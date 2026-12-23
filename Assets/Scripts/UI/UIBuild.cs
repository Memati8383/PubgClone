using System;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Runtime UI construction helpers. No prefabs, no sprites: flat colour Images and legacy Text.</summary>
    public static class UIBuild
    {
        public static readonly Color PanelBg = new Color(0f, 0f, 0f, 0.72f);
        public static readonly Color ModalBg = new Color(0f, 0f, 0f, 0.86f);
        public static readonly Color CardBg = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color FieldBg = new Color(1f, 1f, 1f, 0.10f);
        public static readonly Color ButtonBg = new Color(1f, 1f, 1f, 0.10f);
        public static readonly Color Accent = new Color(0.95f, 0.62f, 0.15f, 1f);
        public static readonly Color AccentDim = new Color(0.95f, 0.62f, 0.15f, 0.22f);
        public static readonly Color White = Color.white;
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.62f);
        public static readonly Color Danger = new Color(0.85f, 0.16f, 0.16f, 1f);
        public static readonly Color Ink = new Color(0.06f, 0.05f, 0.03f, 1f);

        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(string name, Transform parent, Color color, bool raycast = false)
        {
            RectTransform rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int fontSize, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, int fontSize,
            Action onClick, out Text labelText)
        {
            RectTransform rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            if (onClick != null) btn.onClick.AddListener(() => onClick());

            labelText = Label("Label", rt, label, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(labelText.rectTransform, 8f, 4f, 8f, 4f);
            return btn;
        }

        public static InputField Field(Transform parent, string name, string placeholder, int fontSize)
        {
            RectTransform rt = Node(name, parent);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = FieldBg;
            bg.raycastTarget = true;

            var field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.transition = Selectable.Transition.None;

            RectTransform textRt = Node("Text", rt);
            Stretch(textRt, 16f, 6f, 16f, 6f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.color = White;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            field.textComponent = text;

            RectTransform phRt = Node("Placeholder", rt);
            Stretch(phRt, 16f, 6f, 16f, 6f);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = Font;
            ph.fontSize = fontSize;
            ph.color = Dim;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.fontStyle = FontStyle.Italic;
            ph.supportRichText = false;
            ph.raycastTarget = false;
            ph.text = placeholder;
            field.placeholder = ph;

            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 0;
            field.customCaretColor = true;
            field.caretColor = Accent;
            field.caretWidth = 2;
            field.selectionColor = new Color(0.95f, 0.62f, 0.15f, 0.35f);
            return field;
        }

        /// <summary>Flat pill background with a stretched label inside. Returns the label; its parent is the pill.</summary>
        public static Text PillLabel(Transform parent, string name, string text, int fontSize, Color fg,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, bool bold = true)
        {
            Image bgImg = Img(name, parent, bg);
            Place(bgImg.rectTransform, anchor, pivot, pos, size);
            Text t = Label("Label", bgImg.transform, text, fontSize, fg, TextAnchor.MiddleCenter,
                bold ? FontStyle.Bold : FontStyle.Normal);
            Stretch(t.rectTransform, 10f, 2f, 10f, 2f);
            return t;
        }
    }

    /// <summary>Base for a screen owned by GameUI. Root is a full-canvas RectTransform.</summary>
    public abstract class UIPanel
    {
        public RectTransform Root { get; protected set; }
        public abstract void Build(RectTransform parent);
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void Tick(float dt) { }
        public virtual void Dispose() { }
    }
}
