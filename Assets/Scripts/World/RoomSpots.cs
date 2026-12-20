// The room and its 8 spots where learned memes appear (posters on the wall, figures on the shelf/floor).
// OWNER: Programmer B.
//
// • "Build Greybox Room" ON: makes a simple room (floor, walls, window, shelf) + the 8 spots automatically.
//   When Visual B's room is ready: turn it OFF, put the real room in the scene, and drag 8 empty
//   GameObjects (named exactly like the spots) into the "Spots" list.
// • "Place Camera" ON: moves the Main Camera to a good view of the room.
// Listens to ActionDispatcher.onPlaceInRoom by itself.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TeachYouMeme.Content;
using TeachYouMeme.UI;
using TMPro;
using UnityEngine;

namespace TeachYouMeme.World
{
    public class RoomSpots : MonoBehaviour
    {
        public static RoomSpots Instance { get; private set; }

        public static readonly string[] SpotNames =
            { "wall_left", "wall_center", "shelf_1", "shelf_2", "shelf_3", "sill", "floor_left", "floor_right" };

        public bool buildGreyboxRoom = true;
        public bool placeCamera = true;
        [Tooltip("Empty GameObjects named like the spots. Filled automatically when Build Greybox Room is ON.")]
        public List<Transform> spots = new List<Transform>();
        [Tooltip("Optional: Visual B's poster / figure prefabs. If empty, simple quads/cubes with the meme image are used.")]
        public GameObject posterPrefab;
        public GameObject figurePrefab;

        public GameObject WindowObject { get; private set; }
        readonly Dictionary<string, GameObject> placed = new Dictionary<string, GameObject>();   // spot → object

        void Awake()
        {
            Instance = this;
            if (buildGreyboxRoom) BuildRoom();
            if (placeCamera && Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(1.2f, 1.6f, -3.6f);   // room shows on the left; the chat panel covers the right
                Camera.main.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            }
        }

        void Start()
        {
            var d = FindObjectOfType<ActionDispatcher>();
            if (d != null) d.onPlaceInRoom.AddListener((id, spot) => PlaceMeme(id, spot));
        }

        public List<string> FreeSpots() => SpotNames.Where(s => !placed.ContainsKey(s)).ToList();
        public bool HasMeme(string memeId) => placed.Values.Any(go => go != null && go.name.EndsWith(memeId));

        /// Puts a meme poster/figure at a spot. Empty or taken spot → first free spot. Room full → replaces the oldest.
        public string PlaceMeme(string memeId, string spot)
        {
            var meme = ContentLoader.Instance?.Memes?.Get(memeId);
            if (meme == null || HasMeme(memeId)) return null;
            if (string.IsNullOrEmpty(spot) || placed.ContainsKey(spot) || Find(spot) == null)
                spot = FreeSpots().FirstOrDefault();
            if (spot == null) { spot = placed.Keys.First(); Destroy(placed[spot]); placed.Remove(spot); }

            var anchor = Find(spot);
            bool isPoster = spot.StartsWith("wall");
            GameObject go;
            if (isPoster && posterPrefab != null) go = Instantiate(posterPrefab, anchor);
            else if (!isPoster && figurePrefab != null) go = Instantiate(figurePrefab, anchor);
            else go = MakeSimple(meme, isPoster, anchor);
            go.name = (isPoster ? "Poster_" : "Figure_") + memeId;
            placed[spot] = go;
            StartCoroutine(PopIn(go.transform));
            Debug.Log($"[Room] {meme.zh} placed at {spot}");
            return spot;
        }

        Transform Find(string spot) => spots.FirstOrDefault(t => t != null && t.name == spot);

