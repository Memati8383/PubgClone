using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>In-match HUD: alive/zone, vitals, weapon, meds, prompt, kill feed, toast, zone vignette.</summary>
    public class HudPanel : UIPanel
    {
        private const int FeedLineCount = 5;
        private const float FeedLife = 4f;
        private const float ToastLife = 2.5f;

        private static readonly Color SlotActive = UIBuild.AccentDim;
        private static readonly Color SlotInactive = new Color(1f, 1f, 1f, 0.04f);
        private static readonly Color VignetteColor = new Color(0.85f, 0.05f, 0.05f, 0.38f);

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
        private bool _vignetteOn;
        private MinimapPanel _minimap;

        private bool _subscribed;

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
            _minimap = MinimapPanel.Create(Root);
        }

        private void BuildVignette()
        {
            _vignette = new Image[4];

            Image top = UIBuild.Img("VignetteTop", Root, VignetteColor);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 120f);
            top.rectTransform.anchoredPosition = Vector2.zero;

            Image bottom = UIBuild.Img("VignetteBottom", Root, VignetteColor);
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.sizeDelta = new Vector2(0f, 120f);
            bottom.rectTransform.anchoredPosition = Vector2.zero;

            Image left = UIBuild.Img("VignetteLeft", Root, VignetteColor);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.sizeDelta = new Vector2(120f, 0f);
            left.rectTransform.anchoredPosition = Vector2.zero;

            Image right = UIBuild.Img("VignetteRight", Root, VignetteColor);
            right.rectTransform.anchorMin = new Vector2(1f, 0f);
            right.rectTransform.anchorMax = new Vector2(1f, 1f);
            right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.sizeDelta = new Vector2(120f, 0f);
            right.rectTransform.anchoredPosition = Vector2.zero;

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
            UIBuild.Place(block.rectTransform, Vector2.zero, Vector2.zero, new Vector2(32f, 32f), new Vector2(420f, 210f));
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

            _weaponText = UIBuild.Label("Weapon", t, "SILAH YOK", 30, UIBuild.White, TextAnchor.MiddleLeft, FontStyle.Bold);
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
            UIBuild.Place(holder, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(560f, 190f));
            Vector2 tr = new Vector2(1f, 1f);
            for (int i = 0; i < FeedLineCount; i++)
            {
                Text line = UIBuild.Label("Feed" + i, holder, "", 24, UIBuild.White, TextAnchor.MiddleRight);
                UIBuild.Place(line.rectTransform, tr, tr, new Vector2(0f, -i * 34f), new Vector2(560f, 32f));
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
                _subscribed = true;
            }

            for (int i = 0; i < FeedLineCount; i++)
            {
                _feedLines[i].text = "";
                _feedUntil[i] = 0f;
            }
            _toastOn = false;
            if (_toastRoot != null) _toastRoot.SetActive(false);
            OnPrompt(HudSignals.Prompt);
            SetVignette(false);
        }

        public override void OnHide()
        {
            Unsubscribe();
            for (int i = 0; i < FeedLineCount; i++) _feedLines[i].text = "";
            _toastOn = false;
            if (_toastRoot != null) _toastRoot.SetActive(false);
            if (_promptRoot != null) _promptRoot.SetActive(false);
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
                    _weaponText.text = "SILAH YOK";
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

            bool outside = zp != null && zp.IsSpawned && zp.IsOutside(p.transform.position);
            SetVignette(outside);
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
            _weaponText.text = "SILAH YOK";
            _ammoText.text = "-";
            _medsText.text = "BANDAJ 0   ILK YARDIM 0";
            _slotText[0].text = "1  -";
            _slotText[1].text = "2  -";
            _slotBg[0].color = SlotInactive;
            _slotBg[1].color = SlotInactive;
            SetVignette(false);
        }

        private void SetVignette(bool on)
        {
            if (on == _vignetteOn) return;
            _vignetteOn = on;
            for (int i = 0; i < _vignette.Length; i++) _vignette[i].enabled = on;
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
