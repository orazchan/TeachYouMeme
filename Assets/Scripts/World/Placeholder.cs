// Small helpers to build greybox / placeholder objects from Unity primitives.
// The visual team's real models replace these later.
using UnityEngine;

namespace TeachYouMeme.World
{
    public static class Placeholder
    {
        // Our palette (see Docs/ASSET_CONTRACT.md)
        public static readonly Color Void = Hex("#1C0F1F");
        public static readonly Color Plum = Hex("#7A1452");
        public static readonly Color Green = Hex("#86D24A");
        public static readonly Color Ink = Hex("#111111");
        public static readonly Color Paper = Hex("#EFEBE2");
        public static readonly Color Pink = Hex("#F2A7CF");

        public static Color Hex(string hex, Color fallback = default)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
        }

        /// Creates a coloured primitive (cube, sphere, quad…) under a parent.
        public static GameObject Make(PrimitiveType type, string name, Transform parent,
                                      Vector3 localPos, Vector3 scale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            SetColor(go, color);
            return go;
        }

        public static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;   // works for URP Lit (_BaseColor) and Standard (_Color)
        }

        public static void SetTexture(GameObject go, Texture texture)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.material.color = Color.white;
            r.material.mainTexture = texture;
        }
    }
}
