using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Lobby: big join code, room info card, browser list and host start controls.</summary>
    public class LobbyPanel : UIPanel
    {
        private const float TopCards = 276f;
        private const float BottomCards = 120f;

        private readonly GameUI _ui;
        private readonly List<GameObject> _rows = new List<GameObject>();

        private Text _codeText;
        private Text _modeText;
        private Text _playersText;
        private Text _statusText;
        private Text _emptyText;
        private Text _copyFeedback;
        private Text _startWaitingLabel;
        private RectTransform _listContent;
        private Button _startBtn;
        private Button _refreshBtn;
        private Text _refreshLabel;

        private bool _querying;
        private float _tickTimer;
        private float _feedbackTimer;
        private bool _subscribed;

        public LobbyPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("LobbyPanel", parent);
            UIBuild.Stretch(Root);

            UIBuild.Backdrop(Root, true);
            UIBuild.PanelHeader(Root, "LOBI");
            BuildTopCode();
            BuildInfoCard();
            BuildRoomList();
            BuildRoomListHeader();
            BuildBottomActions();
            UIBuild.Footer(Root);
        }

        // ---- Top centre join code -------------------------------------------------------

        private void BuildTopCode()
        {
            Vector2 tc = new Vector2(0.5f, 1f);

            Text caption = UIBuild.Label("CodeCaption", Root, "KATILIM KODU", 12, UIBuild.Muted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(caption.rectTransform, tc, tc, new Vector2(0f, -48f), new Vector2(320f, 16f));

            Image frame = UIBuild.Img("CodeFrame", Root, UIBuild.Accent);
            frame.sprite = UIBuild.RoundedSprite;
            frame.type = Image.Type.Sliced;
            UIBuild.Place(frame.rectTransform, tc, tc, new Vector2(0f, -72f), new Vector2(520f, 104f));

            Image inner = UIBuild.Img("CodeInner", frame.transform, new Color(0f, 0f, 0f, 0.78f));
            inner.sprite = UIBuild.RoundedSprite;
            inner.type = Image.Type.Sliced;
            UIBuild.Stretch(inner.rectTransform, 3f, 3f, 3f, 3f);

            _codeText = UIBuild.Label("Code", inner.transform, "- - - - - -", 64, UIBuild.White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _codeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Stretch(_codeText.rectTransform, 8f, 2f, 8f, 2f);

            Button copyBtn = UIBuild.Btn(Root, "CopyBtn", "KODU PAYLAS", UIBuild.Surface, UIBuild.White, 20,
                OnCopyClicked, out _);
            UIBuild.Place(copyBtn.GetComponent<RectTransform>(), tc, tc, new Vector2(0f, -190f), new Vector2(220f, 46f));

            _copyFeedback = UIBuild.Label("CopyFeedback", Root, "KOPYALANDI", 14, UIBuild.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _copyFeedback.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_copyFeedback.rectTransform, tc, tc, new Vector2(0f, -242f), new Vector2(240f, 18f));
            _copyFeedback.gameObject.SetActive(false);
        }

        // ---- Left room info card --------------------------------------------------------

        private void BuildInfoCard()
        {
            Image card = UIBuild.RegionCard("InfoCard", Root,
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(48f, BottomCards), new Vector2(368f, -TopCards), UIBuild.CardBg);
            Transform c = card.transform;
            Vector2 tl = new Vector2(0f, 1f);

            Text heading = UIBuild.Label("InfoHeading", c, "ODA BILGISI", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(heading.rectTransform, tl, tl, new Vector2(18f, -18f), new Vector2(284f, 16f));

            Image line = UIBuild.Img("InfoLine", c, UIBuild.Accent);
            UIBuild.Place(line.rectTransform, tl, tl, new Vector2(18f, -40f), new Vector2(40f, 3f));

            Text modeCaption = UIBuild.Label("ModeCaption", c, "MOD", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(modeCaption.rectTransform, tl, tl, new Vector2(18f, -58f), new Vector2(284f, 14f));

            _modeText = UIBuild.Label("ModeValue", c, "SOLO", 28, UIBuild.White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _modeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_modeText.rectTransform, tl, tl, new Vector2(18f, -74f), new Vector2(284f, 34f));

            Image sep1 = UIBuild.Img("InfoSep1", c, UIBuild.Hairline);
            UIBuild.Place(sep1.rectTransform, tl, tl, new Vector2(18f, -116f), new Vector2(284f, 1f));

            Text playersCaption = UIBuild.Label("PlayersCaption", c, "OYUNCU", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(playersCaption.rectTransform, tl, tl, new Vector2(18f, -128f), new Vector2(284f, 14f));

            _playersText = UIBuild.Label("PlayersValue", c, "0 / 20", 28, UIBuild.White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _playersText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_playersText.rectTransform, tl, tl, new Vector2(18f, -144f), new Vector2(284f, 34f));

            Image sep2 = UIBuild.Img("InfoSep2", c, UIBuild.Hairline);
            UIBuild.Place(sep2.rectTransform, tl, tl, new Vector2(18f, -186f), new Vector2(284f, 1f));

            Text statusCaption = UIBuild.Label("StatusCaption", c, "DURUM", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(statusCaption.rectTransform, tl, tl, new Vector2(18f, -198f), new Vector2(284f, 14f));

            _statusText = UIBuild.Label("StatusValue", c, "", 16, UIBuild.Muted,
                TextAnchor.UpperLeft);
            UIBuild.Place(_statusText.rectTransform, tl, tl, new Vector2(18f, -216f), new Vector2(284f, 120f));
        }

        // ---- Right room list ------------------------------------------------------------

        private void BuildRoomListHeader()
        {
            Text caption = UIBuild.Label("RoomsCaption", Root, "ODA LISTESI", 12, UIBuild.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(caption.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(-668f, -250f), new Vector2(300f, 16f));

            _refreshBtn = UIBuild.Btn(Root, "RefreshBtn", "YENILE", UIBuild.Surface, UIBuild.White, 14,
                OnRefreshClicked, out _refreshLabel);
            UIBuild.Place(_refreshBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-48f, -240f), new Vector2(110f, 36f));
        }

        private void BuildRoomList()
        {
            Image listImg = UIBuild.RegionCard("RoomList", Root,
                new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-668f, BottomCards), new Vector2(-48f, -TopCards), UIBuild.CardBg, true);
            RectTransform listRt = listImg.rectTransform;
            listImg.gameObject.AddComponent<RectMask2D>();
            var scroll = listImg.gameObject.AddComponent<ScrollRect>();

            _listContent = UIBuild.Node("Content", listRt);
            _listContent.anchorMin = new Vector2(0f, 1f);
            _listContent.anchorMax = new Vector2(1f, 1f);
            _listContent.pivot = new Vector2(0.5f, 1f);
            _listContent.anchoredPosition = Vector2.zero;
            _listContent.sizeDelta = new Vector2(0f, 0f);

            var layout = _listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;

            var fitter = _listContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = _listContent;
            scroll.viewport = listRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;

            _emptyText = UIBuild.Label("Empty", Root, "ODA YOK — KOD ILE KATIL VEYA ODA KUR", 24,
                UIBuild.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(_emptyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(540f, 90f));
        }

        private void BuildBottomActions()
        {
            Vector2 br = new Vector2(1f, 0f);

            _startBtn = UIBuild.Btn(Root, "StartBtn", "BASLA", UIBuild.Accent, UIBuild.Ink, 28,
                OnStartClicked, out _);
            UIBuild.Place(_startBtn.GetComponent<RectTransform>(), br, br,
                new Vector2(-224f, 60f), new Vector2(320f, 64f));

            _startWaitingLabel = UIBuild.Label("HostWaiting", Root, "HOST BEKLENIYOR", 22, UIBuild.Muted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _startWaitingLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_startWaitingLabel.rectTransform, br, br,
                new Vector2(-224f, 60f), new Vector2(320f, 64f));
            _startWaitingLabel.gameObject.SetActive(false);

            Button leaveBtn = UIBuild.Btn(Root, "LeaveBtn", "AYRIL", UIBuild.Surface, UIBuild.White, 22,
                OnLeaveClicked, out _);
            UIBuild.Place(leaveBtn.GetComponent<RectTransform>(), br, br,
                new Vector2(-48f, 60f), new Vector2(160f, 64f));
        }

        // ---- Panel lifecycle ------------------------------------------------------------

        public override void OnShow()
        {
            if (!_subscribed)
            {
                NetBootstrap.StatusChanged += OnStatus;
                _subscribed = true;
            }
            _feedbackTimer = 0f;
            if (_copyFeedback != null) _copyFeedback.gameObject.SetActive(false);
            _tickTimer = 0f;
            RefreshHeader();
            RefreshLobbies();
        }

        public override void OnHide()
        {
            if (_subscribed)
            {
                NetBootstrap.StatusChanged -= OnStatus;
                _subscribed = false;
            }
            _feedbackTimer = 0f;
            if (_copyFeedback != null) _copyFeedback.gameObject.SetActive(false);
        }

        public override void Dispose()
        {
            OnHide();
        }

        public override void Tick(float dt)
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= dt;
                if (_feedbackTimer <= 0f && _copyFeedback != null && _copyFeedback.gameObject.activeSelf)
                {
                    _copyFeedback.gameObject.SetActive(false);
                }
            }

            _tickTimer -= dt;
            if (_tickTimer > 0f) return;
            _tickTimer = 0.25f;
            RefreshHeader();
        }

        // ---- State refresh --------------------------------------------------------------

        private void OnStatus(string s)
        {
            if (_statusText != null) _statusText.text = s ?? "";
        }

        private static string SpacedCode(string code)
        {
            if (string.IsNullOrEmpty(code)) code = "------";
            var sb = new StringBuilder(code.Length * 2);
            for (int i = 0; i < code.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(code[i]);
            }
            return sb.ToString();
        }

        private static string ModeName(int value)
        {
            switch (value)
            {
                case (int)TeamMode.Solo: return "SOLO";
                case (int)TeamMode.Duo: return "DUO";
                case (int)TeamMode.Squad: return "SQUAD";
                default: return "MOD";
            }
        }

        private void RefreshHeader()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null)
            {
                if (_codeText != null) _codeText.text = SpacedCode("------");
                if (_modeText != null) _modeText.text = "-";
                if (_playersText != null) _playersText.text = "0 / " + GameInfo.MaxPlayers;
                if (_statusText != null) _statusText.text = "";
                SetHostState(false, false);
                return;
            }

            string code = string.IsNullOrEmpty(nb.JoinCode) ? "------" : nb.JoinCode.ToUpperInvariant();
            if (_codeText != null) _codeText.text = SpacedCode(code);

            MatchDirector d = MatchDirector.Instance;
            TeamMode mode = d != null && d.IsSpawned ? d.Mode : nb.SelectedMode;
            if (_modeText != null) _modeText.text = ModeName((int)mode);
            if (_statusText != null) _statusText.text = nb.Status ?? "";

            bool listening = nb.Manager != null && nb.Manager.IsListening;
            int players = listening ? nb.Manager.ConnectedClientsIds.Count : 0;
            if (_playersText != null) _playersText.text = players + " / " + GameInfo.MaxPlayers;

            bool isHost = listening && nb.Manager.IsHost;
            bool canStart = false;
            if (isHost)
            {
                canStart = d != null && !d.MatchLive.Value;
            }
            SetHostState(isHost, canStart);
        }

        private void SetHostState(bool isHost, bool canStart)
        {
            if (_startBtn != null)
            {
                if (_startBtn.gameObject.activeSelf != isHost) _startBtn.gameObject.SetActive(isHost);
                if (isHost) _startBtn.interactable = canStart;
            }
            if (_startWaitingLabel != null)
            {
                bool waiting = !isHost;
                if (_startWaitingLabel.gameObject.activeSelf != waiting)
                {
                    _startWaitingLabel.gameObject.SetActive(waiting);
                }
            }
        }

        private async void RefreshLobbies()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || _querying) return;
            _querying = true;
            if (_refreshBtn != null) _refreshBtn.interactable = false;
            if (_refreshLabel != null) _refreshLabel.text = "YUKLENIYOR...";

            try
            {
                var lobbies = await nb.QueryLobbiesAsync();
                if (Root == null) return;
                ClearRows();
                if (lobbies == null || lobbies.Count == 0)
                {
                    if (_emptyText != null) _emptyText.gameObject.SetActive(true);
                    return;
                }
                if (_emptyText != null) _emptyText.gameObject.SetActive(false);
                for (int i = 0; i < lobbies.Count; i++)
                {
                    var lobby = lobbies[i];
                    string code = "";
                    if (lobby.Data != null && lobby.Data.TryGetValue("code", out var codeObj) && codeObj != null)
                    {
                        code = string.IsNullOrEmpty(codeObj.Value) ? "" : codeObj.Value.ToUpperInvariant();
                    }
                    int modeValue = (int)TeamMode.Solo;
                    if (lobby.Data != null && lobby.Data.TryGetValue("mode", out var modeObj) && modeObj != null)
                    {
                        if (int.TryParse(modeObj.Value, out int parsed) && ModeName(parsed) != "MOD") modeValue = parsed;
                    }
                    string modeText = ModeName(modeValue);
                    string name = string.IsNullOrEmpty(lobby.Name) ? "Oda" : lobby.Name;
                    int playerCount = lobby.Players != null ? lobby.Players.Count : 0;
                    int maxPlayers = lobby.MaxPlayers > 0 ? lobby.MaxPlayers : GameInfo.MaxPlayers;
                    AddRow(name, modeText, modeValue, playerCount, maxPlayers, code);
                }
            }
            finally
            {
                _querying = false;
                if (_refreshBtn != null)
                {
                    _refreshBtn.interactable = true;
                    _refreshLabel.text = "YENILE";
                }
            }
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i] != null) Object.Destroy(_rows[i]);
            }
            _rows.Clear();
        }

        private void AddRow(string roomName, string modeLabel, int modeValue, int playerCount, int maxPlayers, string code)
        {
            Button row = UIBuild.Btn(_listContent, "RoomRow", "", UIBuild.RowIdle, UIBuild.White, 18,
                () => JoinLobbyCode(code, modeValue), out Text dummy);
            if (dummy != null) dummy.gameObject.SetActive(false);

            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 64f;
            element.preferredHeight = 64f;
            element.flexibleWidth = 1f;

            RectTransform rt = row.GetComponent<RectTransform>();

            Text name = UIBuild.Label("Name", rt, roomName, 20, UIBuild.White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UIBuild.Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, 0f), new Vector2(300f, 50f));

            Text mode = UIBuild.Label("Mode", rt, modeLabel, 12, UIBuild.Muted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(mode.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-146f, 0f), new Vector2(116f, 20f));

            Text count = UIBuild.Label("Count", rt, playerCount + "/" + maxPlayers, 18, UIBuild.Accent,
                TextAnchor.MiddleRight, FontStyle.Bold);
            UIBuild.Place(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(100f, 24f));

            UIBuild.AddHoverOutline(row);
            _rows.Add(row.gameObject);
        }

        private async void JoinLobbyCode(string code, int modeValue)
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || nb.Busy) return;
            if (string.IsNullOrWhiteSpace(code))
            {
                if (_statusText != null) _statusText.text = "Odada katilim kodu yok.";
                return;
            }
            if (ModeName(modeValue) != "MOD") nb.SelectedMode = (TeamMode)modeValue;
            await nb.JoinRelayAsync(code);
            if (Root != null) RefreshHeader();
        }

        // ---- Input handlers -------------------------------------------------------------

        private void OnCopyClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || string.IsNullOrEmpty(nb.JoinCode)) return;
            string code = nb.JoinCode.ToUpperInvariant();
            GUIUtility.systemCopyBuffer = code;
            if (_copyFeedback != null)
            {
                _copyFeedback.text = "KOPYALANDI";
                _copyFeedback.gameObject.SetActive(true);
            }
            _feedbackTimer = 1.5f;
        }

        private void OnRefreshClicked()
        {
            RefreshLobbies();
        }

        private void OnStartClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            MatchDirector d = MatchDirector.Instance;
            if (nb == null || d == null || nb.Manager == null) return;
            if (!nb.Manager.IsListening || !nb.Manager.IsHost) return;
            if (d.MatchLive.Value) return;

            int humans = nb.Manager.ConnectedClientsIds.Count;
            int bots = Mathf.Max(0, GameInfo.MaxPlayers - humans);
            int seed = int.Parse(System.DateTime.UtcNow.ToString("HHmmss")) + UnityEngine.Random.Range(0, 9999);

            d.BeginMatchServer(nb.SelectedMode, seed);
            d.SpawnBotsServer(bots, nb.SelectedMode);
        }

        private void OnLeaveClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.Leave();
            _ui.Show(GameUI.Screen.Menu);
        }
    }
}
