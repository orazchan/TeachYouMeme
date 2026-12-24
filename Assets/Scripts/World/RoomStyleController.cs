// Room styles: 迷友 can redecorate the lab (meme_lab, student_room, disco_club, craft_room).
// OWNER: Programmer B. Guide: Docs/ROOM_STYLES.md (programmers) and Docs/ROOM_STYLES_VISUAL.md (art).
//
// How it works:
//   • The room right now is a file: <persistentDataPath>/MiyouWorld/room.json
//     Claude will edit this file later (RoomAgent, Programmer A). You can also edit it by hand in Notepad.
//   • Every 0.5 s this script checks the file. If it changed, it checks every value against
//     Content/room_catalog.json and changes the room: light colours, window pictures, decor items.
//   • Bad values are skipped and logged, never crash (same rule as ActionDispatcher).
//   • Mood "neon" shows the style. Other moods (rave, blackout…) cover it for a while.
//
// Until the visual team's models arrive, the items are placeholders made from primitives.
// The disco items (disco ball, DJ booth, boombox) already look like what they are.
//
// Setup: add this component to the Room object. See Docs/ROOM_STYLES.md, section 3.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TeachYouMeme.AI;
using TeachYouMeme.Content;
using TeachYouMeme.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace TeachYouMeme.World
{
    public class RoomStyleController : MonoBehaviour
    {
        [Serializable]
        public class StylePreset
        {
            public string id;
            [Tooltip("Light on 迷友 and the floor.")] public Color main = Color.white;
            [Tooltip("Strips and glowing parts (materials with 'Glow' in their name).")] public Color accent = Color.white;
            [Tooltip("Colour of the dark areas (ambient light).")] public Color shadow = Color.gray;
            [Tooltip("Window_<style>_L picture. Empty = tint the window with Window Tint.")] public Texture2D windowLeft;
            [Tooltip("Window_<style>_R picture. Empty = tint the window with Window Tint.")] public Texture2D windowRight;
            public Color windowTint = Color.white;
        }

        [Serializable]
        public class DecorPrefab
        {
            [Tooltip("Item id from room_catalog.json, e.g. disco_ball")] public string id;
            [Tooltip("Visual B's prefab Decor_<id>. Empty = placeholder.")] public GameObject prefab;
        }

        public static RoomStyleController Instance { get; private set; }

        [Header("Styles (colours + window pictures)")]
        public List<StylePreset> styles = new List<StylePreset>();

        [Header("Decor items (empty = placeholder)")]
        public List<DecorPrefab> decorPrefabs = new List<DecorPrefab>();

        [Header("Room parts (empty = found automatically)")]
        [Tooltip("Lights that take the style's Main colour. Empty = lights whose name starts with 'Lab_Light'.")]
        public List<Light> labLights = new List<Light>();
        [Tooltip("The left window's renderer (the picture). Needed for window pictures.")]
        public Renderer windowLeft;
        [Tooltip("The right window's renderer (the picture).")]
        public Renderer windowRight;
        [Tooltip("Tint glowing materials (name contains 'Glow' or '_Light') with the style's Accent colour.")]
        public bool tintGlowMaterials = true;

        [Header("Testing")]
        [Tooltip("Small buttons at the bottom-left of the game view to switch styles (they write room.json).")]
        public bool showTestButtons = true;
        [Tooltip("Show 迷友's 'say' line in the chat when the room changes.")]
        public bool showSayInChat = true;
        public float checkEverySeconds = 0.5f;

        public string CurrentStyle { get; private set; }
        public string RoomFolder { get; private set; }
        public string RoomFile { get; private set; }
        public bool IsReady { get; private set; }

        /// style id, 迷友's line (may be null)
        public event Action<string, Line> OnRoomChanged;

        // catalog (from Content/room_catalog.json)
        JObject catalog;
        string defaultStyle = "meme_lab";
        readonly List<string> styleIds = new List<string>();
        readonly Dictionary<string, string> slotTypes = new Dictionary<string, string>();   // slot → type
        readonly Dictionary<string, string> itemTypes = new Dictionary<string, string>();   // item → type

        // what the room shows now
        readonly Dictionary<string, Transform> slots = new Dictionary<string, Transform>();
        readonly Dictionary<string, string> decor = new Dictionary<string, string>();       // slot → item
        readonly Dictionary<string, GameObject> decorObjects = new Dictionary<string, GameObject>();

        // the lab's own look, restored for meme_lab
        readonly Dictionary<Light, Color> originalLightColor = new Dictionary<Light, Color>();
        readonly Dictionary<Light, float> originalIntensity = new Dictionary<Light, float>();
        AmbientMode originalAmbientMode;
        Color originalSky, originalEquator, originalGround;
        readonly List<(Material mat, Color emission)> glowMaterials = new List<(Material, Color)>();
        readonly List<(Material mat, Texture tex, Color color)> windowMaterials = new List<(Material, Texture, Color)>();

        // little animations of the placeholder items
        readonly List<(Transform t, Vector3 degreesPerSecond)> spinners = new List<(Transform, Vector3)>();
        readonly List<Transform> beaters = new List<Transform>();
        readonly List<(Transform t, float phase)> bobbers = new List<(Transform, float)>();     // alien classmates breathing / bouncing
        readonly List<(Renderer r, Color c, float phase)> twinklers = new List<(Renderer, Color, float)>(); // fairy light bulbs

        DateTime lastWrite, failedWrite;
        Coroutine transition;

        void Reset() => styles = DefaultStyles();   // when the component is first added

        void Awake()
        {
            Instance = this;
            if (styles == null || styles.Count == 0) styles = DefaultStyles();
        }

        IEnumerator Start()
        {
            // 1. Catalog: same place as the other content files (Remote Base Url on ContentLoader, or StreamingAssets).
            float waited = 0f;
            while ((ContentLoader.Instance == null || !ContentLoader.Instance.IsLoaded) && waited < 5f) { waited += Time.deltaTime; yield return null; }
            string catalogText = null;
            yield return ReadCatalog(t => catalogText = t);
            if (!ParseCatalog(catalogText)) { enabled = false; yield break; }

            // 2. The folder 迷友 may edit: room.json + a copy of the catalog.
            RoomFolder = Path.Combine(Application.persistentDataPath, "MiyouWorld");
            RoomFile = Path.Combine(RoomFolder, "room.json");
            Directory.CreateDirectory(RoomFolder);
            File.WriteAllText(Path.Combine(RoomFolder, "room_catalog.json"), catalogText);
            if (!File.Exists(RoomFile)) WriteRoomFile(defaultStyle, null);
            Debug.Log("[RoomStyle] Room file: " + RoomFile);

            // 3. The lab's own look, so meme_lab can bring it back.
            yield return null;   // let MoodController set its first mood
            RememberLabLook();
            FindSlots();

            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.onMood.AddListener(OnMood);

            // 4. Show the saved room (no animation), then keep checking the file.
            CurrentStyle = defaultStyle;
            ReadRoomFile(false);
            IsReady = true;
            while (true)
            {
                yield return new WaitForSeconds(checkEverySeconds);
                ReadRoomFile(true);
            }
        }

        void Update()
        {
            spinners.RemoveAll(s => s.t == null);
            foreach (var s in spinners) s.t.Rotate(s.degreesPerSecond * Time.deltaTime, Space.Self);
            beaters.RemoveAll(b => b == null);
            float beat = 1f + 0.04f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 2f));   // 120 bpm
            foreach (var b in beaters) b.localScale = Vector3.one * beat;
            bobbers.RemoveAll(b => b.t == null);
            foreach (var b in bobbers)
                b.t.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 2.2f + b.phase)) * 0.06f, 0f);
            twinklers.RemoveAll(w => w.r == null);
            foreach (var w in twinklers)
            {
                float k = 1.2f + Mathf.Sin(Time.time * 2.5f + w.phase) * 0.8f;
                w.r.material.SetColor("_EmissionColor", w.c * k);
            }
        }

        // ---------- public: switch style (writes room.json, like Claude will) ----------

        /// Writes room.json with the style's default items. The file check then changes the room.
        public void SetStyle(string styleId)
        {
            if (!IsReady) { Debug.LogWarning("[RoomStyle] Not ready yet."); return; }
            if (!styleIds.Contains(styleId)) { Debug.LogWarning("[RoomStyle] Unknown style " + styleId); return; }
            WriteRoomFile(styleId, CannedSay(styleId));
        }

        [ContextMenu("Style: meme_lab")] void TestLab() => SetStyle("meme_lab");
        [ContextMenu("Style: student_room")] void TestDorm() => SetStyle("student_room");
        [ContextMenu("Style: disco_club")] void TestDisco() => SetStyle("disco_club");
        [ContextMenu("Style: craft_room")] void TestCraft() => SetStyle("craft_room");
        [ContextMenu("Open room folder")] void OpenFolder() { if (RoomFolder != null) Application.OpenURL("file://" + RoomFolder); }

        // ---------- catalog ----------

        IEnumerator ReadCatalog(Action<string> done)
        {
            const string file = "room_catalog.json";
            string remote = ContentLoader.Instance != null ? ContentLoader.Instance.remoteBaseUrl?.Trim().Trim('"') : null;
            if (!string.IsNullOrEmpty(remote))
            {
                if (remote.StartsWith("http://") || remote.StartsWith("https://"))
                {
                    using (var req = UnityWebRequest.Get(remote.TrimEnd('/') + "/" + file))
                    {
                        yield return req.SendWebRequest();
                        if (req.result == UnityWebRequest.Result.Success) { done(req.downloadHandler.text); yield break; }
                    }
                }
                else
                {
                    string folder = remote.StartsWith("file://") ? new Uri(remote).LocalPath : remote;
                    string p = Path.Combine(folder, file);
                    if (File.Exists(p)) { done(File.ReadAllText(p)); yield break; }
                }
            }
            string local = Path.Combine(Application.streamingAssetsPath, "Content", file);
            if (File.Exists(local)) { done(File.ReadAllText(local)); yield break; }
            done(null);
        }

        bool ParseCatalog(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                Debug.LogError("[RoomStyle] room_catalog.json not found (pull the repo). Room styles are off; the game still works.");
                return false;
            }
            try
            {
                catalog = JObject.Parse(text);
                defaultStyle = (string)catalog["default_style"] ?? "meme_lab";
                foreach (var s in (JArray)catalog["styles"]) styleIds.Add((string)s["id"]);
                foreach (var p in ((JObject)catalog["slots"]).Properties()) slotTypes[p.Name] = (string)p.Value;
                foreach (var p in ((JObject)catalog["items"]).Properties()) itemTypes[p.Name] = (string)p.Value;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[RoomStyle] room_catalog.json is broken: " + e.Message);
                return false;
            }
        }

        JObject DefaultDecorOf(string styleId)
        {
            var s = ((JArray)catalog["styles"]).FirstOrDefault(x => (string)x["id"] == styleId);
            return s?["default_decor"] as JObject ?? new JObject();
        }

        // ---------- room.json ----------

        void WriteRoomFile(string styleId, Line say)
        {
            var dec = new JObject();
            var defaults = DefaultDecorOf(styleId);
            foreach (var slot in slotTypes.Keys) dec[slot] = (string)defaults[slot] ?? "";
            var room = new JObject { ["style"] = styleId, ["decor"] = dec };
            if (say != null) room["say"] = new JObject { ["zh"] = say.zh, ["py"] = say.py, ["en"] = say.en };
            string tmp = RoomFile + ".tmp";
            File.WriteAllText(tmp, room.ToString(Formatting.Indented));
            if (File.Exists(RoomFile)) File.Delete(RoomFile);
            File.Move(tmp, RoomFile);
        }

        void ReadRoomFile(bool animate)
        {
            if (!File.Exists(RoomFile)) return;
            DateTime t = File.GetLastWriteTimeUtc(RoomFile);
            if (t == lastWrite) return;

            JObject room;
            try { room = JObject.Parse(File.ReadAllText(RoomFile)); }
            catch (Exception e)
            {
                // Maybe Claude is still writing: keep the old room and try again next time.
                if (t != failedWrite) { Debug.LogWarning("[RoomStyle] room.json is not valid JSON yet, keeping the old room. " + e.Message); failedWrite = t; }
                return;
            }
            lastWrite = t;
            Apply(room, animate);
        }

        void Apply(JObject room, bool animate)
        {
            // Style: unknown → keep the current one.
            string style = (string)room["style"];
            if (string.IsNullOrEmpty(style) || !styleIds.Contains(style))
            {
                Debug.LogWarning($"[RoomStyle] Unknown style '{style}', keeping '{CurrentStyle}'.");
                style = CurrentStyle;
            }

            // Decor: check every slot. Unknown item or wrong type → keep what is there.
            var wanted = new Dictionary<string, string>();
            var dec = room["decor"] as JObject;
            foreach (var slot in slotTypes.Keys)
            {
                string item = dec?[slot] != null ? ((string)dec[slot] ?? "") : "";
                string now = decor.TryGetValue(slot, out var n) ? n : "";
                if (item != "" && (!itemTypes.TryGetValue(item, out var type) || type != slotTypes[slot]))
                {
                    Debug.LogWarning($"[RoomStyle] '{item}' cannot go in slot '{slot}' (unknown item or wrong type). Keeping '{now}'.");
                    item = now;
                }
                wanted[slot] = item;
            }
            if (dec != null)
                foreach (var p in dec.Properties())
                    if (!slotTypes.ContainsKey(p.Name)) Debug.LogWarning($"[RoomStyle] Unknown slot '{p.Name}', skipped.");

            bool same = style == CurrentStyle && wanted.All(w => (decor.TryGetValue(w.Key, out var n) ? n : "") == w.Value);
            if (same && animate) return;

            Line say = null;
            if (room["say"] is JObject s && !string.IsNullOrEmpty((string)s["zh"]))
                say = new Line { zh = (string)s["zh"], py = (string)s["py"], en = (string)s["en"] };

            if (transition != null) StopCoroutine(transition);
            transition = StartCoroutine(Change(style, wanted, say, animate));
        }

        IEnumerator Change(string style, Dictionary<string, string> wanted, Line say, bool animate)
        {
            Debug.Log($"[RoomStyle] {CurrentStyle} → {style}  ({string.Join(", ", wanted.Where(w => w.Value != "").Select(w => w.Key + "=" + w.Value))})");
            if (animate) yield return FadeLights(1f, 0.15f, 0.4f);     // dim
            CurrentStyle = style;
            ApplyLook(style);
            ApplyDecor(wanted);
            if (animate)
            {
                yield return FadeLights(0.15f, 1f, 0.5f);              // lights back
                var d = FindObjectOfType<ActionDispatcher>();
                d?.Run(new List<BuddyAction>
                {
                    new BuddyAction { type = "buddy_emotion", value = style == defaultStyle ? "happy" : "laughing" },
                    new BuddyAction { type = "buddy_action", value = "spin" }
                });
                if (say != null && showSayInChat)
                {
                    var chat = FindObjectOfType<ChatUI>();
                    if (chat != null && chat.IsReady) chat.AddBotLines(new List<Line> { say });
                }
            }
            OnRoomChanged?.Invoke(style, say);
            transition = null;
        }

        // ---------- look: lights, ambient, glow, windows ----------

        void RememberLabLook()
        {
            if (labLights.Count == 0)
                labLights = FindObjectsOfType<Light>().Where(l => l.name.StartsWith("Lab_Light")).ToList();
            if (labLights.Count == 0)   // greybox scene: use the scene's lights (not the robot's)
                labLights = FindObjectsOfType<Light>().Where(l => !IsUnderRobot(l.transform)).ToList();
            foreach (var l in labLights.Where(l => l != null))
            {
                originalLightColor[l] = l.color;
                originalIntensity[l] = l.intensity;
            }

            originalAmbientMode = RenderSettings.ambientMode;
            originalSky = RenderSettings.ambientSkyColor;
            originalEquator = RenderSettings.ambientEquatorColor;
            originalGround = RenderSettings.ambientGroundColor;

            if (tintGlowMaterials)
                foreach (var r in FindObjectsOfType<Renderer>())
                {
                    if (IsUnderRobot(r.transform) || r.transform.IsChildOf(transform)) continue;
                    if (!r.sharedMaterials.Any(m => m != null && IsGlowName(m.name))) continue;
                    foreach (var m in r.materials)   // instances, so the project's material files are not changed
                        if (m != null && IsGlowName(m.name) && m.HasProperty("_EmissionColor"))
                            glowMaterials.Add((m, m.GetColor("_EmissionColor")));
                }

            // Greybox room (RoomSpots): its one window is the left window.
            if (windowLeft == null && RoomSpots.Instance != null && RoomSpots.Instance.WindowObject != null)
                windowLeft = RoomSpots.Instance.WindowObject.GetComponent<Renderer>();
            foreach (var w in new[] { windowLeft, windowRight })
                if (w != null) windowMaterials.Add((w.material, w.material.mainTexture, w.material.color));
            if (windowLeft == null)
                Debug.Log("[RoomStyle] Tip: drag the window renderers into Window Left / Window Right to change the window pictures.");
            Debug.Log($"[RoomStyle] Ready: {labLights.Count} lab lights, {glowMaterials.Count} glow materials, {windowMaterials.Count} windows.");
        }

        /// Glowing strips: materials with 'Glow' in the name, or the lab's coloured light materials (Green_Light, Pink_Light…).
        static bool IsGlowName(string n) => n.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("_Light", StringComparison.OrdinalIgnoreCase) >= 0;

        bool IsUnderRobot(Transform t) => RobotController.Instance != null && t.IsChildOf(RobotController.Instance.transform);

        void ApplyLook(string style)
        {
            var p = styles.Find(x => x.id == style);
            bool lab = style == defaultStyle || p == null;
            if (!lab && p == null) Debug.LogWarning($"[RoomStyle] No colours for '{style}' in the Styles list, using the lab look.");

            foreach (var l in labLights.Where(l => l != null && originalLightColor.ContainsKey(l)))
            {
                l.color = lab ? originalLightColor[l] : p.main;
                l.intensity = originalIntensity[l];
            }

            if (lab)
            {
                RenderSettings.ambientMode = originalAmbientMode;
                RenderSettings.ambientSkyColor = originalSky;
                RenderSettings.ambientEquatorColor = originalEquator;
                RenderSettings.ambientGroundColor = originalGround;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = p.shadow;
            }

            foreach (var g in glowMaterials.Where(g => g.mat != null))
            {
                g.mat.EnableKeyword("_EMISSION");
                g.mat.SetColor("_EmissionColor", lab ? g.emission : p.accent * 2f);
            }

            for (int i = 0; i < windowMaterials.Count; i++)
            {
                var w = windowMaterials[i];
                if (w.mat == null) continue;
                Texture2D picture = lab ? null : (i == 0 ? p.windowLeft : p.windowRight);
                w.mat.mainTexture = lab ? w.tex : (picture != null ? picture : w.tex);
                w.mat.color = lab ? w.color : (picture != null ? Color.white : p.windowTint);
            }
        }

        IEnumerator FadeLights(float from, float to, float seconds)
        {
            for (float k = 0f; k < 1f; k += Time.deltaTime / seconds)
            {
                float f = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
                foreach (var l in labLights.Where(l => l != null && originalIntensity.ContainsKey(l))) l.intensity = originalIntensity[l] * f;
                yield return null;
            }
            foreach (var l in labLights.Where(l => l != null && originalIntensity.ContainsKey(l))) l.intensity = originalIntensity[l] * to;
        }

        void OnMood(string mood)
        {
            // Other moods cover the style. Back to neon → show the style again (after the mood scripts ran).
            if (mood == "neon" && IsReady) StartCoroutine(ReapplyLook());
        }

        IEnumerator ReapplyLook()
        {
            yield return null;
            yield return null;
            ApplyLook(CurrentStyle);
        }

        // ---------- decor items ----------

        void FindSlots()
        {
            foreach (var slot in slotTypes.Keys)
            {
                var t = transform.Find("DecorSlots/" + slot);
                if (t == null)
                {
                    // A slot somewhere else in the scene: an EMPTY object with exactly this name (not a lab mesh).
                    var go = GameObject.Find(slot);
                    if (go != null && go.GetComponent<Renderer>() == null) t = go.transform;
                }
                if (t == null) t = CreateSlot(slot);
                slots[slot] = t;
            }
        }

        Transform CreateSlot(string slot)
        {
            var root = transform.Find("DecorSlots");
            if (root == null) { root = new GameObject("DecorSlots").transform; root.SetParent(transform, false); }
            var t = new GameObject(slot).transform;
            t.SetParent(root, false);
            var greybox = FindObjectOfType<RoomSpots>();
            if (greybox != null && greybox.buildGreyboxRoom)
            {
                // The repo's greybox room: fixed places that don't cover the 8 meme spots.
                t.position = greybox.transform.TransformPoint(GreyboxPosition(slot));
                if (slot.StartsWith("desk"))   // the greybox has no desks, so make a small one
                {
                    var desk = Placeholder.Make(PrimitiveType.Cube, "Desk_" + slot, root, Vector3.zero, new Vector3(0.6f, 0.75f, 0.45f), Placeholder.Hex("#3A2440"));
                    desk.transform.position = t.position - new Vector3(0f, 0.375f, 0f);
                }
                return t;
            }
            // Another room: a first guess near 迷友. Programmer B moves the slots (see ROOM_STYLES_VISUAL.md).
            var robot = FindObjectOfType<RobotController>();
            Vector3 c = robot != null ? robot.transform.position : transform.position;
            t.position = c + DefaultOffset(slot);
            Debug.Log($"[RoomStyle] Made slot '{slot}' near 迷友. Move it to a good place (right-click the component → Create decor slots, then save the scene).");
            return t;
        }

        /// Slot places in the greybox room (RoomSpots.BuildRoom): floor y = 0, back wall z = 3, ceiling y ≈ 3.25.
        static Vector3 GreyboxPosition(string slot)
        {
            switch (slot)
            {
                case "ceiling": return new Vector3(0.3f, 3.2f, 2.2f);    // above 迷友, in front of the window
                case "floor_l": return new Vector3(-1.9f, 0f, 2.3f);     // under the wall_left poster
                case "floor_r": return new Vector3(0.7f, 0f, 2.4f);      // between the window and the shelf, lower than both
                case "desk_l": return new Vector3(-2.7f, 0.75f, 0.9f);   // small desk, front left
                case "desk_r": return new Vector3(0.9f, 0.75f, 0.7f);    // small desk, front right
                default: return Vector3.zero;
            }
        }

        static Vector3 DefaultOffset(string slot)
        {
            switch (slot)
            {
                case "ceiling": return new Vector3(0f, 3.0f, 0.8f);
                case "floor_l": return new Vector3(-2.0f, 0f, 0.6f);
                case "floor_r": return new Vector3(2.0f, 0f, 0.6f);
                case "desk_l": return new Vector3(-1.4f, 0.75f, 1.4f);
                case "desk_r": return new Vector3(1.4f, 0.75f, 1.4f);
                default: return Vector3.zero;
            }
        }

        /// Edit mode: right-click the component → creates the 5 slot objects so you can move them and save the scene.
        [ContextMenu("Create decor slots")]
        void CreateSlotsInEditor()
        {
            var names = slotTypes.Count > 0 ? slotTypes.Keys.ToList() : new List<string> { "ceiling", "floor_l", "floor_r", "desk_l", "desk_r" };
            foreach (var slot in names)
            {
                if (transform.Find("DecorSlots/" + slot) != null) continue;
                var t = CreateSlot(slot);
#if UNITY_EDITOR
                UnityEditor.Undo.RegisterCreatedObjectUndo(t.gameObject, "Create decor slot");
#endif
            }
        }

        void ApplyDecor(Dictionary<string, string> wanted)
        {
            foreach (var w in wanted)
            {
                string now = decor.TryGetValue(w.Key, out var n) ? n : "";
                if (now == w.Value && (w.Value == "" || decorObjects.ContainsKey(w.Key))) continue;
                if (decorObjects.TryGetValue(w.Key, out var old) && old != null) Destroy(old);
                decorObjects.Remove(w.Key);
                decor[w.Key] = w.Value;
                if (w.Value == "" || !slots.TryGetValue(w.Key, out var slot) || slot == null) continue;

                var prefab = decorPrefabs.Find(x => x.id == w.Value)?.prefab ?? Resources.Load<GameObject>("Decor/Decor_" + w.Value);
                GameObject go = prefab != null ? Instantiate(prefab, slot) : MakePlaceholder(w.Value, itemTypes[w.Value], slot);
                go.name = "Decor_" + w.Value;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                if (w.Value.Contains("alien")) FaceCamera(go.transform);   // classmates look at the player
                decorObjects[w.Key] = go;
                StartCoroutine(PopIn(go.transform));
            }
        }

        /// Turns a character so it faces the player camera (only around the vertical axis).
        static void FaceCamera(Transform t)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 dir = cam.transform.position - t.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
        }

        IEnumerator PopIn(Transform t)
        {
            Vector3 end = t.localScale;
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime * 3f)
            {
                t.localScale = end * Mathf.SmoothStep(0f, 1f, k);
                yield return null;
            }
            if (t != null) t.localScale = end;
        }

        // ---------- placeholder items (until Visual B's prefabs arrive) ----------

        GameObject MakePlaceholder(string id, string type, Transform parent)
        {
            var root = new GameObject("Decor_" + id);
            root.transform.SetParent(parent, false);
            switch (id)
            {
                case "disco_ball": BuildDiscoBall(root.transform); break;
                case "dj_booth": BuildDjBooth(root.transform); break;
                case "boombox": BuildBoombox(root.transform); break;
                case "fairy_lights": BuildFairyLights(root.transform); break;
                case "cat_plush": BuildCatPlush(root.transform); break;
                case "alien_student": BuildAlienStudent(root.transform); break;
                case "scorpion_alien": BuildScorpionAlien(root.transform); break;
                default: BuildBox(root.transform, id, type); break;
            }
            return root;
        }

        // Hanging: pivot at the top. A mirror ball on a rod, turning slowly, with coloured spots sweeping the room.
        void BuildDiscoBall(Transform root)
        {
            Placeholder.Make(PrimitiveType.Cylinder, "Rod", root, new Vector3(0f, -0.3f, 0f), new Vector3(0.03f, 0.3f, 0.03f), Placeholder.Ink);
            var ball = Placeholder.Make(PrimitiveType.Sphere, "Ball", root, new Vector3(0f, -0.85f, 0f), Vector3.one * 0.5f, Color.white);
            var m = ball.GetComponent<Renderer>().material;
            m.mainTexture = MirrorTiles();
            m.mainTextureScale = new Vector2(6f, 3f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.9f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);   // URP
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.95f);   // Built-in
            SetGlow(ball, new Color(0.35f, 0.3f, 0.45f));
            spinners.Add((ball.transform, new Vector3(0f, 25f, 0f)));

            Color[] colors = { Placeholder.Pink, Placeholder.Green, Placeholder.Hex("#B07CFF"), Placeholder.Hex("#5FE3FF") };
            for (int i = 0; i < colors.Length; i++)
            {
                var spot = new GameObject("Spot_" + i).AddComponent<Light>();
                spot.transform.SetParent(ball.transform, false);
                spot.transform.localRotation = Quaternion.Euler(40f, i * 90f, 0f);   // outwards and down
                spot.type = LightType.Spot;
                spot.color = colors[i];
                spot.intensity = 4f;
                spot.range = 10f;
                spot.spotAngle = 24f;
                spot.shadows = LightShadows.None;
            }
        }

        static Texture2D MirrorTiles()
        {
            var tex = new Texture2D(64, 64) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var rnd = new System.Random(7);
            for (int ty = 0; ty < 8; ty++)
                for (int tx = 0; tx < 8; tx++)
                {
                    float g = 0.6f + 0.4f * (float)rnd.NextDouble();
                    for (int y = 0; y < 8; y++)
                        for (int x = 0; x < 8; x++)
                        {
                            bool grout = x == 0 || y == 0;
                            tex.SetPixel(tx * 8 + x, ty * 8 + y, grout ? new Color(0.15f, 0.15f, 0.18f) : new Color(g, g, g * 1.05f));
                        }
                }
            tex.Apply();
            return tex;
        }

        // Floor: pivot at the bottom, front faces the camera (−Z). Inside 1.2 × 1.2 × 1.6 m.
        void BuildDjBooth(Transform root)
        {
            Placeholder.Make(PrimitiveType.Cube, "Desk", root, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.9f, 0.55f), Placeholder.Ink);
            var strip1 = Placeholder.Make(PrimitiveType.Cube, "GlowStrip", root, new Vector3(0f, 0.72f, -0.28f), new Vector3(1.12f, 0.06f, 0.02f), Placeholder.Pink);
            var strip2 = Placeholder.Make(PrimitiveType.Cube, "GlowStrip2", root, new Vector3(0f, 0.2f, -0.28f), new Vector3(1.12f, 0.04f, 0.02f), Placeholder.Green);
            SetGlow(strip1, Placeholder.Pink * 2.5f);
            SetGlow(strip2, Placeholder.Green * 2.5f);
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                var deck = Placeholder.Make(PrimitiveType.Cylinder, "Turntable", root, new Vector3(x, 0.91f, 0f), new Vector3(0.34f, 0.01f, 0.34f), new Color(0.08f, 0.08f, 0.1f));
                var label = Placeholder.Make(PrimitiveType.Cube, "Label", deck.transform, new Vector3(0.25f, 1.2f, 0f), new Vector3(0.3f, 0.5f, 0.12f), x < 0 ? Placeholder.Pink : Placeholder.Green);
                SetGlow(label, (x < 0 ? Placeholder.Pink : Placeholder.Green) * 1.5f);
                spinners.Add((deck.transform, new Vector3(0f, x < 0 ? 200f : -200f, 0f)));
            }
            var mixer = Placeholder.Make(PrimitiveType.Cube, "Mixer", root, new Vector3(0f, 0.93f, 0f), new Vector3(0.18f, 0.05f, 0.26f), Placeholder.Plum);
            SetGlow(mixer, Placeholder.Plum * 1.5f);
        }

        // Desk: pivot at the bottom. Inside 0.4 × 0.4 × 0.4 m. It bounces to a 120 bpm beat.
        void BuildBoombox(Transform root)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            Placeholder.Make(PrimitiveType.Cube, "Case", body, new Vector3(0f, 0.11f, 0f), new Vector3(0.38f, 0.2f, 0.1f), Placeholder.Plum);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                var spk = Placeholder.Make(PrimitiveType.Cylinder, "Speaker", body, new Vector3(x, 0.11f, -0.052f), new Vector3(0.13f, 0.006f, 0.13f), Placeholder.Ink);
                spk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var cone = Placeholder.Make(PrimitiveType.Cylinder, "Cone", body, new Vector3(x, 0.11f, -0.058f), new Vector3(0.05f, 0.004f, 0.05f), Placeholder.Pink);
                cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                SetGlow(cone, Placeholder.Pink * 2f);
            }
            Placeholder.Make(PrimitiveType.Cube, "Handle", body, new Vector3(0f, 0.255f, 0f), new Vector3(0.26f, 0.02f, 0.02f), Placeholder.Ink);
            Placeholder.Make(PrimitiveType.Cube, "PostL", body, new Vector3(-0.12f, 0.23f, 0f), new Vector3(0.02f, 0.05f, 0.02f), Placeholder.Ink);
            Placeholder.Make(PrimitiveType.Cube, "PostR", body, new Vector3(0.12f, 0.23f, 0f), new Vector3(0.02f, 0.05f, 0.02f), Placeholder.Ink);
            beaters.Add(body);
        }

        // ---------- student_room placeholders ----------

        // Hanging: a sagging wire with 11 warm bulbs that twinkle. Pivot at the top.
        void BuildFairyLights(Transform root)
        {
            Color warm = Placeholder.Hex("#FFC46B");
            Color[] tints = { warm, Placeholder.Pink, warm, Placeholder.Hex("#FFE9A8") };
            const int n = 11;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);              // 0 … 1 along the wire
                float x = (u - 0.5f) * 2.8f;
                float y = -0.08f - Mathf.Sin(u * Mathf.PI) * 0.3f;   // the wire sags in the middle
                if (i < n - 1)
                {
                    float u2 = (i + 1) / (float)(n - 1);
                    var a = new Vector3(x, y, 0f);
                    var b = new Vector3((u2 - 0.5f) * 2.8f, -0.08f - Mathf.Sin(u2 * Mathf.PI) * 0.3f, 0f);
                    var wire = Placeholder.Make(PrimitiveType.Cylinder, "Wire", root, (a + b) / 2f, new Vector3(0.012f, (b - a).magnitude / 2f, 0.012f), Placeholder.Ink);
                    wire.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                }
                var c = tints[i % tints.Length];
                var bulb = Placeholder.Make(PrimitiveType.Sphere, "Bulb", root, new Vector3(x, y - 0.06f, 0f), new Vector3(0.07f, 0.09f, 0.07f), c);
                SetGlow(bulb, c * 2f);
                twinklers.Add((bulb.GetComponent<Renderer>(), c, i * 1.3f));
            }
            var glow = new GameObject("WarmGlow").AddComponent<Light>();   // one soft light so the room feels warm
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(0f, -0.5f, -0.3f);
            glow.type = LightType.Point;
            glow.color = warm;
            glow.intensity = 1.5f;
            glow.range = 4f;
        }

        // Desk: a round little cat. Pivot at the bottom.
        void BuildCatPlush(Transform root)
        {
            Color fur = Placeholder.Hex("#F6C9A0");
            Placeholder.Make(PrimitiveType.Sphere, "Body", root, new Vector3(0f, 0.09f, 0.02f), new Vector3(0.24f, 0.18f, 0.2f), fur);
            Placeholder.Make(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 0.22f, -0.03f), new Vector3(0.19f, 0.16f, 0.16f), fur);
            foreach (float x in new[] { -0.055f, 0.055f })
            {
                var ear = Placeholder.Make(PrimitiveType.Cube, "Ear", root, new Vector3(x, 0.3f, -0.02f), new Vector3(0.05f, 0.05f, 0.03f), fur);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Placeholder.Make(PrimitiveType.Sphere, "Eye", root, new Vector3(x * 0.8f, 0.23f, -0.105f), new Vector3(0.025f, 0.03f, 0.01f), Placeholder.Ink);
            }
            Placeholder.Make(PrimitiveType.Sphere, "Nose", root, new Vector3(0f, 0.205f, -0.11f), new Vector3(0.015f, 0.012f, 0.01f), Placeholder.Pink);
            var tail = Placeholder.Make(PrimitiveType.Capsule, "Tail", root, new Vector3(0.12f, 0.1f, 0.1f), new Vector3(0.04f, 0.08f, 0.04f), fur);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
        }

        // Floor: an alien classmate with a big head, antennae and a backpack, bouncing a little. Faces the camera (-Z here = towards the player).
        void BuildAlienStudent(Transform root)
        {
            var body = new GameObject("Body").transform;   // this part bounces
            body.SetParent(root, false);
            bobbers.Add((body, 0f));
            Color skin = Placeholder.Hex("#9EE6A0");
            Placeholder.Make(PrimitiveType.Capsule, "Torso", body, new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.3f, 0.32f), Placeholder.Hex("#7A1452"));   // hoodie
            Placeholder.Make(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.98f, 0f), new Vector3(0.55f, 0.48f, 0.5f), skin);
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                Placeholder.Make(PrimitiveType.Sphere, "Eye", body, new Vector3(x, 1.0f, -0.22f), new Vector3(0.14f, 0.17f, 0.06f), Placeholder.Ink);
                Placeholder.Make(PrimitiveType.Sphere, "Shine", body, new Vector3(x + 0.03f, 1.04f, -0.25f), new Vector3(0.04f, 0.04f, 0.02f), Color.white);
                var stalk = Placeholder.Make(PrimitiveType.Cylinder, "Antenna", body, new Vector3(x * 0.9f, 1.3f, 0f), new Vector3(0.025f, 0.1f, 0.025f), skin);
                stalk.transform.localRotation = Quaternion.Euler(0f, 0f, x < 0 ? 20f : -20f);
                var tip = Placeholder.Make(PrimitiveType.Sphere, "AntennaTip", body, new Vector3(x * 1.45f, 1.4f, 0f), Vector3.one * 0.07f, Placeholder.Pink);
                SetGlow(tip, Placeholder.Pink * 2f);
                Placeholder.Make(PrimitiveType.Capsule, "Leg", body, new Vector3(x * 0.8f, 0.12f, 0f), new Vector3(0.1f, 0.12f, 0.1f), skin);
            }
            Placeholder.Make(PrimitiveType.Cube, "Backpack", body, new Vector3(0f, 0.5f, 0.2f), new Vector3(0.3f, 0.34f, 0.14f), Placeholder.Green);
            Placeholder.Make(PrimitiveType.Cube, "Book", body, new Vector3(0.2f, 0.42f, -0.12f), new Vector3(0.05f, 0.2f, 0.15f), Placeholder.Hex("#FFC46B"));
        }

        // Floor: a friendly scorpion alien — round body, six legs, two claws and a curled tail with a glowing tip.
        void BuildScorpionAlien(Transform root)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            bobbers.Add((body, 1.6f));
            Color shell = Placeholder.Hex("#B07CFF");
            Color dark = Placeholder.Hex("#5B3A8C");
            Placeholder.Make(PrimitiveType.Sphere, "Shell", body, new Vector3(0f, 0.25f, 0f), new Vector3(0.55f, 0.28f, 0.6f), shell);
            Placeholder.Make(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.3f, -0.3f), new Vector3(0.3f, 0.22f, 0.22f), shell);
            foreach (float x in new[] { -0.07f, 0.07f })
                Placeholder.Make(PrimitiveType.Sphere, "Eye", body, new Vector3(x, 0.36f, -0.4f), new Vector3(0.08f, 0.1f, 0.04f), Placeholder.Ink);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)   // three legs per side
                {
                    var leg = Placeholder.Make(PrimitiveType.Capsule, "Leg", body, new Vector3(side * 0.3f, 0.12f, -0.12f + i * 0.14f), new Vector3(0.05f, 0.13f, 0.05f), dark);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, side * 55f);
                }
                var arm = Placeholder.Make(PrimitiveType.Capsule, "Arm", body, new Vector3(side * 0.2f, 0.25f, -0.42f), new Vector3(0.06f, 0.12f, 0.06f), dark);
                arm.transform.localRotation = Quaternion.Euler(70f, side * -25f, 0f);
                Placeholder.Make(PrimitiveType.Sphere, "Claw", body, new Vector3(side * 0.26f, 0.28f, -0.58f), new Vector3(0.13f, 0.09f, 0.15f), shell);
            }
            // Tail: segments curling up and over the back.
            for (int i = 0; i < 5; i++)
            {
                float a = i / 4f * Mathf.PI * 0.75f;
                Placeholder.Make(PrimitiveType.Sphere, "Tail", body, new Vector3(0f, 0.3f + Mathf.Sin(a) * 0.55f, 0.3f + Mathf.Cos(a) * 0.25f - i * 0.03f), Vector3.one * (0.17f - i * 0.02f), i % 2 == 0 ? shell : dark);
            }
            var sting = Placeholder.Make(PrimitiveType.Sphere, "Stinger", body, new Vector3(0f, 0.78f, -0.02f), new Vector3(0.1f, 0.13f, 0.1f), Placeholder.Green);
            SetGlow(sting, Placeholder.Green * 2.5f);
            Placeholder.Make(PrimitiveType.Cube, "Hat", body, new Vector3(0f, 0.43f, -0.3f), new Vector3(0.2f, 0.03f, 0.2f), Placeholder.Ink);   // a little graduation cap
            Placeholder.Make(PrimitiveType.Cube, "HatTop", body, new Vector3(0f, 0.47f, -0.3f), new Vector3(0.28f, 0.015f, 0.28f), Placeholder.Ink);
        }

        // Any other item: a coloured box of the slot's size with the item name on it.
        void BuildBox(Transform root, string id, string type)
        {
            Vector3 size = type == "ceiling" ? new Vector3(2f, 0.12f, 0.12f) : type == "floor" ? new Vector3(0.8f, 1f, 0.8f) : new Vector3(0.25f, 0.25f, 0.25f);
            float y = type == "ceiling" ? -size.y / 2f : size.y / 2f;
            var rnd = new System.Random(id.GetHashCode());
            var color = Color.HSVToRGB((float)rnd.NextDouble(), 0.45f, 0.95f);
            Placeholder.Make(PrimitiveType.Cube, "Box", root, new Vector3(0f, y, 0f), size, color);

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root, false);
            label.transform.localPosition = new Vector3(0f, y, -size.z / 2f - 0.01f);
            if (UIStyle.Font != null) label.font = UIStyle.Font;
            label.text = id;
            label.fontSize = type == "desk" ? 0.8f : 2f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Placeholder.Ink;
            label.rectTransform.sizeDelta = new Vector2(size.x, size.y);
        }

        static void SetGlow(GameObject go, Color emission)
        {
            var m = go.GetComponent<Renderer>().material;
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
        }

        // ---------- defaults (placeholders until the visual team's style cards arrive) ----------

        public static List<StylePreset> DefaultStyles()
        {
            return new List<StylePreset>
            {
                new StylePreset { id = "meme_lab" },   // the lab's own lights and windows
                new StylePreset { id = "student_room", main = Placeholder.Hex("#FFD6A0"), accent = Placeholder.Hex("#FFB86B"), shadow = Placeholder.Hex("#3A2430"), windowTint = Placeholder.Hex("#6A5A8C") },
                new StylePreset { id = "disco_club",   main = Placeholder.Hex("#E7B8FF"), accent = Placeholder.Hex("#FF4FD8"), shadow = Placeholder.Hex("#2A0B3D"), windowTint = Placeholder.Hex("#FF3FA4") },
                new StylePreset { id = "craft_room",   main = Placeholder.Hex("#FFF1D6"), accent = Placeholder.Hex("#86D24A"), shadow = Placeholder.Hex("#4A3A2E"), windowTint = Placeholder.Hex("#FFC977") },
            };
        }

        static Line CannedSay(string style)
        {
            switch (style)
            {
                case "disco_club": return new Line { zh = "舞廳開張囉！", py = "Wǔtīng kāizhāng luo!", en = "The disco is open!" };
                case "student_room": return new Line { zh = "宿舍模式啟動～", py = "Sùshè móshì qǐdòng~", en = "Dorm mode on~" };
                case "craft_room": return new Line { zh = "來做勞作吧！", py = "Lái zuò láozuò ba!", en = "Let's do some crafts!" };
                default: return new Line { zh = "回實驗室囉。", py = "Huí shíyànshì luo.", en = "Back to the lab." };
            }
        }

        // ---------- test buttons ----------

        void OnGUI()
        {
            if (!showTestButtons || !IsReady) return;
            float w = 92f, h = 26f, x = 10f, y = Screen.height - 78f;
            GUI.Label(new Rect(x, y - 20f, 300f, 20f), "Room style: " + CurrentStyle);
            string[] ids = { "meme_lab", "student_room", "disco_club", "craft_room" };
            for (int i = 0; i < ids.Length; i++)
                if (styleIds.Contains(ids[i]) && GUI.Button(new Rect(x + i * (w + 4f), y, w, h), ids[i])) SetStyle(ids[i]);
        }
    }
}
