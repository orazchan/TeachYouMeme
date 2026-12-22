// Data classes that mirror Assets/StreamingAssets/Content/memes.json
// OWNER: programmers. If the leader adds a field to memes.json, add it here too.
using System;
using System.Collections.Generic;

namespace TeachYouMeme.Content
{
    [Serializable] public class Line { public string zh; public string py; public string en; public string note; }   // note = joke explanation (from the AI), may be empty
    [Serializable] public class CharTile { public string c; public string py; public string meaning; }
    [Serializable] public class UsageLine : Line { public string speaker; }
    [Serializable] public class PracticeOption : Line { public string vibe; }   // natural | awkward | misused | no_meme

    [Serializable] public class MemeScene { public Line opener; public List<Line> chips; public Line drop; }
    [Serializable] public class Practice { public Line prompt; public List<PracticeOption> options; }
    [Serializable] public class Scene3D { public List<string> props; public string buddy_anim; public string notes; }

    [Serializable]
    public class Meme
    {
        public string id, zh, py, tag, emotion, color, gloss, status, leader_notes;
        public List<CharTile> chars;      // Meme Lab step 1: 拆字
        public List<Line> origin;         // Meme Lab step 2: 出處
        public List<UsageLine> usage;     // Meme Lab step 3: 怎麼用
        public MemeScene scene;           // daily chat that leads to the meme
        public Practice practice;         // "your turn" situation + reply options
        public List<string> images;       // relative to Content/. Several images = several versions of the SAME meme
        public List<string> aliases;      // other ways people write the same meme (e.g. 是在哈囉？ / 是在哈囉!). Optional.
        public Scene3D scene_3d;          // what the 3D room shows for this meme

        /// A random image of this meme. "avoid" = an image already shown, so the reply shows a different version.
        public string PickImage(string avoid = null)
        {
            if (images == null || images.Count == 0) return null;
            var choices = images.FindAll(i => i != avoid);
            if (choices.Count == 0) choices = images;
            return choices[UnityEngine.Random.Range(0, choices.Count)];
        }

        /// How long the longest form of this meme found in the text is (0 = not found).
        /// Punctuation and spaces are ignored, so 是在哈囉! and 是在哈囉？ both match.
        public int MatchLength(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            string t = Norm(text);
            int best = 0;
            var forms = new List<string> { zh };
            if (aliases != null) forms.AddRange(aliases);
            foreach (var f in forms)
            {
                string n = Norm(f);
                if (n.Length > 0 && t.Contains(n) && n.Length > best) best = n.Length;
            }
            return best;
        }

        static string Norm(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }

    [Serializable]
    public class MemeDatabase
    {
        public int version;
        public string updated;
        public string owner;
        public Dictionary<string, string> tags;
        public List<string> emotions;
        public List<string> vibes;
        public List<Meme> memes;

        public Meme Get(string id) => memes?.Find(m => m.id == id);

        /// The meme the player used in a message (the longest match wins), or null.
        public Meme FindIn(string text)
        {
            Meme best = null; int bestLen = 0;
            if (memes != null)
                foreach (var m in memes)
                {
                    int len = m.MatchLength(text);
                    if (len > bestLen) { best = m; bestLen = len; }
                }
            return best;
        }
    }
}
