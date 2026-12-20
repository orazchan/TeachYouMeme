// Plays a meme's "scene" in the room: spawns its props and plays the robot's meme animation.
// OWNER: Programmer B.
//
// For each prop name in memes.json → scene_3d.props (e.g. "Prop_m01_RedX") it looks for, in order:
//   1. a prefab with that exact name in the "Prop Prefabs" list (drag Visual B's prefabs here), or
//   2. a prefab at Resources/MemeProps/<name>, or
//   3. a placeholder: a coloured cube with the prop name on it.
// Props disappear after "Show Seconds". Listens to ActionDispatcher.onPlayMemeScene by itself.
using System.Collections.Generic;
using TeachYouMeme.Content;
using TMPro;
using UnityEngine;

namespace TeachYouMeme.World
{
    public class MemeSceneSpawner : MonoBehaviour
    {
        public List<GameObject> propPrefabs = new List<GameObject>();
        [Tooltip("Where props appear (next to the robot). Empty = this GameObject.")]
        public Transform propAnchor;
        public float showSeconds = 5f;

        readonly List<GameObject> live = new List<GameObject>();

        void Start()
        {
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.onPlayMemeScene.AddListener(Play);
            if (propAnchor == null) propAnchor = transform;
        }

        public void Play(string memeId)
        {
            var meme = ContentLoader.Instance?.Memes?.Get(memeId);
            if (meme == null) return;
            Clear();

            var robot = RobotController.Instance;
            if (robot != null)
            {
                robot.SetEmotion(meme.emotion);
                robot.PlayMemeAnim(meme.scene_3d?.buddy_anim);
            }

            var props = meme.scene_3d?.props ?? new List<string>();
            for (int i = 0; i < props.Count; i++)
            {
                var go = Spawn(props[i], meme);
                go.transform.SetParent(propAnchor, false);
                go.transform.localPosition = new Vector3(0.9f + i * 0.7f, 1.1f + (i % 2) * 0.4f, 0f);   // to the robot's right
                live.Add(go);
                Destroy(go, showSeconds);
            }
            Debug.Log($"[MemeScene] {meme.zh}: {string.Join(", ", props)}");
        }

        public void Clear()
        {
            foreach (var go in live) if (go != null) Destroy(go);
            live.Clear();
        }

        GameObject Spawn(string propName, Meme meme)
        {
            var prefab = propPrefabs.Find(p => p != null && p.name == propName);
            if (prefab == null) prefab = Resources.Load<GameObject>("MemeProps/" + propName);
            if (prefab != null) { var g = Instantiate(prefab); g.name = propName; return g; }

            // placeholder
            var root = new GameObject(propName + " (placeholder)");
            Placeholder.Make(PrimitiveType.Cube, "Box", root.transform, Vector3.zero, Vector3.one * 0.35f,
                             Placeholder.Hex(meme.color, Placeholder.Pink));
            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0, 0.32f, 0);
            label.text = propName.Replace("Prop_" + meme.id + "_", "");
            label.fontSize = 1.6f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Placeholder.Paper;
            label.rectTransform.sizeDelta = new Vector2(1.6f, 0.4f);
            return root;
        }
    }
}
