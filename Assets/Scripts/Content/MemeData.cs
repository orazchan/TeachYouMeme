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
        public List<string> images;       // relative to Content/
        public Scene3D scene_3d;          // what the 3D room shows for this meme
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
    }
}
