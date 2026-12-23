using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Settings overlay: look sensitivity, gyro toggle, first/third person toggle.</summary>
    public class SettingsPanel : UIPanel
    {
        private const float MinSensitivity = 0.2f;
        private const float MaxSensitivity = 3.0f;

        private readonly GameUI _ui;
        private Slider _sensitivitySlider;
        private Text _sensitivityValue;
        private Button _gyroBtn;
        private Image _gyroImg;
        private Text _gyroLabel;
        private Button _camBtn;
        private Image _camImg;
        private Text _camLabel;

        public SettingsPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("SettingsPanel", parent);
            UIBuild.Stretch(Root);

            Image bg = UIBuild.Img("Bg", Root, UIBuild.ModalBg, true);
            UIBuild.Stretch(bg.rectTransform);

            Image card = UIBuild.Img("Card", Root, UIBuild.PanelBg);
            UIBuild.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(800f, 580f));
            Transform c = card.transform;
            Vector2 cTop = new Vector2(0.5f, 1f);
            Vector2 cTopLeft = new Vector2(0f, 1f);

            Text title = UIBuild.Label("Title", c, "AYARLAR", 48, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, cTop, cTop, new Vector2(0f, -28f), new Vector2(700f, 60f));

            Image underline = UIBuild.Img("Underline", c, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, cTop, cTop, new Vector2(0f, -92f), new Vector2(220f, 5f));

            // Sensitivity.
            Text sensLabel = UIBuild.Label("SensLabel", c, "HASSASIYET", 26, UIBuild.White, TextAnchor.MiddleLeft);
            UIBuild.Place(sensLabel.rectTransform, cTopLeft, cTopLeft, new Vector2(48f, -132f), new Vector2(360f, 34f));

            _sensitivityValue = UIBuild.Label("SensValue", c, "1.00", 26, UIBuild.Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            UIBuild.Place(_sensitivityValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -132f), new Vector2(200f, 34f));

            _sensitivitySlider = BuildSlider(c, new Vector2(48f, -192f), new Vector2(704f, 34f));

            // Gyro.
            Text gyroCaption = UIBuild.Label("GyroCaption", c, "JIROSKOP", 26, UIBuild.White, TextAnchor.MiddleLeft);
            UIBuild.Place(gyroCaption.rectTransform, cTopLeft, cTopLeft, new Vector2(48f, -286f), new Vector2(360f, 34f));

            _gyroBtn = UIBuild.Btn(c, "GyroBtn", "KAPALI", UIBuild.ButtonBg, UIBuild.White, 26, OnGyroClicked, out _gyroLabel);
            _gyroImg = (Image)_gyroBtn.targetGraphic;
            UIBuild.Place(_gyroBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-48f, -272f), new Vector2(220f, 58f));

            // Camera.
            Text camCaption = UIBuild.Label("CamCaption", c, "KAMERA", 26, UIBuild.White, TextAnchor.MiddleLeft);
            UIBuild.Place(camCaption.rectTransform, cTopLeft, cTopLeft, new Vector2(48f, -366f), new Vector2(360f, 34f));

            _camBtn = UIBuild.Btn(c, "CamBtn", "TPP", UIBuild.ButtonBg, UIBuild.White, 26, OnCamClicked, out _camLabel);
            _camImg = (Image)_camBtn.targetGraphic;
            UIBuild.Place(_camBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-48f, -352f), new Vector2(220f, 58f));

            Button backBtn = UIBuild.Btn(c, "BackBtn", "GERI", UIBuild.Accent, UIBuild.Ink, 30, OnBackClicked, out _);
            UIBuild.Place(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 44f), new Vector2(300f, 72f));
        }

        private Slider BuildSlider(Transform parent, Vector2 pos, Vector2 size)
        {
            RectTransform rt = UIBuild.Node("SensitivitySlider", parent);
            UIBuild.Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            var slider = rt.gameObject.AddComponent<Slider>();

            Image bg = UIBuild.Img("Background", rt, new Color(1f, 1f, 1f, 0.16f), true);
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
            UIBuild.Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            RectTransform handleArea = UIBuild.Node("Handle Slide Area", rt);
            UIBuild.Stretch(handleArea);

            Image handle = UIBuild.Img("Handle", handleArea, UIBuild.White, true);
            handle.rectTransform.sizeDelta = new Vector2(32f, 32f);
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

        public override void OnShow()
        {
            float s = Mathf.Clamp(InputHub.Sensitivity, MinSensitivity, MaxSensitivity);
            if (_sensitivitySlider != null) _sensitivitySlider.SetValueWithoutNotify(s);
            if (_sensitivityValue != null) _sensitivityValue.text = s.ToString("0.00");
            RefreshGyro();
            RefreshCamera();
        }

        private void OnSensitivityChanged(float value)
        {
            float s = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            InputHub.Sensitivity = s;
            if (_sensitivityValue != null) _sensitivityValue.text = s.ToString("0.00");
        }

        private void OnGyroClicked()
        {
            InputHub.GyroEnabled = !InputHub.GyroEnabled;
            RefreshGyro();
        }

        private void RefreshGyro()
        {
            bool on = InputHub.GyroEnabled;
            if (_gyroLabel != null) _gyroLabel.text = on ? "ACIK" : "KAPALI";
            if (_gyroImg != null) _gyroImg.color = on ? UIBuild.Accent : UIBuild.ButtonBg;
            if (_gyroLabel != null) _gyroLabel.color = on ? UIBuild.Ink : UIBuild.White;
        }

        private void OnCamClicked()
        {
            MatchDirector d = MatchDirector.Instance;
            PlayerNet lp = d != null ? d.LocalPlayer : null;
            if (lp != null && lp.Cam != null) lp.Cam.ToggleView();
            RefreshCamera();
        }

        private void RefreshCamera()
        {
            MatchDirector d = MatchDirector.Instance;
            PlayerNet lp = d != null ? d.LocalPlayer : null;
            bool firstPerson = lp != null && lp.Cam != null && lp.Cam.FirstPerson;
            if (_camLabel != null) _camLabel.text = firstPerson ? "FPP" : "TPP";
            if (_camImg != null) _camImg.color = UIBuild.ButtonBg;
            if (_camLabel != null) _camLabel.color = UIBuild.White;
        }

        private void OnBackClicked()
        {
            _ui.CloseSettings();
        }
    }
}
