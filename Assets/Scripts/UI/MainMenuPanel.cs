using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// PUBG Mobile style main menu built entirely from code: shared gradient backdrop, identity card,
    /// mode selector, stats grid and the central DEPLOY briefing block.
    /// </summary>
    public class MainMenuPanel : UIPanel
    {
        private const string NameKey = "pubg.name";
        private const string ModeKey = "pubg.mode";
        private const string MatchesKey = "pubg.matches";
        private const string KillsKey = "pubg.kills";
        private const string BestKey = "pubg.best";

        private const float Margin = 48f;
        private const float BottomActions = 64f;

        private static readonly TeamMode[] Modes = { TeamMode.Solo, TeamMode.Duo, TeamMode.Squad };
        private static readonly string[] ModeNames = { "SOLO", "DUO", "SQUAD" };
        private static readonly string[] StatCaptions = { "TOPLAM MAÇ", "TOPLAM KILL", "EN İYİ SIRA" };
        private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

        private static readonly Color AvatarFill = new Color(0.10f, 0.13f, 0.19f, 0.96f);
        private static readonly Color OnlineGreen = new Color(0.35f, 0.85f, 0.45f, 1f);

        private readonly GameUI _ui;
        private readonly Image[] _modeBg = new Image[Modes.Length];
        private readonly Text[] _modeLabels = new Text[Modes.Length];
        private readonly Image[] _modeStrips = new Image[Modes.Length];
        private readonly Text[] _statValues = new Text[3];

        private InputField _nameField;
        private Text _nameDisplay;
        private Text _initialText;
        private InputField _codeField;
        private Text _statusText;
        private Text _heroModeText;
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

            UIBuild.Backdrop(Root, true);
            UIBuild.PanelHeader(Root, "ANA MENU");
            BuildLogo();
            BuildHero();
            BuildActionColumn();
            BuildIdentity();
            BuildModeRows();
            BuildStats();
            BuildFooter();
        }

        // ---- Logo block -----------------------------------------------------------------

        private void BuildLogo()
        {
            Vector2 tl = new Vector2(0f, 1f);

            Text title = UIBuild.Label("LogoTitle", Root, "PUBG", 96, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(title.rectTransform, tl, tl, new Vector2(Margin, -82f), new Vector2(480f, 112f));

            Image bar = UIBuild.Img("LogoBar", Root, UIBuild.Accent);
            UIBuild.Place(bar.rectTransform, tl, tl, new Vector2(Margin, -192f), new Vector2(300f, 5f));

            Text clone = UIBuild.Label("LogoClone", Root, "C L O N E", 24, new Color(1f, 1f, 1f, 0.86f),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            clone.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(clone.rectTransform, tl, tl, new Vector2(Margin, -198f), new Vector2(300f, 34f));

            Text tag = UIBuild.Label("LogoTags", Root, "BATTLE ROYALE · 20 OYUNCU · 600 M ADA", 15, UIBuild.Muted,
                TextAnchor.MiddleLeft);
            tag.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(tag.rectTransform, tl, tl, new Vector2(Margin, -234f), new Vector2(620f, 20f));
        }

        // ---- Centre deploy block --------------------------------------------------------

        private void BuildHero()
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            Image card = UIBuild.Card("HeroCard", Root, mid, mid, Vector2.zero, new Vector2(420f, 270f),
                new Color(0f, 0f, 0f, 0.42f));
            Transform h = card.transform;
            Vector2 top = new Vector2(0.5f, 1f);

            Text kicker = UIBuild.Label("HeroKicker", h, "BATTLE ROYALE", 12, UIBuild.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            kicker.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(kicker.rectTransform, top, top, new Vector2(0f, -20f), new Vector2(360f, 16f));

            Text title = UIBuild.Label("HeroTitle", h, "DEPLOY", 46, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(title.rectTransform, top, top, new Vector2(0f, -38f), new Vector2(380f, 58f));

            Color info = new Color(1f, 1f, 1f, 0.88f);
            Text line1 = UIBuild.Label("HeroLine1", h, "20 OYUNCU  ·  600 M ADA", 17, info, TextAnchor.MiddleCenter);
            line1.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(line1.rectTransform, top, top, new Vector2(0f, -110f), new Vector2(380f, 22f));

            Text line2 = UIBuild.Label("HeroLine2", h, "5 BOLGE FAZI  ·  TEK KAZANAN", 17, info, TextAnchor.MiddleCenter);
            line2.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(line2.rectTransform, top, top, new Vector2(0f, -136f), new Vector2(380f, 22f));

            _heroModeText = UIBuild.Label("HeroLine3", h, "MOD  ·  SOLO", 17, info, TextAnchor.MiddleCenter, FontStyle.Bold);
            _heroModeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_heroModeText.rectTransform, top, top, new Vector2(0f, -162f), new Vector2(380f, 22f));

            Image divider = UIBuild.Img("HeroDivider", h, new Color(1f, 1f, 1f, 0.14f));
            UIBuild.Place(divider.rectTransform, top, top, new Vector2(0f, -196f), new Vector2(320f, 1f));

            Text tagline = UIBuild.Label("HeroTagline", h, "SON OYUNCU AYAKTA", 12, UIBuild.Muted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            tagline.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(tagline.rectTransform, top, top, new Vector2(0f, -210f), new Vector2(360f, 16f));
        }

        // ---- Left action column ---------------------------------------------------------

        private void BuildActionColumn()
        {
            Vector2 bl = Vector2.zero;
            float ySettings = BottomActions + 24f;
            float yJoin = ySettings + 52f + 12f;
            float yLocal = yJoin + 64f + 10f;
            float yMain = yLocal + 64f + 16f;

            MakeButton("FindMatchBtn", "MAÇ BUL", UIBuild.Accent, UIBuild.Ink, 38,
                bl, bl, new Vector2(Margin, yMain), new Vector2(420f, 92f), OnFindMatchClicked, out _);

            MakeButton("LocalBtn", "YEREL MAÇ", UIBuild.Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin, yLocal), new Vector2(205f, 64f), OnLocalClicked, out _);
            MakeButton("HostBtn", "ODA KUR", UIBuild.Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin + 215f, yLocal), new Vector2(205f, 64f), OnHostClicked, out _);

            MakeButton("JoinBtn", "ODAYA KATIL", UIBuild.Surface, UIBuild.White, 22,
                bl, bl, new Vector2(Margin, yJoin), new Vector2(205f, 64f), OnJoinClicked, out _);

            _codeField = MakeField("CodeField", "ODA KODU", 18, 6,
                bl, bl, new Vector2(Margin + 215f, yJoin), new Vector2(205f, 64f));
            _codeField.onValueChanged.AddListener(OnCodeChanged);

            MakeButton("SettingsBtn", "AYARLAR", UIBuild.Surface, UIBuild.White, 18,
                bl, bl, new Vector2(Margin, ySettings), new Vector2(130f, 52f), OnSettingsClicked, out _);

            MakeButton("AutoTestBtn", "OTO TEST", UIBuild.Surface, UIBuild.White, 18,
                bl, bl, new Vector2(Margin + 140f, ySettings), new Vector2(130f, 52f), OnAutoTestClicked, out _);
        }

        // ---- Top-right identity card ----------------------------------------------------

        private void BuildIdentity()
        {
            Vector2 tr = new Vector2(1f, 1f);
            Image card = UIBuild.Card("PlayerCard", Root, tr, tr, new Vector2(-Margin, -Margin),
                new Vector2(380f, 196f), UIBuild.CardBg);
            Transform c = card.transform;

            Image dot = UIBuild.Img("OnlineDot", c, OnlineGreen);
            dot.sprite = UIBuild.CircleSprite;
            UIBuild.Place(dot.rectTransform, tr, tr, new Vector2(-112f, -24f), new Vector2(8f, 8f));

            Text online = UIBuild.Label("OnlineLabel", c, "ÇEVRİMİÇİ", 11, UIBuild.Muted,
                TextAnchor.MiddleRight, FontStyle.Bold);
            online.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(online.rectTransform, tr, tr, new Vector2(-20f, -18f), new Vector2(86f, 18f));

            Image ring = UIBuild.Img("AvatarRing", c, UIBuild.AccentDim);
            ring.sprite = UIBuild.CircleSprite;
            UIBuild.Place(ring.rectTransform, tr, tr, new Vector2(-284f, -40f), new Vector2(80f, 80f));

            Image avatar = UIBuild.Img("Avatar", c, AvatarFill);
            avatar.sprite = UIBuild.CircleSprite;
            UIBuild.Place(avatar.rectTransform, tr, tr, new Vector2(-288f, -44f), new Vector2(72f, 72f));

            _initialText = UIBuild.Label("AvatarInitial", avatar.transform, "P", 30, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(_initialText.rectTransform);

            Image lvlBg = UIBuild.Img("LevelPill", c, UIBuild.AccentDim);
            lvlBg.sprite = UIBuild.RoundedSprite;
            lvlBg.type = Image.Type.Sliced;
            UIBuild.Place(lvlBg.rectTransform, tr, tr, new Vector2(-288f, -126f), new Vector2(72f, 24f));

            Text lvl = UIBuild.Label("LevelText", lvlBg.transform, "LV 1", 12, UIBuild.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(lvl.rectTransform, 2f, 0f, 2f, 0f);

            Text caption = UIBuild.Label("PlayerCaption", c, "OYUNCU", 11, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(caption.rectTransform, tr, tr, new Vector2(-20f, -42f), new Vector2(250f, 16f));

            _nameDisplay = UIBuild.Label("PlayerName", c, "Player", 26, UIBuild.White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _nameDisplay.horizontalOverflow = HorizontalWrapMode.Wrap;
            _nameDisplay.verticalOverflow = VerticalWrapMode.Truncate;
            UIBuild.Place(_nameDisplay.rectTransform, tr, tr, new Vector2(-20f, -58f), new Vector2(250f, 36f));

            _nameField = MakeField(c, "NameField", "İSİM", 16, 16,
                tr, tr, new Vector2(-20f, -108f), new Vector2(250f, 42f));
            _nameField.onValueChanged.AddListener(OnNameChanged);
            _nameField.onEndEdit.AddListener(OnNameEndEdit);
        }

        // ---- Right-middle mode selector -------------------------------------------------

        private void BuildModeRows()
        {
            Vector2 rm = new Vector2(1f, 0.5f);

            Text caption = UIBuild.Label("ModeCaption", Root, "MOD", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(caption.rectTransform, rm, rm, new Vector2(-Margin, 116f), new Vector2(200f, 18f));

            for (int i = 0; i < Modes.Length; i++)
            {
                int index = i;
                float y = (1 - i) * 68f;
                Button btn = UIBuild.Btn(Root, "ModeRow" + i, ModeNames[i], UIBuild.RowIdle, UIBuild.White, 20,
                    () => SelectMode(index), out Text label);
                Image bg = (Image)btn.targetGraphic;
                UIBuild.Place(btn.GetComponent<RectTransform>(), rm, rm, new Vector2(-Margin, y), new Vector2(200f, 56f));

                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.rectTransform.offsetMin = new Vector2(22f, 4f);
                label.rectTransform.offsetMax = new Vector2(-12f, -4f);
                _modeBg[i] = bg;
                _modeLabels[i] = label;

                Image strip = UIBuild.Img("Strip", btn.transform, UIBuild.White);
                UIBuild.Place(strip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(4f, 28f));
                strip.enabled = false;
                _modeStrips[i] = strip;
            }
        }

        // ---- Bottom-right stats card ----------------------------------------------------

        private void BuildStats()
        {
            Vector2 br = new Vector2(1f, 0f);
            Image card = UIBuild.Card("StatsCard", Root, br, br, new Vector2(-Margin, BottomActions),
                new Vector2(360f, 96f), UIBuild.CardBg);
            Transform ct = card.transform;

            Image topLine = UIBuild.Img("StatsTopLine", Root, UIBuild.Accent);
            UIBuild.Place(topLine.rectTransform, br, br, new Vector2(-Margin, BottomActions + 96f),
                new Vector2(360f, 3f));

            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = UIBuild.Node("StatCell" + i, ct);
                UIBuild.Place(cell, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * 120f, 0f), new Vector2(120f, 96f));

                Text caption = UIBuild.Label("Caption", cell, StatCaptions[i], 11, UIBuild.Muted,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                UIBuild.Place(caption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -18f), new Vector2(116f, 16f));

                _statValues[i] = UIBuild.Label("Value", cell, "0", 30, UIBuild.TextFaint,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UIBuild.Place(_statValues[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -38f), new Vector2(116f, 40f));

                if (i < 2)
                {
                    Image sep = UIBuild.Img("StatsSep" + i, ct, UIBuild.Hairline);
                    UIBuild.Place(sep.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2((i + 1) * 120f, 0f), new Vector2(1f, 56f));
                }
            }
        }

        // ---- Footer ---------------------------------------------------------------------

        private void BuildFooter()
        {
            UIBuild.Footer(Root);

            _statusText = UIBuild.Label("Status", Root, "", 14, UIBuild.Muted, TextAnchor.MiddleCenter);
            _statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(900f, 16f));
        }

        // ---- Widget helpers -------------------------------------------------------------

        private Button MakeButton(string name, string label, Color bg, Color fg, int fontSize,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, System.Action onClick, out Text text)
        {
            Button btn = UIBuild.Btn(Root, name, label, bg, fg, fontSize, onClick, out text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(btn.GetComponent<RectTransform>(), anchor, pivot, pos, size);
            return btn;
        }

        private InputField MakeField(string name, string placeholder, int fontSize, int charLimit,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            InputField field = UIBuild.Field(Root, name, placeholder, fontSize);
            Image bg = (Image)field.targetGraphic;
            bg.color = UIBuild.Surface;
            field.characterLimit = charLimit;
            UIBuild.Place(field.GetComponent<RectTransform>(), anchor, pivot, pos, size);
            return field;
        }

        private InputField MakeField(Transform parent, string name, string placeholder, int fontSize, int charLimit,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            InputField field = UIBuild.Field(parent, name, placeholder, fontSize);
            Image bg = (Image)field.targetGraphic;
            bg.color = UIBuild.Surface;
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
                if (_modeBg[i] != null) _modeBg[i].color = on ? UIBuild.Accent : UIBuild.RowIdle;
                if (_modeLabels[i] != null) _modeLabels[i].color = on ? UIBuild.Ink : UIBuild.White;
                if (_modeStrips[i] != null) _modeStrips[i].enabled = on;
            }
            if (_heroModeText != null) _heroModeText.text = "MOD  ·  " + ModeNames[_modeIndex];
        }

        private void RefreshStats()
        {
            int matches = PlayerPrefs.GetInt(MatchesKey, 0);
            int kills = PlayerPrefs.GetInt(KillsKey, 0);
            int best = PlayerPrefs.GetInt(BestKey, 0);
            SetStat(0, matches);
            SetStat(1, kills);
            SetStat(2, best);
        }

        private void SetStat(int index, int value)
        {
            if (_statValues[index] == null) return;
            _statValues[index].text = value.ToString(CultureInfo.InvariantCulture);
            _statValues[index].color = value == 0 ? UIBuild.TextFaint : UIBuild.White;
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

        private void OnAutoTestClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || nb.Busy) return;
            SyncName();
            PlayBot.Launch();
        }

        private async void OnFindMatchClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null) { SetStatus("Ağ yok."); return; }
            if (nb.Busy) return;
            SyncName();
            // Find Match opens a real online room (Relay + Lobby); the offline button below is local only.
            bool ok = await nb.HostRelayAsync(Modes[_modeIndex], GameInfo.MaxPlayers);
            if (!ok || Root == null) return;
            MatchDirector d = MatchDirector.Instance;
            bool live = d != null && d.MatchLive.Value;
            if (!live) _ui.Show(GameUI.Screen.Lobby);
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
