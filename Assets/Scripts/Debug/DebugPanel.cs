// In-game debug panel for the main scene: shows the last AI answer (JSON) and the actions it ran.
// Great for the class demo: it proves "the AI's decision changes the Unity app".
// Click the small "AI debug" button (top-left) to open/close. Also: reload content, switch sample replies.
// OWNER: Programmer A.
using System.Collections.Generic;
using TeachYouMeme.AI;
using TeachYouMeme.Content;
using TeachYouMeme.World;
using UnityEngine;

namespace TeachYouMeme.DebugTools
{
    public class DebugPanel : MonoBehaviour
    {
        public bool startOpen = false;

        bool open;
        string lastJson = "No AI answer yet.";
        readonly List<string> actionLog = new List<string>();
        Vector2 scroll;
        ClaudeClient client;

        void Start()
        {
            open = startOpen;
            client = FindObjectOfType<ClaudeClient>();
            if (client != null) client.OnRawResponse += json => lastJson = json;
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.OnLog += s =>
            {
                actionLog.Add(System.DateTime.Now.ToString("HH:mm:ss ") + s);
                if (actionLog.Count > 20) actionLog.RemoveAt(0);
            };
        }

        void OnGUI()
        {
            if (GUI.Button(new Rect(10, 10, 110, 28), open ? "Close debug" : "AI debug")) open = !open;
            if (!open) return;

            GUILayout.BeginArea(new Rect(10, 44, 520, Screen.height * 0.8f), GUI.skin.box);
            var c = ContentLoader.Instance;
            GUILayout.Label(c != null && c.IsLoaded ? $"Content: {c.Memes.memes.Count} memes (updated {c.Memes.updated})" : "Content: loading…");
            if (GUILayout.Button("Reload content (after git pull)")) c?.Reload();
            if (client != null)
            {
                client.useSampleReplies = GUILayout.Toggle(client.useSampleReplies, " Use Sample Replies (no Claude)");
                GUILayout.Label(client.useSampleReplies ? "AI: sample replies" : "AI: Claude Code (" + client.model + ")" + (client.Busy ? " · thinking…" : ""));
            }
            GUILayout.Label("Actions run in the room:");
            foreach (var a in actionLog) GUILayout.Label("  ▶ " + a);
            GUILayout.Label("Last AI answer (JSON):");
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.TextArea(lastJson);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
