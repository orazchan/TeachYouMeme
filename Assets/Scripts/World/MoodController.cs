// Room lighting for the 5 moods: neon, glitch, acid_rain, rave, blackout.
// OWNER: Programmer B. Visual B can tweak the colours in the Inspector (or replace with real lighting presets).
//
// Uses the scene's Directional Light (finds it, or creates one), the ambient light, the camera background
// and the window colour from RoomSpots. Listens to ActionDispatcher.onMood by itself.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachYouMeme.World
{
    public class MoodController : MonoBehaviour
    {
        [Serializable]
        public class MoodPreset
        {
            public string name;
            public Color lightColor = Color.white;
            public float lightIntensity = 1f;
            public Color ambient = Color.gray;
            public Color background = Color.black;
            public Color window = Color.gray;
            public bool flicker;        // glitch
            public bool partyLights;    // rave
        }

        public Light mainLight;
        public string startMood = "neon";
        public List<MoodPreset> presets = new List<MoodPreset>();

        public string CurrentMood { get; private set; }
        Coroutine fx;

        void Reset() => presets = DefaultPresets();   // when the component is first added

        void Awake()
        {
            if (presets == null || presets.Count == 0) presets = DefaultPresets();
            if (mainLight == null)
            {
                foreach (var l in FindObjectsOfType<Light>()) if (l.type == LightType.Directional) { mainLight = l; break; }
            }
            if (mainLight == null)
            {
                var go = new GameObject("Directional Light");
                mainLight = go.AddComponent<Light>();
                mainLight.type = LightType.Directional;
                go.transform.rotation = Quaternion.Euler(45, -30, 0);
            }
        }

        void Start()
        {
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.onMood.AddListener(SetMood);
            SetMood(startMood);
        }

        public void SetMood(string mood)
        {
            var p = presets.Find(x => x.name == mood);
            if (p == null) { Debug.LogWarning("[Mood] Unknown mood " + mood); return; }
            CurrentMood = mood;
            if (fx != null) StopCoroutine(fx);

            mainLight.color = p.lightColor;
            mainLight.intensity = p.lightIntensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = p.ambient;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = p.background; }
            var window = RoomSpots.Instance != null ? RoomSpots.Instance.WindowObject : null;
            if (window != null) Placeholder.SetColor(window, p.window);

            if (p.flicker) fx = StartCoroutine(Flicker(p));
            else if (p.partyLights) fx = StartCoroutine(Party(p));
        }

        IEnumerator Flicker(MoodPreset p)
        {
            while (true)
            {
                mainLight.intensity = p.lightIntensity * UnityEngine.Random.Range(0.2f, 1.3f);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.04f, 0.2f));
            }
        }

        IEnumerator Party(MoodPreset p)
        {
            Color[] colors = { Placeholder.Green, Placeholder.Pink, Placeholder.Plum, Color.white };
            int i = 0;
            while (true)
            {
                mainLight.color = colors[i++ % colors.Length];
                yield return new WaitForSeconds(0.35f);
            }
        }

        public static List<MoodPreset> DefaultPresets()
        {
            return new List<MoodPreset>
            {
                new MoodPreset { name = "neon",      lightColor = Placeholder.Hex("#FFE3F1"), lightIntensity = 1.0f, ambient = Placeholder.Hex("#4A2A4F"), background = Placeholder.Void, window = Placeholder.Hex("#3A1F5C") },
                new MoodPreset { name = "glitch",    lightColor = Placeholder.Pink, lightIntensity = 0.9f, ambient = Placeholder.Hex("#5A0F2E"), background = Placeholder.Hex("#2A0612"), window = Placeholder.Hex("#7A1452"), flicker = true },
                new MoodPreset { name = "acid_rain", lightColor = Placeholder.Hex("#BDF59A"), lightIntensity = 0.7f, ambient = Placeholder.Hex("#1E3A2A"), background = Placeholder.Hex("#0F2233"), window = Placeholder.Hex("#2E5A3A") },
                new MoodPreset { name = "rave",      lightColor = Placeholder.Green, lightIntensity = 1.2f, ambient = Placeholder.Hex("#3A1F4A"), background = Placeholder.Void, window = Placeholder.Hex("#86D24A"), partyLights = true },
                new MoodPreset { name = "blackout",  lightColor = Placeholder.Hex("#8888AA"), lightIntensity = 0.08f, ambient = Placeholder.Hex("#0A050C"), background = Color.black, window = Color.black },
            };
        }
    }
}