        GameObject MakeSimple(Meme meme, bool poster, Transform anchor)
        {
            var root = new GameObject("Meme");
            root.transform.SetParent(anchor, false);
            Color frame = Placeholder.Hex(meme.color, Placeholder.Paper);
            GameObject picture;
            if (poster)
            {
                Placeholder.Make(PrimitiveType.Cube, "Frame", root.transform, new Vector3(0, 0, 0.02f), new Vector3(0.95f, 0.95f, 0.02f), Placeholder.Ink);
                picture = Placeholder.Make(PrimitiveType.Quad, "Picture", root.transform, Vector3.zero, new Vector3(0.85f, 0.85f, 1f), frame);
            }
            else
            {
                Placeholder.Make(PrimitiveType.Cube, "Block", root.transform, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.4f, 0.1f), Placeholder.Ink);
                picture = Placeholder.Make(PrimitiveType.Quad, "Picture", root.transform, new Vector3(0, 0.2f, -0.06f), new Vector3(0.36f, 0.36f, 1f), frame);
            }
            // Label under the picture
            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = poster ? new Vector3(0, -0.6f, -0.01f) : new Vector3(0, -0.08f, -0.06f);
            if (UIStyle.Font != null) label.font = UIStyle.Font;
            label.text = meme.zh;
            label.fontSize = poster ? 3f : 1.8f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Placeholder.Paper;
            label.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
            // Meme image (if the meme has one)
            if (meme.images != null && meme.images.Count > 0)
                StartCoroutine(ContentLoader.Instance.LoadImage(meme.images[0], tex => { if (picture != null) Placeholder.SetTexture(picture, tex); }));
            return root;
        }

        IEnumerator PopIn(Transform t)
        {
            Vector3 end = t.localScale;
            float k = 0f;
            while (k < 1f) { k += Time.deltaTime * 3f; t.localScale = end * Mathf.SmoothStep(0f, 1f, Mathf.Min(k, 1f)); yield return null; }
            t.localScale = end;
        }

        // ---------- greybox room ----------
        void BuildRoom()
        {
            var room = new GameObject("GreyboxRoom").transform;
            room.SetParent(transform, false);
            Placeholder.Make(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, 1.5f), new Vector3(7f, 0.1f, 4f), Placeholder.Hex("#2A1830"));
            Placeholder.Make(PrimitiveType.Cube, "BackWall", room, new Vector3(0, 1.6f, 3.05f), new Vector3(7f, 3.3f, 0.1f), Placeholder.Void);
            Placeholder.Make(PrimitiveType.Cube, "LeftWall", room, new Vector3(-3.5f, 1.6f, 1.5f), new Vector3(0.1f, 3.3f, 4f), Placeholder.Hex("#24132A"));
            Placeholder.Make(PrimitiveType.Cube, "RightWall", room, new Vector3(3.5f, 1.6f, 1.5f), new Vector3(0.1f, 3.3f, 4f), Placeholder.Hex("#24132A"));
            // window (MoodController changes its colour) + sill
            Placeholder.Make(PrimitiveType.Cube, "WindowFrame", room, new Vector3(-0.6f, 1.95f, 3.0f), new Vector3(1.5f, 1.1f, 0.05f), Placeholder.Ink);
            WindowObject = Placeholder.Make(PrimitiveType.Quad, "Window", room, new Vector3(-0.6f, 1.95f, 2.97f), new Vector3(1.35f, 0.95f, 1f), Placeholder.Plum);
            Placeholder.Make(PrimitiveType.Cube, "Sill", room, new Vector3(-0.6f, 1.38f, 2.85f), new Vector3(1.6f, 0.06f, 0.35f), Placeholder.Paper);
            // shelf
            Placeholder.Make(PrimitiveType.Cube, "Shelf", room, new Vector3(1.9f, 1.25f, 2.8f), new Vector3(1.8f, 0.06f, 0.4f), Placeholder.Green);

            spots.Clear();
            AddSpot(room, "wall_left",   new Vector3(-2.4f, 2.0f, 2.98f));
            AddSpot(room, "wall_center", new Vector3(1.9f, 2.35f, 2.98f));
            AddSpot(room, "shelf_1",     new Vector3(1.3f, 1.28f, 2.8f));
            AddSpot(room, "shelf_2",     new Vector3(1.9f, 1.28f, 2.8f));
            AddSpot(room, "shelf_3",     new Vector3(2.5f, 1.28f, 2.8f));
            AddSpot(room, "sill",        new Vector3(-0.6f, 1.41f, 2.8f));
            AddSpot(room, "floor_left",  new Vector3(-2.5f, 0f, 1.6f));
            AddSpot(room, "floor_right", new Vector3(2.7f, 0f, 1.2f));
        }

        void AddSpot(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            spots.Add(t);
        }
    }
}
