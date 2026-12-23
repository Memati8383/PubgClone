using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PubgClone
{
    /// <summary>
    /// Top-left minimap: baked island texture, zone ring, POI labels, fixed player arrow and an
    /// off-zone warning row. Every graphic is generated in code; nothing is loaded from assets.
    /// </summary>
    public class MinimapPanel : MonoBehaviour
    {
        private const float MapSize = 190f;
        private const float FrameOffset = 24f;
        private const float BorderThickness = 4f;
        private const float RefreshInterval = 0.1f;
        private const int MapResolution = 96;

        private static Texture2D _mapTexture;
        private static Texture2D _emptyTexture;
        private static Sprite _ringSprite;
        private static Sprite _arrowSprite;

        private RectTransform _root;
        private RectTransform _mapArea;
        private RectTransform _poiLayer;
        private RawImage _mapImage;
        private Image _zoneRing;
        private Image _playerArrow;
        private Image _warnArrow;
        private Text _warnText;
        private GameObject _warnRoot;

        private bool _visible = true;
        private bool _poiBuilt;
        private float _nextRefresh;
        private string _lastWarnText = "";

        public static MinimapPanel Create(RectTransform parent)
        {
            GameObject go = new GameObject("MinimapPanel", typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;

            MinimapPanel panel = go.AddComponent<MinimapPanel>();
            panel._root = rt;
            panel.Build();
            return panel;
        }

        public void SetVisible(bool v)
        {
            _visible = v;
            if (_root != null && _root.gameObject.activeSelf != v) _root.gameObject.SetActive(v);
        }

        private void Build()
        {
            UIBuild.Place(_root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(FrameOffset, -FrameOffset), new Vector2(MapSize, MapSize));

            Image frame = UIBuild.Img("Frame", _root, new Color(0.03f, 0.03f, 0.04f, 1f));
            UIBuild.Stretch(frame.rectTransform);

            _mapArea = UIBuild.Node("MapArea", _root);
            UIBuild.Stretch(_mapArea);
            _mapArea.gameObject.AddComponent<RectMask2D>();

            RectTransform mapRt = UIBuild.Node("Map", _mapArea);
            UIBuild.Stretch(mapRt);
            _mapImage = mapRt.gameObject.AddComponent<RawImage>();
            _mapImage.raycastTarget = false;
            _mapImage.texture = _mapTexture != null ? _mapTexture : EmptyTexture();

            _zoneRing = UIBuild.Img("ZoneRing", _mapArea, new Color(0.35f, 0.75f, 1f, 0.95f));
            PlaceMapChild(_zoneRing.rectTransform);
            _zoneRing.sprite = RingSprite();
            _zoneRing.enabled = false;

            _poiLayer = UIBuild.Node("PoiLayer", _mapArea);
            UIBuild.Stretch(_poiLayer);

            _playerArrow = UIBuild.Img("PlayerArrow", _mapArea, Color.white);
            _playerArrow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.anchoredPosition = Vector2.zero;
            _playerArrow.rectTransform.sizeDelta = new Vector2(16f, 16f);
            _playerArrow.sprite = ArrowSprite();
            _playerArrow.enabled = false;

            BuildBorder();
            BuildWarningRow();
        }

        private void BuildBorder()
        {
            Color c = new Color(0.03f, 0.03f, 0.04f, 1f);

            Image top = UIBuild.Img("BorderTop", _root, c);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, BorderThickness);
            top.rectTransform.anchoredPosition = Vector2.zero;

            Image bottom = UIBuild.Img("BorderBottom", _root, c);
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.sizeDelta = new Vector2(0f, BorderThickness);
            bottom.rectTransform.anchoredPosition = Vector2.zero;

            Image left = UIBuild.Img("BorderLeft", _root, c);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.sizeDelta = new Vector2(BorderThickness, 0f);
            left.rectTransform.anchoredPosition = Vector2.zero;

            Image right = UIBuild.Img("BorderRight", _root, c);
            right.rectTransform.anchorMin = new Vector2(1f, 0f);
            right.rectTransform.anchorMax = new Vector2(1f, 1f);
            right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.sizeDelta = new Vector2(BorderThickness, 0f);
            right.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void BuildWarningRow()
        {
            RectTransform warn = UIBuild.Node("ZoneWarn", _root);
            UIBuild.Place(warn, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -(MapSize + 6f)), new Vector2(MapSize, 22f));
            _warnRoot = warn.gameObject;

            _warnArrow = UIBuild.Img("WarnArrow", warn, UIBuild.Danger);
            UIBuild.Place(_warnArrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(12f, 0f), new Vector2(16f, 16f));
            _warnArrow.sprite = ArrowSprite();

            _warnText = UIBuild.Label("WarnText", warn, "", 13, UIBuild.Danger, TextAnchor.MiddleLeft, FontStyle.Bold);
            _warnText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuild.Place(_warnText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 0f), new Vector2(MapSize - 28f, 20f));

            _warnRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Refresh immediately when the panel comes back; the 10 Hz gate still holds afterwards.
            _nextRefresh = 0f;
        }

        private void Update()
        {
            if (!_visible) return;
            float now = Time.unscaledTime;
            if (now < _nextRefresh) return;
            _nextRefresh = now + RefreshInterval;

            IslandGenerator island = IslandGenerator.Instance;
            bool generated = island != null && island.Pois != null && island.Pois.Count > 0;

            if (_mapTexture == null && generated) BuildMapTexture(island);
            if (_mapImage != null)
            {
                Texture2D want = _mapTexture != null ? _mapTexture : EmptyTexture();
                if (!ReferenceEquals(_mapImage.texture, want)) _mapImage.texture = want;
            }
            if (generated && !_poiBuilt) BuildPoiLabels(island);

            MatchDirector director = MatchDirector.Instance;
            PlayerNet local = director != null ? director.LocalPlayer : null;
            ZoneController zone = ZoneController.Instance;

            UpdatePlayerArrow(local);
            UpdateZone(local, zone, generated);
        }

        private void UpdatePlayerArrow(PlayerNet local)
        {
            if (_playerArrow == null) return;
            bool hasPlayer = local != null;
            if (_playerArrow.enabled != hasPlayer) _playerArrow.enabled = hasPlayer;
            if (!hasPlayer) return;

            float yaw = 0f;
            if (local.Cam != null) yaw = local.Cam.YawDeg;
            _playerArrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -yaw);
        }

        private void UpdateZone(PlayerNet local, ZoneController zone, bool generated)
        {
            bool hasZone = zone != null && generated;
            if (_zoneRing != null)
            {
                if (_zoneRing.enabled != hasZone) _zoneRing.enabled = hasZone;
                if (hasZone)
                {
                    Vector3 center = zone.Center.Value;
                    float radius = Mathf.Max(0f, zone.Radius.Value);
                    float diameter = radius * 2f / GameInfo.MapSizeMeters * MapSize;
                    _zoneRing.rectTransform.sizeDelta = new Vector2(diameter, diameter);
                    _zoneRing.rectTransform.anchoredPosition = WorldToMap(center.x, center.z);
                }
            }

            if (_warnRoot == null) return;

            bool outside = false;
            int distance = 0;
            float arrowZ = 0f;
            if (zone != null && local != null)
            {
                Vector3 pos = local.transform.position;
                outside = zone.IsOutside(pos);
                if (outside)
                {
                    Vector3 center = zone.Center.Value;
                    float dx = center.x - pos.x;
                    float dz = center.z - pos.z;
                    float flat = Mathf.Sqrt(dx * dx + dz * dz);
                    distance = Mathf.Max(0, Mathf.RoundToInt(flat - zone.Radius.Value));
                    arrowZ = -Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                }
            }

            if (_warnRoot.activeSelf != outside) _warnRoot.SetActive(outside);
            if (!outside) return;

            if (_warnArrow != null) _warnArrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, arrowZ);
            if (_warnText != null)
            {
                string text = "ZONE DISI  " + distance + "m";
                if (!string.Equals(text, _lastWarnText))
                {
                    _lastWarnText = text;
                    _warnText.text = text;
                }
            }
        }

        private void BuildPoiLabels(IslandGenerator island)
        {
            _poiBuilt = true;
            List<PoiInfo> pois = island.Pois;
            if (pois == null) return;

            float limit = MapSize - 10f;
            for (int i = 0; i < pois.Count; i++)
            {
                PoiInfo poi = pois[i];
                string label = poi.Name ?? "";
                Text t = UIBuild.Label("Poi" + i, _poiLayer, label, 11, Color.white, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                PlaceMapChild(t.rectTransform);
                Vector2 p = WorldToMap(poi.Center.x, poi.Center.z);
                p.x = Mathf.Clamp(p.x, 10f, limit);
                p.y = Mathf.Clamp(p.y, 10f, limit);
                t.rectTransform.anchoredPosition = p;
            }
        }

        private static void PlaceMapChild(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private static Vector2 WorldToMap(float wx, float wz)
        {
            float half = GameInfo.MapSizeMeters * 0.5f;
            float u = (wx + half) / GameInfo.MapSizeMeters * MapSize;
            float v = (wz + half) / GameInfo.MapSizeMeters * MapSize;
            return new Vector2(u, v);
        }

        private static void BuildMapTexture(IslandGenerator island)
        {
            const int n = MapResolution;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[n * n];
            float half = GameInfo.MapSizeMeters * 0.5f;
            float span = GameInfo.MapSizeMeters;

            for (int y = 0; y < n; y++)
            {
                float wz = -half + (y + 0.5f) / n * span;
                for (int x = 0; x < n; x++)
                {
                    float wx = -half + (x + 0.5f) / n * span;
                    float h = island.SampleHeight(wx, wz);
                    Color32 c;
                    if (h < 2f) c = new Color32(16, 38, 78, 255);
                    else if (h < 6f) c = new Color32(194, 178, 128, 255);
                    else if (h < 60f) c = new Color32(34, 74, 34, 255);
                    else c = new Color32(112, 100, 86, 255);
                    pixels[y * n + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _mapTexture = tex;
        }

        private static Texture2D EmptyTexture()
        {
            if (_emptyTexture != null) return _emptyTexture;
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(new[] { new Color32(48, 48, 52, 255) });
            tex.Apply(false, true);
            _emptyTexture = tex;
            return tex;
        }

        private static Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool on = d <= 30f && d >= 26.5f;
                    pixels[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _ringSprite;
        }

        private static Sprite ArrowSprite()
        {
            if (_arrowSprite != null) return _arrowSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                // Tip at the top row (map "up"), base at row 2.
                float halfWidth = y >= 2 && y <= 14 ? (14 - y) / 12f * 5.5f : -1f;
                for (int x = 0; x < size; x++)
                {
                    bool on = halfWidth >= 0f && Mathf.Abs(x - cx) <= halfWidth + 0.5f;
                    pixels[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _arrowSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _arrowSprite;
        }
    }
}
