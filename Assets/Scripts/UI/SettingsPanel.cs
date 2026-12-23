using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Settings overlay: sensitivity, control toggles and the credits browser.</summary>
    public class SettingsPanel : UIPanel
    {
        private const float MinSensitivity = 0.2f;
        private const float MaxSensitivity = 3.0f;
        private const string FpsPrefKey = "pubg.fps";

        private readonly GameUI _ui;
        private Slider _sensitivitySlider;
        private Text _sensitivityValue;
        private ToggleView _gyroToggle;
        private ToggleView _fpsToggle;
        private Image _camTppBg;
        private Text _camTppLabel;
        private Image _camFppBg;
        private Text _camFppLabel;
        private RectTransform _creditsOverlay;
        private ScrollRect _creditsScroll;

        public SettingsPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("SettingsPanel", parent);
            UIBuild.Stretch(Root);

            UIBuild.Backdrop(Root, true);
            UIBuild.PanelHeader(Root, "AYARLAR");
            BuildCard();
            UIBuild.Footer(Root);
            BuildCreditsOverlay();
        }

        private void BuildCard()
        {
            Image card = UIBuild.Card("Card", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 560f), UIBuild.CardBg, true);
            Transform c = card.transform;
            Vector2 tl = new Vector2(0f, 1f);
            Vector2 tr = new Vector2(1f, 1f);

            Text title = UIBuild.Label("Title", c, "AYARLAR", 30, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(title.rectTransform, tl, tl, new Vector2(32f, -12f), new Vector2(240f, 38f));

            Image underline = UIBuild.Img("Underline", c, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, tl, tl, new Vector2(32f, -56f), new Vector2(64f, 3f));

            Button closeBtn = UIBuild.Btn(c, "CloseBtn", "X", UIBuild.Surface, UIBuild.White, 20, OnBackClicked, out _);
            UIBuild.Place(closeBtn.GetComponent<RectTransform>(), tr, tr, new Vector2(-20f, -12f), new Vector2(40f, 40f));

            // Section 1: sensitivity.
            SectionLabel(c, "HASSASIYET", -68f);
            Image sensRow = Row(c, "SensRow", -88f);
            RowLabel(sensRow.transform, "BAKIS HIZI");

            _sensitivityValue = UIBuild.Label("SensValue", sensRow.transform, "1.00", 26, UIBuild.Accent,
                TextAnchor.MiddleRight, FontStyle.Bold);
            UIBuild.Place(_sensitivityValue.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 0f), new Vector2(78f, 34f));

            _sensitivitySlider = BuildSlider(sensRow.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-124f, 0f), new Vector2(320f, 32f));

            // Section 2: controls.
            SectionLabel(c, "KONTROL", -162f);

            Image gyroRow = Row(c, "GyroRow", -182f);
            RowLabel(gyroRow.transform, "JIROSKOP");
            _gyroToggle = UIBuild.Toggle(gyroRow.transform, "GyroToggle",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), OnGyroClicked);

            Image camRow = Row(c, "CamRow", -250f);
            RowLabel(camRow.transform, "KAMERA");
            RectTransform seg = UIBuild.Node("CamToggle", camRow.transform);
            UIBuild.Place(seg, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(190f, 40f));

            Button tppBtn = UIBuild.Btn(seg, "TppBtn", "TPP", UIBuild.Surface, UIBuild.White, 14, OnTppClicked, out _camTppLabel);
            _camTppBg = (Image)tppBtn.targetGraphic;
            UIBuild.Place(tppBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(92f, 36f));

            Button fppBtn = UIBuild.Btn(seg, "FppBtn", "FPP", UIBuild.Surface, UIBuild.White, 14, OnFppClicked, out _camFppLabel);
            _camFppBg = (Image)fppBtn.targetGraphic;
            UIBuild.Place(fppBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(92f, 36f));

            Image fpsRow = Row(c, "FpsRow", -318f);
            RowLabel(fpsRow.transform, "FPS PANOSU");
            _fpsToggle = UIBuild.Toggle(fpsRow.transform, "FpsToggle",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), OnFpsClicked);

            // Section 3: account / credits.
            SectionLabel(c, "HESAP", -392f);
            Image creditsRow = Row(c, "CreditsRow", -412f);
            RowLabel(creditsRow.transform, "HESAP / KREDILER");
            Button creditsBtn = UIBuild.Btn(creditsRow.transform, "CreditsBtn", "GORUNTULE",
                UIBuild.Surface, UIBuild.White, 15, OnCreditsClicked, out _);
            UIBuild.Place(creditsBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(160f, 40f));

            Button backBtn = UIBuild.Btn(c, "BackBtn", "GERI", UIBuild.Accent, UIBuild.Ink, 22, OnBackClicked, out _);
            UIBuild.Place(backBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 18f), new Vector2(190f, 48f));
        }

        private static void SectionLabel(Transform parent, string text, float y)
        {
            Text t = UIBuild.Label("Section_" + text, parent, text, 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, y), new Vector2(420f, 16f));

            Image tick = UIBuild.Img("SectionTick_" + text, parent, UIBuild.Accent);
            UIBuild.Place(tick.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, y - 2f), new Vector2(3f, 12f));
        }

        private static Image Row(Transform parent, string name, float y)
        {
            return UIBuild.Card(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, y), new Vector2(672f, 64f), new Color(1f, 1f, 1f, 0.045f));
        }

        private static void RowLabel(Transform row, string text)
        {
            Text l = UIBuild.Label("Label", row, text, 18, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            l.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(300f, 30f));
        }

        // ---- Credits overlay ------------------------------------------------------------

        private void BuildCreditsOverlay()
        {
            _creditsOverlay = UIBuild.Node("CreditsOverlay", Root);
            UIBuild.Stretch(_creditsOverlay);

            UIBuild.Backdrop(_creditsOverlay, true);
            UIBuild.PanelHeader(_creditsOverlay, "KREDILER");
            UIBuild.Footer(_creditsOverlay);

            Image card = UIBuild.Card("CreditsCard", _creditsOverlay,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(800f, 640f), UIBuild.CardBg, true);
            Transform c = card.transform;
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 tl = new Vector2(0f, 1f);
            Vector2 tr = new Vector2(1f, 1f);

            Text title = UIBuild.Label("CreditsTitle", c, "KREDILER", 34, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(title.rectTransform, top, top, new Vector2(0f, -14f), new Vector2(360f, 42f));

            Image underline = UIBuild.Img("CreditsUnderline", c, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, top, top, new Vector2(0f, -60f), new Vector2(72f, 3f));

            Button closeX = UIBuild.Btn(c, "CreditsCloseX", "X", UIBuild.Surface, UIBuild.White, 20,
                OnCreditsClosed, out _);
            UIBuild.Place(closeX.GetComponent<RectTransform>(), tr, tr, new Vector2(-18f, -14f), new Vector2(40f, 40f));

            RectTransform viewport = UIBuild.Node("CreditsViewport", c);
            UIBuild.Place(viewport, tl, tl, new Vector2(40f, -76f), new Vector2(720f, 486f));
            Image viewportImg = viewport.gameObject.AddComponent<Image>();
            viewportImg.color = new Color(1f, 1f, 1f, 0.035f);
            viewportImg.sprite = UIBuild.RoundedSprite;
            viewportImg.type = Image.Type.Sliced;
            viewportImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform contentRt = UIBuild.Node("CreditsContent", viewport);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            var layout = contentRt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 2f;
            layout.padding = new RectOffset(18, 18, 14, 18);
            layout.childAlignment = TextAnchor.UpperLeft;

            var fitter = contentRt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            AddCreditsHeader(contentRt, "MODELLER");
            AddCreditsRow(contentRt, "Ak47", "wburton");
            AddCreditsRow(contentRt, "Mp5", "Long Nguyen");
            AddCreditsRow(contentRt, "Low-Poly Kar98K", "TastyTony");
            AddCreditsRow(contentRt, "FPS sniper", "Cransh");
            AddCreditsRow(contentRt, "Beretta M92", "Lolik123654");
            AddCreditsRow(contentRt, "Tactical Soldier", "MissingTray1151");
            AddCreditsRow(contentRt, "Modern Army Soldier", "abdlilah ben");
            AddCreditsRow(contentRt, "Supply Crate", "Smokahontas");
            AddCreditsRow(contentRt, "Shipping container", "ehsan.avard");
            AddCreditsRow(contentRt, "C17 Plane", "HaVe");
            AddCreditsRow(contentRt, "Meshy AI karakter", "Meshy AI");

            AddCreditsHeader(contentRt, "SESLER");
            AddCreditsRow(contentRt, "gun_ar.wav", "GaryQ");
            AddCreditsRow(contentRt, "gun_smg.wav", "wadaltmon");
            AddCreditsRow(contentRt, "gun_bolt.wav", "LeMudCrab");
            AddCreditsRow(contentRt, "gun_pistol.wav", "michorvath");
            AddCreditsRow(contentRt, "reload_ar.wav", "qubodup");
            AddCreditsRow(contentRt, "reload_smg.wav", "GFL7");
            AddCreditsRow(contentRt, "reload_pistol.wav", "nioczkus");
            AddCreditsRow(contentRt, "reload_bolt.wav", "AugustSandberg");
            AddCreditsRow(contentRt, "step_dirt.wav", "monte32");
            AddCreditsRow(contentRt, "step_grass.wav", "Yuval");
            AddCreditsRow(contentRt, "step_concrete.wav", "florianreichelt");
            AddCreditsRow(contentRt, "step_wood.wav", "florianreichelt");
            AddCreditsRow(contentRt, "hit_body.wav", "insanity54");
            AddCreditsRow(contentRt, "hitmarker.wav", "aruscio28");
            AddCreditsRow(contentRt, "headshot.wav", "MadPanCake");
            AddCreditsRow(contentRt, "kill_confirm.wav", "MadPanCake");
            AddCreditsRow(contentRt, "ui_click.wav", "suntemple");
            AddCreditsRow(contentRt, "zone_warn.wav", "Qvantor");
            AddCreditsRow(contentRt, "wind.wav", "dhallcomposer");
            AddCreditsRow(contentRt, "zone_hum.wav", "JoeDinesSound");
            AddCreditsRow(contentRt, "parachute.wav", "2create");
            AddCreditsRow(contentRt, "plane_loop.wav", "modusmogulus");
            AddCreditsRow(contentRt, "pickup.wav", "nicholasdaryl");
            AddCreditsRow(contentRt, "body_fall.wav", "leonelmail");
            AddCreditsRow(contentRt, "jump_land.wav", "nhill2003");

            AddCreditsFooter(contentRt, "Tam liste: CREDITS.md");

            _creditsScroll = viewport.gameObject.AddComponent<ScrollRect>();
            _creditsScroll.viewport = viewport;
            _creditsScroll.content = contentRt;
            _creditsScroll.horizontal = false;
            _creditsScroll.vertical = true;
            _creditsScroll.movementType = ScrollRect.MovementType.Clamped;
            _creditsScroll.scrollSensitivity = 34f;
            _creditsScroll.inertia = true;

            Button closeBtn = UIBuild.Btn(c, "CreditsCloseBtn", "KAPAT", UIBuild.Accent, UIBuild.Ink, 20,
                OnCreditsClosed, out _);
            UIBuild.Place(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(200f, 46f));

            _creditsOverlay.gameObject.SetActive(false);
        }

        private static void AddCreditsHeader(Transform parent, string text)
        {
            Text t = UIBuild.Label("Header_" + text, parent, text, 14, UIBuild.Accent,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 34f;
            le.minHeight = 34f;
        }

        private static void AddCreditsRow(Transform parent, string title, string creator)
        {
            Text t = UIBuild.Label("Row", parent, title + " — " + creator, 17,
                new Color(0.9f, 0.92f, 0.95f, 1f), TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 28f;
            le.minHeight = 28f;
        }

        private static void AddCreditsFooter(Transform parent, string text)
        {
            Text t = UIBuild.Label("CreditsFooter", parent, text, 15, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 44f;
            le.minHeight = 44f;
        }

        // ---- Slider ---------------------------------------------------------------------

        private Slider BuildSlider(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = UIBuild.Node("SensitivitySlider", parent);
            UIBuild.Place(rt, anchor, pivot, pos, size);
            var slider = rt.gameObject.AddComponent<Slider>();

            Image bg = UIBuild.Img("Background", rt, new Color(1f, 1f, 1f, 0.14f), true);
            bg.sprite = UIBuild.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            RectTransform fillArea = UIBuild.Node("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            Image fill = UIBuild.Img("Fill", fillArea, UIBuild.Accent);
            fill.sprite = UIBuild.RoundedSprite;
            fill.type = Image.Type.Sliced;
            UIBuild.Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            RectTransform handleArea = UIBuild.Node("Handle Slide Area", rt);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.pivot = new Vector2(0.5f, 0.5f);
            handleArea.offsetMin = new Vector2(0f, -14f);
            handleArea.offsetMax = new Vector2(0f, 14f);

            Image handle = UIBuild.Img("Handle", handleArea, UIBuild.White, true);
            handle.sprite = UIBuild.CircleSprite;
            handle.rectTransform.sizeDelta = new Vector2(28f, 0f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = false;
            slider.minValue = MinSensitivity;
            slider.maxValue = MaxSensitivity;
            slider.value = Mathf.Clamp(InputHub.Sensitivity, MinSensitivity, MaxSensitivity);
            slider.onValueChanged.AddListener(OnSensitivityChanged);
            return slider;
        }

        // ---- Panel lifecycle ------------------------------------------------------------

        public override void OnShow()
        {
            if (_creditsOverlay != null) _creditsOverlay.gameObject.SetActive(false);
            float s = Mathf.Clamp(InputHub.Sensitivity, MinSensitivity, MaxSensitivity);
            if (_sensitivitySlider != null) _sensitivitySlider.SetValueWithoutNotify(s);
            if (_sensitivityValue != null) _sensitivityValue.text = s.ToString("0.00", CultureInfo.InvariantCulture);
            RefreshGyro();
            RefreshCamera();
            RefreshFps();
        }

        public override void OnHide()
        {
            if (_creditsOverlay != null) _creditsOverlay.gameObject.SetActive(false);
        }

        public override void Dispose()
        {
            OnHide();
        }

        // ---- Control handlers -----------------------------------------------------------

        private void OnSensitivityChanged(float value)
        {
            float s = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            InputHub.Sensitivity = s;
            InputHub.Save();
            if (_sensitivityValue != null) _sensitivityValue.text = s.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void OnGyroClicked()
        {
            InputHub.GyroEnabled = !InputHub.GyroEnabled;
            InputHub.Save();
            RefreshGyro();
        }

        private void RefreshGyro()
        {
            if (_gyroToggle != null) _gyroToggle.Set(InputHub.GyroEnabled);
        }

        private void OnFpsClicked()
        {
            bool on = PlayerPrefs.GetInt(FpsPrefKey, 1) == 1;
            PlayerPrefs.SetInt(FpsPrefKey, on ? 0 : 1);
            PlayerPrefs.Save();
            RefreshFps();
        }

        private void RefreshFps()
        {
            if (_fpsToggle != null) _fpsToggle.Set(PlayerPrefs.GetInt(FpsPrefKey, 1) == 1);
        }

        private void OnTppClicked()
        {
            SetCameraView(false);
        }

        private void OnFppClicked()
        {
            SetCameraView(true);
        }

        private void SetCameraView(bool firstPerson)
        {
            MatchDirector d = MatchDirector.Instance;
            PlayerNet lp = d != null ? d.LocalPlayer : null;
            if (lp != null && lp.Cam != null && lp.Cam.FirstPerson != firstPerson) lp.Cam.ToggleView();
            RefreshCamera();
        }

        private void RefreshCamera()
        {
            MatchDirector d = MatchDirector.Instance;
            PlayerNet lp = d != null ? d.LocalPlayer : null;
            bool firstPerson = lp != null && lp.Cam != null && lp.Cam.FirstPerson;

            if (_camTppBg != null) _camTppBg.color = firstPerson ? UIBuild.Surface : UIBuild.Accent;
            if (_camTppLabel != null) _camTppLabel.color = firstPerson ? UIBuild.White : UIBuild.Ink;
            if (_camFppBg != null) _camFppBg.color = firstPerson ? UIBuild.Accent : UIBuild.Surface;
            if (_camFppLabel != null) _camFppLabel.color = firstPerson ? UIBuild.Ink : UIBuild.White;
        }

        /// <summary>Test hook: opens the credits overlay the same way the button does.</summary>
        public void OpenCreditsForShot()
        {
            OnCreditsClicked();
        }

        private void OnCreditsClicked()
        {
            if (_creditsOverlay == null) return;
            _creditsOverlay.gameObject.SetActive(true);
            if (_creditsScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                _creditsScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void OnCreditsClosed()
        {
            if (_creditsOverlay != null) _creditsOverlay.gameObject.SetActive(false);
        }

        private void OnBackClicked()
        {
            if (_creditsOverlay != null && _creditsOverlay.gameObject.activeSelf)
            {
                OnCreditsClosed();
                return;
            }
            _ui.CloseSettings();
        }
    }
}
