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

        public Screen Current => _current;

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

            _menu.Root.gameObject.SetActive(false);
            _lobby.Root.gameObject.SetActive(false);
            _hud.Root.gameObject.SetActive(false);
            _results.Root.gameObject.SetActive(false);
            _settings.Root.gameObject.SetActive(false);

            _current = Screen.Menu;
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
        }

        private void AutoTransitions()
        {
            MatchDirector director = MatchDirector.Instance;
            if (director == null) return;

            NetBootstrap nb = NetBootstrap.Instance;
            if (nb == null || nb.Manager == null || !nb.Manager.IsListening) return;

            if (director.MatchOver.Value)
            {
                if (_current != Screen.Results) Show(Screen.Results);
                return;
            }

            if (director.MatchLive.Value && _current != Screen.Hud && _current != Screen.Settings)
            {
                Show(Screen.Hud);
            }
        }
    }
}
