using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>In-match HUD: alive/zone, vitals, weapon, meds, prompt, kill feed, toast, zone vignette.</summary>
    public class HudPanel : UIPanel
    {
        private const int FeedLineCount = 5;
        private const float FeedLife = 4f;
        private const float ToastLife = 2.5f;
        private const int ScoreRows = 20;
        private const float ScoreRowHeight = 17f;
        private const int PerfSamples = 30;
        private const float PerfInterval = 0.5f;
        private const float PerfObjInterval = 2f;
        private const string PerfPrefKey = "pubg.fps";

        private static readonly Color SlotActive = UIBuild.AccentDim;
        private static readonly Color SlotInactive = new Color(1f, 1f, 1f, 0.04f);
        private static readonly Color VignetteColor = new Color(0.20f, 0.45f, 1.0f, 0.40f);
        private static readonly Color ZoneTintColor = new Color(0.15f, 0.35f, 0.95f, 0.10f);

        private Text _aliveText;
        private Text _zoneText;

        private Image _hpFill;
        private Text _hpText;
        private Text _armorText;
        private Text _weaponText;
        private Text _ammoText;

        private Text _medsText;
        private readonly Image[] _slotBg = new Image[2];
        private readonly Text[] _slotText = new Text[2];

        private readonly Text[] _feedLines = new Text[FeedLineCount];
        private readonly float[] _feedUntil = new float[FeedLineCount];

        private GameObject _promptRoot;
        private Text _promptText;
        private GameObject _toastRoot;
        private Text _toastText;
        private float _toastUntil;
        private bool _toastOn;

        private Image[] _vignette;
        private Image _zoneTint;
        private bool _vignetteOn;
        private MinimapPanel _minimap;
        private GameObject _scopeRoot;

        private GameObject _perfRoot;
        private Text _perfFpsText;
        private Text _perfMsText;
        private Text _perfObjText;
        private bool _perfOn = true;
        private readonly float[] _frameDts = new float[PerfSamples];
        private int _frameIdx;
        private int _frameCount;
        private float _perfNextPush;
        private float _perfNextObj;

        private GameObject _scoreRoot;
        private readonly GameObject[] _scoreRows = new GameObject[ScoreRows];
        private readonly Image[] _scoreRowBg = new Image[ScoreRows];
        private readonly Text[] _scoreName = new Text[ScoreRows];
        private readonly Text[] _scoreKills = new Text[ScoreRows];
        private readonly Text[] _scoreHealth = new Text[ScoreRows];
        private readonly Text[] _scoreTag = new Text[ScoreRows];
        private bool _scoreVisible;
        private bool _scoreForced;

        private bool _subscribed;

        // Combat feedback: damage direction chevron and hit marker cross.
        private Image _dmgArrow;
        private float _dmgUntil;
        private float _dmgAngle;
        private GameObject _hitRoot;
        private Image[] _hitBars;
        private float _hitUntil;
        private float _hitHead;

        public override void Build(RectTransform parent)
        {
            Root = UIBuild.Node("HudPanel", parent);
            UIBuild.Stretch(Root);

            BuildVignette();
            MobileControls.Create(Root);
            BuildTopCenter();
            BuildVitals();
            BuildGear();
            BuildKillFeed();
            BuildPromptAndToast();
            BuildPerfPanel();
            BuildScoreboard();
            _minimap = MinimapPanel.Create(Root);
            BuildScopeCrosshair();
            BuildCombatFx();
        }

        private void BuildCombatFx()
        {
            // Damage direction chevron: a red bar orbiting the screen centre toward the attacker.
            var arrow = UIBuild.Img("DamageArrow", Root, new Color(0.95f, 0.15f, 0.12f, 0.9f));
            arrow.sprite = UIBuild.RoundedSprite;
            arrow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.sizeDelta = new Vector2(180f, 16f);
            arrow.rectTransform.anchoredPosition = new Vector2(0f, 250f);
            arrow.raycastTarget = false;
            arrow.enabled = false;
            _dmgArrow = arrow;

            // Hit marker: four short diagonal bars forming an X at the crosshair.
            var hit = UIBuild.Node("HitMarker", Root);
            UIBuild.Place(hit, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            _hitRoot = hit.gameObject;
            _hitBars = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var bar = UIBuild.Img("HitBar" + i, hit, Color.white);
                bar.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                bar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                bar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bar.rectTransform.sizeDelta = new Vector2(3f, 18f);
                float sx = (i % 2 == 0) ? 1f : -1f;
                float sy = (i < 2) ? 1f : -1f;
                bar.rectTransform.anchoredPosition = new Vector2(sx * 14f, sy * 14f);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sx * sy * -45f);
                bar.raycastTarget = false;
                _hitBars[i] = bar;
            }
            _hitRoot.SetActive(false);
        }

        private void OnDamageFrom(float angleDeg)
        {
            if (float.IsNaN(angleDeg) || _dmgArrow == null) return;
            _dmgAngle = angleDeg;
            _dmgUntil = Time.unscaledTime + 1.1f;
            _dmgArrow.enabled = true;
        }

        private void OnHitMarker(bool headshot)
        {
            if (_hitRoot == null) return;
            _hitUntil = Time.unscaledTime + 0.14f;
            _hitHead = headshot ? 1f : 0f;
            _hitRoot.SetActive(true);
            Color c = headshot ? new Color(0.95f, 0.3f, 0.2f, 1f) : Color.white;
            for (int i = 0; i < _hitBars.Length; i++) _hitBars[i].color = c;
        }

        private void BuildScopeCrosshair()
        {
            RectTransform root = UIBuild.Node("ScopeCrosshair", Root);
            UIBuild.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            _scopeRoot = root.gameObject;

            Color ink = new Color(0f, 0f, 0f, 0.9f);
            AddScopeTick(root, "Left", new Vector2(-26f, 0f), new Vector2(28f, 2f), ink);
            AddScopeTick(root, "Right", new Vector2(26f, 0f), new Vector2(28f, 2f), ink);
            AddScopeTick(root, "Top", new Vector2(0f, 26f), new Vector2(2f, 28f), ink);
            AddScopeTick(root, "Bottom", new Vector2(0f, -26f), new Vector2(2f, 28f), ink);
            AddScopeTick(root, "Dot", Vector2.zero, new Vector2(3f, 3f), ink);

            _scopeRoot.SetActive(false);
        }

        private static void AddScopeTick(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            Image img = UIBuild.Img(name, parent, color);
            UIBuild.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        private void SetScopeVisible(bool on)
        {
            if (_scopeRoot != null && _scopeRoot.activeSelf != on) _scopeRoot.SetActive(on);
        }

        private void BuildPerfPanel()
        {
            Image panel = UIBuild.Img("PerfPanel", Root, UIBuild.PanelBg);
            // Top-left, tucked beside the minimap: clear of the right button column.
            UIBuild.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(272f, -20f), new Vector2(168f, 84f));
            _perfRoot = panel.gameObject;
            Transform t = panel.transform;
            Vector2 tl = new Vector2(0f, 1f);

            _perfFpsText = UIBuild.Label("PerfFps", t, "FPS: --", 18, UIBuild.White, TextAnchor.MiddleLeft);
            UIBuild.Place(_perfFpsText.rectTransform, tl, tl, new Vector2(12f, -6f), new Vector2(144f, 22f));
            _perfMsText = UIBuild.Label("PerfMs", t, "MS: --", 18, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(_perfMsText.rectTransform, tl, tl, new Vector2(12f, -30f), new Vector2(144f, 22f));
            _perfObjText = UIBuild.Label("PerfObj", t, "OBJ: --", 18, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(_perfObjText.rectTransform, tl, tl, new Vector2(12f, -54f), new Vector2(144f, 22f));
        }

        private void SetPerfEnabled(bool on, bool persist)
        {
            _perfOn = on;
            if (_perfRoot != null && _perfRoot.activeSelf != on) _perfRoot.SetActive(on);
            if (persist) PlayerPrefs.SetInt(PerfPrefKey, on ? 1 : 0);
        }

        private void TickPerf(float dt)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) SetPerfEnabled(!_perfOn, true);

            if (!_perfOn) return;

            _frameDts[_frameIdx] = Mathf.Clamp(dt, 0.0005f, 1f);
            _frameIdx = (_frameIdx + 1) % PerfSamples;
            if (_frameCount < PerfSamples) _frameCount++;

            float now = Time.unscaledTime;
            if (now < _perfNextPush) return;
            _perfNextPush = now + PerfInterval;

            if (_frameCount > 0)
            {
                float sum = 0f;
                for (int i = 0; i < _frameCount; i++) sum += _frameDts[i];
                float avg = sum / _frameCount;
                float ms = avg * 1000f;
                int fps = Mathf.RoundToInt(1f / avg);
                _perfFpsText.text = "FPS: " + fps;
                _perfMsText.text = "MS: " + ms.ToString("0.0", CultureInfo.InvariantCulture);
                _perfMsText.color = ms > 33f ? UIBuild.Danger : (ms > 20f ? UIBuild.Accent : UIBuild.Dim);
            }

            if (now >= _perfNextObj)
            {
                _perfNextObj = now + PerfObjInterval;
                int count = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Length;
                _perfObjText.text = "OBJ: " + count;
            }
        }

        private void BuildScoreboard()
        {
            Image panel = UIBuild.Img("Scoreboard", Root, new Color(0.02f, 0.02f, 0.03f, 0.86f));
            UIBuild.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(520f, 420f));
            _scoreRoot = panel.gameObject;
            Transform t = panel.transform;
            Vector2 tl = new Vector2(0f, 1f);

            Text title = UIBuild.Label("ScoreTitle", t, "SKORBORD", 16, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(title.rectTransform, tl, tl, new Vector2(14f, -8f), new Vector2(220f, 20f));

            Text headName = UIBuild.Label("HeadName", t, "OYUNCU", 13, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(headName.rectTransform, tl, tl, new Vector2(14f, -34f), new Vector2(286f, 18f));
            Text headKills = UIBuild.Label("HeadKills", t, "KILL", 13, UIBuild.Dim, TextAnchor.MiddleRight);
            UIBuild.Place(headKills.rectTransform, tl, tl, new Vector2(306f, -34f), new Vector2(60f, 18f));
            Text headHp = UIBuild.Label("HeadHp", t, "CAN", 13, UIBuild.Dim, TextAnchor.MiddleRight);
            UIBuild.Place(headHp.rectTransform, tl, tl, new Vector2(382f, -34f), new Vector2(70f, 18f));
            Text headTag = UIBuild.Label("HeadTag", t, "TIP", 13, UIBuild.Dim, TextAnchor.MiddleCenter);
            UIBuild.Place(headTag.rectTransform, tl, tl, new Vector2(456f, -34f), new Vector2(50f, 18f));

            for (int i = 0; i < ScoreRows; i++)
            {
                Image row = UIBuild.Img("ScoreRow" + i, t, new Color(1f, 1f, 1f, 0f));
                UIBuild.Place(row.rectTransform, tl, tl, new Vector2(10f, -56f - i * ScoreRowHeight), new Vector2(500f, 16f));
                _scoreRows[i] = row.gameObject;
                _scoreRowBg[i] = row;

                _scoreName[i] = UIBuild.Label("Name", row.transform, "", 14, UIBuild.White, TextAnchor.MiddleLeft);
                UIBuild.Place(_scoreName[i].rectTransform, tl, tl, new Vector2(4f, 0f), new Vector2(286f, 16f));
                _scoreKills[i] = UIBuild.Label("Kills", row.transform, "", 14, UIBuild.White, TextAnchor.MiddleRight);
                UIBuild.Place(_scoreKills[i].rectTransform, tl, tl, new Vector2(296f, 0f), new Vector2(60f, 16f));
                _scoreHealth[i] = UIBuild.Label("Health", row.transform, "", 14, UIBuild.White, TextAnchor.MiddleRight);
                UIBuild.Place(_scoreHealth[i].rectTransform, tl, tl, new Vector2(372f, 0f), new Vector2(70f, 16f));
                _scoreTag[i] = UIBuild.Label("Tag", row.transform, "", 14, UIBuild.Dim, TextAnchor.MiddleCenter);
                UIBuild.Place(_scoreTag[i].rectTransform, tl, tl, new Vector2(446f, 0f), new Vector2(50f, 16f));

                row.gameObject.SetActive(false);
            }
            _scoreRoot.SetActive(false);
        }

        private void BuildVignette()
        {
            _vignette = new Image[4];

            Image top = UIBuild.Img("VignetteTop", Root, VignetteColor);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 170f);
            top.rectTransform.anchoredPosition = Vector2.zero;

            Image bottom = UIBuild.Img("VignetteBottom", Root, VignetteColor);
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.sizeDelta = new Vector2(0f, 170f);
            bottom.rectTransform.anchoredPosition = Vector2.zero;

            Image left = UIBuild.Img("VignetteLeft", Root, VignetteColor);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.sizeDelta = new Vector2(170f, 0f);
            left.rectTransform.anchoredPosition = Vector2.zero;

            Image right = UIBuild.Img("VignetteRight", Root, VignetteColor);
            right.rectTransform.anchorMin = new Vector2(1f, 0f);
            right.rectTransform.anchorMax = new Vector2(1f, 1f);
            right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.sizeDelta = new Vector2(170f, 0f);
            right.rectTransform.anchoredPosition = Vector2.zero;

            // Full-screen blue wash behind the edges: pulses while the blue zone is hurting us.
            Image tint = UIBuild.Img("ZoneTint", Root, ZoneTintColor);
            tint.rectTransform.anchorMin = Vector2.zero;
            tint.rectTransform.anchorMax = Vector2.one;
            tint.rectTransform.offsetMin = Vector2.zero;
            tint.rectTransform.offsetMax = Vector2.zero;
            tint.raycastTarget = false;
            tint.enabled = false;
            _zoneTint = tint;

            _vignette[0] = top;
            _vignette[1] = bottom;
            _vignette[2] = left;
            _vignette[3] = right;
            for (int i = 0; i < _vignette.Length; i++) _vignette[i].enabled = false;
        }

        private void BuildTopCenter()
        {
            Vector2 top = new Vector2(0.5f, 1f);
            _aliveText = UIBuild.PillLabel(Root, "AlivePill", "KALAN  0", 36, UIBuild.White,
                top, top, new Vector2(0f, -20f), new Vector2(340f, 60f), UIBuild.PanelBg);
            _zoneText = UIBuild.PillLabel(Root, "ZonePill", "", 26, UIBuild.White,
                top, top, new Vector2(0f, -88f), new Vector2(620f, 48f), UIBuild.PanelBg, false);
        }

        private void BuildVitals()
        {
            Image block = UIBuild.Img("PlayerBlock", Root, UIBuild.PanelBg);
            UIBuild.Place(block.rectTransform, Vector2.zero, Vector2.zero, new Vector2(300f, 26f), new Vector2(400f, 150f));
            Transform t = block.transform;
            Vector2 tl = new Vector2(0f, 1f);

            Image hpBack = UIBuild.Img("HpBack", t, new Color(1f, 1f, 1f, 0.14f));
            UIBuild.Place(hpBack.rectTransform, tl, tl, new Vector2(16f, -16f), new Vector2(388f, 28f));

            _hpFill = UIBuild.Img("HpFill", hpBack.transform, UIBuild.Accent);
            _hpFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hpFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _hpFill.rectTransform.offsetMin = Vector2.zero;
            _hpFill.rectTransform.offsetMax = Vector2.zero;

            _hpText = UIBuild.Label("HpText", hpBack.transform, "100", 20, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(_hpText.rectTransform);

            _armorText = UIBuild.Label("Armor", t, "KASK -   YELEK -", 22, UIBuild.Dim, TextAnchor.MiddleLeft);
            UIBuild.Place(_armorText.rectTransform, tl, tl, new Vector2(16f, -54f), new Vector2(388f, 30f));

            _weaponText = UIBuild.Label("Weapon", t, "SİLAH YOK", 30, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(_weaponText.rectTransform, tl, tl, new Vector2(16f, -92f), new Vector2(388f, 40f));

            _ammoText = UIBuild.Label("Ammo", t, "-", 26, UIBuild.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(_ammoText.rectTransform, tl, tl, new Vector2(16f, -136f), new Vector2(388f, 34f));
        }

        private void BuildGear()
        {
            Image block = UIBuild.Img("GearBlock", Root, UIBuild.PanelBg);
            UIBuild.Place(block.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-410f, 34f), new Vector2(430f, 152f));
            Transform t = block.transform;
            Vector2 tl = new Vector2(0f, 1f);

            _medsText = UIBuild.Label("Meds", t, "BANDAJ 0   ILK YARDIM 0", 24, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIBuild.Place(_medsText.rectTransform, tl, tl, new Vector2(16f, -12f), new Vector2(398f, 32f));

            for (int i = 0; i < 2; i++)
            {
                Image row = UIBuild.Img("Slot" + i, t, SlotInactive);
                UIBuild.Place(row.rectTransform, tl, tl, new Vector2(16f, -52f - i * 44f), new Vector2(398f, 38f));
                _slotBg[i] = row;
                _slotText[i] = UIBuild.Label("SlotLabel" + i, row.transform, (i + 1) + "  -", 24, UIBuild.White, TextAnchor.MiddleLeft);
                UIBuild.Stretch(_slotText[i].rectTransform, 12f, 0f, 12f, 0f);
            }
        }

        private void BuildKillFeed()
        {
            RectTransform holder = UIBuild.Node("KillFeed", Root);
            UIBuild.Place(holder, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -270f), new Vector2(560f, 190f));
            Vector2 tl = new Vector2(0f, 1f);
            for (int i = 0; i < FeedLineCount; i++)
            {
                Text line = UIBuild.Label("Feed" + i, holder, "", 22, UIBuild.White, TextAnchor.MiddleLeft);
                UIBuild.Place(line.rectTransform, tl, tl, new Vector2(0f, -i * 32f), new Vector2(560f, 30f));
                _feedLines[i] = line;
                _feedUntil[i] = 0f;
            }
        }

        private void BuildPromptAndToast()
        {
            Image prompt = UIBuild.Img("Prompt", Root, UIBuild.PanelBg);
            UIBuild.Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -140f), new Vector2(640f, 54f));
            _promptRoot = prompt.gameObject;
            _promptText = UIBuild.Label("PromptText", prompt.transform, "", 26, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(_promptText.rectTransform, 12f, 2f, 12f, 2f);
            _promptRoot.SetActive(false);

            Image toast = UIBuild.Img("Toast", Root, UIBuild.PanelBg);
            UIBuild.Place(toast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(760f, 52f));
            _toastRoot = toast.gameObject;
            _toastText = UIBuild.Label("ToastText", toast.transform, "", 26, UIBuild.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuild.Stretch(_toastText.rectTransform, 12f, 2f, 12f, 2f);
            _toastRoot.SetActive(false);
        }

        public override void OnShow()
        {
            if (!_subscribed)
            {
                HudSignals.PromptChanged += OnPrompt;
                HudSignals.Toast += OnToast;
                HudSignals.KillFeed += OnKillFeed;
                HudSignals.DamageFrom += OnDamageFrom;
                HudSignals.HitMarker += OnHitMarker;
                _subscribed = true;
            }

            for (int i = 0; i < FeedLineCount; i++)
            {
                _feedLines[i].text = "";
                _feedUntil[i] = 0f;
            }
            _toastOn = false;
            if (_toastRoot != null) _toastRoot.SetActive(false);
            _scoreVisible = false;
            _scoreForced = false;
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
            _frameIdx = 0;
            _frameCount = 0;
            _perfNextPush = 0f;
            _perfNextObj = 0f;
            _perfFpsText.text = "FPS: --";
            _perfMsText.text = "MS: --";
            _perfMsText.color = UIBuild.Dim;
            _perfObjText.text = "OBJ: --";
            SetPerfEnabled(PlayerPrefs.GetInt(PerfPrefKey, 1) == 1, false);
            if (_minimap != null) _minimap.SetVisible(true);
            SetScopeVisible(false);
            OnPrompt(HudSignals.Prompt);
            SetVignette(false);
        }

        public override void OnHide()
        {
            Unsubscribe();
            if (_minimap != null) _minimap.SetVisible(false);
            for (int i = 0; i < FeedLineCount; i++) _feedLines[i].text = "";
            _toastOn = false;
            if (_toastRoot != null) _toastRoot.SetActive(false);
            if (_promptRoot != null) _promptRoot.SetActive(false);
            _scoreVisible = false;
            _scoreForced = false;
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
            ClearPlayerReadout();
            SetVignette(false);
        }

        public override void Dispose()
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            HudSignals.PromptChanged -= OnPrompt;
            HudSignals.Toast -= OnToast;
            HudSignals.KillFeed -= OnKillFeed;
            HudSignals.DamageFrom -= OnDamageFrom;
            HudSignals.HitMarker -= OnHitMarker;
            _subscribed = false;
        }

        private void OnPrompt(string text)
        {
            if (_promptRoot == null) return;
            bool show = !string.IsNullOrEmpty(text);
            _promptText.text = show ? text : "";
            if (_promptRoot.activeSelf != show) _promptRoot.SetActive(show);
        }

        private void OnToast(string text)
        {
            if (_toastRoot == null || string.IsNullOrEmpty(text)) return;
            _toastText.text = text;
            _toastUntil = Time.unscaledTime + ToastLife;
            _toastOn = true;
            if (!_toastRoot.activeSelf) _toastRoot.SetActive(true);
        }

        private void OnKillFeed(int killerId, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = FeedLineCount - 1; i > 0; i--)
            {
                _feedLines[i].text = _feedLines[i - 1].text;
                _feedUntil[i] = _feedUntil[i - 1];
            }
            _feedLines[0].text = text;
            _feedUntil[0] = Time.unscaledTime + FeedLife;
        }

        public override void Tick(float dt)
        {
            TickPerf(dt);
            TickScoreboard();
            float now = Time.unscaledTime;

            for (int i = 0; i < FeedLineCount; i++)
            {
                if (_feedLines[i].text.Length > 0 && now >= _feedUntil[i]) _feedLines[i].text = "";
            }

            if (_toastOn && now >= _toastUntil)
            {
                _toastOn = false;
                if (_toastRoot != null) _toastRoot.SetActive(false);
            }

            MatchDirector d = MatchDirector.Instance;
            if (d == null || !d.IsSpawned) return;

            _aliveText.text = "KALAN  " + d.AliveCount.Value;

            if (d.LobbyPhase.Value)
            {
                int humans = d.LobbyHumans.Value;
                float left = d.LobbyCountdown.Value;
                string wait = "OYUNCULAR BEKLENİYOR  " + humans + "/" + GameInfo.MaxPlayers;
                if (left > 0.01f) wait += "   •   UÇAĞA " + Mathf.CeilToInt(left) + " sn";
                _zoneText.text = wait;
                _zoneText.color = UIBuild.Accent;
                _aliveText.text = "KALAN  " + d.Players.Count;
                return;
            }
            ZoneController zp = ZoneController.Instance;
            if (zp != null && zp.IsSpawned)
            {
                int phase = zp.Phase.Value;
                string phaseName = phase < 0 ? "HAZIRLIK" : "FAZ " + (phase + 1);
                bool shrinking = zp.Shrinking.Value;
                string suffix = shrinking ? "   ALAN DARALIYOR" : "   SONRAKI ALAN";
                _zoneText.text = phaseName + "   " + FormatTime(zp.PhaseTimeLeft.Value) + suffix;
                _zoneText.color = shrinking ? new Color(1f, 0.45f, 0.35f, 1f) : UIBuild.White;
            }

            PlayerNet p = d.LocalPlayer;
            if (p == null)
            {
                ClearPlayerReadout();
                return;
            }

            float hp = Mathf.Clamp(p.Health.Value, 0f, PlayerNet.MaxHealth);
            float pct = Mathf.Clamp01(hp / PlayerNet.MaxHealth);
            _hpFill.rectTransform.anchorMax = new Vector2(pct, 1f);
            _hpFill.rectTransform.offsetMin = Vector2.zero;
            _hpFill.rectTransform.offsetMax = Vector2.zero;
            _hpFill.color = pct <= 0.3f ? UIBuild.Danger : UIBuild.Accent;
            _hpText.text = Mathf.CeilToInt(hp).ToString();

            _armorText.text = "KASK " + TierText(p.HelmetTier.Value) + "   YELEK " + TierText(p.VestTier.Value);

            PlayerInventory inv = p.Inventory;
            if (inv != null)
            {
                ushort weaponId = inv.ActiveWeaponId;
                ItemDef def = weaponId != ItemIds.None ? Items.Get(weaponId) : null;
                if (def == null)
                {
                    _weaponText.text = "SİLAH YOK";
                    _ammoText.text = "-";
                }
                else
                {
                    _weaponText.text = def.Name;
                    _ammoText.text = inv.ActiveMag + " / " + inv.AmmoFor(def.AmmoId);
                }

                UpdateSlot(0, inv.Weapon0.Value, inv.Mag0.Value, inv.ActiveSlot.Value == 0);
                UpdateSlot(1, inv.Weapon1.Value, inv.Mag1.Value, inv.ActiveSlot.Value == 1);

                _medsText.text = "BANDAJ " + inv.Bandages.Value + "   ILK YARDIM " + inv.FirstAids.Value;
            }

            bool scope = p.Cam != null && p.Cam.FirstPerson && p.Cam.IsAiming
                && inv != null && inv.ActiveWeaponId == ItemIds.Bolt98;
            SetScopeVisible(scope);

            // Combat feedback timers
            if (_dmgArrow != null && _dmgArrow.enabled)
            {
                float left = _dmgUntil - Time.unscaledTime;
                if (left <= 0f) _dmgArrow.enabled = false;
                else
                {
                    float rad = _dmgAngle * Mathf.Deg2Rad;
                    // 0 deg = front (up), positive = right
                    Vector2 dirv = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
                    _dmgArrow.rectTransform.anchoredPosition = dirv * 250f;
                    _dmgArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_dmgAngle);
                    Color c = new Color(0.95f, 0.15f, 0.12f, Mathf.Clamp01(left / 0.5f) * 0.9f);
                    _dmgArrow.color = c;
                }
            }
            if (_hitRoot != null && _hitRoot.activeSelf)
            {
                if (Time.unscaledTime >= _hitUntil) _hitRoot.SetActive(false);
                else
                {
                    float a = Mathf.Clamp01((_hitUntil - Time.unscaledTime) / 0.14f);
                    for (int i = 0; i < _hitBars.Length; i++)
                    {
                        Color c = _hitBars[i].color;
                        c.a = a;
                        _hitBars[i].color = c;
                    }
                }
            }

            bool outside = zp != null && zp.IsSpawned && zp.IsOutside(p.transform.position);
            bool zoneHurting = outside && zp.Phase.Value >= 0 && p.IsAlive;
            SetVignette(zoneHurting);
            if (zoneHurting)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.6f);
                Color edge = VignetteColor;
                edge.a = 0.24f + 0.28f * pulse;
                for (int i = 0; i < _vignette.Length; i++) _vignette[i].color = edge;
                if (_zoneTint != null)
                {
                    Color tint = ZoneTintColor;
                    tint.a = 0.06f + 0.09f * pulse;
                    _zoneTint.color = tint;
                }
            }
        }

        /// <summary>Test hook: pins the scoreboard open (or closed) without a physical Tab key.</summary>
        public void SetScoreboardForced(bool on)
        {
            _scoreForced = on;
            if (on)
            {
                _scoreVisible = true;
                if (_scoreRoot != null && !_scoreRoot.activeSelf) _scoreRoot.SetActive(true);
            }
        }

        private void TickScoreboard()
        {
            Keyboard kb = Keyboard.current;
            bool show = _scoreForced || (kb != null && kb.tabKey.isPressed);
            if (show != _scoreVisible)
            {
                _scoreVisible = show;
                if (_scoreRoot != null && _scoreRoot.activeSelf != show) _scoreRoot.SetActive(show);
            }
            if (!show) return;

            MatchDirector d = MatchDirector.Instance;
            int count = 0;
            if (d != null)
            {
                var players = d.Players;
                for (int i = 0; i < players.Count && count < ScoreRows; i++)
                {
                    PlayerNet p = players[i];
                    if (p == null) continue;
                    FillScoreRow(count, p, d);
                    count++;
                }
            }
            for (int i = count; i < ScoreRows; i++)
            {
                if (_scoreRows[i] != null && _scoreRows[i].activeSelf) _scoreRows[i].SetActive(false);
            }
        }

        private void FillScoreRow(int row, PlayerNet p, MatchDirector d)
        {
            GameObject go = _scoreRows[row];
            if (go == null) return;
            if (!go.activeSelf) go.SetActive(true);

            bool self = d != null && d.LocalPlayer == p;
            bool bot = p.IsBot.Value;
            string name = p.Nameplate.Value.ToString();
            if (string.IsNullOrEmpty(name)) name = bot ? "Bot" : "Oyuncu";

            _scoreName[row].text = name;
            _scoreKills[row].text = p.Kills.Value.ToString();
            _scoreHealth[row].text = Mathf.CeilToInt(Mathf.Max(0f, p.Health.Value)).ToString();
            _scoreTag[row].text = bot ? "BOT" : "";

            Color c = self ? UIBuild.Accent : (p.IsAlive ? UIBuild.White : new Color(1f, 1f, 1f, 0.35f));
            _scoreName[row].color = c;
            _scoreKills[row].color = c;
            _scoreHealth[row].color = p.IsAlive ? c : UIBuild.Danger;
            _scoreTag[row].color = bot ? UIBuild.Dim : c;
            _scoreRowBg[row].color = self ? new Color(0.95f, 0.62f, 0.15f, 0.18f) : new Color(1f, 1f, 1f, 0f);
        }

        private void UpdateSlot(int slot, ushort weaponId, int mag, bool active)
        {
            ItemDef def = weaponId != ItemIds.None ? Items.Get(weaponId) : null;
            _slotText[slot].text = (slot + 1) + "  " + (def != null ? def.Name + "    " + mag : "-");
            _slotBg[slot].color = active ? SlotActive : SlotInactive;
        }

        private void ClearPlayerReadout()
        {
            _hpFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hpFill.rectTransform.offsetMin = Vector2.zero;
            _hpFill.rectTransform.offsetMax = Vector2.zero;
            _hpText.text = "0";
            _armorText.text = "KASK -   YELEK -";
            _weaponText.text = "SİLAH YOK";
            _ammoText.text = "-";
            _medsText.text = "BANDAJ 0   ILK YARDIM 0";
            _slotText[0].text = "1  -";
            _slotText[1].text = "2  -";
            _slotBg[0].color = SlotInactive;
            _slotBg[1].color = SlotInactive;
            SetScopeVisible(false);
            SetVignette(false);
        }

        private void SetVignette(bool on)
        {
            if (on == _vignetteOn) return;
            _vignetteOn = on;
            for (int i = 0; i < _vignette.Length; i++) _vignette[i].enabled = on;
            if (_zoneTint != null) _zoneTint.enabled = on;
        }

        private static string TierText(ArmorTier tier)
        {
            switch (tier)
            {
                case ArmorTier.L1: return "L1";
                case ArmorTier.L2: return "L2";
                case ArmorTier.L3: return "L3";
                default: return "-";
            }
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int m = total / 60;
            int s = total % 60;
            return (m < 10 ? "0" : "") + m + ":" + (s < 10 ? "0" : "") + s;
        }
    }
}
