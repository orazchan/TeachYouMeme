// Talks to Claude through Claude Code on THIS computer ("claude -p"), using the
// programmer's own Claude account. No API key is needed.
//
// Two ways to run (switch "Keep Claude Running" on the component):
//   ON  (default, faster): ONE Claude Code process starts when the game starts and stays open.
//        Each turn is sent to it as one line of JSON (--input-format stream-json), so there is
//        no start-up wait per reply. Claude also remembers the chat by itself.
//   OFF (simple, slower):  Claude Code is started again for every reply (claude -p ... once).
// If the running process fails, the game falls back to the simple way for that reply.
//
// Every reply must follow the buddy_turn schema (--json-schema) → "structured_output" → BuddyTurn.
// Works in the Unity Editor and desktop builds (Windows / Mac / Linux). Not on phones or WebGL.
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TeachYouMeme.Content;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace TeachYouMeme.AI
{
    public class ClaudeClient : MonoBehaviour
    {
        [Tooltip("Full path to the claude program. Leave empty to find it automatically. " +
                 "To find it: Windows → run `where claude` in PowerShell; Mac → run `which claude` in Terminal.")]
        public string claudePath = "";

        [Tooltip("haiku = fastest (recommended for chat). sonnet = smarter but slower.")]
        public string model = "haiku";

        [Tooltip("Give up if Claude takes longer than this.")]
        public int timeoutSeconds = 90;

        [Tooltip("ON = don't call Claude; answer with Content/sample_replies.json. Use this to build UI and the 3D room without a Claude account.")]
        public bool useSampleReplies = false;

        [Tooltip("ON (faster) = keep one Claude Code process open for the whole game. OFF = start Claude Code again for every reply.")]
        public bool keepClaudeRunning = true;

        [Tooltip("Restart the running Claude Code after this many replies, so its memory stays small and fast.")]
        public int restartAfterReplies = 30;

        [Tooltip("How many past exchanges 迷友 remembers (sent inside each message).")]
        public int maxExchanges = 8;

        public event Action<string> OnRawResponse;   // debug panel
        public bool Busy { get; private set; }

        readonly List<string> history = new List<string>();      // full short memory (for new sessions / one-shot calls)
        readonly List<string> pendingNotes = new List<string>(); // game-written 迷友 lines not yet sent to the running session
        string workDir;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        // The running Claude Code process (when keepClaudeRunning is ON)
        Process live;
        ConcurrentQueue<string> liveLines;      // stdout lines, filled by a background thread
        readonly StringBuilder liveErr = new StringBuilder();
        int liveReplies;
        bool liveFresh;                          // true = new session that has not seen the chat yet
        bool liveBroken;                         // the running session gave no structured answer → use one-shot for the rest of the game

        void Awake()
        {
            // Run Claude Code in an EMPTY folder, so it does not load this repo's CLAUDE.md or project settings.
            workDir = Path.Combine(Application.temporaryCachePath, "miyou_runtime");
            Directory.CreateDirectory(workDir);
            if (string.IsNullOrEmpty(claudePath)) claudePath = FindClaude();
            UnityEngine.Debug.Log(useSampleReplies ? "[Claude] Using SAMPLE replies (Claude is off)." : "[Claude] Using Claude Code at: " + claudePath);
        }

        IEnumerator Start()
        {
            if (useSampleReplies || !keepClaudeRunning || liveBroken) yield break;
            // Start Claude Code early (while the player looks at the Home screen), so the first reply is fast too.
            while (ContentLoader.Instance == null || !ContentLoader.Instance.IsLoaded) yield return null;
            ContentLoader.Instance.OnLoaded += StopLive;   // content reloaded → restart with the new persona/memes
            StartLive();
        }

        void OnDestroy()
        {
            if (ContentLoader.Instance != null) ContentLoader.Instance.OnLoaded -= StopLive;
            StopLive();
        }
        void OnApplicationQuit() => StopLive();

        public void ResetConversation()
        {
            history.Clear();
            pendingNotes.Clear();
            StopLive();
        }

        /// A line the GAME showed as 迷友 without asking Claude (for example the opening question from memes.json).
        /// Claude sees it under RECENT CONVERSATION, so it knows what "it" already said.
        public void NoteBotLine(string zh)
        {
            if (string.IsNullOrEmpty(zh)) return;
            history.Add("迷友: " + zh);
            pendingNotes.Add("迷友: " + zh);
            TrimHistory();
        }

        void TrimHistory()
        {
            while (history.Count > maxExchanges * 2) history.RemoveAt(0);
        }

        /// mode: "chat" | "drop_meme" | "vibe_check"  (see actions_contract.json)
        public void SendTurn(string mode, JObject gameState, string playerText,
                             Action<BuddyTurn> onDone, Action<string> onError)
        {
            if (Busy) { onError?.Invoke("Already waiting for 迷友."); return; }
            StartCoroutine(Send(mode, gameState, playerText, onDone, onError));
        }

        IEnumerator Send(string mode, JObject gameState, string playerText,
                         Action<BuddyTurn> onDone, Action<string> onError)
        {
            var content = ContentLoader.Instance;
            if (content == null || !content.IsLoaded) { onError?.Invoke("Content not loaded yet."); yield break; }
            Busy = true;

            if (useSampleReplies)   // practice mode: no Claude needed
            {
                yield return new WaitForSeconds(1f);   // pretend 迷友 is typing
                Busy = false;
                // drop_meme / vibe_check: a fake reply built from memes.json for the CURRENT meme (works for every meme)
                var built = SampleReplyBuilder.Build(mode, gameState, playerText, content.Memes);
                if (built != null)
                {
                    built.rawJson = "// SAMPLE REPLY built from memes.json (not from Claude)\n" + JObject.FromObject(built).ToString(Formatting.Indented);
                    OnRawResponse?.Invoke(built.rawJson);
                    onDone?.Invoke(built);
                    yield break;
                }
                // chat (or unknown meme): the fixed reply in sample_replies.json
                if (!(content.SampleReplies?[mode] is JObject sample)) { onError?.Invoke("No sample reply for mode " + mode); yield break; }
                var fake = sample.ToObject<BuddyTurn>();
                fake.rawJson = "// SAMPLE REPLY (not from Claude)\n" + sample.ToString(Formatting.Indented);
                OnRawResponse?.Invoke(fake.rawJson);
                onDone?.Invoke(fake);
                yield break;
            }

            float started = Time.realtimeSinceStartup;
            JObject result = null;
            string error = null;
            string how = "one-shot";

            // A. Fast way: the running Claude Code session
            if (keepClaudeRunning && !liveBroken && (LiveAlive || StartLive()))
            {
                // A new session has not seen the chat yet → send the short memory; otherwise only what is new.
                string message = liveFresh ? BuildMessage(mode, gameState, playerText)
                                           : BuildLiveMessage(mode, gameState, playerText);
                bool timedOut = false;
                yield return RunLive(message, r => result = r, e => error = e, () => timedOut = true);
                if (result != null && (bool?)result["is_error"] != true && !(result["structured_output"] is JObject))
                {
                    // Safety net: this Claude Code version did not return the schema answer in a running session.
                    liveBroken = true;
                    result = null;
                    error = "no structured answer from the running session";
                }
                if (result != null)
                {
                    how = "running session";
                    liveFresh = false;
                    liveReplies++;
                    if ((bool?)result["is_error"] == true || liveReplies >= restartAfterReplies) StopLive();
                }
                else
                {
                    StopLive();
                    if (timedOut) { Busy = false; pendingNotes.Clear(); onError?.Invoke(error); yield break; }
                    UnityEngine.Debug.LogWarning("[Claude] The running session failed (" + error + "). Trying a one-shot call.");
                    error = null;
                }
            }

            // B. Simple way: start Claude Code just for this reply
            if (result == null)
                yield return RunOnce(BuildMessage(mode, gameState, playerText), r => result = r, e => error = e);

            pendingNotes.Clear();
            Busy = false;
            UnityEngine.Debug.Log($"[Claude] {mode} reply took {Time.realtimeSinceStartup - started:0.0}s ({how})");
            if (result == null) { onError?.Invoke(error); yield break; }

            // Read the answer
            BuddyTurn turn;
            try
            {
                string resultText = (string)result["result"] ?? "";
                if ((bool?)result["is_error"] == true)
                    throw new Exception(FriendlyError(resultText));
                if (!(result["structured_output"] is JObject output))
                    throw new Exception("No structured answer. Claude said: " + resultText);
                turn = output.ToObject<BuddyTurn>();
                turn.rawJson = output.ToString(Formatting.Indented);
            }
            catch (Exception e)
            {
                onError?.Invoke(e.Message);
                yield break;
            }

            Remember(playerText, turn);
            OnRawResponse?.Invoke(turn.rawJson);
            onDone?.Invoke(turn);
        }

        // ---------- A. the running Claude Code session ----------

        bool LiveAlive => live != null && !live.HasExited;

        bool StartLive()
        {
            StopLive();
            var content = ContentLoader.Instance;
            if (content == null || !content.IsLoaded) return false;
            try
            {
                string systemPath = Path.Combine(workDir, "system_prompt_live.md");
                File.WriteAllText(systemPath, BuildSystemPrompt(content), Utf8);
                var psi = NewStartInfo(BuildArgs(systemPath, Schema(content), true));
                var queue = new ConcurrentQueue<string>();
                var p = new Process { StartInfo = psi };
                p.OutputDataReceived += (s, e) => { if (e.Data != null) queue.Enqueue(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (liveErr) liveErr.AppendLine(e.Data); };
                lock (liveErr) liveErr.Clear();
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                live = p;
                liveLines = queue;
                liveReplies = 0;
                liveFresh = true;
                UnityEngine.Debug.Log("[Claude] Started a running Claude Code session (faster replies).");
                return true;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[Claude] Could not start a running session: " + e.Message);
                live = null;
                return false;
            }
        }

        void StopLive()
        {
            if (live == null) return;
            var p = live;
            live = null;
            try { p.StandardInput.Close(); } catch { }        // tells Claude Code to finish
            try { if (!p.HasExited) p.Kill(); } catch { }
            try { p.Dispose(); } catch { }
        }

        // Sends one user message as a JSON line and waits for the matching "result" line.
        IEnumerator RunLive(string message, Action<JObject> done, Action<string> fail, Action onTimeout)
        {
            string l;
            while (liveLines.TryDequeue(out l)) { }            // forget old output
            var line = new JObject
            {
                ["type"] = "user",
                ["message"] = new JObject { ["role"] = "user", ["content"] = message }
            }.ToString(Formatting.None) + "\n";
            try
            {
                var bytes = Utf8.GetBytes(line);
                live.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                live.StandardInput.BaseStream.Flush();
            }
            catch (Exception e) { fail("could not send the message: " + e.Message); yield break; }

            float started = Time.realtimeSinceStartup;
            while (true)
            {
                while (liveLines.TryDequeue(out l))
                {
                    if (!l.StartsWith("{")) continue;
                    JObject o;
                    try { o = JObject.Parse(l); } catch { continue; }
                    if ((string)o["type"] == "result") { done(o); yield break; }
                }
                if (live == null || live.HasExited)
                {
                    string err; lock (liveErr) err = liveErr.ToString().Trim();
                    fail("Claude Code stopped. " + err);
                    yield break;
                }
                if (Time.realtimeSinceStartup - started > timeoutSeconds)
                {
                    onTimeout();
                    fail($"迷友 took longer than {timeoutSeconds}s. Try again.");
                    yield break;
                }
                yield return null;
            }
        }

        // Message for a session that already knows the chat: only the game-written lines since the last reply.
        string BuildLiveMessage(string mode, JObject gameState, string playerText)
        {
            var sb = new StringBuilder();
            if (pendingNotes.Count > 0)
            {
                sb.AppendLine("LINES THE GAME SHOWED AS 迷友 SINCE YOUR LAST REPLY (they are yours):");
                foreach (var n in pendingNotes) sb.AppendLine(n);
                sb.AppendLine("---");
            }
            sb.AppendLine("MODE: " + mode);
            sb.AppendLine("GAME STATE: " + gameState.ToString(Formatting.None));
            sb.AppendLine("PLAYER: " + playerText);
            return sb.ToString();
        }

        // ---------- B. one Claude Code run per reply ----------

        IEnumerator RunOnce(string message, Action<JObject> done, Action<string> fail)
        {
            string systemPath = Path.Combine(workDir, "system_prompt.md");
            Process p = null;
            Task<string> outTask = null, errTask = null;
            string startError = null;
            try
            {
                var content = ContentLoader.Instance;
                File.WriteAllText(systemPath, BuildSystemPrompt(content), Utf8);
                p = Process.Start(NewStartInfo(BuildArgs(systemPath, Schema(content), false)));
                outTask = p.StandardOutput.ReadToEndAsync();
                errTask = p.StandardError.ReadToEndAsync();
                var bytes = Utf8.GetBytes(message);
                p.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                p.StandardInput.BaseStream.Flush();
                p.StandardInput.Close();
            }
            catch (Exception e)
            {
                startError = e is System.ComponentModel.Win32Exception
                    ? $"Claude Code was not found at \"{claudePath}\". Install it (see CLAUDE.md, Step 5) or set Claude Path on the ClaudeClient component."
                    : "Could not start Claude Code: " + e.Message;
            }
            if (startError != null) { fail(startError); yield break; }

            float started = Time.realtimeSinceStartup;
            while (!p.HasExited)
            {
                if (Time.realtimeSinceStartup - started > timeoutSeconds)
                {
                    try { p.Kill(); } catch { }
                    fail($"迷友 took longer than {timeoutSeconds}s. Try again.");
                    yield break;
                }
                yield return null;
            }
            while (!outTask.IsCompleted || !errTask.IsCompleted) yield return null;
            string stdout = outTask.Result, stderr = errTask.Result;
            p.Dispose();

            if (string.IsNullOrWhiteSpace(stdout)) { fail("Claude Code printed nothing. " + stderr); yield break; }
            JObject res;
            try { res = JObject.Parse(stdout); }
            catch (Exception e) { fail("Could not read Claude Code's answer: " + e.Message); yield break; }
            done(res);
        }

        // ---------- building the request ----------

        ProcessStartInfo NewStartInfo(string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = claudePath,
                Arguments = args,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            // Faster start: skip update checks, telemetry and other background network calls.
            psi.EnvironmentVariables["CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"] = "1";
            psi.EnvironmentVariables["DISABLE_AUTOUPDATER"] = "1";
            return psi;
        }

        static string Schema(ContentLoader content) =>
            StripDescriptions((JObject)content.BuddyTool["input_schema"]).ToString(Formatting.None);

        string BuildArgs(string systemPath, string schema, bool running)
        {
            var args = new List<string>();
            if (running)   // stays open, one JSON line in → JSON lines out
                args.AddRange(new[] { "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose" });
            else           // one reply, then exit; the message comes on stdin
                args.AddRange(new[] { "-p", Q("Reply to the game message you received on stdin."), "--output-format", "json" });
            args.AddRange(new[]
            {
                "--system-prompt-file", Q(systemPath),
                "--json-schema", Q(schema),
                "--tools", Q(""),                 // 迷友 needs no tools: it can't run commands or read files
                "--model", Q(model),
                "--max-turns", "5",
                "--no-session-persistence",       // don't save these chats in Claude Code's history
                "--strict-mcp-config",            // don't load MCP servers
                "--disable-slash-commands"        // don't load skills/commands (faster start)
            });
            return string.Join(" ", args);
        }

        // Quote one argument (works for Windows, Mac and Linux process rules).
        static string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        string BuildSystemPrompt(ContentLoader content)
        {
            var sb = new StringBuilder();
            sb.AppendLine(content.Persona);
            sb.AppendLine();
            sb.AppendLine("# MEME LIST (the only memes you may teach)");
            sb.AppendLine(content.MemeListForPrompt());
            sb.AppendLine("# OUTPUT FORMAT (buddy_turn)");
            sb.AppendLine((string)content.BuddyTool["description"]);
            DescribeFields((JObject)content.BuddyTool["input_schema"], "", sb);
            return sb.ToString();
        }

        // Turns the "description" texts in buddy_tool.json into a readable guide for the prompt.
        static void DescribeFields(JObject schema, string prefix, StringBuilder sb)
        {
            if (!(schema?["properties"] is JObject props)) return;
            foreach (var prop in props.Properties())
            {
                var field = (JObject)prop.Value;
                string desc = (string)field["description"];
                if (!string.IsNullOrEmpty(desc)) sb.AppendLine($"- {prefix}{prop.Name}: {desc}");
                if (field["items"] is JObject items) DescribeFields(items, prefix + prop.Name + "[].", sb);
                DescribeFields(field, prefix + prop.Name + ".", sb);
            }
        }

        // The command-line schema keeps only the structure (shorter and safer to pass as an argument).
        static JObject StripDescriptions(JObject schema)
        {
            var copy = (JObject)schema.DeepClone();
            foreach (var d in copy.Descendants().OfType<JProperty>().Where(x => x.Name == "description").ToList())
                d.Remove();
            return copy;
        }

        string BuildMessage(string mode, JObject gameState, string playerText)
        {
            var sb = new StringBuilder();
            if (history.Count > 0)
            {
                sb.AppendLine("RECENT CONVERSATION (oldest first):");
                foreach (var h in history) sb.AppendLine(h);
                sb.AppendLine("---");
            }
            sb.AppendLine("MODE: " + mode);
            sb.AppendLine("GAME STATE: " + gameState.ToString(Formatting.None));
            sb.AppendLine("PLAYER: " + playerText);
            return sb.ToString();
        }

        void Remember(string playerText, BuddyTurn turn)
        {
            var said = new StringBuilder();
            if (turn.lines != null) foreach (var l in turn.lines) said.Append(l.zh).Append(' ');
            if (!string.IsNullOrEmpty(turn.drop_meme_id)) said.Append($"[sent meme {turn.drop_meme_id}] ");
            if (!string.IsNullOrEmpty(turn.vibe) && turn.vibe != "none") said.Append($"[vibe: {turn.vibe}]");
            history.Add("PLAYER: " + playerText);
            history.Add("迷友: " + said.ToString().Trim());
            TrimHistory();
        }

        static string FriendlyError(string result)
        {
            string r = result.ToLowerInvariant();
            if (r.Contains("sign") || r.Contains("log in") || r.Contains("login") || r.Contains("auth"))
                return "Claude Code is not signed in. Open a terminal, run `claude`, and log in with your Claude account. (" + result + ")";
            if (r.Contains("limit"))
                return "Your Claude usage limit is reached. Wait until it resets. (" + result + ")";
            return "Claude Code error: " + result;
        }

        // ---------- finding the claude program ----------

        public static string FindClaude()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var places = new List<string>();
            bool windows = Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer;
            if (windows)
            {
                places.Add(Path.Combine(home, ".local", "bin", "claude.exe"));                                         // native installer
                places.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm", "claude.cmd")); // npm
            }
            else
            {
                places.Add(Path.Combine(home, ".local", "bin", "claude"));   // native installer
                places.Add(Path.Combine(home, ".claude", "local", "claude"));
                places.Add("/opt/homebrew/bin/claude");
                places.Add("/usr/local/bin/claude");
            }
            foreach (var path in places) if (File.Exists(path)) return path;
            return windows ? "claude.exe" : "claude";   // last try: PATH
        }
    }
}
