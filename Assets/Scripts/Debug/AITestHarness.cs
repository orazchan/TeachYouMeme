// Tonight's test tool: a simple on-screen panel to talk to 迷友 and watch the actions, before any real UI exists.
// Add to any GameObject together with ContentLoader, ClaudeClient and ActionDispatcher. Press Play.
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TeachYouMeme.AI;
using TeachYouMeme.Content;
using TeachYouMeme.World;
using UnityEngine;

namespace TeachYouMeme.DebugTools
{
    public class AITestHarness : MonoBehaviour
    {
        public ClaudeClient client;
        public ActionDispatcher dispatcher;
        public string tipLanguage = "English";

        readonly string[] modes = { "chat", "drop_meme", "vibe_check" };
        int mode;
        string memeId = "m12";
        string input = "還沒，報告還沒寫完…";
        string log = "";
        Vector2 scroll;
        int friendship = 20;
        readonly HashSet<string> taken = new HashSet<string>();

        void Awake()
        {
            if (!client) client = FindObjectOfType<ClaudeClient>();
            if (!dispatcher) dispatcher = FindObjectOfType<ActionDispatcher>();
            if (dispatcher) dispatcher.OnLog += s => Add("   ▶ " + s);
            if (dispatcher) dispatcher.onPlaceInRoom.AddListener((id, spot) => { if (spot != null) taken.Add(spot); });
            if (dispatcher) dispatcher.onFriendship.AddListener(d => friendship = Mathf.Clamp(friendship + d, 0, 100));
        }

        void OnGUI()
        {
            var c = ContentLoader.Instance;
            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("Teach You Meme · AI test harness");
            GUILayout.Label(c != null && c.IsLoaded ? $"Content: {c.Memes.memes.Count} memes · friendship {friendship}" : "Content: loading…");
            if (GUILayout.Button("Reload content (after the leader pushes)")) c?.Reload();
            mode = GUILayout.Toolbar(mode, modes);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Current meme id", GUILayout.Width(110));
            memeId = GUILayout.TextField(memeId, GUILayout.Width(60));
            if (c != null && c.IsLoaded && c.Memes.Get(memeId) is Meme m) GUILayout.Label($"{m.zh}  {m.py}");
            GUILayout.EndHorizontal();
            input = GUILayout.TextField(input);
            GUI.enabled = c != null && c.IsLoaded && client != null && !client.Busy;
            if (GUILayout.Button(client != null && client.Busy ? "迷友 is typing…" : "Send to 迷友")) Send();
            GUI.enabled = true;
            if (GUILayout.Button("Clear")) { log = ""; client?.ResetConversation(); }
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(log);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void Send()
        {
            var c = ContentLoader.Instance;
            var meme = c.Memes.Get(memeId);
            var state = new JObject
            {
                ["current_meme_id"] = memeId,
                ["current_meme"] = meme != null ? $"{meme.zh} ({meme.py}): {meme.gloss}" : "",
                ["your_last_question"] = meme != null && modes[mode] == "vibe_check" ? meme.practice.prompt.zh : "",
                ["friendship"] = friendship,
                ["free_spots"] = new JArray(((JArray)c.Contract["room_spots"]).Select(s => (string)s).Where(s => !taken.Contains(s))),
                ["tip_language"] = tipLanguage
            };
            Add($"\nYOU ({modes[mode]}): {input}");
            client.SendTurn(modes[mode], state, input, OnTurn, err => Add("ERROR: " + err));
        }

        void OnTurn(BuddyTurn t)
        {
            if (t.lines != null) foreach (var l in t.lines) Add($"迷友: {l.zh}\n      {l.py}\n      {l.en}");
            if (!string.IsNullOrEmpty(t.drop_meme_id)) Add($"[meme card: {t.drop_meme_id}]");
            if (!string.IsNullOrEmpty(t.vibe) && t.vibe != "none") Add($"VIBE: {t.vibe} · {t.tip}\n   better: {t.better?.zh} {t.better?.py}");
            if (t.reply_options != null) foreach (var o in t.reply_options) Add($"   option: {o.zh} ({o.py})");
            if (!string.IsNullOrEmpty(t.next_meme_id)) { Add($"next meme: {t.next_meme_id} · weak tag: {t.weak_tag}"); memeId = t.next_meme_id; }
            dispatcher?.Run(t.actions);
        }

        void Add(string s) { log += s + "\n"; scroll.y = float.MaxValue; }
    }
}
