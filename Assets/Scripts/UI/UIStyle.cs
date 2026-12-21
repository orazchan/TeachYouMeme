// Shared colours and small helpers to build UI from code (Unity UI + TextMeshPro).
// OWNER: Programmer A. Building the UI in code means no prefabs to set up: add the component and press Play.
// Later you can replace any part with designed prefabs.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TeachYouMeme.UI
{
    public static class UIStyle
    {
        // Palette (Docs/ASSET_CONTRACT.md)
        public static readonly Color Void = Hex("#1C0F1F");
        public static readonly Color VoidLight = Hex("#2A1830");
        public static readonly Color Plum = Hex("#7A1452");
        public static readonly Color Green = Hex("#86D24A");
        public static readonly Color Ink = Hex("#111111");
        public static readonly Color Paper = Hex("#EFEBE2");
        public static readonly Color Pink = Hex("#F2A7CF");
        public static readonly Color InkSoft = new Color(0.07f, 0.07f, 0.07f, 0.65f);

        /// Chinese font (Noto Sans TC font asset). Set on the ChatUI component.
        public static TMP_FontAsset Font;

        static Canvas canvas;

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        /// One shared Screen Space canvas for the whole game UI.
        public static Canvas GetCanvas()
        {
            if (canvas != null) return canvas;
            var go = new GameObject("GameUI (built by code)");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
                Debug.LogError("[UI] No EventSystem in the scene, so buttons won't click. Add one: GameObject > UI > Event System.");
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                                   Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
                                           TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        /// A simple button with one centred label.
        public static Button Button(string name, Transform parent, string label, Color bg, Color fg,
                                    Action onClick, float fontSize = 24, float minHeight = 56)
        {
            var img = Panel(name, parent, bg);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = Text("Label", img.transform, label, fontSize, fg, TextAlignmentOptions.Center);
            Stretch(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 4), new Vector2(-10, -4));
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;
            // Never let a layout squeeze the button narrower than its label
            // (otherwise the text wraps one letter per line).
            le.minWidth = t.GetPreferredValues(label).x + 24;
            le.preferredWidth = le.minWidth;
            return b;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, int pad, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, int pad, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        /// Single-line text input. onSubmit gets the trimmed text (Enter key or Send button).
        public static TMP_InputField Input(string name, Transform parent, string placeholder, Action<string> onSubmit)
        {
            var img = Panel(name, parent, Paper);
            img.gameObject.SetActive(false);   // add the input component while inactive, then wire its parts
            var field = img.gameObject.AddComponent<TMP_InputField>();
            var area = Rect("Text Area", img.transform);
            Stretch(area, Vector2.zero, Vector2.one, new Vector2(14, 6), new Vector2(-14, -6));
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text("Placeholder", area, placeholder, 22, new Color(0, 0, 0, 0.4f), TextAlignmentOptions.MidlineLeft);
            Stretch(ph.rectTransform, Vector2.zero, Vector2.one);
            var tx = Text("Text", area, "", 22, Ink, TextAlignmentOptions.MidlineLeft);
            Stretch(tx.rectTransform, Vector2.zero, Vector2.one);
            field.textViewport = area;
            field.textComponent = tx;
            field.placeholder = ph;
            if (Font != null) field.fontAsset = Font;
            field.onSubmit.AddListener(v =>
            {
                if (string.IsNullOrWhiteSpace(v)) return;
                onSubmit?.Invoke(v.Trim());
                field.text = "";
            });
            img.gameObject.SetActive(true);
            return field;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
