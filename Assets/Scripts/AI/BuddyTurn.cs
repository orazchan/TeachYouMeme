// What Claude returns through the buddy_turn tool (schema: Content/buddy_tool.json).
using System;
using System.Collections.Generic;
using TeachYouMeme.Content;

namespace TeachYouMeme.AI
{
    [Serializable]
    public class BuddyAction
    {
        public string type;     // buddy_emotion | buddy_action | play_meme_scene | set_mood | place_in_room | friendship
        public string value;
        public string meme_id;
        public string spot;
        public int? delta;
    }

    [Serializable]
    public class BuddyTurn
    {
        public List<Line> lines;
        public string drop_meme_id;
        public string vibe;              // natural | awkward | misused | no_meme | none
        public string tip;
        public Line better;
        public List<Line> reply_options;
        public List<BuddyAction> actions;
        public string weak_tag;
        public string next_meme_id;

        [NonSerialized] public string rawJson;   // for the debug panel
    }
}
