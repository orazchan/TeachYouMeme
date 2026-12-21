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

        [Tooltip("Optional. Where to read the content from, instead of StreamingAssets/Content. Text AND meme images are read from here.\n" +
                 "• A folder on this computer, e.g. C:\\Users\\me\\Desktop\\TeachYouMeme\\Assets\\StreamingAssets\\Content (git pull, then Reload content).\n" +
                 "• A PUBLIC web address, e.g. https://raw.githubusercontent.com/<owner>/<repo>/main/Assets/StreamingAssets/Content\n" +
                 "If a file fails here, the local copy in StreamingAssets is used. Leave empty to use only the local copy.")]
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
                Debug.Log($"[Content] Loaded {Memes.memes.Count} memes (v{Memes.version}, updated {Memes.updated}) from " + (string.IsNullOrWhiteSpace(remoteBaseUrl) ? "StreamingAssets" : remoteBaseUrl.Trim()) + ".");
                OnLoaded?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError("[Content] Could not parse content files: " + e.Message);
            }
        }

        /// Full address of a content file in remoteBaseUrl, or null if remoteBaseUrl is empty.
        /// Works with a web address (http/https), a file:// address, or a plain folder path like C:\\...\\Content.
        string RemoteUrl(string file)
        {
            if (string.IsNullOrWhiteSpace(remoteBaseUrl)) return null;
            string baseUrl = remoteBaseUrl.Trim().Trim('"');
            if (baseUrl.StartsWith("http://") || baseUrl.StartsWith("https://"))
                // "?t=..." asks the web server for a fresh copy (no old cached file).
                return baseUrl.TrimEnd('/') + "/" + file + "?t=" + DateTime.UtcNow.Ticks;
            if (baseUrl.StartsWith("file://"))
                return baseUrl.TrimEnd('/') + "/" + file;
            // Plain folder path: turn it into a file:// address (spaces etc. are handled for us).
            return new Uri(Path.GetFullPath(Path.Combine(baseUrl, file))).AbsoluteUri;
        }

        IEnumerator Fetch(string file, Action<string> done)
        {
            string remote = RemoteUrl(file);
            if (remote != null)
            {
                using (var req = UnityWebRequest.Get(remote))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) { done(req.downloadHandler.text); yield break; }
                    Debug.LogWarning($"[Content] Remote {file} failed ({req.error}) at {remote} ; using the local copy.");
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
        /// Tries remoteBaseUrl first (if set), then the local copy in StreamingAssets/Content.
        public IEnumerator LoadImage(string relativePath, Action<Texture2D> done)
        {
            string remote = RemoteUrl(relativePath);
            if (remote != null)
            {
                using (var req = UnityWebRequestTexture.GetTexture(remote))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) { done(DownloadHandlerTexture.GetContent(req)); yield break; }
                    Debug.LogWarning($"[Content] Remote image {relativePath} failed ({req.error}) at {remote} ; trying the local copy.");
                }
            }
            string path = Application.streamingAssetsPath + "/Content/" + relativePath;
            if (!path.Contains("://")) path = new Uri(path).AbsoluteUri;   // file:// address, spaces handled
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
