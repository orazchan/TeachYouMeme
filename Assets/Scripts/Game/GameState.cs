// Everything the game remembers during one play: friendship, learned memes, stats per tag, current meme.
// Also builds the GAME STATE that is sent to 迷友 (Claude) every turn.
// OWNER: Programmer A.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TeachYouMeme.Content;
using TeachYouMeme.World;
using UnityEngine;

namespace TeachYouMeme.Game
{
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        [Range(0, 100)] public int friendship = 20;
        [Tooltip("Language for 迷友's tips: English, Tiếng Việt, 繁體中文…")]
        public string tipLanguage = "English";

        public readonly HashSet<string> learned = new HashSet<string>();
        public readonly Dictionary<string, int[]> stats = new Dictionary<string, int[]>();   // tag → [attempts, natural]
        public Meme current;

        public event Action OnChanged;

        void Awake() => Instance = this;

        void Start()
        {
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.onFriendship.AddListener(AddFriendship);
        }

        public void AddFriendship(int delta)
        {
            friendship = Mathf.Clamp(friendship + delta, 0, 100);
            OnChanged?.Invoke();
        }

        public void Record(string tag, bool natural)
        {
            if (string.IsNullOrEmpty(tag)) return;
            if (!stats.ContainsKey(tag)) stats[tag] = new int[2];
            stats[tag][0]++;
            if (natural) stats[tag][1]++;
            OnChanged?.Invoke();
        }

        public void Learn(string memeId)
        {
            learned.Add(memeId);
            OnChanged?.Invoke();
        }

        /// The AI's suggestion if it's valid and not learned yet; otherwise the next unlearned meme.
        public Meme NextMeme(string suggestedId)
        {
            var db = ContentLoader.Instance.Memes;
            var s = db.Get(suggestedId);
            if (s != null && s != current && !learned.Contains(s.id)) return s;
            return db.memes.FirstOrDefault(m => m != current && !learned.Contains(m.id))
                ?? db.memes.FirstOrDefault(m => m != current)
                ?? db.memes[0];
        }

        public List<Meme> LearnedMemes()
        {
            var db = ContentLoader.Instance.Memes;
            return db.memes.Where(m => learned.Contains(m.id)).ToList();
        }

        /// GAME STATE sent to Claude. extra = mode-specific facts, e.g. ("meme_to_drop", "m01").
        public JObject Build(params (string key, string value)[] extra)
        {
            var o = new JObject
            {
                ["current_meme_id"] = current?.id,
                ["current_meme"] = current != null ? $"{current.zh} ({current.py}): {current.gloss}" : "",
                ["friendship"] = friendship,
                ["learned_memes"] = new JArray(learned.ToArray()),
                ["free_spots"] = new JArray((RoomSpots.Instance != null ? RoomSpots.Instance.FreeSpots() : new List<string>()).ToArray()),
                ["tip_language"] = tipLanguage
            };
            var st = new JObject();
            foreach (var kv in stats) st[kv.Key] = new JObject { ["a"] = kv.Value[0], ["c"] = kv.Value[1] };
            o["stats_by_tag"] = st;
            foreach (var e in extra) o[e.key] = e.value;
            return o;
        }
    }
}
