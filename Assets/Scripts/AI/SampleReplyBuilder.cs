// Sample replies for people WITHOUT a Claude account (ClaudeClient → Use Sample Replies = ON).
// Instead of one fixed answer, it builds a fake 迷友 reply from memes.json for the CURRENT meme,
// so every meme can be played from start to end without Claude:
//   drop_meme  → 迷友 says the meme's scene.drop line and plays its meme scene
//   vibe_check → simple local check: practice option the player picked, or "does the text contain the meme?"
//   chat       → returns null, so the fixed reply in sample_replies.json is used
// This is NOT the AI: answers don't change with what you type (except the simple vibe check).
// OWNER: Programmer A.
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TeachYouMeme.Content;

namespace TeachYouMeme.AI
{
    public static class SampleReplyBuilder
    {
        /// A fake reply for this mode, or null if it can't build one (then the fixed sample is used).
        public static BuddyTurn Build(string mode, JObject gameState, string playerText, MemeDatabase db)
        {
            if (db == null || gameState == null) return null;
            string id = (string)gameState["meme_to_drop"] ?? (string)gameState["current_meme_id"];
            var meme = db.Get(id);
            if (meme == null) return null;

            if (mode == "drop_meme") return Drop(meme);
            if (mode == "vibe_check") return Vibe(meme, playerText, gameState);
            return null;
        }

        static BuddyTurn Drop(Meme meme)
        {
            return new BuddyTurn
            {
                lines = new List<Line> { meme.scene?.drop ?? new Line { zh = meme.zh, py = meme.py, en = meme.gloss } },
                drop_meme_id = meme.id,
                vibe = "none",
                actions = new List<BuddyAction>
                {
                    new BuddyAction { type = "buddy_emotion", value = Emotion(meme.emotion) },
                    new BuddyAction { type = "play_meme_scene", meme_id = meme.id },
                    new BuddyAction { type = "set_mood", value = "neon" }
                }
            };
        }

        static BuddyTurn Vibe(Meme meme, string text, JObject gameState)
        {
            string vibe = GuessVibe(meme, text);
            var good = meme.practice?.options?.FirstOrDefault(o => o.vibe == "natural");
            var t = new BuddyTurn { vibe = vibe, better = good, actions = new List<BuddyAction>() };

            switch (vibe)
            {
                case "natural":
                    t.lines = new List<Line> { new Line { zh = "讚！超道地！", py = "Zàn! Chāo dàodì!", en = "Nice! Super natural!" } };
                    t.tip = $"Perfect use of {meme.zh}: {meme.gloss}";
                    t.actions.Add(new BuddyAction { type = "buddy_emotion", value = "laughing" });
                    t.actions.Add(new BuddyAction { type = "buddy_action", value = "laugh" });
                    t.actions.Add(new BuddyAction { type = "set_mood", value = "rave" });
                    string spot = (gameState["free_spots"] as JArray)?.FirstOrDefault()?.ToString();
                    t.actions.Add(new BuddyAction { type = "place_in_room", meme_id = meme.id, spot = spot });
                    t.actions.Add(new BuddyAction { type = "friendship", delta = 5 });
                    break;
                case "misused":
                    t.lines = new List<Line> { new Line { zh = "嗯…這樣用怪怪的喔。", py = "Ńg… zhèyàng yòng guàiguài de o.", en = "Hmm… that use is a bit off." } };
                    t.tip = $"{meme.zh} ({meme.py}) means: {meme.gloss}";
                    t.actions.Add(new BuddyAction { type = "buddy_emotion", value = "cracked" });
                    t.actions.Add(new BuddyAction { type = "buddy_action", value = "shake" });
                    t.actions.Add(new BuddyAction { type = "set_mood", value = "acid_rain" });
                    break;
                case "awkward":
                    t.lines = new List<Line> { new Line { zh = "有點卡卡的，但很接近了！", py = "Yǒudiǎn kǎkǎ de, dàn hěn jiējìn le!", en = "A bit awkward, but close!" } };
                    t.tip = $"{meme.zh} ({meme.py}) means: {meme.gloss}";
                    t.actions.Add(new BuddyAction { type = "buddy_emotion", value = "thinking" });
                    t.actions.Add(new BuddyAction { type = "buddy_action", value = "shake" });
                    break;
                default:   // no_meme
                    t.lines = new List<Line> { new Line { zh = "你沒有用到迷因喔～再試一次！", py = "Nǐ méiyǒu yòng dào míyīn o~ Zài shì yí cì!", en = "You didn't use the meme~ Try again!" } };
                    t.tip = $"Try to use {meme.zh} ({meme.py}) in your reply.";
                    t.actions.Add(new BuddyAction { type = "buddy_emotion", value = "thinking" });
                    t.actions.Add(new BuddyAction { type = "buddy_action", value = "hide" });
                    break;
            }
            return t;
        }

        /// Simple local "vibe check" (the real one is Claude's job).
        static string GuessVibe(Meme meme, string text)
        {
            if (string.IsNullOrEmpty(text)) return "no_meme";
            // 1. The player tapped one of the practice options → use its vibe from memes.json.
            var picked = meme.practice?.options?.FirstOrDefault(o => Same(o.zh, text));
            if (picked != null && !string.IsNullOrEmpty(picked.vibe)) return picked.vibe;
            // 2. The player sent a sticker: natural if it is this meme, awkward if another one.
            if (text.StartsWith("[sends the meme sticker")) return meme.MatchLength(text) > 0 ? "natural" : "awkward";
            // 3. Typed text: natural if it contains the meme (or one of its aliases).
            return meme.MatchLength(text) > 0 ? "natural" : "no_meme";
        }

        static bool Same(string a, string b) => Norm(a) == Norm(b);

        static string Norm(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        // Only emotions that are in actions_contract.json.
        static string Emotion(string e)
        {
            var ok = new[] { "neutral", "happy", "laughing", "shocked", "sad", "smug", "thinking", "sleepy", "cracked", "angry" };
            return ok.Contains(e) ? e : "happy";
        }
    }
}
