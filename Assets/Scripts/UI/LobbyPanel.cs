using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Lobby: join code, live status, open-room browser and host start.</summary>
    public class LobbyPanel : UIPanel
    {
        private readonly GameUI _ui;
        private readonly List<GameObject> _rows = new List<GameObject>();

        private Text _codeText;
        private Text _statusText;
        private Text _playersText;
        private Text _emptyText;
        private RectTransform _listContent;
        private Button _startBtn;
        private Button _refreshBtn;
        private Text _refreshLabel;

        private bool _querying;
        private float _tickTimer;
        private bool _subscribed;

        public LobbyPanel(GameUI ui)
        {
            _ui = ui;
        }

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("LobbyPanel", parent);
            UIBuild.Stretch(Root);

            Image bg = UIBuild.Img("Bg", Root, UIBuild.PanelBg, true);
            UIBuild.Stretch(bg.rectTransform);

            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 topRight = new Vector2(1f, 1f);
            Vector2 bottomRight = new Vector2(1f, 0f);

            Text header = UIBuild.Label("Header", Root, "LOBI", 46, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(header.rectTransform, topLeft, topLeft, new Vector2(60f, -36f), new Vector2(500f, 60f));

            Text codeCaption = UIBuild.Label("CodeCaption", Root, "KATILIM KODU", 22, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(codeCaption.rectTransform, topLeft, topLeft, new Vector2(60f, -104f), new Vector2(400f, 28f));

            _codeText = UIBuild.Label("Code", Root, "-", 68, UIBuild.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(_codeText.rectTransform, topLeft, topLeft, new Vector2(60f, -134f), new Vector2(640f, 84f));

            Button copyBtn = UIBuild.Btn(Root, "CopyBtn", "KOPYALA", UIBuild.ButtonBg, UIBuild.White, 24,
                OnCopyClicked, out _);
            UIBuild.Place(copyBtn.GetComponent<RectTransform>(), topLeft, topLeft, new Vector2(660f, -154f), new Vector2(160f, 56f));

            _statusText = UIBuild.Label("Status", Root, "", 24, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(_statusText.rectTransform, topLeft, topLeft, new Vector2(60f, -230f), new Vector2(1100f, 34f));

            Text roomsCaption = UIBuild.Label("RoomsCaption", Root, "ODALAR", 24, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(roomsCaption.rectTransform, topLeft, topLeft, new Vector2(60f, -276f), new Vector2(300f, 30f));

            // Scrollable room list.
            RectTransform listRt = UIBuild.Node("List", Root);
            UIBuild.Place(listRt, Vector2.zero, Vector2.zero, new Vector2(60f, 120f), new Vector2(1080f, 430f));
            var listImg = listRt.gameObject.AddComponent<Image>();
            listImg.color = UIBuild.CardBg;
            listImg.raycastTarget = true;
            listRt.gameObject.AddComponent<RectMask2D>();
            var scroll = listRt.gameObject.AddComponent<ScrollRect>();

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
            layout.spacing = 6f;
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

            _emptyText = UIBuild.Label("Empty", listRt, "Oda bulunamadi", 24, UIBuild.Dim, TextAnchor.MiddleCenter);
            UIBuild.Stretch(_emptyText.rectTransform);

            // Bottom-right actions.
            Button leaveBtn = UIBuild.Btn(Root, "LeaveBtn", "AYRIL", new Color(0.36f, 0.10f, 0.10f, 0.9f), UIBuild.White, 28,
                OnLeaveClicked, out _);
            UIBuild.Place(leaveBtn.GetComponent<RectTransform>(), bottomRight, bottomRight, new Vector2(-60f, 54f), new Vector2(200f, 84f));

            _startBtn = UIBuild.Btn(Root, "StartBtn", "BASLA", UIBuild.Accent, UIBuild.Ink, 32,
                OnStartClicked, out _);
            UIBuild.Place(_startBtn.GetComponent<RectTransform>(), bottomRight, bottomRight, new Vector2(-280f, 54f), new Vector2(360f, 84f));

            _refreshBtn = UIBuild.Btn(Root, "RefreshBtn", "ODALARI YENILE", UIBuild.ButtonBg, UIBuild.White, 24,
                OnRefreshClicked, out _refreshLabel);
            UIBuild.Place(_refreshBtn.GetComponent<RectTransform>(), bottomRight, bottomRight, new Vector2(-60f, 154f), new Vector2(260f, 56f));

            _playersText = UIBuild.Label("Players", Root, "", 24, UIBuild.Dim, TextAnchor.MiddleRight);
            UIBuild.Place(_playersText.rectTransform, bottomRight, bottomRight, new Vector2(-340f, 158f), new Vector2(400f, 48f));
        }

        public override void OnShow()
        {
            if (!_subscribed)
            {
                NetBootstrap.StatusChanged += OnStatus;
                _subscribed = true;
            }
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
        }

        public override void Dispose()
        {
            OnHide();
        }

        public override void Tick(float dt)
        {
            _tickTimer -= dt;
            if (_tickTimer > 0f) return;
            _tickTimer = 0.25f;
            RefreshHeader();
        }

        private void OnStatus(string s)
        {
            if (_statusText != null) _statusText.text = s ?? "";
        }

        private void RefreshHeader()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null)
            {
                if (_codeText != null) _codeText.text = "-";
                if (_playersText != null) _playersText.text = "";
                if (_startBtn != null) _startBtn.gameObject.SetActive(false);
                return;
            }

            if (_codeText != null) _codeText.text = string.IsNullOrEmpty(nb.JoinCode) ? "-" : nb.JoinCode.ToUpperInvariant();
            if (_statusText != null) _statusText.text = nb.Status ?? "";

            bool listening = nb.Manager != null && nb.Manager.IsListening;
            int players = listening ? nb.Manager.ConnectedClientsIds.Count : 0;
            if (_playersText != null) _playersText.text = listening ? "OYUNCU  " + players + " / " + GameInfo.MaxPlayers : "BAGLI DEGIL";

            bool isHost = listening && nb.Manager.IsHost;
            if (_startBtn != null && _startBtn.gameObject.activeSelf != isHost)
            {
                _startBtn.gameObject.SetActive(isHost);
            }
            if (_startBtn != null && isHost)
            {
                MatchDirector d = MatchDirector.Instance;
                bool canStart = d != null && !d.MatchLive.Value;
                _startBtn.interactable = canStart;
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
                    string name = string.IsNullOrEmpty(lobby.Name) ? "Oda" : lobby.Name;
                    int playerCount = lobby.Players != null ? lobby.Players.Count : 0;
                    string line = name + "    " + playerCount + "/" + lobby.MaxPlayers +
                        (code.Length > 0 ? "    KOD " + code : "");
                    string captured = code;
                    AddRow(line, captured);
                }
            }
            finally
            {
                _querying = false;
                if (_refreshBtn != null) _refreshBtn.interactable = true;
                if (_refreshLabel != null) _refreshLabel.text = "ODALARI YENILE";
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

        private void AddRow(string text, string code)
        {
            Button row = UIBuild.Btn(_listContent, "Row", text, UIBuild.ButtonBg, UIBuild.White, 24,
                () => JoinLobbyCode(code), out Text rowLabel);
            rowLabel.alignment = TextAnchor.MiddleLeft;
            rowLabel.rectTransform.offsetMin = new Vector2(18f, 4f);
            rowLabel.rectTransform.offsetMax = new Vector2(-18f, -4f);

            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 60f;
            element.preferredHeight = 60f;
            element.flexibleWidth = 1f;
            _rows.Add(row.gameObject);
        }

        private async void JoinLobbyCode(string code)
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || nb.Busy) return;
            if (string.IsNullOrWhiteSpace(code))
            {
                if (_statusText != null) _statusText.text = "Odada katilim kodu yok.";
                return;
            }
            await nb.JoinRelayAsync(code);
        }

        private void OnCopyClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || string.IsNullOrEmpty(nb.JoinCode)) return;
            GUIUtility.systemCopyBuffer = nb.JoinCode.ToUpperInvariant();
            if (_statusText != null) _statusText.text = "Kod kopyalandi: " + nb.JoinCode.ToUpperInvariant();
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
