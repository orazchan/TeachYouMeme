// Sends one turn to Claude and returns a BuddyTurn.
// The system prompt = persona.md + meme list (both owned by the leader).
// Claude is forced to answer through the buddy_turn tool, so we always get structured data.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TeachYouMeme.Content;
using UnityEngine;
using UnityEngine.Networking;

namespace TeachYouMeme.AI
{
    public class ClaudeClient : MonoBehaviour
    {
        const string Url = "https://api.anthropic.com/v1/messages";

        [Tooltip("How many past user/assistant exchanges to keep as memory.")]
        public int maxExchanges = 10;

        public event Action<string> OnRawResponse;   // debug panel
        public bool Busy { get; private set; }

        readonly List<JObject> history = new List<JObject>();
        ClaudeConfig cfg;

        void Awake() => cfg = ClaudeConfig.Load();

        public void ResetConversation() => history.Clear();

        /// mode: "chat" | "drop_meme" | "vibe_check"  (see actions_contract.json)
        /// gameState: anything the AI should know (current meme, friendship, free spots, tip language…)
        public void SendTurn(string mode, JObject gameState, string playerText,
                             Action<BuddyTurn> onDone, Action<string> onError)
        {
            if (Busy) { onError?.Invoke("Already waiting for a reply."); return; }
            StartCoroutine(Send(mode, gameState, playerText, onDone, onError));
        }

        IEnumerator Send(string mode, JObject gameState, string playerText,
                         Action<BuddyTurn> onDone, Action<string> onError)
        {
            var content = ContentLoader.Instance;
            if (content == null || !content.IsLoaded) { onError?.Invoke("Content not loaded yet."); yield break; }
            if (string.IsNullOrEmpty(cfg.api_key)) { onError?.Invoke("Missing API key (LocalConfig/claude_config.json)."); yield break; }

            Busy = true;
            string system = content.Persona + "\n\n# MEME LIST (the only memes you may teach)\n" + content.MemeListForPrompt();
            string user = $"MODE: {mode}\nGAME STATE: {gameState.ToString(Formatting.None)}\nPLAYER: {playerText}";

            var messages = new JArray();
            foreach (var h in history) messages.Add(h);
            messages.Add(new JObject { ["role"] = "user", ["content"] = user });

            var body = new JObject
            {
                ["model"] = cfg.model,
                ["max_tokens"] = cfg.max_tokens,
                ["system"] = system,
                ["messages"] = messages,
                ["tools"] = new JArray(content.BuddyTool),
                ["tool_choice"] = new JObject { ["type"] = "tool", ["name"] = "buddy_turn" }
            };

            string responseText = null, error = null;
            long code = 0;
            using (var req = new UnityWebRequest(Url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Formatting.None)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("content-type", "application/json");
                req.SetRequestHeader("x-api-key", cfg.api_key);
                req.SetRequestHeader("anthropic-version", "2023-06-01");
                yield return req.SendWebRequest();
                code = req.responseCode;
                responseText = req.downloadHandler.text;
                if (req.result != UnityWebRequest.Result.Success) error = req.error;
            }
            Busy = false;

            if (error != null) { onError?.Invoke($"HTTP {code} {error}\n{responseText}"); yield break; }

            BuddyTurn turn;
            try
            {
                var res = JObject.Parse(responseText);
                var toolUse = res["content"]?.FirstOrDefault(b => (string)b["type"] == "tool_use");
                if (toolUse == null) throw new Exception("No tool_use block in the response.");
                var input = (JObject)toolUse["input"];
                turn = input.ToObject<BuddyTurn>();
                turn.rawJson = input.ToString(Formatting.Indented);
            }
            catch (Exception e)
            {
                onError?.Invoke("Could not read Claude's answer: " + e.Message + "\n" + responseText);
                yield break;
            }

            Remember(user, turn);
            OnRawResponse?.Invoke(turn.rawJson);
            onDone?.Invoke(turn);
        }

        void Remember(string user, BuddyTurn turn)
        {
            var said = new StringBuilder();
            if (turn.lines != null) foreach (var l in turn.lines) said.Append(l.zh).Append(' ');
            if (!string.IsNullOrEmpty(turn.drop_meme_id)) said.Append($"[sent meme {turn.drop_meme_id}] ");
            if (!string.IsNullOrEmpty(turn.vibe) && turn.vibe != "none") said.Append($"[vibe: {turn.vibe}]");
            if (said.Length == 0) said.Append("(no text)");

            history.Add(new JObject { ["role"] = "user", ["content"] = user });
            history.Add(new JObject { ["role"] = "assistant", ["content"] = said.ToString().Trim() });
            while (history.Count > maxExchanges * 2) history.RemoveRange(0, 2);   // keep user/assistant pairs
        }
    }
}
