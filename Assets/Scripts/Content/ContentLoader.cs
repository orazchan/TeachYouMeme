// Loads everything the leader controls: memes.json, persona.md, buddy_tool.json, actions_contract.json
// Put this on one GameObject in the first scene. Right-click the component > "Reload content" to hot-reload.
using System;
using System.Collections;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace TeachYouMeme.Content
{
    public class ContentLoader : MonoBehaviour
    {
        public static ContentLoader Instance { get; private set; }

        [Tooltip("Optional. If the repo is PUBLIC, the raw URL of the Content folder, e.g. https://raw.githubusercontent.com/<owner>/<repo>/main/Assets/StreamingAssets/Content/ . Then the leader's pushes show up after Reload, without pulling. Leave empty to use the local copy.")]
        public string remoteBaseUrl = "";

        public MemeDatabase Memes { get; private set; }
        public string Persona { get; private set; }
        public JObject BuddyTool { get; private set; }
        public JObject Contract { get; private set; }
        public JObject SampleReplies { get; private set; }   // optional, for building without Claude
        public bool IsLoaded { get; private set; }
        public event Action OnLoaded;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start() => Reload();

        [ContextMenu("Reload content")]
        public void Reload() => StartCoroutine(LoadAll());

        IEnumerator LoadAll()
        {
            string memes = null, persona = null, tool = null, contract = null;
            yield return Fetch("memes.json", t => memes = t);
            yield return Fetch("persona.md", t => persona = t);
            yield return Fetch("buddy_tool.json", t => tool = t);
            yield return Fetch("actions_contract.json", t => contract = t);
            string samples = null;
            yield return Fetch("sample_replies.json", t => samples = t);
            try
            {
                Memes = JsonConvert.DeserializeObject<MemeDatabase>(memes);
                Persona = persona;
                BuddyTool = JObject.Parse(tool);
                Contract = JObject.Parse(contract);
                SampleReplies = samples != null ? JObject.Parse(samples) : null;
                IsLoaded = true;
                Debug.Log($"[Content] Loaded {Memes.memes.Count} memes (v{Memes.version}, updated {Memes.updated}).");
                OnLoaded?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError("[Content] Could not parse content files: " + e.Message);
            }
        }

        IEnumerator Fetch(string file, Action<string> done)
        {
            if (!string.IsNullOrEmpty(remoteBaseUrl))
            {
                using (var req = UnityWebRequest.Get(remoteBaseUrl.TrimEnd('/') + "/" + file + "?t=" + DateTime.UtcNow.Ticks))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) { done(req.downloadHandler.text); yield break; }
                    Debug.LogWarning($"[Content] Remote {file} failed ({req.error}); using the local copy.");
                }
            }
            string path = Application.streamingAssetsPath + "/Content/" + file;
            if (!path.Contains("://"))   // Editor, Windows, Mac: plain file
            {
                if (File.Exists(path)) done(File.ReadAllText(path, Encoding.UTF8));
                else Debug.LogError("[Content] Missing file: " + path);
                yield break;
            }
            using (var req = UnityWebRequest.Get(path))   // Android/WebGL
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) done(req.downloadHandler.text);
                else Debug.LogError($"[Content] Could not load {file}: {req.error}");
            }
        }

        /// Loads a meme image, e.g. meme.images[0] ("images/m12_zhen_de_jia_de_cat.png").
        public IEnumerator LoadImage(string relativePath, Action<Texture2D> done)
        {
            string path = Application.streamingAssetsPath + "/Content/" + relativePath;
            if (!path.Contains("://")) path = "file://" + path;
            using (var req = UnityWebRequestTexture.GetTexture(path))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) done(DownloadHandlerTexture.GetContent(req));
                else Debug.LogWarning($"[Content] Image {relativePath} failed: {req.error}");
            }
        }

        /// Compact meme list appended to the system prompt.
        public string MemeListForPrompt()
        {
            var sb = new StringBuilder();
            foreach (var m in Memes.memes)
                sb.AppendLine($"- {m.id} | {m.zh} ({m.py}) | tag: {m.tag} | meaning: {m.gloss}");
            return sb.ToString();
        }
    }
}
