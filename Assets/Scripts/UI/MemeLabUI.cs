// The Meme Lab: 迷友 explains a meme in 3 steps. All content comes from memes.json (not from the AI).
//   1. 拆字 chāi zì   — tap each character tile to see pinyin + meaning
//   2. 出處 chūchù    — where it comes from (lines appear one by one; 迷友 acts the meme out in the room)
//   3. 怎麼用 zěnme yòng — a short A/B example, then "Your turn"
// OWNER: Programmer A. Built from code (panel at the top-left, over the 3D room).
using System;
using System.Collections.Generic;
using TeachYouMeme.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachYouMeme.UI
{
    public class MemeLabUI : MonoBehaviour
    {
        public Vector2 anchorMin = new Vector2(0.02f, 0.45f);
        public Vector2 anchorMax = new Vector2(0.6f, 0.98f);

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        RectTransform root, body, steps;
        TextMeshProUGUI title, gloss, hint;
        Button nextButton;
        TextMeshProUGUI nextLabel;

        Meme meme;
        int step, originShown;
        bool originStarted;
        readonly HashSet<int> opened = new HashSet<int>();
        Action onOriginStart, onDone;

        void Start() => Build();

        /// onOriginStart: called once when step 2 starts (use it to act the meme out in the room).
        /// onDone: called when the player presses "Your turn".
        public void Open(Meme m, Action onOriginStart, Action onDone)
        {
            if (root == null) Build();
            meme = m;
            this.onOriginStart = onOriginStart;
            this.onDone = onDone;
            step = 0; originShown = 0; originStarted = false;
            opened.Clear();
            title.text = $"{m.zh}   <size=60%>{m.py}</size>";
            gloss.text = m.gloss;
            root.gameObject.SetActive(true);
            Render();
        }

        public void Close()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        void Render()
        {
            UIStyle.ClearChildren(body);
            UIStyle.ClearChildren(steps);
            string[] names = { "拆字 chāi zì · characters", "出處 chūchù · origin", "怎麼用 zěnme yòng · usage" };
            for (int i = 0; i < 3; i++)
            {
                var tab = UIStyle.Panel("Step", steps, i == step ? UIStyle.Green : UIStyle.VoidLight);
                tab.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
                var t = UIStyle.Text("Label", tab.transform, names[i], 18, i == step ? UIStyle.Ink : UIStyle.Paper, TextAlignmentOptions.Center);
                UIStyle.Stretch(t.rectTransform, Vector2.zero, Vector2.one);
            }

            if (step == 0) RenderTiles();
            else if (step == 1) RenderOrigin();
            else RenderUsage();
        }

        void RenderTiles()
        {
            var row = UIStyle.Rect("Tiles", body);
            UIStyle.HLayout(row.gameObject, 12, 4, TextAnchor.MiddleCenter);
            for (int i = 0; i < meme.chars.Count; i++)
            {
                int idx = i;
                var c = meme.chars[i];
                bool open = opened.Contains(i);
                var img = UIStyle.Panel("Tile", row, open ? UIStyle.Pink : UIStyle.Paper);
                var le = img.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = c.c.Length > 2 ? 230 : 140;
                le.preferredHeight = 190;
                var b = img.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                UIStyle.VLayout(img.gameObject, 2, 10, TextAnchor.UpperCenter);
                UIStyle.Text("Py", img.transform, c.py, 20, UIStyle.Plum, TextAlignmentOptions.Center);
                UIStyle.Text("Char", img.transform, c.c, c.c.Length > 2 ? 34 : 56, UIStyle.Ink, TextAlignmentOptions.Center);
                UIStyle.Text("Meaning", img.transform, open ? c.meaning : "tap me", 16, UIStyle.InkSoft, TextAlignmentOptions.Center);
                b.onClick.AddListener(() => { opened.Add(idx); Render(); });
            }
            bool all = opened.Count >= meme.chars.Count;
            SetFooter($"Tap every tile ({opened.Count}/{meme.chars.Count})", all ? "Next: where does it come from?" : null,
                      () => { step = 1; Render(); });
        }

        void RenderOrigin()
        {
            if (!originStarted) { originStarted = true; originShown = 1; onOriginStart?.Invoke(); }
            for (int i = 0; i < originShown && i < meme.origin.Count; i++) AddSay(body, "迷友", meme.origin[i], UIStyle.Green);
            bool more = originShown < meme.origin.Count;
            SetFooter("迷友 is acting it out in the room", more ? "Keep going" : "Next: how do people use it?",
                      () => { if (more) originShown++; else step = 2; Render(); });
        }

        void RenderUsage()
        {
            foreach (var u in meme.usage) AddSay(body, u.speaker, u, u.speaker == "B" ? UIStyle.Pink : UIStyle.Green);
            SetFooter("Now try it in the chat", "換你了 huàn nǐ le · Your turn", () => { Close(); onDone?.Invoke(); });
        }

        void AddSay(Transform parent, string who, Line l, Color tagColor)
        {
            var row = UIStyle.Rect("Say", parent);
            UIStyle.HLayout(row.gameObject, 12, 0, TextAnchor.UpperLeft);
            var tag = UIStyle.Panel("Who", row, tagColor);
            var tle = tag.gameObject.AddComponent<LayoutElement>();
            tle.preferredWidth = 70; tle.preferredHeight = 34;
            var tt = UIStyle.Text("Label", tag.transform, who, 18, UIStyle.Ink, TextAlignmentOptions.Center);
            UIStyle.Stretch(tt.rectTransform, Vector2.zero, Vector2.one);
            var col = UIStyle.Rect("Text", row);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UIStyle.VLayout(col.gameObject, 2, 0);
            UIStyle.Text("Zh", col, l.zh, 26, UIStyle.Ink);
            UIStyle.Text("Py", col, l.py, 18, UIStyle.Plum);
            UIStyle.Text("En", col, l.en, 18, UIStyle.InkSoft);
        }

        void SetFooter(string hintText, string buttonText, Action onNext)
        {
            hint.text = hintText;
            nextButton.gameObject.SetActive(buttonText != null);
            nextLabel.text = buttonText ?? "";
            nextButton.onClick.RemoveAllListeners();
            if (onNext != null) nextButton.onClick.AddListener(() => onNext());
        }

        void Build()
        {
            if (root != null) return;
            var canvas = UIStyle.GetCanvas();
            var outline = UIStyle.Panel("MemeLab", canvas.transform, UIStyle.Ink).rectTransform;
            UIStyle.Stretch(outline, anchorMin, anchorMax);
            root = outline;
            var panel = UIStyle.Panel("Inner", outline, UIStyle.Paper).rectTransform;
            UIStyle.Stretch(panel, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            UIStyle.VLayout(panel.gameObject, 10, 20);

            title = UIStyle.Text("Title", panel, "", 40, UIStyle.Plum);
            title.fontStyle = FontStyles.Bold;
            gloss = UIStyle.Text("Gloss", panel, "", 20, UIStyle.Ink);
            steps = UIStyle.Rect("Steps", panel);
            var sh = UIStyle.HLayout(steps.gameObject, 6, 0);
            sh.childForceExpandWidth = true;
            body = UIStyle.Rect("Body", panel);
            UIStyle.VLayout(body.gameObject, 10, 4);
            body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            var footer = UIStyle.Rect("Footer", panel);
            UIStyle.HLayout(footer.gameObject, 12, 0);
            hint = UIStyle.Text("Hint", footer, "", 18, UIStyle.InkSoft);
            hint.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            nextButton = UIStyle.Button("Next", footer, "Next", UIStyle.Green, UIStyle.Ink, null, 20, 52);
            nextButton.GetComponent<LayoutElement>().preferredWidth = 360;
            nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>();
            root.gameObject.SetActive(false);
        }
    }
}
