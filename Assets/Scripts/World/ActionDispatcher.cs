// Turns the AI's actions into things that happen in the 3D room.
// OWNER: Programmer B. Hook the UnityEvents in the Inspector (or replace them with direct calls).
// Every value is checked against actions_contract.json first; anything unknown is skipped, never crashes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TeachYouMeme.AI;
using TeachYouMeme.Content;
using UnityEngine;
using UnityEngine.Events;

namespace TeachYouMeme.World
{
    public class ActionDispatcher : MonoBehaviour
    {
        [Serializable] public class StringEvent : UnityEvent<string> { }
        [Serializable] public class MemeSpotEvent : UnityEvent<string, string> { }
        [Serializable] public class IntEvent : UnityEvent<int> { }

        public float delayBetweenActions = 0.6f;

        [Header("Hook these to the room systems")]
        public StringEvent onEmotion = new StringEvent();        // emotion name → robot visor face (Visual A)
        public StringEvent onBuddyAction = new StringEvent();    // bounce/jump/… → robot animation
        public StringEvent onPlayMemeScene = new StringEvent();  // meme id → spawn scene_3d.props + play scene_3d.buddy_anim
        public StringEvent onMood = new StringEvent();           // mood → lighting preset Mood_<Name> (Visual B)
        public MemeSpotEvent onPlaceInRoom = new MemeSpotEvent();  // meme id, spot → poster/figure in the room
        public IntEvent onFriendship = new IntEvent();        // delta

        public event Action<string> OnLog;   // debug panel

        public Coroutine Run(List<BuddyAction> actions) => StartCoroutine(RunAll(actions));

        IEnumerator RunAll(List<BuddyAction> actions)
        {
            if (actions == null) yield break;
            foreach (var a in actions)
            {
                if (!IsValid(a, out string why)) { Log($"SKIP {a?.type}: {why}"); continue; }
                switch (a.type)
                {
                    case "buddy_emotion":   onEmotion?.Invoke(a.value); break;
                    case "buddy_action":    onBuddyAction?.Invoke(a.value); break;
                    case "play_meme_scene": onPlayMemeScene?.Invoke(a.meme_id); break;
                    case "set_mood":        onMood?.Invoke(a.value); break;
                    case "place_in_room":   onPlaceInRoom?.Invoke(a.meme_id, a.spot); break;
                    case "friendship":      onFriendship?.Invoke(Mathf.Clamp(a.delta ?? 0, -3, 10)); break;
                }
                Log($"{a.type} {a.value}{a.meme_id}{(a.spot != null ? " → " + a.spot : "")}{(a.delta.HasValue ? " " + a.delta : "")}");
                yield return new WaitForSeconds(delayBetweenActions);
            }
        }

        bool IsValid(BuddyAction a, out string why)
        {
            why = "";
            var c = ContentLoader.Instance;
            if (a == null || string.IsNullOrEmpty(a.type)) { why = "empty"; return false; }
            switch (a.type)
            {
                case "buddy_emotion":   if (In("emotions", a.value)) return true; why = "unknown emotion " + a.value; return false;
                case "buddy_action":    if (In("buddy_actions", a.value)) return true; why = "unknown action " + a.value; return false;
                case "set_mood":        if (In("moods", a.value)) return true; why = "unknown mood " + a.value; return false;
                case "play_meme_scene": if (c.Memes.Get(a.meme_id) != null) return true; why = "unknown meme " + a.meme_id; return false;
                case "place_in_room":
                    if (c.Memes.Get(a.meme_id) == null) { why = "unknown meme " + a.meme_id; return false; }
                    if (!In("room_spots", a.spot)) a.spot = null;   // room picks the first free spot
                    return true;
                case "friendship":      if (a.delta.HasValue) return true; why = "no delta"; return false;
                default: why = "unknown type"; return false;
            }
        }

        bool In(string list, string v)
        {
            var arr = ContentLoader.Instance.Contract[list] as JArray;
            return v != null && arr != null && arr.Any(x => (string)x == v);
        }

        void Log(string s) { Debug.Log("[Actions] " + s); OnLog?.Invoke(s); }
    }
}
