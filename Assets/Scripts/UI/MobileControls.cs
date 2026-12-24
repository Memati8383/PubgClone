using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// Touch HUD: virtual stick, look pad and action buttons. Every pointer handler tracks its own
    /// pointerId so stick, look and buttons work as separate fingers at the same time.
    /// Action indices match InputHub: 0 Fire, 1 Ads, 2 Sprint, 3 Crouch, 4 Jump, 5 Reload, 6 Interact, 7 SwitchView.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        private const float StickSize = 220f;
        private const float StickTravel = 62f;
        private const float FireSize = 170f;
        private const float ButtonSize = 110f;

        private TouchStick _stick;
        private TouchLookPad _look;
        private readonly List<HoldButton> _holds = new List<HoldButton>();

        public static MobileControls Create(RectTransform parent)
        {
            RectTransform root = UIBuild.Node("MobileControls", parent);
            UIBuild.Stretch(root);
            var controls = root.gameObject.AddComponent<MobileControls>();
            controls.BuildWidgets(root);
            return controls;
        }

        private void BuildWidgets(RectTransform root)
        {
            // Bottom layer: right-half look pad. Buttons below sit on higher sibling indices and win raycasts.
            RectTransform padRt = UIBuild.Node("LookPad", root);
            padRt.anchorMin = new Vector2(0.45f, 0f);
            padRt.anchorMax = new Vector2(1f, 1f);
            padRt.pivot = new Vector2(0.5f, 0.5f);
            padRt.offsetMin = Vector2.zero;
            padRt.offsetMax = Vector2.zero;
            var padImg = padRt.gameObject.AddComponent<Image>();
            padImg.color = new Color(0f, 0f, 0f, 0.02f);
            padImg.raycastTarget = true;
            _look = padRt.gameObject.AddComponent<TouchLookPad>();

            // Side cluster: two columns on the right, anchored bottom-right.
            Vector2 br = new Vector2(1f, 0f);
            const float colA = -60f;
            const float colB = -190f;
            const float row0 = 840f;
            const float row1 = 710f;
            const float row2 = 580f;
            const float row3 = 450f;
            Vector2 btn = new Vector2(ButtonSize, ButtonSize);

            MakeHold(root, "AdsButton", "NISAN", 1,
                UIBuild.Place(UIBuild.Node("AdsButton", root), br, br, new Vector2(colB, row0), btn), UIBuild.ButtonBg, UIBuild.White);

            MakeTap(root, "ViewButton", "BAKIS", () => InputHub.Press(7),
                UIBuild.Place(UIBuild.Node("ViewButton", root), br, br, new Vector2(colA, row0), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "JumpButton", "ZIPLA", () => InputHub.Press(4),
                UIBuild.Place(UIBuild.Node("JumpButton", root), br, br, new Vector2(colA, row1), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "ReloadButton", "SARJ", () => InputHub.Press(5),
                UIBuild.Place(UIBuild.Node("ReloadButton", root), br, br, new Vector2(colB, row1), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "InteractButton", "AL", () => InputHub.Press(6),
                UIBuild.Place(UIBuild.Node("InteractButton", root), br, br, new Vector2(colA, row2), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "HealButton", "SIFA", () => { InputHub.HealPressed = true; },
                UIBuild.Place(UIBuild.Node("HealButton", root), br, br, new Vector2(colB, row2), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "SwitchButton", "SILAH", SwitchWeapon,
                UIBuild.Place(UIBuild.Node("SwitchButton", root), br, br, new Vector2(colA, row3), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "GrenadeButton", "BOMBA", () => InputHub.Press(11),
                UIBuild.Place(UIBuild.Node("GrenadeButton", root), br, br, new Vector2(colB, row3), btn), UIBuild.ButtonBg, UIBuild.White);

            // Left cluster: stance and lean, above the stick so the thumb can reach both.
            Vector2 bl = new Vector2(0f, 0f);
            MakeHold(root, "CrouchButton", "COMEL", 3,
                UIBuild.Place(UIBuild.Node("CrouchButton", root), bl, bl, new Vector2(70f, 372f), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeTap(root, "ProneButton", "YAT", () => InputHub.Press(8),
                UIBuild.Place(UIBuild.Node("ProneButton", root), bl, bl, new Vector2(196f, 372f), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeHold(root, "LeanLeftButton", "SOL", 9,
                UIBuild.Place(UIBuild.Node("LeanLeftButton", root), bl, bl, new Vector2(70f, 498f), btn), UIBuild.ButtonBg, UIBuild.White);
            MakeHold(root, "LeanRightButton", "SAG", 10,
                UIBuild.Place(UIBuild.Node("LeanRightButton", root), bl, bl, new Vector2(196f, 498f), btn), UIBuild.ButtonBg, UIBuild.White);

            // Top layer: fire button, then the stick above everything.
            Vector2 fireSize = new Vector2(FireSize, FireSize);
            MakeHold(root, "FireButton", "ATES", 0,
                UIBuild.Place(UIBuild.Node("FireButton", root), br, br, new Vector2(-60f, 90f), fireSize),
                new Color(0.95f, 0.62f, 0.15f, 0.85f), UIBuild.Ink);

            RectTransform stickRt = UIBuild.Node("Joystick", root);
            UIBuild.Place(stickRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(70f, 70f), new Vector2(StickSize, StickSize));
            var stickImg = stickRt.gameObject.AddComponent<Image>();
            stickImg.color = new Color(0f, 0f, 0f, 0.45f);
            stickImg.raycastTarget = true;

            RectTransform knobRt = UIBuild.Node("Knob", stickRt);
            UIBuild.Place(knobRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            var knobImg = knobRt.gameObject.AddComponent<Image>();
            knobImg.color = new Color(1f, 1f, 1f, 0.55f);
            knobImg.raycastTarget = false;

            _stick = stickRt.gameObject.AddComponent<TouchStick>();
            _stick.Init(knobRt, StickTravel);
        }

        private void MakeHold(Transform parent, string name, string label, int action, RectTransform rt, Color bg, Color fg)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            var hold = rt.gameObject.AddComponent<HoldButton>();
            hold.Init(action);
            _holds.Add(hold);
            Text t = UIBuild.Label("Label", rt, label, 20, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sh = t.gameObject.AddComponent<UnityEngine.UI.Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.85f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            UIBuild.Stretch(t.rectTransform, 6f, 4f, 6f, 4f);
        }

        private static void MakeTap(Transform parent, string name, string label, Action onTap, RectTransform rt, Color bg, Color fg)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            var tap = rt.gameObject.AddComponent<TapButton>();
            tap.Init(onTap);
            Text t = UIBuild.Label("Label", rt, label, 20, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sh = t.gameObject.AddComponent<UnityEngine.UI.Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.85f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            UIBuild.Stretch(t.rectTransform, 6f, 4f, 6f, 4f);
        }

        private void SwitchWeapon()
        {
            MatchDirector d = MatchDirector.Instance;
            if (d == null) return;
            PlayerNet lp = d.LocalPlayer;
            if (lp == null || lp.Inventory == null) return;
            lp.Inventory.SwitchSlotServerRpc();
        }

        private void OnDisable()
        {
            if (_stick != null) _stick.ResetStick();
            if (_look != null) _look.ResetPad();
            for (int i = 0; i < _holds.Count; i++)
            {
                if (_holds[i] != null) _holds[i].Release();
            }
        }
    }

    /// <summary>Virtual stick. Owns one pointerId; writes the normalised -1..1 vector to InputHub.SetStick.</summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _rect;
        private RectTransform _knob;
        private float _travel = 62f;
        private int _pointerId = -1;

        public void Init(RectTransform knob, float travel)
        {
            _knob = knob;
            _travel = travel;
            _rect = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != -1) return;
            _pointerId = eventData.pointerId;
            Apply(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Apply(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            ResetStick();
        }

        private void Apply(PointerEventData eventData)
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
            Vector2 v = Vector2.ClampMagnitude(local / _travel, 1f);
            if (_knob != null) _knob.anchoredPosition = v * _travel;
            InputHub.SetStick(v);
        }

        public void ResetStick()
        {
            _pointerId = -1;
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            InputHub.SetStick(Vector2.zero);
        }

        private void OnDisable()
        {
            ResetStick();
        }
    }

    /// <summary>Right-side look pad. Owns one pointerId and feeds pixel deltas into InputHub.AddLook.</summary>
    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _pointerId = -1;
        private Vector2 _last;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != -1) return;
            _pointerId = eventData.pointerId;
            _last = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Vector2 delta = eventData.position - _last;
            _last = eventData.position;
            InputHub.AddLook(delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) _pointerId = -1;
        }

        public void ResetPad()
        {
            _pointerId = -1;
        }

        private void OnDisable()
        {
            ResetPad();
        }
    }

    /// <summary>Press-and-hold button: SetHeld while down, a single Press on the initial touch.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private int _action;
        private bool _down;

        public void Init(int action)
        {
            _action = action;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_down) return;
            _down = true;
            InputHub.SetHeld(_action, true);
            InputHub.Press(_action);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void Release()
        {
            if (!_down) return;
            _down = false;
            InputHub.SetHeld(_action, false);
        }

        private void OnDisable()
        {
            Release();
        }
    }

    /// <summary>Tap button: fires its callback on pointer down.</summary>
    public class TapButton : MonoBehaviour, IPointerDownHandler
    {
        private Action _onTap;

        public void Init(Action onTap)
        {
            _onTap = onTap;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _onTap?.Invoke();
        }
    }
}
