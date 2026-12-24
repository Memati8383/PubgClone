using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>Owns the single overlay canvas and every screen built on it at runtime.</summary>
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        public enum Screen { Menu, Lobby, Hud, Settings, Results }

        private MainMenuPanel _menu;
        private LobbyPanel _lobby;
        private HudPanel _hud;
        private SettingsPanel _settings;
        private ResultsPanel _results;

        private Screen _current = Screen.Menu;
        private Screen _settingsReturn = Screen.Menu;
        private bool _built;

        private RectTransform _reconnectRoot;
        private Text _reconnectStatus;
        private bool _reconnecting;

        public Screen Current => _current;

        /// <summary>Test hook: keeps the automatic screen transitions from overriding a scripted screen.</summary>
        public bool AutoTransitionsPaused { get; set; }

        /// <summary>Test hook: opens the credits overlay inside the settings screen.</summary>
        public void OpenCreditsForShot()
        {
            if (_settings != null) _settings.OpenCreditsForShot();
        }

        /// <summary>Test hook: pins the HUD scoreboard visible regardless of Tab input.</summary>
        public void SetScoreboardForcedForShot(bool on)
        {
            if (_hud != null) _hud.SetScoreboardForced(on);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindAnyObjectByType<GameUI>() != null) return;
            var go = new GameObject("GameUI");
            go.AddComponent<GameUI>();
        }

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            DisposePanel(_menu);
            DisposePanel(_lobby);
            DisposePanel(_hud);
            DisposePanel(_settings);
            DisposePanel(_results);
        }

        private static void DisposePanel(UIPanel panel)
        {
            if (panel != null) panel.Dispose();
        }

        /// <summary>Builds the canvas, event system and panels. Safe to call more than once.</summary>
        public void Build()
        {
            InputHub.Load();
            if (_built) return;
            _built = true;

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.layer = 5;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();

            RectTransform root = (RectTransform)canvasGo.transform;

            _menu = new MainMenuPanel(this);
            _menu.Build(root);
            _lobby = new LobbyPanel(this);
            _lobby.Build(root);
            _hud = new HudPanel();
            _hud.Build(root);
            _results = new ResultsPanel(this);
            _results.Build(root);
            _settings = new SettingsPanel(this);
            _settings.Build(root);
            BuildReconnectOverlay(root);

            _menu.Root.gameObject.SetActive(false);
            _lobby.Root.gameObject.SetActive(false);
            _hud.Root.gameObject.SetActive(false);
            _results.Root.gameObject.SetActive(false);
            _settings.Root.gameObject.SetActive(false);

            _current = Screen.Menu;
            Show(Screen.Menu);
        }

        /// <summary>Connection-lost overlay: sits above every screen, never a Screen state.</summary>
        private void BuildReconnectOverlay(RectTransform root)
        {
            _reconnectRoot = UIBuild.Node("ReconnectOverlay", root);
            UIBuild.Stretch(_reconnectRoot);

            Image dim = UIBuild.Img("Dim", _reconnectRoot, UIBuild.ModalBg, true);
            UIBuild.Stretch(dim.rectTransform);

            Image card = UIBuild.Img("Card", _reconnectRoot, new Color(0.07f, 0.08f, 0.11f, 0.98f));
            UIBuild.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 320f));
            Transform c = card.transform;
            Vector2 top = new Vector2(0.5f, 1f);

            Text title = UIBuild.Label("Title", c, "BAĞLANTI KOPTU", 40, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, top, top, new Vector2(0f, -34f), new Vector2(540f, 56f));

            Image underline = UIBuild.Img("Underline", c, UIBuild.Accent);
            UIBuild.Place(underline.rectTransform, top, top, new Vector2(0f, -92f), new Vector2(220f, 5f));

            _reconnectStatus = UIBuild.Label("Status", c, "Sunucu baglantisi kesildi.", 24, UIBuild.Dim, TextAnchor.MiddleCenter);
            UIBuild.Place(_reconnectStatus.rectTransform, top, top, new Vector2(0f, -116f), new Vector2(540f, 68f));

            Button retry = UIBuild.Btn(c, "RetryBtn", "YENIDEN BAGLAN", UIBuild.Accent, UIBuild.Ink, 26,
                OnReconnectClicked, out _);
            UIBuild.Place(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-120f, 42f), new Vector2(270f, 68f));

            Button exit = UIBuild.Btn(c, "ExitBtn", "ÇIKIŞ", UIBuild.Danger, UIBuild.White, 26,
                OnReconnectExitClicked, out _);
            UIBuild.Place(exit.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(160f, 42f), new Vector2(220f, 68f));

            _reconnectRoot.gameObject.SetActive(false);
            _reconnectRoot.SetAsLastSibling();
        }

        private async void OnReconnectClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || _reconnecting) return;
            _reconnecting = true;
            if (_reconnectStatus != null) _reconnectStatus.text = "Yeniden bağlanılıyor...";
            bool ok = false;
            try
            {
                ok = await nb.ReconnectAsync();
            }
            finally
            {
                _reconnecting = false;
            }
            if (!ok && _reconnectStatus != null)
            {
                _reconnectStatus.text = string.IsNullOrEmpty(nb.Status) ? "Bağlanılamadı." : nb.Status;
            }
        }

        private void OnReconnectExitClicked()
        {
            NetBootstrap nb = NetBootstrap.Instance;
            if (nb != null) nb.Leave();
            if (_reconnectRoot != null) _reconnectRoot.gameObject.SetActive(false);
            Show(Screen.Menu);
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public void Show(Screen s)
        {
            if (!_built) Build();

            if (s == Screen.Settings && _current != Screen.Settings)
            {
                _settingsReturn = _current;
            }

            UIPanel next = PanelOf(s);
            if (next == null) return;
            if (s == _current && next.Root.gameObject.activeSelf) return;

            UIPanel prev = PanelOf(_current);
            if (prev != null && prev != next)
            {
                prev.OnHide();
                prev.Root.gameObject.SetActive(false);
            }

            // Returning to the menu drops the HUD state left over from the finished match.
            if (s == Screen.Menu)
            {
                if (_hud != null && _hud != prev) _hud.OnHide();
                HudSignals.SetPrompt(null);
            }

            next.Root.gameObject.SetActive(true);
            _current = s;
            next.OnShow();
        }

        internal void CloseSettings()
        {
            Screen back = _settingsReturn == Screen.Settings ? Screen.Menu : _settingsReturn;
            Show(back);
        }

        private UIPanel PanelOf(Screen s)
        {
            switch (s)
            {
                case Screen.Menu: return _menu;
                case Screen.Lobby: return _lobby;
                case Screen.Hud: return _hud;
                case Screen.Settings: return _settings;
                case Screen.Results: return _results;
                default: return null;
            }
        }

        private void Update()
        {
            if (!_built) return;

            AutoTransitions();

            UIPanel active = PanelOf(_current);
            if (active != null) active.Tick(Time.unscaledDeltaTime);

            TickReconnectOverlay();
        }

        private void TickReconnectOverlay()
        {
            if (_reconnectRoot == null) return;
            NetBootstrap nb = NetBootstrap.Instance;
            bool lost = nb != null && nb.ConnectionLost;
            if (_reconnectRoot.gameObject.activeSelf != lost) _reconnectRoot.gameObject.SetActive(lost);
            if (!lost || _reconnecting || _reconnectStatus == null) return;
            string status = string.IsNullOrEmpty(nb.Status) ? "Sunucu baglantisi kesildi." : nb.Status;
            if (!string.Equals(_reconnectStatus.text, status)) _reconnectStatus.text = status;
        }

        private void AutoTransitions()
        {
            if (AutoTransitionsPaused) return;
            MatchDirector director = MatchDirector.Instance;
            if (director == null || !director.IsSpawned) return;

            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || nb.Manager == null || !nb.Manager.IsListening) return;

            if (director.MatchOver.Value)
            {
                if (_current != Screen.Results) Show(Screen.Results);
                return;
            }

            // While the lobby is open the room screen owns the display; the HUD only takes over
            // once the plane starts. Settings always wins because the player opened it on purpose.
            if (director.MatchLive.Value && director.LobbyPhase.Value)
            {
                if (_current != Screen.Lobby && _current != Screen.Settings) Show(Screen.Lobby);
                return;
            }

            if (director.MatchLive.Value && _current != Screen.Hud && _current != Screen.Settings)
            {
                Show(Screen.Hud);
            }
        }
    }
}
