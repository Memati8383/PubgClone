using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Runtime UI construction helpers. No prefabs, no sprites: flat colour Images, procedural Sprites and legacy Text.</summary>
    public static class UIBuild
    {
        public static readonly Color PanelBg = new Color(0f, 0f, 0f, 0.72f);
        public static readonly Color ModalBg = new Color(0f, 0f, 0f, 0.86f);
        public static readonly Color CardBg = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color FieldBg = new Color(1f, 1f, 1f, 0.10f);
        public static readonly Color ButtonBg = new Color(1f, 1f, 1f, 0.62f);
        public static readonly Color Accent = new Color(0.95f, 0.62f, 0.15f, 1f);
        public static readonly Color AccentDim = new Color(0.95f, 0.62f, 0.15f, 0.22f);
        public static readonly Color White = Color.white;
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.62f);
        public static readonly Color Danger = new Color(0.85f, 0.16f, 0.16f, 1f);
        public static readonly Color Ink = new Color(0.06f, 0.05f, 0.03f, 1f);

        // Shared design language tokens.
        public static readonly Color BgTop = new Color32(0x1b, 0x24, 0x32, 0xff);
        public static readonly Color BgBottom = new Color32(0x0a, 0x0d, 0x12, 0xff);
        public static readonly Color Muted = new Color(0.62f, 0.66f, 0.72f, 1f);
        public static readonly Color TextFaint = new Color(0.62f, 0.66f, 0.72f, 0.55f);
        public static readonly Color Surface = new Color(1f, 1f, 1f, 0.06f);
        public static readonly Color SurfaceHover = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color Hairline = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color FooterBg = new Color(0f, 0f, 0f, 0.35f);
        public static readonly Color FooterText = new Color(0.62f, 0.66f, 0.72f, 0.75f);
        public static readonly Color ScanlineColor = new Color(1f, 1f, 1f, 0.03f);
        public static readonly Color RowIdle = new Color(1f, 1f, 1f, 0.055f);

        private static Font _font;
        private static Sprite _rounded;
        private static Sprite _roundedOutline;
        private static Sprite _circle;
        private static readonly Dictionary<string, Sprite> FadeCache = new Dictionary<string, Sprite>();
        private static readonly List<Texture2D> OwnedTextures = new List<Texture2D>();

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (_rounded == null) _rounded = MakeRoundedSprite();
                return _rounded;
            }
        }

        public static Sprite RoundedOutlineSprite
        {
            get
            {
                if (_roundedOutline == null) _roundedOutline = MakeRoundedOutlineSprite();
                return _roundedOutline;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circle == null) _circle = MakeCircleSprite();
                return _circle;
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

        // ---- Shared design language ------------------------------------------------------

        private static uint Pack(Color c)
        {
            Color32 k = c;
            return ((uint)k.r << 24) | ((uint)k.g << 16) | ((uint)k.b << 8) | k.a;
        }

        private static string FadeKey(char axis, Color a, Color b)
        {
            return axis + Pack(a).ToString("x8") + Pack(b).ToString("x8");
        }

        private static Sprite RegisterFade(string key, Texture2D tex)
        {
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            FadeCache[key] = sprite;
            return sprite;
        }

        /// <summary>Vertical gradient sprite: bottom at y=0, top at y=1.</summary>
        public static Sprite VerticalFade(Color bottom, Color top)
        {
            string key = FadeKey('v', bottom, top);
            if (FadeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            const int h = 128;
            Texture2D tex = NewTexture(1, h);
            var px = new Color32[h];
            for (int y = 0; y < h; y++) px[y] = Color.Lerp(bottom, top, y / (float)(h - 1));
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return RegisterFade(key, tex);
        }

        /// <summary>Horizontal gradient sprite: left at x=0, right at x=1.</summary>
        public static Sprite HorizontalFade(Color left, Color right)
        {
            string key = FadeKey('h', left, right);
            if (FadeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            const int w = 128;
            Texture2D tex = NewTexture(w, 1);
            var px = new Color32[w];
            for (int x = 0; x < w; x++) px[x] = Color.Lerp(left, right, x / (float)(w - 1));
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return RegisterFade(key, tex);
        }

        private static Texture2D NewTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;
            OwnedTextures.Add(tex);
            return tex;
        }

        private static Sprite MakeRoundedSprite()
        {
            const int size = 64;
            const float radius = 12f;
            const float half = size * 0.5f;
            float inner = half - radius;
            Texture2D tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f - half;
                for (int x = 0; x < size; x++)
                {
                    float pxx = x + 0.5f - half;
                    float qx = Mathf.Abs(pxx) - inner;
                    float qy = Mathf.Abs(py) - inner;
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float outside = Mathf.Sqrt(ox * ox + oy * oy);
                    float dist = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - dist);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite MakeRoundedOutlineSprite()
        {
            const int size = 64;
            const float radius = 12f;
            const float thickness = 2.2f;
            const float half = size * 0.5f;
            float inner = half - radius;
            Texture2D tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f - half;
                for (int x = 0; x < size; x++)
                {
                    float pxx = x + 0.5f - half;
                    float qx = Mathf.Abs(pxx) - inner;
                    float qy = Mathf.Abs(py) - inner;
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float outside = Mathf.Sqrt(ox * ox + oy * oy);
                    float dist = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float outerA = Mathf.Clamp01(0.5f - dist);
                    float innerA = Mathf.Clamp01(0.5f - (dist + thickness));
                    float a = outerA * (1f - innerA);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite MakeCircleSprite()
        {
            const int size = 64;
            const float half = size * 0.5f;
            const float radius = half - 0.5f;
            Texture2D tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius + 0.5f - dist);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, Vector4.zero);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Full-panel backdrop: vertical gradient, edge vignette and 3% scanlines.</summary>
        public static void Backdrop(RectTransform parent, bool raycast = true)
        {
            Image bg = Img("Backdrop", parent, Color.white, raycast);
            bg.sprite = VerticalFade(BgBottom, BgTop);
            Stretch(bg.rectTransform);

            AddEdge("VignetteTop", parent,
                VerticalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.62f)),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 220f));
            AddEdge("VignetteBottom", parent,
                VerticalFade(new Color(0f, 0f, 0f, 0.62f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f));
            AddEdge("VignetteLeft", parent,
                HorizontalFade(new Color(0f, 0f, 0f, 0.52f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(240f, 0f));
            AddEdge("VignetteRight", parent,
                HorizontalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.52f)),
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(240f, 0f));

            const int lineCount = 60;
            for (int i = 1; i < lineCount; i++)
            {
                Image line = Img("Scanline" + i, parent, ScanlineColor);
                RectTransform rt = line.rectTransform;
                float y = i / (float)lineCount;
                rt.anchorMin = new Vector2(0f, y);
                rt.anchorMax = new Vector2(1f, y);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 2f);
            }
        }

        private static void AddEdge(string name, Transform parent, Sprite sprite,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            Image img = Img(name, parent, Color.white);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        /// <summary>Small top-left panel heading with the orange underline.</summary>
        public static void PanelHeader(RectTransform parent, string title)
        {
            Vector2 tl = new Vector2(0f, 1f);
            Text t = Label("PanelHeader", parent, title, 13, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(t.rectTransform, tl, tl, new Vector2(48f, -48f), new Vector2(520f, 18f));

            Image line = Img("PanelHeaderLine", parent, Accent);
            Place(line.rectTransform, tl, tl, new Vector2(48f, -70f), new Vector2(54f, 3f));
        }

        /// <summary>Bottom band with the version string pinned to the left margin.</summary>
        public static void Footer(RectTransform parent)
        {
            Image band = Img("FooterBand", parent, FooterBg, false);
            RectTransform rt = band.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 36f);

            Image line = Img("FooterLine", parent, Hairline, false);
            RectTransform lrt = line.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 0f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, 36f);
            lrt.sizeDelta = new Vector2(0f, 1f);

            Text version = Label("Version", parent, "PubgClone v0.1", 12, FooterText, TextAnchor.MiddleLeft);
            version.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(version.rectTransform, Vector2.zero, Vector2.zero, new Vector2(48f, 10f), new Vector2(220f, 16f));
        }

        /// <summary>Rounded panel card placed from an anchor.</summary>
        public static Image Card(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
            Color? fill = null, bool raycast = false)
        {
            Image img = Img(name, parent, fill ?? CardBg, raycast);
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;
            Place(img.rectTransform, anchor, pivot, pos, size);
            return img;
        }

        /// <summary>Rounded card stretched between two anchors and pixel insets.</summary>
        public static Image RegionCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color? fill = null, bool raycast = false)
        {
            Image img = Img(name, parent, fill ?? CardBg, raycast);
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return img;
        }

        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, int fontSize,
            Action onClick, out Text labelText)
        {
            RectTransform rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;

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
            bg.sprite = RoundedSprite;
            bg.type = Image.Type.Sliced;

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

        /// <summary>Adds an orange rounded hover border driven by pointer enter/exit. Returns the border object.</summary>
        public static GameObject AddHoverOutline(Button button)
        {
            if (button == null) return null;
            Image outline = Img("HoverOutline", button.transform, Accent);
            outline.sprite = RoundedOutlineSprite;
            outline.type = Image.Type.Sliced;
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);
            outline.gameObject.SetActive(false);
            HoverOutline hover = button.gameObject.AddComponent<HoverOutline>();
            hover.Outline = outline.gameObject;
            return outline.gameObject;
        }

        /// <summary>Switch row control: state label + rounded track with sliding knob.</summary>
        public static ToggleView Toggle(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Action onClick)
        {
            RectTransform root = Node(name, parent);
            Place(root, anchor, pivot, pos, new Vector2(190f, 40f));

            Text state = Label("State", root, "KAPALI", 13, Muted, TextAnchor.MiddleRight, FontStyle.Bold);
            state.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(state.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-78f, 0f), new Vector2(98f, 20f));

            Image track = Img("Track", root, new Color(1f, 1f, 1f, 0.12f), true);
            track.sprite = RoundedSprite;
            track.type = Image.Type.Sliced;
            Place(track.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(64f, 32f));

            var btn = track.gameObject.AddComponent<Button>();
            btn.targetGraphic = track;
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

            Image knob = Img("Knob", track.transform, White);
            knob.sprite = CircleSprite;
            Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(4f, 0f), new Vector2(24f, 24f));

            var view = new ToggleView
            {
                Button = btn,
                Track = track,
                Knob = knob,
                State = state
            };
            view.Set(false);
            return view;
        }
    }

    public sealed class ToggleView
    {
        public Button Button;
        public Image Track;
        public Image Knob;
        public Text State;

        public void Set(bool on)
        {
            if (Track != null) Track.color = on ? UIBuild.Accent : new Color(1f, 1f, 1f, 0.12f);
            if (Knob != null) Knob.rectTransform.anchoredPosition = new Vector2(on ? 36f : 4f, 0f);
            if (State != null)
            {
                State.text = on ? "ACIK" : "KAPALI";
                State.color = on ? UIBuild.Accent : UIBuild.Muted;
            }
        }
    }

    /// <summary>Shows an outline object while the pointer is over the owning button.</summary>
    public class HoverOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject Outline;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Outline != null) Outline.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Outline != null) Outline.SetActive(false);
        }

        private void OnDisable()
        {
            if (Outline != null) Outline.SetActive(false);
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
