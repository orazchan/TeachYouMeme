// The game loop. One meme at a time:
//
//   1. CHAT      迷友 opens with a daily-life question (memes.json → scene.opener); the player taps a reply or types.
//   2. DROP      AI (mode drop_meme) answers and drops the meme naturally → meme card in chat + meme scene in the room.
//   3. MEME LAB  "Break it down": characters → origin → usage (from memes.json).
//   4. PRACTICE  迷友 asks the practice question; the player picks an option, sends a sticker, or types.
//   5. VIBE      AI (mode vibe_check) judges the vibe, explains, changes the room (actions), picks the next meme.
//   6. NEXT      natural → meme learned (sticker + poster in the room) → next meme.
//                Not natural → 迷友 explains the mistake and asks the SAME question again (skip only after 2 mistakes).
//
// If Claude fails (offline, not signed in, limit…), the game keeps going with simple built-in replies.
// OWNER: Programmer A. It finds all other components by itself.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TeachYouMeme.AI;
using TeachYouMeme.Content;
using TeachYouMeme.UI;
using TeachYouMeme.World;
using UnityEngine;

namespace TeachYouMeme.Game
{
    public class GameFlow : MonoBehaviour
    {
        public string startMemeId = "m03";   // if this id is not in memes.json, the first meme is used

        enum Stage { Chat, Dropped, Lab, Practice, Waiting }
        Stage stage = Stage.Waiting;

        ContentLoader content;
        ClaudeClient client;
        ActionDispatcher dispatcher;
        GameState state;
        ChatUI chat;
        MemeLabUI lab;
        MemeSceneSpawner spawner;
        TranscriptLogger log;
        Meme meme;
        string lastBotImage;   // the image 迷友 showed for the current meme
        int wrongTries;        // how many times the player got the CURRENT meme wrong
        readonly HashSet<string> wrongOptions = new HashSet<string>();   // practice options already tried and wrong

        IEnumerator Start()
        {
            content = FindObjectOfType<ContentLoader>();
            client = FindObjectOfType<ClaudeClient>();
            dispatcher = FindObjectOfType<ActionDispatcher>();
            state = FindObjectOfType<GameState>();
            chat = FindObjectOfType<ChatUI>();
            lab = FindObjectOfType<MemeLabUI>();
            spawner = FindObjectOfType<MemeSceneSpawner>();
            log = FindObjectOfType<TranscriptLogger>();

            var missing = new List<string>();
            if (content == null) missing.Add("ContentLoader");
            if (client == null) missing.Add("ClaudeClient");
            if (dispatcher == null) missing.Add("ActionDispatcher");
            if (state == null) missing.Add("GameState");
            if (chat == null) missing.Add("ChatUI");
            if (lab == null) missing.Add("MemeLabUI");
            if (missing.Count > 0)
            {
                Debug.LogError("[GameFlow] Missing components in the scene: " + string.Join(", ", missing) + ". See Docs/SCENE_SETUP.md.");
                yield break;
            }

            while (!content.IsLoaded || !chat.IsReady) yield return null;
            state.OnChanged += () => chat.SetFriendship(state.friendship);
            chat.SetFriendship(state.friendship);
            chat.AddSystem("Welcome to Taipei, alien classmate! 迷友 is texting you…");
            StartMeme(content.Memes.Get(startMemeId) ?? content.Memes.memes[0]);
        }

        // ---------- 1. CHAT ----------
        void StartMeme(Meme m)
        {
            meme = m;
            state.current = m;
            wrongTries = 0;
            wrongOptions.Clear();
            stage = Stage.Chat;
            spawner?.Clear();
            RobotController.Instance?.ResetPose();
            RobotController.Instance?.SetEmotion("happy");
            chat.SetStickers(null, null);
            Bot(m.scene.opener);
            client.NoteBotLine(m.scene.opener?.zh);   // so Claude knows it asked this question
            chat.ShowChoices(m.scene.chips, l => SmallTalk(l.zh));
            chat.SetInput(true, "Reply to 迷友…", SmallTalk);
        }

        // ---------- 2. DROP ----------
        void SmallTalk(string text)
        {
            if (stage != Stage.Chat) return;
            stage = Stage.Waiting;
            chat.ClearChoices();
            chat.SetInput(false, null, null);
            chat.AddPlayerText(text);
            Log("Player", text);
            chat.SetTyping(true);
            // story_idea = the little "news" from memes.json that leads to the meme, so 迷友 has something real to say.
            client.SendTurn("drop_meme", state.Build(("meme_to_drop", meme.id), ("story_idea", meme.scene.drop?.en ?? "")), text,
                turn =>
                {
                    chat.SetTyping(false);
                    Bot(turn.lines != null && turn.lines.Count > 0 ? turn.lines : new List<Line> { meme.scene.drop });
                    ShowDrop(turn.actions);
                },
                err =>
                {
                    chat.SetTyping(false);
                    Offline(err);
                    Bot(meme.scene.drop);
                    ShowDrop(null);
                });
        }

