using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// Touch HUD rebuilt from scratch: virtual stick, look pad and a layered action deck.
    /// Every pointer handler tracks its own pointerId so stick, look and buttons work as
    /// separate fingers at the same time.
    /// Action indices match InputHub: 0 Fire, 1 Ads, 2 Sprint, 3 Crouch, 4 Jump, 5 Reload,
    /// 6 Interact, 7 SwitchView, 8 Prone, 9 LeanLeft, 10 LeanRight, 11 Grenade.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        // Palette — darker glass than the old flat grey, accent reserved for fire.
        // PUBG-style: thin white ring, almost clear fill, gold accents on fire/grenade.
        private static readonly Color Glass = new Color(0f, 0f, 0f, 0.12f);
        private static readonly Color GlassStrong = new Color(0f, 0f, 0f, 0.16f);
        private static readonly Color GlassPressed = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color Outline = new Color(1f, 1f, 1f, 0.82f);
        private static readonly Color OutlinePressed = new Color(0.98f, 0.80f, 0.25f, 1f);
        private static readonly Color TextColor = new Color(1f, 1f, 1f, 0.96f);
        private static readonly Color FireColor = new Color(0f, 0f, 0f, 0.10f);
        private static readonly Color FirePressed = new Color(0.98f, 0.80f, 0.25f, 0.28f);

        private const float StickDiameter = 288f;
        private const float StickKnob = 116f;
        private const float StickTravel = 92f;
        private const float StickDeadzone = 0.12f;

        private TouchStick _stick;
        private TouchLookPad _look;
        private readonly List<TouchButton> _buttons = new List<TouchButton>();

        public static MobileControls Create(RectTransform parent)
        {
            RectTransform root = UIBuild.Node("MobileControls", parent);
            UIBuild.Stretch(root);
            var controls = root.gameObject.AddComponent<MobileControls>();
            controls.BuildWidgets(root);

            // Desktop builds have no touch surface; keeping the joystick and the 12-button deck
            // on screen only clutters the HUD. Editor keeps them visible so the test suite can
            // still find and drive the widgets.
            if (!Application.isMobilePlatform && !Application.isEditor)
            {
                root.gameObject.SetActive(false);
            }
            return controls;
        }

        private void BuildWidgets(RectTransform root)
        {
            // ---- look pad: right half, lowest sibling so buttons win raycasts ------------
            RectTransform padRt = UIBuild.Node("LookPad", root);
            padRt.anchorMin = new Vector2(0.42f, 0f);
            padRt.anchorMax = new Vector2(1f, 1f);
            padRt.pivot = new Vector2(0.5f, 0.5f);
            padRt.offsetMin = Vector2.zero;
            padRt.offsetMax = Vector2.zero;
            var padImg = padRt.gameObject.AddComponent<Image>();
            padImg.color = new Color(0f, 0f, 0f, 0.015f);
            padImg.raycastTarget = true;
            _look = padRt.gameObject.AddComponent<TouchLookPad>();

            // ---- joystick bottom-left ----------------------------------------------------
            BuildStick(root);

            // ---- left stance cluster, thumb-reachable above the stick --------------------
            Vector2 bl = new Vector2(0f, 0f);
            MakeHold(root, "CrouchButton", "ÇÖMEL", 3, bl, bl, new Vector2(62f, 516f), new Vector2(104f, 104f), true);
            MakeTap(root, "ProneButton", "YAT", () => InputHub.Press(8), bl, bl, new Vector2(178f, 516f), new Vector2(104f, 104f), true);
            MakeHold(root, "LeanLeftButton", "SOL", 9, bl, bl, new Vector2(62f, 404f), new Vector2(104f, 104f), true);
            MakeHold(root, "LeanRightButton", "SAĞ", 10, bl, bl, new Vector2(178f, 404f), new Vector2(104f, 104f), true);
            MakeHold(root, "SprintButton", "KOŞ", 2, bl, bl, new Vector2(380f, 206f), new Vector2(100f, 100f), false);

            // ---- right action deck --------------------------------------------------------
            Vector2 br = new Vector2(1f, 0f);
            MakeHold(root, "FireButton", "ATEŞ", 0, br, br, new Vector2(-64f, 150f), new Vector2(158f, 158f), false, true);
            MakeTap(root, "JumpButton", "ZIPLA", () => InputHub.Press(4), br, br, new Vector2(-270f, 84f), new Vector2(116f, 116f), false);
            MakeHold(root, "AdsButton", "NİŞAN", 1, br, br, new Vector2(-276f, 224f), new Vector2(116f, 116f), false);
            MakeTap(root, "ReloadButton", "ŞARJ", () => InputHub.Press(5), br, br, new Vector2(-276f, 364f), new Vector2(116f, 116f), false);
            MakeTap(root, "HealButton", "ŞİFA", () => InputHub.RequestHeal(), br, br, new Vector2(-276f, 644f), new Vector2(116f, 116f), false);
            MakeTap(root, "GrenadeButton", "BOMBA", () => InputHub.Press(11), br, br, new Vector2(-90f, 466f), new Vector2(112f, 112f), false);
            MakeTap(root, "SwitchButton", "SİLAH", SwitchWeapon, br, br, new Vector2(-90f, 600f), new Vector2(112f, 112f), false);
            MakeTap(root, "ViewButton", "BAKIŞ", () => InputHub.Press(7), br, br, new Vector2(-420f, 364f), new Vector2(112f, 112f), false);
        }

        private void BuildStick(RectTransform root)
        {
            Vector2 bl = new Vector2(0f, 0f);
            RectTransform stickRt = UIBuild.Node("Joystick", root);
            // Anchor bottom-left with a centre pivot so local coordinates are centred on the pad.
            stickRt.anchorMin = bl;
            stickRt.anchorMax = bl;
            stickRt.pivot = new Vector2(0.5f, 0.5f);
            stickRt.anchoredPosition = new Vector2(158f, 196f);
            stickRt.sizeDelta = new Vector2(StickDiameter, StickDiameter);

            Image ring = stickRt.gameObject.AddComponent<Image>();
            ring.sprite = UIBuild.CircleSprite;
            ring.color = new Color(0f, 0f, 0f, 0.14f);
            ring.raycastTarget = true;

            Image ringEdge = UIBuild.Img("Edge", stickRt, new Color(1f, 1f, 1f, 0.80f));
            ringEdge.sprite = UIBuild.CircleSprite;
            ringEdge.raycastTarget = false;
            UIBuild.Stretch(ringEdge.rectTransform, 2f, 2f, 2f, 2f);

            Image innerRing = UIBuild.Img("Inner", stickRt, new Color(1f, 1f, 1f, 0.05f));
            innerRing.sprite = UIBuild.CircleSprite;
            innerRing.raycastTarget = false;
            UIBuild.Place(innerRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(StickDiameter * 0.52f, StickDiameter * 0.52f));

            // Four direction ticks around the rim.
            for (int i = 0; i < 4; i++)
            {
                Image tick = UIBuild.Img("Tick" + i, stickRt, new Color(1f, 1f, 1f, 0.20f));
                tick.raycastTarget = false;
                tick.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                tick.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                float angle = i * 90f * Mathf.Deg2Rad;
                tick.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (StickDiameter * 0.5f - 16f);
                tick.rectTransform.sizeDelta = (i % 2 == 0) ? new Vector2(18f, 4f) : new Vector2(4f, 18f);
                tick.color = new Color(1f, 1f, 1f, 0.55f);
            }

            RectTransform knobRt = UIBuild.Node("Knob", stickRt);
            UIBuild.Place(knobRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(StickKnob, StickKnob));
            Image knob = knobRt.gameObject.AddComponent<Image>();
            knob.sprite = UIBuild.CircleSprite;
            knob.color = new Color(1f, 1f, 1f, 0.16f);
            knob.raycastTarget = false;

            Image knobEdge = UIBuild.Img("Edge", knobRt, new Color(1f, 1f, 1f, 0.85f));
            knobEdge.sprite = UIBuild.CircleSprite;
            knobEdge.raycastTarget = false;
            UIBuild.Stretch(knobEdge.rectTransform, 2f, 2f, 2f, 2f);

            Image knobDot = UIBuild.Img("Dot", knobRt, UIBuild.Accent);
            knobDot.sprite = UIBuild.CircleSprite;
            knobDot.raycastTarget = false;
            UIBuild.Place(knobDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));

            _stick = stickRt.gameObject.AddComponent<TouchStick>();
            _stick.Init(knobRt, StickTravel);
        }

        private void MakeHold(RectTransform parent, string name, string label, int action, Vector2 anchor, Vector2 pivot,
            Vector2 pos, Vector2 size, bool square, bool fire = false)
        {
            TouchButton b = MakeButton(parent, name, label, anchor, pivot, pos, size, square, fire);
            b.InitHold(action);
            _buttons.Add(b);
        }

        private void MakeTap(RectTransform parent, string name, string label, Action onTap, Vector2 anchor, Vector2 pivot,
            Vector2 pos, Vector2 size, bool square)
        {
            TouchButton b = MakeButton(parent, name, label, anchor, pivot, pos, size, square, false);
            b.InitTap(onTap);
            _buttons.Add(b);
        }

        private static TouchButton MakeButton(RectTransform parent, string name, string label, Vector2 anchor, Vector2 pivot,
            Vector2 pos, Vector2 size, bool square, bool fire)
        {
            RectTransform rt = UIBuild.Node(name, parent);
            UIBuild.Place(rt, anchor, pivot, pos, size);

            Image bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = square ? UIBuild.RoundedSprite : UIBuild.CircleSprite;
            bg.color = fire ? FireColor : Glass;
            bg.raycastTarget = true;

            Color edgeCol = fire ? new Color(0.98f, 0.80f, 0.25f, 0.95f) : Outline;
            if (!fire && label == "BOMBA") edgeCol = new Color(0.98f, 0.80f, 0.25f, 0.90f);
            Image edge = UIBuild.Img("Edge", rt, edgeCol);
            edge.sprite = square ? UIBuild.RoundedOutlineSprite : UIBuild.CircleSprite;
            edge.raycastTarget = false;
            UIBuild.Stretch(edge.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);

            Color labelCol = fire || label == "BOMBA" ? new Color(0.98f, 0.82f, 0.30f, 1f) : TextColor;
            Text t = UIBuild.Label("Label", rt, label, fire ? 24 : (square ? 17 : 18),
                labelCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            var sh = t.gameObject.AddComponent<Shadow>();
            if (fire)
            {
                sh.enabled = false;
            }
            else
            {
                sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
                sh.effectDistance = new Vector2(1.2f, -1.2f);
            }
            UIBuild.Stretch(t.rectTransform, 4f, 3f, 4f, 3f);

            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Bind(bg, edge, rt, fire);
            return button;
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
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i] != null) _buttons[i].Release();
            }
        }
    }

    /// <summary>Virtual stick. Owns one pointerId; writes the normalised -1..1 vector to InputHub.SetStick.</summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _rect;
        private RectTransform _knob;
        private float _travel = 92f;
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
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            // The rect pivot is its centre, so local is already relative to the pad centre.
            Vector2 v = Vector2.ClampMagnitude(local / _travel, 1f);

            // Small deadzone kills thumb jitter around the centre.
            float mag = v.magnitude;
            if (mag < 0.12f) v = Vector2.zero;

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

    /// <summary>Right-side look pad. Owns one pointerId and feeds pixel deltas into InputHub.AddLook.
    /// A short, unmoved press is treated as a world tap (loot pickup / vehicle).</summary>
    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float TapSlop = 16f;
        private const float TapTime = 0.32f;

        private int _pointerId = -1;
        private Vector2 _last;
        private Vector2 _downPos;
        private float _downTime;
        private bool _moved;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != -1) return;
            _pointerId = eventData.pointerId;
            _last = eventData.position;
            _downPos = eventData.position;
            _downTime = Time.unscaledTime;
            _moved = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Vector2 delta = eventData.position - _last;
            _last = eventData.position;
            if ((eventData.position - _downPos).sqrMagnitude > TapSlop * TapSlop) _moved = true;
            InputHub.AddLook(delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = -1;
            if (!_moved && Time.unscaledTime - _downTime <= TapTime)
            {
                WorldTap.Handle(eventData.position, eventData.pressEventCamera);
            }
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

    /// <summary>
    /// One button with press feedback. Hold buttons write InputHub.SetHeld while down; tap
    /// buttons fire a callback once on pointer down. Scale + colour change on press.
    /// </summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Image _bg;
        private Image _edge;
        private RectTransform _rect;
        private bool _fire;
        private int _action = -1;
        private Action _onTap;
        private bool _down;
        private int _pointerId = -1;

        public void Bind(Image bg, Image edge, RectTransform rect, bool fire)
        {
            _bg = bg;
            _edge = edge;
            _rect = rect;
            _fire = fire;
        }

        public void InitHold(int action) => _action = action;
        public void InitTap(Action onTap) => _onTap = onTap;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_down) return;
            _down = true;
            _pointerId = eventData.pointerId;
            if (_rect != null) _rect.localScale = Vector3.one * 0.93f;
            if (_bg != null) _bg.color = _fire ? MobileColors.FirePressed : MobileColors.GlassPressed;
            if (_edge != null) _edge.color = MobileColors.OutlinePressed;

            if (_action >= 0)
            {
                InputHub.SetHeld(_action, true);
                InputHub.Press(_action);
            }
            _onTap?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        public void Release()
        {
            if (!_down) return;
            _down = false;
            _pointerId = -1;
            if (_rect != null) _rect.localScale = Vector3.one;
            if (_bg != null) _bg.color = _fire ? MobileColors.Fire : MobileColors.Glass;
            if (_edge != null) _edge.color = _fire ? MobileColors.FireEdge : MobileColors.Outline;
            if (_action >= 0) InputHub.SetHeld(_action, false);
        }

        private void OnDisable()
        {
            Release();
        }
    }

    /// <summary>Tap on a loot crate or a parked car in the world (ray from the tap point).</summary>
    public static class WorldTap
    {
        private const float LootReach = 2.4f;   // matches PlayerInteractor.Reach

        public static void Handle(Vector2 screenPos, Camera eventCamera)
        {
            var d = MatchDirector.Instance;
            var lp = d != null ? d.LocalPlayer : null;
            if (lp == null || !lp.IsOwner || lp.IsBot.Value || !lp.IsAlive) return;

            Camera cam = eventCamera != null ? eventCamera : Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 60f, GameInfo.MaskLoot | GameInfo.MaskWorld, QueryTriggerInteraction.Collide))
                return;

            var loot = hit.collider.GetComponentInParent<LootPickup>();
            if (loot != null)
            {
                if (Vector3.Distance(lp.transform.position, loot.transform.position) <= LootReach)
                {
                    var interactor = lp.GetComponent<PlayerInteractor>();
                    if (interactor != null) interactor.TryTake(loot);
                }
                return;
            }

            var car = hit.collider.GetComponentInParent<VehicleUaz>();
            if (car != null) car.TapBy(lp);
        }
    }

    /// <summary>Shared colours for the rebuilt mobile deck (kept separate so the button class
    /// and the panel builder stay in step).</summary>
    internal static class MobileColors
    {
        public static readonly Color Glass = new Color(0f, 0f, 0f, 0.12f);
        public static readonly Color GlassPressed = new Color(1f, 1f, 1f, 0.16f);
        public static readonly Color Outline = new Color(1f, 1f, 1f, 0.82f);
        public static readonly Color OutlinePressed = new Color(0.98f, 0.80f, 0.25f, 1f);
        public static readonly Color Fire = new Color(0f, 0f, 0f, 0.10f);
        public static readonly Color FirePressed = new Color(0.98f, 0.80f, 0.25f, 0.28f);
        public static readonly Color FireEdge = new Color(0.98f, 0.80f, 0.25f, 0.95f);
    }
}
