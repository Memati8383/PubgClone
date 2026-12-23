using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// PUBG Mobile style main menu built entirely from code: procedural textures for the
    /// backdrop gradient, vignette, light beam and rounded surfaces. No assets, legacy Text only.
    /// </summary>
    public class MainMenuPanel : UIPanel
    {
        private const string NameKey = "pubg.name";
        private const string ModeKey = "pubg.mode";
        private const string MatchesKey = "pubg.matches";
        private const string KillsKey = "pubg.kills";
        private const string BestKey = "pubg.best";

        private const float Margin = 48f;
        private const float LogoBarWidth = 320f;

        private static readonly TeamMode[] Modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
        private static readonly string[] ModeNames = { "SOLO", "DUO", "SQUAD" };
        private static readonly string[] StatCaptions = { "TOPLAM MAÇ", "TOPLAM KILL", "EN İYİ SIRA" };
        private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

        private static readonly Color BgTop = new Color32(0x1b, 0x24, 0x32, 0xff);
        private static readonly Color BgBottom = new Color32(0x0a, 0x0d, 0x12, 0xff);
        private static readonly Color Accent = new Color(0.95f, 0.62f, 0.15f, 1f);
        private static readonly Color DarkInk = new Color(0.08f, 0.08f, 0.10f, 1f);
        private static readonly Color Surface = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color RowIdle = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color CardFill = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color AvatarFill = new Color(0.10f, 0.13f, 0.19f, 0.96f);
        private static readonly Color OnlineGreen = new Color(0.35f, 0.85f, 0.45f, 1f);

        private readonly GameUI _ui;
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly List<Sprite> _sprites = new List<Sprite>();

        private readonly Image[] _modeBg = new Image[Modes.Length];
        private readonly Text[] _modeLabels = new Text[Modes.Length];
        private readonly Image[] _modeStrips = new Image[Modes.Length];
        private readonly Text[] _statValues = new Text[3];

        private Sprite _rounded;
        private Sprite _circle;
        private Sprite _beam;

        private InputField _nameField;
        private Text _nameDisplay;
        private Text _initialText;
        private InputField _codeField;
        private Text _statusText;
        private int _modeIndex;
        private bool _subscribed;

        public MainMenuPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("MainMenuPanel", parent);
            UIBuild.Stretch(Root);

            _rounded = MakeRoundedSprite();
            _circle = MakeCircleSprite();
            _beam = MakeBeamSprite();

            BuildBackdrop();
            BuildHero();
            BuildLogo();
            BuildActionColumn();
            BuildIdentity();
            BuildModeRows();
            BuildStats();
            BuildFooter();
        }

        // ---- Procedural textures --------------------------------------------------------

        private Texture2D NewTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            _textures.Add(tex);
            return tex;
        }

        private Sprite RegisterSprite(Texture2D tex, Vector4 border)
        {
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            _sprites.Add(sprite);
            return sprite;
        }

        private Sprite VerticalFade(Color bottom, Color top)
        {
            const int h = 128;
            Texture2D tex = NewTexture(1, h);
            var px = new Color32[h];
            for (int y = 0; y < h; y++)
            {
                px[y] = Color.Lerp(bottom, top, y / (float)(h - 1));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return RegisterSprite(tex, Vector4.zero);
        }

        private Sprite HorizontalFade(Color left, Color right)
        {
            const int w = 128;
            Texture2D tex = NewTexture(w, 1);
            var px = new Color32[w];
            for (int x = 0; x < w; x++)
            {
                px[x] = Color.Lerp(left, right, x / (float)(w - 1));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return RegisterSprite(tex, Vector4.zero);
        }

        private Sprite MakeRoundedSprite()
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
            return RegisterSprite(tex, new Vector4(16f, 16f, 16f, 16f));
        }

        private Sprite MakeCircleSprite()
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
            return RegisterSprite(tex, Vector4.zero);
        }

        private Sprite MakeBeamSprite()
        {
            const int size = 128;
            Texture2D tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float t = (y + 0.5f) / size;            // 0 = bottom, 1 = top
                float down = 1f - t;
                float halfW = Mathf.Lerp(0.06f, 0.55f, down);
                float vfade = Mathf.Lerp(0.40f, 1f, t);
                for (int x = 0; x < size; x++)
                {
                    float u = ((x + 0.5f) / size) * 2f - 1f;
                    float d = Mathf.Abs(u) / halfW;
                    float f = 1f - Mathf.Clamp01(d);
                    float soft = f * f * (3f - 2f * f);
                    float a = soft * vfade * 0.075f;
                    px[y * size + x] = new Color(0.72f, 0.84f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return RegisterSprite(tex, Vector4.zero);
        }

        // ---- Backdrop -------------------------------------------------------------------

        private void BuildBackdrop()
        {
            Image bg = UIBuild.Img("Bg", Root, Color.white);
            bg.sprite = VerticalFade(BgBottom, BgTop);
            UIBuild.Stretch(bg.rectTransform);

            Image beam = UIBuild.Img("LightBeam", Root, Color.white);
            beam.sprite = _beam;
            UIBuild.Stretch(beam.rectTransform);

            BuildScanlines();

            Edge("VignetteTop", VerticalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.62f)),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 220f));
            Edge("VignetteBottom", VerticalFade(new Color(0f, 0f, 0f, 0.62f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f));
            Edge("VignetteLeft", HorizontalFade(new Color(0f, 0f, 0f, 0.52f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(240f, 0f));
            Edge("VignetteRight", HorizontalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.52f)),
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(240f, 0f));
        }

        private void BuildScanlines()
        {
            float[] heights = { 0.24f, 0.52f, 0.78f };
            for (int i = 0; i < heights.Length; i++)
            {
                Image line = UIBuild.Img("Scanline" + i, Root, new Color(1f, 1f, 1f, 0.03f));
                RectTransform rt = line.rectTransform;
                rt.anchorMin = new Vector2(0f, heights[i]);
                rt.anchorMax = new Vector2(1f, heights[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 2f);
            }
        }

        private void Edge(string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            Image img = UIBuild.Img(name, Root, Color.white);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        // ---- Centre hero block ----------------------------------------------------------

        private void BuildHero()
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);

            Image body = UIBuild.Img("HeroBody", Root, new Color(0f, 0f, 0f, 0.06f));
            UIBuild.Place(body.rectTransform, mid, mid, new Vector2(0f, -12f), new Vector2(420f, 520f));

            for (int i = 0; i < 4; i++)
            {
                Image line = UIBuild.Img("HeroLine" + i, body.transform, new Color(1f, 1f, 1f, 0.05f));
                float y = -150f + i * 100f;
                UIBuild.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(360f, 2f));
            }

            Text deploy = UIBuild.Label("HeroDeploy", Root, "D E P L O Y", 14, new Color(Accent.r, Accent.g, Accent.b, 0.5f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            deploy.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(deploy.rectTransform, mid, mid, new Vector2(0f, 286f), new Vector2(420f, 22f));

            Text tagline = UIBuild.Label("HeroTagline", Root, "20 OYUNCU · 1 KM ADA · TEK KAZANAN", 12,
                new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleCenter);
            tagline.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(tagline.rectTransform, mid, mid, new Vector2(0f, -306f), new Vector2(420f, 20f));
        }

        // ---- Logo block -----------------------------------------------------------------

        private void BuildLogo()
        {
            Vector2 tl = new Vector2(0f, 1f);

            Text title = UIBuild.Label("LogoTitle", Root, "PUBG", 110, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(title.rectTransform, tl, tl, new Vector2(Margin, -Margin), new Vector2(480f, 134f));

            Image bar = UIBuild.Img("LogoBar", Root, Accent);
            UIBuild.Place(bar.rectTransform, tl, tl, new Vector2(Margin, -182f), new Vector2(LogoBarWidth, 6f));

            Text clone = UIBuild.Label("LogoClone", Root, "C L O N E", 26, new Color(1f, 1f, 1f, 0.82f),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            clone.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(clone.rectTransform, tl, tl, new Vector2(Margin, -194f), new Vector2(LogoBarWidth, 38f));

            Text tag = UIBuild.Label("LogoTags", Root, "BATTLE ROYALE · 20 OYUNCU · 1 KM ADA", 16, UIBuild.Dim,
                TextAnchor.MiddleLeft);
            tag.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(tag.rectTransform, tl, tl, new Vector2(Margin, -238f), new Vector2(620f, 22f));
        }

        // ---- Left action column ---------------------------------------------------------

        private void BuildActionColumn()
        {
            Vector2 bl = Vector2.zero;
            float ySettings = Margin + 24f;
            float yJoin = ySettings + 52f + 12f;
            float yLocal = yJoin + 64f + 10f;
            float yMain = yLocal + 64f + 16f;

            Image shadow = UIBuild.Img("MainShadow", Root, new Color(0f, 0f, 0f, 0.55f));
            UIBuild.Place(shadow.rectTransform, bl, bl, new Vector2(Margin, yMain - 6f), new Vector2(420f, 6f));

            MakeButton(Root, "FindMatchBtn", "MAÇ BUL", Accent, DarkInk, 40,
                bl, bl, new Vector2(Margin, yMain), new Vector2(420f, 92f), OnFindMatchClicked, out _);

            MakeButton(Root, "LocalBtn", "YEREL MAÇ", Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin, yLocal), new Vector2(205f, 64f), OnLocalClicked, out _);

            MakeButton(Root, "HostBtn", "ODA KUR", Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin + 215f, yLocal), new Vector2(205f, 64f), OnHostClicked, out _);

            MakeButton(Root, "JoinBtn", "ODAYA KATIL", Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin, yJoin), new Vector2(205f, 64f), OnJoinClicked, out _);

            _codeField = MakeField(Root, "CodeField", "ODA KODU", 20, 8,
                bl, bl, new Vector2(Margin + 215f, yJoin), new Vector2(205f, 64f));
            _codeField.onValueChanged.AddListener(OnCodeChanged);

            MakeButton(Root, "SettingsBtn", "AYARLAR", Surface, UIBuild.White, 20,
                bl, bl, new Vector2(Margin, ySettings), new Vector2(130f, 52f), OnSettingsClicked, out _);
        }

        // ---- Top-right identity card ----------------------------------------------------

        private void BuildIdentity()
        {
            Vector2 tr = new Vector2(1f, 1f);

            Image card = UIBuild.Img("PlayerCard", Root, new Color(0f, 0f, 0f, 0.30f));
            card.sprite = _rounded;
            card.type = Image.Type.Sliced;
            UIBuild.Place(card.rectTransform, tr, tr, new Vector2(-24f, -30f), new Vector2(360f, 186f));

            Image dot = UIBuild.Img("OnlineDot", Root, OnlineGreen);
            dot.sprite = _circle;
            UIBuild.Place(dot.rectTransform, tr, tr, new Vector2(-124f, -50f), new Vector2(8f, 8f));

            Text online = UIBuild.Label("OnlineLabel", Root, "ÇEVRİMİÇİ", 12, new Color(1f, 1f, 1f, 0.78f),
                TextAnchor.MiddleRight, FontStyle.Bold);
            online.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(online.rectTransform, tr, tr, new Vector2(-Margin, -44f), new Vector2(72f, 20f));

            Image avatar = UIBuild.Img("Avatar", Root, AvatarFill);
            avatar.sprite = _circle;
            UIBuild.Place(avatar.rectTransform, tr, tr, new Vector2(-Margin, -84f), new Vector2(64f, 64f));

            _initialText = UIBuild.Label("AvatarInitial", avatar.transform, "P", 28, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(_initialText.rectTransform);

            Text caption = UIBuild.Label("PlayerCaption", Root, "OYUNCU", 12, UIBuild.Dim, TextAnchor.MiddleRight, FontStyle.Bold);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(caption.rectTransform, tr, tr, new Vector2(-128f, -90f), new Vector2(240f, 18f));

            _nameDisplay = UIBuild.Label("PlayerName", Root, "Player", 26, UIBuild.White, TextAnchor.MiddleRight, FontStyle.Bold);
            _nameDisplay.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_nameDisplay.rectTransform, tr, tr, new Vector2(-128f, -108f), new Vector2(248f, 36f));

            _nameField = MakeField(Root, "NameField", "İSİM", 18, 16,
                tr, tr, new Vector2(-Margin, -158f), new Vector2(220f, 44f));
            _nameField.onValueChanged.AddListener(OnNameChanged);
            _nameField.onEndEdit.AddListener(OnNameEndEdit);
        }

        // ---- Right-middle mode selector -------------------------------------------------

        private void BuildModeRows()
        {
            Vector2 rm = new Vector2(1f, 0.5f);

            Text caption = UIBuild.Label("ModeCaption", Root, "MOD", 12, UIBuild.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(caption.rectTransform, rm, rm, new Vector2(-Margin, 116f), new Vector2(200f, 18f));

            for (int i = 0; i < Modes.Length; i++)
            {
                int index = i;
                float y = (1 - i) * 68f;
                Button btn = UIBuild.Btn(Root, "ModeRow" + i, ModeNames[i], RowIdle, UIBuild.White, 22,
                    () => SelectMode(index), out Text label);
                Image bg = (Image)btn.targetGraphic;
                bg.sprite = _rounded;
                bg.type = Image.Type.Sliced;

                RectTransform rt = btn.GetComponent<RectTransform>();
                UIBuild.Place(rt, rm, rm, new Vector2(-Margin, y), new Vector2(200f, 56f));

                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.rectTransform.offsetMin = new Vector2(22f, 4f);
                label.rectTransform.offsetMax = new Vector2(-12f, -4f);
                _modeBg[i] = bg;
                _modeLabels[i] = label;

                Image strip = UIBuild.Img("Strip", rt, UIBuild.White);
                UIBuild.Place(strip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(4f, 32f));
                strip.enabled = false;
                _modeStrips[i] = strip;
            }
        }

        // ---- Bottom-right stats card ----------------------------------------------------

        private void BuildStats()
        {
            // Sag alt: anchor (1,0). (0,0) kartı sol kenardan dışarı atıp AYARLAR'ın üstüne bindiriyordu.
            Vector2 br = new Vector2(1f, 0f);

            Image card = UIBuild.Img("StatsCard", Root, CardFill);
            card.sprite = _rounded;
            card.type = Image.Type.Sliced;
            UIBuild.Place(card.rectTransform, br, br, new Vector2(-Margin, Margin), new Vector2(360f, 96f));

            Image topLine = UIBuild.Img("StatsTopLine", Root, Accent);
            UIBuild.Place(topLine.rectTransform, br, br, new Vector2(-Margin, Margin + 96f), new Vector2(360f, 3f));

            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = UIBuild.Node("StatCell" + i, card.transform);
                UIBuild.Place(cell, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * 120f, 0f), new Vector2(120f, 96f));

                Text caption = UIBuild.Label("Caption", cell, StatCaptions[i], 12, UIBuild.Dim,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                UIBuild.Place(caption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -20f), new Vector2(116f, 16f));

                _statValues[i] = UIBuild.Label("Value", cell, "0", 30, UIBuild.White,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UIBuild.Place(_statValues[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -40f), new Vector2(116f, 40f));

                if (i < 2)
                {
                    Image sep = UIBuild.Img("StatsSep" + i, card.transform, new Color(1f, 1f, 1f, 0.07f));
                    UIBuild.Place(sep.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2((i + 1) * 120f, 0f), new Vector2(1f, 56f));
                }
            }
        }

        // ---- Footer ---------------------------------------------------------------------

        private void BuildFooter()
        {
            Text version = UIBuild.Label("Version", Root, "PubgClone v0.1", 11, new Color(1f, 1f, 1f, 0.42f),
                TextAnchor.MiddleLeft);
            version.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(version.rectTransform, Vector2.zero, Vector2.zero,
                new Vector2(Margin, Margin), new Vector2(220f, 16f));

            _statusText = UIBuild.Label("Status", Root, "", 16, UIBuild.Dim, TextAnchor.MiddleCenter);
            _statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, Margin), new Vector2(900f, 24f));
        }

        // ---- Widget helpers -------------------------------------------------------------

        private Button MakeButton(Transform parent, string name, string label, Color bg, Color fg, int fontSize,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, System.Action onClick, out Text text)
        {
            Button btn = UIBuild.Btn(parent, name, label, bg, fg, fontSize, onClick, out text);
            Image img = (Image)btn.targetGraphic;
            img.sprite = _rounded;
            img.type = Image.Type.Sliced;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(btn.GetComponent<RectTransform>(), anchor, pivot, pos, size);
            return btn;
        }

        private InputField MakeField(Transform parent, string name, string placeholder, int fontSize, int charLimit,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            InputField field = UIBuild.Field(parent, name, placeholder, fontSize);
            Image bg = (Image)field.targetGraphic;
            bg.sprite = _rounded;
            bg.type = Image.Type.Sliced;
            field.characterLimit = charLimit;
            UIBuild.Place(field.GetComponent<RectTransform>(), anchor, pivot, pos, size);
            return field;
        }

        // ---- Panel lifecycle ------------------------------------------------------------

        public override void OnShow()
        {
            NetBootstrap nb = NetBootstrap.Instance;

            string savedName = PlayerPrefs.GetString(NameKey, "");
            string display = !string.IsNullOrEmpty(savedName) ? savedName : (nb != null ? nb.PlayerName : "");
            if (string.IsNullOrEmpty(display)) display = "Player";
            if (nb != null) nb.PlayerName = display;
            if (_nameField != null && !string.Equals(_nameField.text, display))
            {
                _nameField.SetTextWithoutNotify(display);
            }
            RefreshName(display);

            TeamMode mode = TeamMode.Solo;
            int savedMode = PlayerPrefs.GetInt(ModeKey, (int)TeamMode.Solo);
            if (IsKnownMode(savedMode)) mode = (TeamMode)savedMode;
            else if (nb != null && IsKnownMode((int)nb.SelectedMode)) mode = nb.SelectedMode;
            if (nb != null) nb.SelectedMode = mode;
            PlayerPrefs.SetInt(ModeKey, (int)mode);

            _modeIndex = 0;
            for (int i = 0; i < Modes.Length; i++)
            {
                if (Modes[i] == mode) { _modeIndex = i; break; }
            }
            RefreshModes();
            RefreshStats();

            if (_statusText != null) _statusText.text = nb != null && nb.Status != null ? nb.Status : "";
            if (!_subscribed)
            {
                NetBootstrap.StatusChanged += OnStatus;
                _subscribed = true;
            }
        }

        public override void OnHide()
        {
            if (_subscribed)
            {
                NetBootstrap.StatusChanged -= OnStatus;
                _subscribed = false;
            }
        }

        public override void Dispose()
        {
            OnHide();
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i] != null) Object.Destroy(_sprites[i]);
            }
            _sprites.Clear();
            for (int i = 0; i < _textures.Count; i++)
            {
                if (_textures[i] != null) Object.Destroy(_textures[i]);
            }
            _textures.Clear();
            _rounded = null;
            _circle = null;
            _beam = null;
        }

        // ---- State refresh --------------------------------------------------------------

        private static bool IsKnownMode(int value)
        {
            return value == (int)TeamMode.Solo || value == (int)TeamMode.Duo || value == (int)TeamMode.Squad;
        }

        private void OnStatus(string s)
        {
            if (_statusText != null) _statusText.text = s ?? "";
        }

        private void SetStatus(string s)
        {
            if (_statusText != null) _statusText.text = s ?? "";
        }

        private void RefreshName(string display)
        {
            string shown = string.IsNullOrEmpty(display) ? "Player" : display;
            if (_nameDisplay != null) _nameDisplay.text = shown;
            if (_initialText != null) _initialText.text = InitialOf(shown);
        }

        private static string InitialOf(string display)
        {
            string trimmed = display != null ? display.Trim() : "";
            if (trimmed.Length == 0) return "P";
            return trimmed.Substring(0, 1).ToUpper(Turkish);
        }

        private void RefreshModes()
        {
            for (int i = 0; i < Modes.Length; i++)
            {
                bool on = i == _modeIndex;
                if (_modeBg[i] != null) _modeBg[i].color = on ? Accent : RowIdle;
                if (_modeLabels[i] != null) _modeLabels[i].color = on ? DarkInk : UIBuild.White;
                if (_modeStrips[i] != null) _modeStrips[i].enabled = on;
            }
        }

        private void RefreshStats()
        {
            int matches = PlayerPrefs.GetInt(MatchesKey, 0);
            int kills = PlayerPrefs.GetInt(KillsKey, 0);
            int best = PlayerPrefs.GetInt(BestKey, 0);
            if (_statValues[0] != null) _statValues[0].text = matches.ToString();
            if (_statValues[1] != null) _statValues[1].text = kills.ToString();
            if (_statValues[2] != null) _statValues[2].text = best.ToString();
        }

        // ---- Input handlers -------------------------------------------------------------

        private void OnNameChanged(string value)
        {
            string trimmed = value != null ? value.Trim() : "";
            string final = trimmed.Length == 0 ? "Player" : trimmed;
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.PlayerName = final;
            PlayerPrefs.SetString(NameKey, final);
            RefreshName(final);
        }

        private void OnNameEndEdit(string value)
        {
            SyncName();
            PlayerPrefs.Save();
        }

        private void OnCodeChanged(string value)
        {
            if (_codeField == null) return;
            string upper = value != null ? value.ToUpperInvariant() : "";
            if (!string.Equals(upper, value))
            {
                _codeField.SetTextWithoutNotify(upper);
            }
        }

        private void SelectMode(int index)
        {
            _modeIndex = Mathf.Clamp(index, 0, Modes.Length - 1);
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.SelectedMode = Modes[_modeIndex];
            PlayerPrefs.SetInt(ModeKey, (int)Modes[_modeIndex]);
            PlayerPrefs.Save();
            RefreshModes();
        }

        private void SyncName()
        {
            string raw = _nameField != null ? _nameField.text : "";
            string trimmed = raw != null ? raw.Trim() : "";
            string final = trimmed.Length == 0 ? "Player" : trimmed;
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.PlayerName = final;
            PlayerPrefs.SetString(NameKey, final);
            RefreshName(final);
        }

        // ---- Button actions -------------------------------------------------------------

        private void OnFindMatchClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Ağ yok."); return; }
            if (nb.Busy) return;
            SyncName();
            nb.HostOffline(Modes[_modeIndex]);
        }

        private void OnLocalClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Ağ yok."); return; }
            if (nb.Busy) return;
            SyncName();
            nb.HostOffline(Modes[_modeIndex]);
        }

        private async void OnHostClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Ağ yok."); return; }
            if (nb.Busy) return;
            SyncName();
            bool ok = await nb.HostRelayAsync(Modes[_modeIndex], GameInfo.MaxPlayers);
            if (!ok || Root == null) return;
            MatchDirector d = MatchDirector.Instance;
            bool live = d != null && d.MatchLive.Value;
            if (!live) _ui.Show(GameUI.Screen.Lobby);
        }

        private async void OnJoinClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Ağ yok."); return; }
            if (nb.Busy) return;
            string code = _codeField != null ? _codeField.text.Trim().ToUpperInvariant() : "";
            if (code.Length == 0) { SetStatus("Katılım kodu gir."); return; }
            SyncName();
            bool ok = await nb.JoinRelayAsync(code);
            if (!ok || Root == null) return;
            MatchDirector d = MatchDirector.Instance;
            bool live = d != null && d.MatchLive.Value;
            if (!live) _ui.Show(GameUI.Screen.Lobby);
        }

        private void OnSettingsClicked()
        {
            _ui.Show(GameUI.Screen.Settings);
        }
    }
}
