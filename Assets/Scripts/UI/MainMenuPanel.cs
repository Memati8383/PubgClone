using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// Main menu rebuilt around a PUBG Mobile style layout: gradient backdrop with edge vignette,
    /// logo block top-left, vertical action column, identity + mode selector top-right,
    /// match stats bottom-right. Everything is built at runtime, no assets.
    /// </summary>
    public class MainMenuPanel : UIPanel
    {
        private const string NameKey = "pubg.name";
        private const string ModeKey = "pubg.mode";
        private const string MatchesKey = "pubg.matches";
        private const string KillsKey = "pubg.kills";
        private const string BestKey = "pubg.best";

        private static readonly TeamMode[] Modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
        private static readonly string[] ModeNames = { "SOLO", "DUO", "SQUAD" };
        private static readonly string[] StatCaptions = { "TOPLAM MAC", "TOPLAM KILL", "EN IYI SIRA" };

        private static readonly Color BgTop = new Color(0x1b / 255f, 0x24 / 255f, 0x32 / 255f, 1f);
        private static readonly Color BgBottom = new Color(0x0a / 255f, 0x0d / 255f, 0x12 / 255f, 1f);
        private static readonly Color RowBg = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        private static readonly Color CardFill = new Color(0f, 0f, 0f, 0.42f);

        private readonly GameUI _ui;
        private readonly Image[] _modeFrames = new Image[Modes.Length];
        private readonly Text[] _modeLabels = new Text[Modes.Length];
        private readonly Text[] _statValues = new Text[3];
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly List<Sprite> _sprites = new List<Sprite>();

        private InputField _nameField;
        private Text _nameDisplay;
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

            BuildBackdrop();
            BuildLogo();
            BuildActionColumn();
            BuildRightIdentity();
            BuildModeRows();
            BuildStatsPanel();
            BuildFooter();
        }

        // ---- Backdrop -------------------------------------------------------------------

        private void BuildBackdrop()
        {
            Image bg = UIBuild.Img("Bg", Root, Color.white, true);
            bg.sprite = VerticalFade(BgBottom, BgTop);
            bg.type = Image.Type.Simple;
            UIBuild.Stretch(bg.rectTransform);

            Edge("VignetteTop", VerticalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.62f)),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 200f));
            Edge("VignetteBottom", VerticalFade(new Color(0f, 0f, 0f, 0.62f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f));
            Edge("VignetteLeft", HorizontalFade(new Color(0f, 0f, 0f, 0.52f), new Color(0f, 0f, 0f, 0f)),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(220f, 0f));
            Edge("VignetteRight", HorizontalFade(new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.52f)),
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(220f, 0f));
        }

        private void Edge(string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            Image img = UIBuild.Img(name, Root, Color.white, false);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        private Sprite VerticalFade(Color bottom, Color top)
        {
            var tex = new Texture2D(1, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixel(0, 0, bottom);
            tex.SetPixel(0, 1, top);
            tex.Apply();
            _textures.Add(tex);

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 2f), new Vector2(0.5f, 0.5f), 100f);
            _sprites.Add(sprite);
            return sprite;
        }

        private Sprite HorizontalFade(Color left, Color right)
        {
            var tex = new Texture2D(2, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixel(0, 0, left);
            tex.SetPixel(1, 0, right);
            tex.Apply();
            _textures.Add(tex);

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 1f), new Vector2(0.5f, 0.5f), 100f);
            _sprites.Add(sprite);
            return sprite;
        }

        // ---- Logo block -----------------------------------------------------------------

        private void BuildLogo()
        {
            Vector2 topLeft = new Vector2(0f, 1f);

            Text title = UIBuild.Label("Title", Root, "PUBG", 96, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, topLeft, topLeft, new Vector2(90f, -60f), new Vector2(640f, 120f));

            Image underline = UIBuild.Img("Underline", Root, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, topLeft, topLeft, new Vector2(96f, -186f), new Vector2(300f, 6f));

            Text subtitle = UIBuild.Label("SubTitle", Root, "C L O N E", 28, new Color(1f, 1f, 1f, 0.8f),
                TextAnchor.UpperLeft, FontStyle.Bold);
            UIBuild.Place(subtitle.rectTransform, topLeft, topLeft, new Vector2(96f, -200f), new Vector2(400f, 40f));
        }

        // ---- Action column --------------------------------------------------------------

        private void BuildActionColumn()
        {
            Vector2 leftMid = new Vector2(0f, 0.5f);

            Button findBtn = UIBuild.Btn(Root, "FindMatchBtn", "MAC BUL", UIBuild.Accent, UIBuild.Ink, 40,
                OnFindMatchClicked, out _);
            UIBuild.Place(findBtn.GetComponent<RectTransform>(), leftMid, leftMid, new Vector2(90f, 140f), new Vector2(380f, 88f));

            Button localBtn = UIBuild.Btn(Root, "LocalBtn", "YEREL MAC", UIBuild.ButtonBg, UIBuild.White, 26,
                OnLocalClicked, out _);
            UIBuild.Place(localBtn.GetComponent<RectTransform>(), leftMid, leftMid, new Vector2(90f, 58f), new Vector2(380f, 64f));

            Button hostBtn = UIBuild.Btn(Root, "HostBtn", "ODA KUR", UIBuild.ButtonBg, UIBuild.White, 26,
                OnHostClicked, out _);
            UIBuild.Place(hostBtn.GetComponent<RectTransform>(), leftMid, leftMid, new Vector2(90f, -14f), new Vector2(380f, 64f));

            Button joinBtn = UIBuild.Btn(Root, "JoinBtn", "ODAYA KATIL", UIBuild.ButtonBg, UIBuild.White, 22,
                OnJoinClicked, out _);
            UIBuild.Place(joinBtn.GetComponent<RectTransform>(), leftMid, leftMid, new Vector2(90f, -86f), new Vector2(196f, 64f));

            _codeField = UIBuild.Field(Root, "CodeField", "KOD", 22);
            UIBuild.Place(_codeField.GetComponent<RectTransform>(), leftMid, leftMid,
                new Vector2(294f, -86f), new Vector2(176f, 60f));
            _codeField.characterLimit = 8;
            _codeField.onValueChanged.AddListener(OnCodeChanged);

            Button settingsBtn = UIBuild.Btn(Root, "SettingsBtn", "AYARLAR", UIBuild.ButtonBg, UIBuild.White, 24,
                OnSettingsClicked, out _);
            UIBuild.Place(settingsBtn.GetComponent<RectTransform>(), leftMid, leftMid, new Vector2(90f, -158f), new Vector2(380f, 58f));
        }

        // ---- Right: identity ------------------------------------------------------------

        private void BuildRightIdentity()
        {
            Vector2 topRight = new Vector2(1f, 1f);

            Text caption = UIBuild.Label("NameCaption", Root, "OYUNCU", 18, UIBuild.Dim, TextAnchor.MiddleRight);
            UIBuild.Place(caption.rectTransform, topRight, topRight, new Vector2(-90f, -56f), new Vector2(420f, 24f));

            _nameDisplay = UIBuild.Label("NameDisplay", Root, "Player", 32, UIBuild.White, TextAnchor.MiddleRight, FontStyle.Bold);
            UIBuild.Place(_nameDisplay.rectTransform, topRight, topRight, new Vector2(-90f, -82f), new Vector2(420f, 42f));

            _nameField = UIBuild.Field(Root, "NameField", "ISIM DEGISTIR", 22);
            UIBuild.Place(_nameField.GetComponent<RectTransform>(), topRight, topRight,
                new Vector2(-90f, -130f), new Vector2(420f, 54f));
            _nameField.characterLimit = 16;
            _nameField.onValueChanged.AddListener(OnNameChanged);
            _nameField.onEndEdit.AddListener(OnNameEndEdit);
        }

        // ---- Right: mode rows -----------------------------------------------------------

        private void BuildModeRows()
        {
            Vector2 topRight = new Vector2(1f, 1f);

            Text caption = UIBuild.Label("ModeCaption", Root, "MOD", 18, UIBuild.Dim, TextAnchor.MiddleRight);
            UIBuild.Place(caption.rectTransform, topRight, topRight, new Vector2(-90f, -212f), new Vector2(420f, 24f));

            float[] rowY = { -248f, -312f, -376f };
            for (int i = 0; i < Modes.Length; i++)
            {
                int index = i;
                RectTransform row = UIBuild.Node("ModeRow" + i, Root);
                UIBuild.Place(row, topRight, topRight, new Vector2(-90f, rowY[i]), new Vector2(420f, 56f));

                Image frame = UIBuild.Img("Frame", row, UIBuild.Accent, false);
                UIBuild.Stretch(frame.rectTransform);
                _modeFrames[i] = frame;

                Button btn = UIBuild.Btn(row, "Btn", ModeNames[i], RowBg, UIBuild.White, 26,
                    () => SelectMode(index), out Text label);
                UIBuild.Stretch(btn.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(24f, 4f);
                label.rectTransform.offsetMax = new Vector2(-24f, -4f);
                _modeLabels[i] = label;
            }
        }

        // ---- Stats + footer -------------------------------------------------------------

        private void BuildStatsPanel()
        {
            Vector2 bottomRight = new Vector2(1f, 0f);

            Image card = UIBuild.Img("StatsCard", Root, CardFill);
            UIBuild.Place(card.rectTransform, bottomRight, bottomRight, new Vector2(-90f, 40f), new Vector2(560f, 132f));

            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = UIBuild.Node("Cell" + i, card.transform);
                UIBuild.Place(cell, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(10f + i * 182f, 0f), new Vector2(176f, 132f));
                Vector2 cellTop = new Vector2(0.5f, 1f);

                Text caption = UIBuild.Label("Caption", cell, StatCaptions[i], 18, UIBuild.Dim, TextAnchor.MiddleCenter);
                UIBuild.Place(caption.rectTransform, cellTop, cellTop, new Vector2(0f, -20f), new Vector2(170f, 26f));

                _statValues[i] = UIBuild.Label("Value", cell, "0", 44, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIBuild.Place(_statValues[i].rectTransform, cellTop, cellTop, new Vector2(0f, -56f), new Vector2(170f, 60f));
            }
        }

        private void BuildFooter()
        {
            Text version = UIBuild.Label("Version", Root, "PubgClone v0.1", 18, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(version.rectTransform, Vector2.zero, Vector2.zero, new Vector2(90f, 26f), new Vector2(340f, 26f));

            _statusText = UIBuild.Label("Status", Root, "", 20, UIBuild.Dim, TextAnchor.MiddleCenter);
            UIBuild.Place(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(1200f, 30f));
        }

        // ---- Panel lifecycle ------------------------------------------------------------

        public override void OnShow()
        {
            NetBootstrap nb = NetBootstrap.Instance;

            string savedName = PlayerPrefs.GetString(NameKey, "");
            if (nb != null && !string.IsNullOrEmpty(savedName)) nb.PlayerName = savedName;
            string display = nb != null ? nb.PlayerName : savedName;
            if (string.IsNullOrEmpty(display)) display = "Player";
            if (nb != null && string.IsNullOrEmpty(nb.PlayerName)) nb.PlayerName = display;
            if (_nameField != null) _nameField.SetTextWithoutNotify(display);
            RefreshName(display);

            TeamMode mode = TeamMode.Solo;
            int savedMode = PlayerPrefs.GetInt(ModeKey, 0);
            if (TryModeFromValue(savedMode, out TeamMode stored))
            {
                mode = stored;
                if (nb != null) nb.SelectedMode = mode;
            }
            else if (nb != null)
            {
                mode = nb.SelectedMode;
                PlayerPrefs.SetInt(ModeKey, (int)mode);
            }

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
        }

        // ---- Refresh helpers ------------------------------------------------------------

        private static bool TryModeFromValue(int value, out TeamMode mode)
        {
            switch (value)
            {
                case (int)TeamMode.Solo: mode = TeamMode.Solo; return true;
                case (int)TeamMode.Duo: mode = TeamMode.Duo; return true;
                case (int)TeamMode.Squad: mode = TeamMode.Squad; return true;
                default: mode = TeamMode.Solo; return false;
            }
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
            if (_nameDisplay != null) _nameDisplay.text = string.IsNullOrEmpty(display) ? "Player" : display;
        }

        private void RefreshModes()
        {
            for (int i = 0; i < Modes.Length; i++)
            {
                bool on = i == _modeIndex;
                if (_modeFrames[i] != null) _modeFrames[i].enabled = on;
                if (_modeLabels[i] != null) _modeLabels[i].color = on ? UIBuild.Accent : UIBuild.White;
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
            string final = string.IsNullOrEmpty(trimmed) ? "Player" : trimmed;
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
            if (upper != value) _codeField.text = upper;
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
            string v = _nameField != null ? _nameField.text.Trim() : "";
            string final = string.IsNullOrEmpty(v) ? "Player" : v;
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.PlayerName = final;
            PlayerPrefs.SetString(NameKey, final);
            RefreshName(final);
        }

        // ---- Button actions -------------------------------------------------------------

        private void OnFindMatchClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Net yok."); return; }
            if (nb.Busy) return;
            SyncName();
            // Host starts the match on its own (MatchDirector.StartMatchFromBootstrap);
            // GameUI flips to the HUD once MatchLive is true.
            nb.HostOffline(Modes[_modeIndex]);
        }

        private void OnLocalClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Net yok."); return; }
            if (nb.Busy) return;
            SyncName();
            nb.HostOffline(Modes[_modeIndex]);
        }

        private async void OnHostClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Net yok."); return; }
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
            if (nb == null) { SetStatus("Net yok."); return; }
            if (nb.Busy) return;
            string code = _codeField != null ? _codeField.text.Trim().ToUpperInvariant() : "";
            if (code.Length == 0) { SetStatus("Katilim kodu gir."); return; }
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