        void ShowDrop(List<BuddyAction> actions)
        {
            stage = Stage.Dropped;
            lastBotImage = meme.PickImage();   // a random version of this meme
            chat.AddMemeCard(meme, true, null, lastBotImage);   // no button inside the card: the big "Break it down" button below is enough
            if (actions != null && actions.Count > 0) dispatcher.Run(actions);
            if (actions == null || !actions.Exists(a => a.type == "play_meme_scene")) spawner?.Play(meme.id);
            chat.ShowButtons(("拆解 chāijiě · Break it down", (System.Action)OpenLab));
        }

        // ---------- 3. MEME LAB ----------
        void OpenLab()
        {
            if (stage != Stage.Dropped) return;
            stage = Stage.Lab;
            chat.ClearChoices();
            Log("Game", "Meme Lab opened: " + meme.zh);
            lab.Open(meme, () => spawner?.Play(meme.id), () => StartPractice());
        }

        /// After a wrong answer: open the same lesson again, then go back to the same question.
        void ReviewLab()
        {
            if (stage != Stage.Practice) return;
            stage = Stage.Lab;
            chat.ClearChoices();
            chat.SetInput(false, null, null);
            chat.SetStickers(null, null);
            Log("Game", "Meme Lab opened again: " + meme.zh);
            lab.Open(meme, () => spawner?.Play(meme.id), () =>
            {
                spawner?.Clear();
                RobotController.Instance?.ResetPose();
                StartPractice();
            });
        }

        // ---------- 4. PRACTICE ----------
        /// 迷友 asks the practice question. After a wrong answer it asks the SAME question again,
        /// so the player stays on this meme until they get it (or choose to skip).
        void StartPractice()
        {
            bool retry = wrongTries > 0;
            stage = Stage.Practice;
            if (!retry)   // on a retry, let 迷友's reaction to the mistake keep playing
            {
                spawner?.Clear();
                RobotController.Instance?.ResetPose();
            }

            // 迷友 says something about ITS OWN day; the player answers using the meme.
            var turnLine = new Line
            {
                zh = (retry ? "再試一次！用「" : "換你了！用「") + meme.zh + "」回我：",
                py = (retry ? "Zài shì yí cì! Yòng \"" : "Huàn nǐ le! Yòng \"") + meme.py + "\" huí wǒ:",
                en = (retry ? "Try again! Reply to me with " : "Your turn! Reply to me with ") + meme.zh + ":"
            };
            Bot(turnLine, meme.practice.prompt);
            client.NoteBotLine(turnLine.zh + " " + meme.practice.prompt?.zh);

            // Options the player already got wrong are not shown again.
            var options = meme.practice.options.Where(o => !wrongOptions.Contains(o.zh))
                              .Cast<Line>().OrderBy(_ => Random.value).ToList();
            chat.ShowChoices(options, l => TryIt(l.zh, null, (l as PracticeOption)?.vibe));
            if (retry)
            {
                var review = ("複習 fùxí · Show me the lesson again", (System.Action)ReviewLab);
                // Skip appears only after 2 mistakes, so the first mistake always leads back to the meme.
                if (wrongTries < 2) chat.ShowButtons(review);
                else chat.ShowButtons(review, ("Skip this meme", (System.Action)(() => StartMeme(state.NextMeme(null)))));
            }
            var stickers = state.LearnedMemes();
            if (!stickers.Contains(meme)) stickers.Add(meme);
            chat.SetStickers(stickers, s => TryIt(null, s, null));
            chat.SetInput(true, "Try using " + meme.zh + "…", t => TryIt(t, null, null));
        }

        // ---------- 5. VIBE ----------
        void TryIt(string text, Meme sticker, string knownVibe)
        {
            if (stage != Stage.Practice) return;
            stage = Stage.Waiting;
            chat.ClearChoices();
            chat.SetInput(false, null, null);
            chat.SetStickers(null, null);

            string forAI;
            if (sticker != null)
            {
                // Same meme as 迷友's → show a DIFFERENT image of it (same content, new picture).
                chat.AddPlayerSticker(sticker, sticker.PickImage(sticker == meme ? lastBotImage : null));
                forAI = $"[sends the meme sticker {sticker.zh} ({sticker.py}) = {sticker.gloss}]";
                Log("Player", "[sticker] " + sticker.zh);
            }
            else
            {
                chat.AddPlayerText(text);
                var used = content.Memes.FindIn(text);   // also finds other spellings (aliases)
                if (used != null) chat.AddMemeCard(used, false, null, used.PickImage(used == meme ? lastBotImage : null));   // show the meme the player used
                forAI = text;
                Log("Player", text);
            }

            chat.SetTyping(true);
            // you_just_said = what 迷友 told the player (about 迷友's OWN life). The player is answering THAT.
            client.SendTurn("vibe_check", state.Build(
                    ("you_just_said", $"{meme.practice.prompt.zh} ({meme.practice.prompt.en})"),
                    ("meme_to_use", $"{meme.id} {meme.zh}"),
                    ("try_number", (wrongTries + 1).ToString()),          // 迷友 gives more help each time
                    ("leader_verdict", knownVibe ?? ""),                  // tapped options already have a verdict in memes.json
                    ("correct_example", CorrectExample())), forAI,
                turn =>
                {
                    chat.SetTyping(false);
                    if (!string.IsNullOrEmpty(knownVibe)) turn.vibe = knownVibe;   // memes.json decides for tapped options
                    OnVibe(turn, text);
                },
                err => { chat.SetTyping(false); Offline(err); OnVibe(LocalVibe(text, sticker, knownVibe), text); });
        }

