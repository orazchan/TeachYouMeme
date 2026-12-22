// The chat panel on the right side of the screen (built from code at Start).
// OWNER: Programmer A.
//
// Shows: 迷友's lines (Chinese / pinyin / English + "?" joke notes), the player's messages, meme cards with images,
// vibe-check results, choice buttons, a text input, and a sticker panel (learned memes, like LINE stickers).
// GameFlow decides WHAT to show; this class only draws it.
//
// Inspector: drag your Noto Sans TC TMP font asset into "Chinese Font", or Chinese shows as □□□.
using System;
using System.Collections;
using System.Collections.Generic;
using TeachYouMeme.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachYouMeme.UI
{
    public class ChatUI : MonoBehaviour
    {
        public TMP_FontAsset chineseFont;
        [Range(0.25f, 0.6f)] public float panelWidth = 0.38f;
        public bool showPinyin = true;
        public bool showEnglish = true;

        public bool IsReady { get; private set; }

        RectTransform content;          // chat log
        ScrollRect scroll;
        TextMeshProUGUI status, friendLabel;
        RectTransform friendFill;
        TMP_InputField input;
        Button sendButton, stickerButton;
        RectTransform stickerPanel, stickerGrid;
        GameObject typingBubble;
        readonly List<GameObject> pinyinObjs = new List<GameObject>();
        readonly List<GameObject> englishObjs = new List<GameObject>();
        readonly List<GameObject> pendingBlocks = new List<GameObject>();   // choice / button blocks
        Action<string> onSend;
        Action<Meme> onSticker;

        void Awake()
        {
            if (chineseFont != null) UIStyle.Font = chineseFont;
            else Debug.LogWarning("[ChatUI] No Chinese font set: Chinese text will show as boxes. See CLAUDE.md Step 6.");
        }

        void Start()
        {
            Build();
            IsReady = true;
        }

        // ================= public API (used by GameFlow) =================

        public void AddBotLines(IEnumerable<Line> lines)
        {
            foreach (var l in lines) if (l != null) AddLineBubble(l, false);
            ScrollDown();
        }

        public void AddPlayerText(string text)
        {
            AddLineBubble(new Line { zh = text }, true);
            ScrollDown();
        }

        public void AddPlayerSticker(Meme meme, string image = null) => AddMemeCard(meme, false, null, image);

        /// fromBot = 迷友 sent it (left). onBreakDown = show the "Break it down" button (null = no button).
        /// image = which version of the meme to show (null = the first image).
        public void AddMemeCard(Meme meme, bool fromBot, Action onBreakDown, string image = null)
        {
            if (string.IsNullOrEmpty(image) && meme.images != null && meme.images.Count > 0) image = meme.images[0];
            var bubble = NewBubble(!fromBot, fromBot ? UIStyle.Paper : UIStyle.Plum);
            var holder = UIStyle.Rect("ImageHolder", bubble);
            holder.gameObject.AddComponent<LayoutElement>().preferredHeight = 240;
            if (!string.IsNullOrEmpty(image))
            {
                var raw = UIStyle.Rect("Image", holder).gameObject.AddComponent<RawImage>();
                UIStyle.Stretch(raw.rectTransform, Vector2.zero, Vector2.one);
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                raw.color = new Color(1, 1, 1, 0);
                StartCoroutine(ContentLoader.Instance.LoadImage(image, tex =>
                {
                    if (raw == null) return;
                    raw.texture = tex;
                    raw.color = Color.white;
                    fit.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
                }));
            }
            else
            {
                var bg = UIStyle.Panel("NoImage", holder, UIStyle.Hex(string.IsNullOrEmpty(meme.color) ? "#F2A7CF" : meme.color));
                UIStyle.Stretch(bg.rectTransform, Vector2.zero, Vector2.one);
            }
            Color fg = fromBot ? UIStyle.Ink : UIStyle.Paper;
            UIStyle.Text("Zh", bubble, meme.zh, 38, fg, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
            Track(UIStyle.Text("Py", bubble, meme.py, 20, fromBot ? UIStyle.Plum : UIStyle.Pink, TextAlignmentOptions.Center).gameObject, pinyinObjs, showPinyin);
            if (onBreakDown != null)
                UIStyle.Button("BreakDown", bubble, "拆解 chāijiě · Break it down", UIStyle.Green, UIStyle.Ink, onBreakDown, 22, 52);
            ScrollDown();
        }

        /// Result of a vibe check: coloured box + tip + "a local might say".
        public void AddVibe(string vibe, string tip, Line better)
        {
            Color c = vibe == "natural" ? UIStyle.Green : vibe == "misused" ? UIStyle.Pink : vibe == "awkward" ? UIStyle.Hex("#F5D36B") : UIStyle.Paper;
            string title = vibe == "natural" ? "道地 dàodì · natural!" : vibe == "awkward" ? "差一點 chà yìdiǎn · almost" :
                           vibe == "misused" ? "用錯了 yòng cuò le · wrong meaning" : "沒用迷因 · no meme used";
            var box = NewBlock(c);
            UIStyle.Text("Title", box, "Vibe check: " + title, 22, UIStyle.Ink).fontStyle = FontStyles.Bold;
            if (!string.IsNullOrEmpty(tip)) UIStyle.Text("Tip", box, tip, 20, UIStyle.Ink);
            if (better != null && !string.IsNullOrEmpty(better.zh))
            {
                UIStyle.Text("Better", box, "A local might say:", 18, UIStyle.InkSoft);
                AddLineTexts(box, better, UIStyle.Ink);
            }
            ScrollDown();
        }

        public void AddSystem(string text)
        {
            var t = UIStyle.Text("System", content, text, 18, UIStyle.Pink, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Italic;
            ScrollDown();
        }

        /// Tappable choices (each shows zh / pinyin / English). The block disappears after a tap.
        public void ShowChoices(List<Line> options, Action<Line> onPick)
        {
            if (options == null || options.Count == 0) return;
            var block = NewBlock(new Color(0, 0, 0, 0));
            UIStyle.Text("Hint", block, "Tap a reply:", 18, UIStyle.Pink);
            foreach (var o in options)
            {
                var opt = o;
                var img = UIStyle.Panel("Choice", block, UIStyle.Plum);
                var b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                UIStyle.VLayout(img.gameObject, 2, 12);
                AddLineTexts(img.transform, opt, UIStyle.Paper);
                b.onClick.AddListener(() => { ClearChoices(); onPick?.Invoke(opt); });
            }
            pendingBlocks.Add(block.gameObject);
            ScrollDown();
        }

        /// One or more buttons (e.g. "Next meme", "Try again"). The block disappears after a tap.
        public void ShowButtons(params (string label, Action action)[] buttons)
        {
            var block = NewBlock(new Color(0, 0, 0, 0));
            foreach (var bt in buttons)
            {
                var act = bt.action;
                UIStyle.Button("Button", block, bt.label, UIStyle.Green, UIStyle.Ink, () => { ClearChoices(); act?.Invoke(); }, 22, 52);
            }
            pendingBlocks.Add(block.gameObject);
            ScrollDown();
        }

        public void ClearChoices()
        {
            foreach (var b in pendingBlocks) if (b != null) Destroy(b);
            pendingBlocks.Clear();
        }

        /// Turn the text box on/off. handler = what happens when the player sends text.
        public void SetInput(bool enabled, string placeholder, Action<string> handler)
        {
            onSend = enabled ? handler : null;
            input.interactable = enabled;
            sendButton.interactable = enabled;
            if (input.placeholder is TextMeshProUGUI ph) ph.text = enabled ? (placeholder ?? "Type here…") : "";
        }

        /// Stickers the player can send (null = sticker button off).
        public void SetStickers(List<Meme> memes, Action<Meme> handler)
        {
            onSticker = handler;
            stickerButton.interactable = handler != null && memes != null && memes.Count > 0;
            stickerPanel.gameObject.SetActive(false);
            UIStyle.ClearChildren(stickerGrid);
            if (memes == null) return;
            foreach (var m in memes)
            {
                var meme = m;
                var img = UIStyle.Panel("Sticker_" + m.id, stickerGrid, UIStyle.Hex(string.IsNullOrEmpty(m.color) ? "#F2A7CF" : m.color));
                var b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                b.onClick.AddListener(() => { stickerPanel.gameObject.SetActive(false); onSticker?.Invoke(meme); });
                if (meme.images != null && meme.images.Count > 0)
                {
                    var raw = UIStyle.Rect("Image", img.transform).gameObject.AddComponent<RawImage>();
                    UIStyle.Stretch(raw.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
                    raw.raycastTarget = false;
                    StartCoroutine(ContentLoader.Instance.LoadImage(meme.images[0], tex => { if (raw != null) raw.texture = tex; }));
                }
                else
                {
                    var t = UIStyle.Text("Zh", img.transform, meme.zh, 24, UIStyle.Ink, TextAlignmentOptions.Center);
                    UIStyle.Stretch(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
                }
            }
        }

        public void SetTyping(bool on)
        {
            status.text = on ? "typing…" : "online";
            if (on && typingBubble == null)
            {
                var b = NewBubble(false, UIStyle.Paper);
                UIStyle.Text("Dots", b, "• • •", 28, UIStyle.Plum);
                typingBubble = b.parent.gameObject;
                ScrollDown();
            }
            else if (!on && typingBubble != null) { Destroy(typingBubble); typingBubble = null; }
        }

        public void SetFriendship(int value)
        {
            friendLabel.text = "Friendship " + value;
            friendFill.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1);
        }

        // ================= building blocks =================

        void AddLineBubble(Line l, bool player)
        {
            var bubble = NewBubble(player, player ? UIStyle.Plum : UIStyle.Paper);
            AddLineTexts(bubble, l, player ? UIStyle.Paper : UIStyle.Ink);
        }

        void AddLineTexts(Transform parent, Line l, Color fg)
        {
            UIStyle.Text("Zh", parent, l.zh, 28, fg);
            if (!string.IsNullOrEmpty(l.py))
                Track(UIStyle.Text("Py", parent, l.py, 19, fg == UIStyle.Ink ? UIStyle.Plum : UIStyle.Pink).gameObject, pinyinObjs, showPinyin);
            if (!string.IsNullOrEmpty(l.en))
                Track(UIStyle.Text("En", parent, l.en, 19, fg == UIStyle.Ink ? UIStyle.InkSoft : new Color(1, 1, 1, 0.75f)).gameObject, englishObjs, showEnglish);
            if (!string.IsNullOrEmpty(l.note))
            {
                var noteText = UIStyle.Text("Note", parent, l.note, 18, fg);
                noteText.fontStyle = FontStyles.Italic;
                noteText.gameObject.SetActive(false);
                UIStyle.Button("JokeButton", parent, "? What's the joke", UIStyle.Pink, UIStyle.Ink,
                               () => noteText.gameObject.SetActive(!noteText.gameObject.activeSelf), 18, 36);
            }
        }

        /// A row in the chat log with a bubble on the left (迷友) or right (player).
        RectTransform NewBubble(bool right, Color color)
        {
            var row = UIStyle.Rect(right ? "PlayerRow" : "BotRow", content);
            var h = UIStyle.HLayout(row.gameObject, 0, 0, right ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            h.padding = right ? new RectOffset(90, 0, 0, 0) : new RectOffset(0, 90, 0, 0);
            h.childForceExpandWidth = true;
            var img = UIStyle.Panel("Bubble", row, color);
            UIStyle.VLayout(img.gameObject, 3, 16);
            return img.rectTransform;
        }

        RectTransform NewBlock(Color color)
        {
            var img = UIStyle.Panel("Block", content, color);
            UIStyle.VLayout(img.gameObject, 8, color.a > 0 ? 14 : 0);
            return img.rectTransform;
        }

        void Track(GameObject go, List<GameObject> list, bool visible)
        {
            list.Add(go);
            go.SetActive(visible);
        }

        void Toggle(List<GameObject> list, bool visible)
        {
            list.RemoveAll(g => g == null);
            foreach (var g in list) g.SetActive(visible);
        }

        void ScrollDown()
        {
            if (isActiveAndEnabled) StartCoroutine(ScrollNextFrame());
        }

        IEnumerator ScrollNextFrame()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f;
        }

        // ================= build the panel =================

        void Build()
        {
            var canvas = UIStyle.GetCanvas();
            var root = UIStyle.Panel("ChatPanel", canvas.transform, UIStyle.VoidLight).rectTransform;
            UIStyle.Stretch(root, new Vector2(1f - panelWidth, 0f), Vector2.one);

            // Header
            var header = UIStyle.Panel("Header", root, UIStyle.Plum).rectTransform;
            UIStyle.Stretch(header, new Vector2(0, 1), Vector2.one, new Vector2(0, -120), Vector2.zero);
            var title = UIStyle.Text("Title", header, "迷友 Mí Yǒu", 34, UIStyle.Paper);
            UIStyle.Stretch(title.rectTransform, new Vector2(0, 0.5f), new Vector2(0.6f, 1f), new Vector2(20, 0), Vector2.zero);
            status = UIStyle.Text("Status", header, "online", 20, UIStyle.Green);
            UIStyle.Stretch(status.rectTransform, new Vector2(0, 0.25f), new Vector2(0.6f, 0.5f), new Vector2(20, 0), Vector2.zero);
            friendLabel = UIStyle.Text("Friendship", header, "Friendship 20", 18, UIStyle.Paper, TextAlignmentOptions.Right);
            UIStyle.Stretch(friendLabel.rectTransform, new Vector2(0.55f, 0.62f), new Vector2(1f, 0.95f), Vector2.zero, new Vector2(-20, 0));
            var bar = UIStyle.Panel("FriendBar", header, UIStyle.Void).rectTransform;
            UIStyle.Stretch(bar, new Vector2(0.62f, 0.5f), new Vector2(1f, 0.6f), Vector2.zero, new Vector2(-20, 0));
            friendFill = UIStyle.Panel("Fill", bar, UIStyle.Green).rectTransform;
            UIStyle.Stretch(friendFill, Vector2.zero, new Vector2(0.2f, 1));
            var py = UIStyle.Button("PinyinToggle", header, "Pinyin", UIStyle.Green, UIStyle.Ink, null, 18, 40);
            UIStyle.Stretch((RectTransform)py.transform, new Vector2(0.62f, 0.08f), new Vector2(0.8f, 0.4f));
            py.onClick.AddListener(() => { showPinyin = !showPinyin; Toggle(pinyinObjs, showPinyin); });
            var en = UIStyle.Button("EnglishToggle", header, "English", UIStyle.Green, UIStyle.Ink, null, 18, 40);
            UIStyle.Stretch((RectTransform)en.transform, new Vector2(0.82f, 0.08f), new Vector2(1f, 0.4f), Vector2.zero, new Vector2(-20, 0));
            en.onClick.AddListener(() => { showEnglish = !showEnglish; Toggle(englishObjs, showEnglish); });

            // Chat log (scroll view)
            var viewport = UIStyle.Panel("Viewport", root, new Color(0, 0, 0, 0)).rectTransform;
            UIStyle.Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(0, 96), new Vector2(0, -120));
            viewport.gameObject.AddComponent<RectMask2D>();
            content = UIStyle.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1); content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            UIStyle.VLayout(content.gameObject, 14, 18);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            // Sticker panel (hidden until the sticker button is pressed)
            stickerPanel = UIStyle.Panel("StickerPanel", root, UIStyle.Paper).rectTransform;
            UIStyle.Stretch(stickerPanel, Vector2.zero, new Vector2(1, 0), new Vector2(0, 96), new Vector2(0, 420));
            var stTitle = UIStyle.Text("Title", stickerPanel, "Your memes · tap one to send", 20, UIStyle.Plum);
            UIStyle.Stretch(stTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -38), new Vector2(-14, -6));
            stickerGrid = UIStyle.Rect("Grid", stickerPanel);
            UIStyle.Stretch(stickerGrid, Vector2.zero, Vector2.one, new Vector2(14, 14), new Vector2(-14, -40));
            var grid = stickerGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(130, 130);
            grid.spacing = new Vector2(10, 10);
            stickerPanel.gameObject.SetActive(false);

            // Bottom bar: [stickers] [input] [send]
            var bottom = UIStyle.Panel("BottomBar", root, UIStyle.Void).rectTransform;
            UIStyle.Stretch(bottom, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 96));
            UIStyle.HLayout(bottom.gameObject, 10, 16).childForceExpandHeight = true;
            stickerButton = UIStyle.Button("Stickers", bottom, "Memes", UIStyle.Pink, UIStyle.Ink,
                                           () => stickerPanel.gameObject.SetActive(!stickerPanel.gameObject.activeSelf), 20, 60);
            stickerButton.GetComponent<LayoutElement>().preferredWidth = 110;
            input = UIStyle.Input("Input", bottom, "Type here…", t => onSend?.Invoke(t));
            var le = input.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1; le.minHeight = 60;
            sendButton = UIStyle.Button("Send", bottom, "Send", UIStyle.Green, UIStyle.Ink, () =>
            {
                if (string.IsNullOrWhiteSpace(input.text) || onSend == null) return;
                var t = input.text.Trim();
                input.text = "";
                onSend(t);
            }, 22, 60);
            sendButton.GetComponent<LayoutElement>().preferredWidth = 110;

            SetInput(false, null, null);
            SetStickers(null, null);
        }
    }
}
