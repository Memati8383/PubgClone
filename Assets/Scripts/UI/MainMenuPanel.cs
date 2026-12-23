using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Main menu: identity, team mode, host/join/local entry points.</summary>
    public class MainMenuPanel : UIPanel
    {
        private static readonly TeamMode[] Modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
        private static readonly string[] ModeNames = { "SOLO", "DUO", "SQUAD" };

        private readonly GameUI _ui;
        private readonly Button[] _modeButtons = new Button[3];
        private readonly Image[] _modeImgs = new Image[3];
        private readonly Text[] _modeLabels = new Text[3];

        private InputField _nameField;
        private InputField _codeField;
        private Text _statusText;
        private int _modeIndex;
        private Texture2D _gradientTex;
        private Sprite _gradientSprite;

        public MainMenuPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("MainMenuPanel", parent);
            UIBuild.Stretch(Root);

            _gradientTex = new Texture2D(1, 2, TextureFormat.RGBA32, false);
            _gradientTex.wrapMode = TextureWrapMode.Clamp;
            _gradientTex.filterMode = FilterMode.Bilinear;
            _gradientTex.SetPixel(0, 0, new Color(0.03f, 0.05f, 0.08f, 1f));
            _gradientTex.SetPixel(0, 1, new Color(0.12f, 0.16f, 0.22f, 1f));
            _gradientTex.Apply();
            _gradientSprite = Sprite.Create(_gradientTex, new Rect(0f, 0f, 1f, 2f), new Vector2(0.5f, 0.5f), 100f);

            Image bg = UIBuild.Img("Bg", Root, Color.white, true);
            bg.sprite = _gradientSprite;
            bg.type = Image.Type.Simple;
            UIBuild.Stretch(bg.rectTransform);

            Image shade = UIBuild.Img("Shade", Root, new Color(0f, 0f, 0f, 0.35f), true);
            UIBuild.Stretch(shade.rectTransform);

            Vector2 top = new Vector2(0.5f, 1f);
            Text title = UIBuild.Label("Title", Root, GameInfo.Title, 96, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, top, top, new Vector2(0f, -70f), new Vector2(1400f, 120f));

            Image underline = UIBuild.Img("Underline", Root, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, top, top, new Vector2(0f, -190f), new Vector2(360f, 6f));

            Image card = UIBuild.Img("Card", Root, UIBuild.CardBg);
            UIBuild.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -60f), new Vector2(780f, 700f));
            Transform c = card.transform;

            Vector2 cTop = new Vector2(0.5f, 1f);

            Text nameLabel = UIBuild.Label("NameLabel", c, "OYUNCU ADI", 24, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(nameLabel.rectTransform, cTop, cTop, new Vector2(0f, -28f), new Vector2(680f, 30f));

            _nameField = UIBuild.Field(c, "NameField", "Oyuncu adi", 28);
            UIBuild.Place(_nameField.GetComponent<RectTransform>(), cTop, cTop, new Vector2(0f, -64f), new Vector2(680f, 64f));
            _nameField.characterLimit = 16;
            _nameField.onValueChanged.AddListener(OnNameChanged);
            _nameField.onEndEdit.AddListener(OnNameChanged);

            Text modeLabel = UIBuild.Label("ModeLabel", c, "MOD", 24, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(modeLabel.rectTransform, cTop, cTop, new Vector2(0f, -150f), new Vector2(680f, 30f));

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                _modeButtons[i] = UIBuild.Btn(c, "Mode" + i, ModeNames[i], UIBuild.ButtonBg, UIBuild.White, 28,
                    () => SelectMode(index), out _modeLabels[i]);
                _modeImgs[i] = (Image)_modeButtons[i].targetGraphic;
                UIBuild.Place(_modeButtons[i].GetComponent<RectTransform>(), cTop, cTop,
                    new Vector2((i - 1) * 226f, -186f), new Vector2(210f, 64f));
            }

            _codeField = UIBuild.Field(c, "CodeField", "Katilim kodu", 28);
            UIBuild.Place(_codeField.GetComponent<RectTransform>(), cTop, cTop, new Vector2(-115f, -280f), new Vector2(430f, 64f));
            _codeField.characterLimit = 8;
            _codeField.onValueChanged.AddListener(OnCodeChanged);

            Button joinBtn = UIBuild.Btn(c, "JoinBtn", "ODAYA KATIL", UIBuild.ButtonBg, UIBuild.White, 26,
                OnJoinClicked, out Text joinLabel);
            UIBuild.Place(joinBtn.GetComponent<RectTransform>(), cTop, cTop, new Vector2(200f, -280f), new Vector2(240f, 64f));
            joinLabel.alignment = TextAnchor.MiddleCenter;

            Button hostBtn = UIBuild.Btn(c, "HostBtn", "ODA KUR", UIBuild.Accent, UIBuild.Ink, 32,
                OnHostClicked, out Text hostLabel);
            UIBuild.Place(hostBtn.GetComponent<RectTransform>(), cTop, cTop, new Vector2(0f, -372f), new Vector2(680f, 72f));
            hostLabel.alignment = TextAnchor.MiddleCenter;

            Button localBtn = UIBuild.Btn(c, "LocalBtn", "YEREL MAC", UIBuild.ButtonBg, UIBuild.White, 32,
                OnLocalClicked, out Text localLabel);
            UIBuild.Place(localBtn.GetComponent<RectTransform>(), cTop, cTop, new Vector2(0f, -462f), new Vector2(680f, 72f));
            localLabel.alignment = TextAnchor.MiddleCenter;

            Button settingsBtn = UIBuild.Btn(c, "SettingsBtn", "AYARLAR", UIBuild.ButtonBg, UIBuild.White, 28,
                OnSettingsClicked, out Text settingsLabel);
            UIBuild.Place(settingsBtn.GetComponent<RectTransform>(), cTop, cTop, new Vector2(0f, -560f), new Vector2(680f, 60f));
            settingsLabel.alignment = TextAnchor.MiddleCenter;

            _statusText = UIBuild.Label("Status", Root, "", 22, UIBuild.Dim, TextAnchor.MiddleCenter);
            UIBuild.Place(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(1200f, 34f));

            Text version = UIBuild.Label("Version", Root, "PubgClone v0.1", 20, UIBuild.Dim, TextAnchor.LowerLeft);
            UIBuild.Place(version.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 18f), new Vector2(300f, 28f));
        }

        public override void OnShow()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null)
            {
                if (_nameField != null && string.IsNullOrEmpty(_nameField.text))
                {
                    _nameField.text = string.IsNullOrEmpty(nb.PlayerName) ? "Player" : nb.PlayerName;
                }
                for (int i = 0; i < Modes.Length; i++)
                {
                    if (Modes[i] == nb.SelectedMode) { _modeIndex = i; break; }
                }
                _statusText.text = nb.Status ?? "";
            }
            RefreshModes();
            NetBootstrap.StatusChanged += OnStatus;
        }

        public override void OnHide()
        {
            NetBootstrap.StatusChanged -= OnStatus;
        }

        public override void Dispose()
        {
            NetBootstrap.StatusChanged -= OnStatus;
            if (_gradientSprite != null) Object.Destroy(_gradientSprite);
            if (_gradientTex != null) Object.Destroy(_gradientTex);
        }

        private void OnStatus(string s)
        {
            if (_statusText != null) _statusText.text = s ?? "";
        }

        private void OnNameChanged(string value)
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) return;
            string trimmed = value != null ? value.Trim() : "";
            nb.PlayerName = string.IsNullOrEmpty(trimmed) ? "Player" : trimmed;
        }

        private void OnCodeChanged(string value)
        {
            if (_codeField == null) return;
            string upper = value != null ? value.ToUpperInvariant() : "";
            if (upper != value) _codeField.text = upper;
        }

        private void SelectMode(int index)
        {
            _modeIndex = Mathf.Clamp(index, 0, Modes.Length - 1);
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.SelectedMode = Modes[_modeIndex];
            RefreshModes();
        }

        private void RefreshModes()
        {
            for (int i = 0; i < _modeButtons.Length; i++)
            {
                bool on = i == _modeIndex;
                _modeImgs[i].color = on ? UIBuild.Accent : UIBuild.ButtonBg;
                _modeLabels[i].color = on ? UIBuild.Ink : UIBuild.White;
            }
        }

        private void SyncName()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) return;
            string v = _nameField != null ? _nameField.text.Trim() : "";
            nb.PlayerName = string.IsNullOrEmpty(v) ? "Player" : v;
        }

        private async void OnHostClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { OnStatus("Net yok."); return; }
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
            if (nb == null) { OnStatus("Net yok."); return; }
            if (nb.Busy) return;
            string code = _codeField != null ? _codeField.text.Trim().ToUpperInvariant() : "";
            if (code.Length == 0) { OnStatus("Katilim kodu gir."); return; }
            SyncName();
            bool ok = await nb.JoinRelayAsync(code);
            if (!ok || Root == null) return;
            MatchDirector d = MatchDirector.Instance;
            bool live = d != null && d.MatchLive.Value;
            if (!live) _ui.Show(GameUI.Screen.Lobby);
        }

        private void OnLocalClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { OnStatus("Net yok."); return; }
            SyncName();
            nb.HostOffline(Modes[_modeIndex]);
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