        /// A correct use of the current meme from memes.json, so 迷友 teaches from the leader's content.
        string CorrectExample()
        {
            var lines = meme.usage?.Select(u => $"{u.speaker}: {u.zh} ({u.en})");
            var good = meme.practice.options.FirstOrDefault(o => o.vibe == "natural");
            return (lines != null ? string.Join(" / ", lines) : "") + (good != null ? $" | good answer now: {good.zh} ({good.en})" : "");
        }

        /// playerText = what the player typed or tapped (null for a sticker).
        void OnVibe(BuddyTurn t, string playerText)
        {
            string vibe = string.IsNullOrEmpty(t.vibe) || t.vibe == "none" ? "no_meme" : t.vibe;
            if (t.lines != null) Bot(t.lines);
            chat.AddVibe(vibe, t.tip, t.better);
            Log("Vibe", vibe + " · " + t.tip);
            bool natural = vibe == "natural";
            state.Record(meme.tag, natural);
            // Game rule: no poster and no friendship points for a wrong use, even if the AI sends them.
            if (!natural) t.actions?.RemoveAll(a => a.type == "place_in_room" || (a.type == "friendship" && a.delta > 0));
            if (t.actions != null) dispatcher.Run(t.actions);

            if (natural)
            {
                state.Learn(meme.id);
                if (t.actions == null || !t.actions.Exists(a => a.type == "place_in_room")) RoomSpots.Instance?.PlaceMeme(meme.id, null);
                if (t.actions == null || !t.actions.Exists(a => a.type == "friendship")) state.AddFriendship(5);
                if (state.learned.Count >= content.Memes.memes.Count)
                {
                    chat.AddSystem("You learned every meme! 迷友 is proud of you (but will never admit it).");
                    chat.ShowButtons(("Play again", (System.Action)(() => { state.learned.Clear(); StartMeme(content.Memes.memes[0]); })));
                    return;
                }
                var next = state.NextMeme(t.next_meme_id);
                chat.ShowButtons(("Next meme →", (System.Action)(() => StartMeme(next))));
            }
            else
            {
                // Not natural → stay on this meme: 迷友 has just explained it, now ask the same question again.
                wrongTries++;
                if (meme.practice.options.Any(o => o.zh == playerText && o.vibe != "natural")) wrongOptions.Add(playerText);
                StartPractice();
            }
        }

        // ---------- offline fallback ----------
        BuddyTurn LocalVibe(string text, Meme sticker, string knownVibe)
        {
            string v = knownVibe ?? (sticker != null ? (sticker == meme ? "natural" : "awkward")
                                                     : (meme.MatchLength(text) > 0 ? "natural" : "no_meme"));
            var good = meme.practice.options.FirstOrDefault(o => o.vibe == "natural");
            return new BuddyTurn
            {
                vibe = v,
                lines = new List<Line>
                {
                    v == "natural" ? new Line { zh = "哈哈，超道地！", py = "Hāhā, chāo dàodì!", en = "Haha, so natural!" }
                                   : new Line { zh = "嗯…好像怪怪的。", py = "Ēn… hǎoxiàng guài guài de.", en = "Hmm… that sounds a bit off." }
                },
                tip = $"{meme.zh} ({meme.py}) means: {meme.gloss}.",
                better = good,
                actions = new List<BuddyAction>
                {
                    new BuddyAction { type = "buddy_emotion", value = v == "natural" ? "laughing" : "thinking" },
                    new BuddyAction { type = "buddy_action", value = v == "natural" ? "laugh" : "shake" },
                    new BuddyAction { type = "set_mood", value = v == "natural" ? "rave" : "neon" }
                }
            };
        }

        void Offline(string error)
        {
            Debug.LogWarning("[GameFlow] Claude error, using a simple reply: " + error);
            chat.AddSystem("(迷友 couldn't reach Claude: using a simple reply. Details in the Console.)");
        }

        // ---------- helpers ----------
        void Bot(params Line[] lines) => Bot((IEnumerable<Line>)lines);

        void Bot(IEnumerable<Line> lines)
        {
            var list = lines.Where(l => l != null && !string.IsNullOrEmpty(l.zh)).ToList();
            chat.AddBotLines(list);
            foreach (var l in list) Log("迷友", $"{l.zh} | {l.py} | {l.en}" + (string.IsNullOrEmpty(l.note) ? "" : $" | note: {l.note}"));
        }

        void Log(string who, string text) => log?.Write(who, text);
    }
}
