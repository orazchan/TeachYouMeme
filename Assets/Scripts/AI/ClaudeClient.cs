// Talks to Claude through Claude Code on THIS computer ("claude -p"), using the
// programmer's own Claude account. No API key is needed.
//
// Each turn:
//   1. writes the system prompt (persona.md + meme list + output guide) to a temp file
//   2. runs:  claude -p --system-prompt-file <file> --output-format json --json-schema <buddy_turn schema> ...
//   3. sends the game message through stdin
//   4. reads "structured_output" from Claude Code's JSON answer → BuddyTurn
//
// Works in the Unity Editor and desktop builds (Windows / Mac / Linux). Not on phones or WebGL.
using System;
using System.Collections;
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

        [Tooltip("How many past exchanges 迷友 remembers (sent inside each message).")]
        public int maxExchanges = 8;

        public event Action<string> OnRawResponse;   // debug panel
        public bool Busy { get; private set; }

        readonly List<string> history = new List<string>();
        string workDir;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        void Awake()
        {
            // Run Claude Code in an EMPTY folder, so it does not load this repo's CLAUDE.md or project settings.
            workDir = Path.Combine(Application.temporaryCachePath, "miyou_runtime");
            Directory.CreateDirectory(workDir);
            if (string.IsNullOrEmpty(claudePath)) claudePath = FindClaude();
            UnityEngine.Debug.Log(useSampleReplies ? "[Claude] Using SAMPLE replies (Claude is off)." : "[Claude] Using Claude Code at: " + claudePath);
        }

        public void ResetConversation() => history.Clear();

        /// A line the GAME showed as 迷友 without asking Claude (for example the opening question from memes.json).
        /// Claude sees it under RECENT CONVERSATION, so it knows what "it" already said.
        public void NoteBotLine(string zh)
        {
            if (string.IsNullOrEmpty(zh)) return;
            history.Add("迷友: " + zh);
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
                if (!(content.SampleReplies?[mode] is JObject sample)) { onError?.Invoke("No sample reply for mode " + mode); yield break; }
                var fake = sample.ToObject<BuddyTurn>();
                fake.rawJson = "// SAMPLE REPLY (not from Claude)\n" + sample.ToString(Formatting.Indented);
                OnRawResponse?.Invoke(fake.rawJson);
                onDone?.Invoke(fake);
                yield break;
            }

            // 1. Files and arguments
            string systemPath = Path.Combine(workDir, "system_prompt.md");
            string message = BuildMessage(mode, gameState, playerText);
            Process p = null;
            Task<string> outTask = null, errTask = null;
            string startError = null;
            try
            {
                File.WriteAllText(systemPath, BuildSystemPrompt(content), Utf8);
                var schema = StripDescriptions((JObject)content.BuddyTool["input_schema"]).ToString(Formatting.None);
                var psi = new ProcessStartInfo
                {
                    FileName = claudePath,
                    Arguments = BuildArgs(systemPath, schema),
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

                // 2. Start Claude Code and send the message through stdin
                p = Process.Start(psi);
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
            if (startError != null) { Busy = false; onError?.Invoke(startError); yield break; }

            // 3. Wait without freezing the game
            float started = Time.realtimeSinceStartup;
            while (!p.HasExited)
            {
                if (Time.realtimeSinceStartup - started > timeoutSeconds)
                {
                    try { p.Kill(); } catch { }
                    Busy = false;
                    onError?.Invoke($"迷友 took longer than {timeoutSeconds}s. Try again.");
                    yield break;
                }
                yield return null;
            }
            while (!outTask.IsCompleted || !errTask.IsCompleted) yield return null;
            UnityEngine.Debug.Log($"[Claude] {mode} reply took {Time.realtimeSinceStartup - started:0.0}s");
            string stdout = outTask.Result, stderr = errTask.Result;
            p.Dispose();
            Busy = false;

            // 4. Read the answer
            BuddyTurn turn;
            try
            {
                if (string.IsNullOrWhiteSpace(stdout)) throw new Exception("Claude Code printed nothing. " + stderr);
                var res = JObject.Parse(stdout);
                string resultText = (string)res["result"] ?? "";
                if ((bool?)res["is_error"] == true)
                    throw new Exception(FriendlyError(resultText));
                if (!(res["structured_output"] is JObject output))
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

        // ---------- building the request ----------

        string BuildArgs(string systemPath, string schema)
        {
            return string.Join(" ", new[]
            {
                "-p", Q("Reply to the game message you received on stdin."),
                "--system-prompt-file", Q(systemPath),
                "--output-format", "json",
                "--json-schema", Q(schema),
                "--tools", Q(""),                 // 迷友 needs no tools: it can't run commands or read files
                "--model", Q(model),
                "--max-turns", "5",
                "--no-session-persistence",       // don't save these chats in Claude Code's history
                "--strict-mcp-config",            // don't load MCP servers
                "--disable-slash-commands"        // don't load skills/commands (faster start)
            });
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
