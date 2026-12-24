using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
        private const float FullMapSize = 620f;
        private const float FullMapBorder = 4f;
        private const float FrameOffset = 24f;
        private const float BorderThickness = 4f;
        private const float MinZoom = 0.75f;
        private const float MaxZoom = 3f;
        private const float RefreshInterval = 0.1f;
        private const int MapResolution = 96;

        private static Texture2D _mapTexture;

        /// <summary>Drops the cached island texture so the next minimap build reads the new seed.</summary>
        public static void InvalidateMap()
        {
            if (_mapTexture != null) { Object.Destroy(_mapTexture); _mapTexture = null; }
            _poiBuilt = false;
        }
        private static Texture2D _emptyTexture;
        private static Sprite _ringSprite;
        private static Sprite _arrowSprite;
        private static Sprite _teamDotSprite;

        private RectTransform _root;
        private RectTransform _canvasParent;
        private RectTransform _mapArea;
        private RectTransform _content;
        private RectTransform _poiLayer;
        private RectTransform _teamLayer;
        private readonly List<Image> _teamDots = new List<Image>();
        private RawImage _mapImage;
        private Image _zoneRing;
        private Image _playerArrow;
        private Image _routeLine;
        private Image _warnArrow;
        private Text _warnText;
        private GameObject _warnRoot;

        private RectTransform _fullRoot;
        private RectTransform _fullContent;
        private RectTransform _fullPoiLayer;
        private RectTransform _fullTeamLayer;
        private readonly List<Image> _fullTeamDots = new List<Image>();
        private RawImage _fullImage;
        private Image _fullZoneRing;
        private Image _fullArrow;

        private bool _visible = true;
        private bool _fullOpen;
        private static bool _poiBuilt;
        private bool _fullPoiBuilt;
        private float _zoom = 1f;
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
            panel._canvasParent = parent;
            panel.Build();
            return panel;
        }

        public void SetVisible(bool v)
        {
            _visible = v;
            if (_root != null && _root.gameObject.activeSelf != v) _root.gameObject.SetActive(v);
            if (!v) CloseFullMap();
        }

        /// <summary>Scales the map content around its centre. 1 is the full island, clamped to [0.75, 3].</summary>
        public void SetZoom(float z)
        {
            _zoom = Mathf.Clamp(z, MinZoom, MaxZoom);
            ApplyZoom();
        }

        /// <summary>Shows or hides the centred 620x620 map overlay. Bound to M in Update.</summary>
        public void ToggleFullMap()
        {
            if (_fullRoot == null) return;
            _fullOpen = !_fullOpen;
            if (_fullRoot.gameObject.activeSelf != _fullOpen) _fullRoot.gameObject.SetActive(_fullOpen);
            if (_fullOpen) RefreshFullMap();
        }

        private void CloseFullMap()
        {
            _fullOpen = false;
            if (_fullRoot != null && _fullRoot.gameObject.activeSelf) _fullRoot.gameObject.SetActive(false);
        }

        private void ApplyZoom()
        {
            Vector3 scale = new Vector3(_zoom, _zoom, 1f);
            if (_content != null) _content.localScale = scale;
            if (_fullContent != null) _fullContent.localScale = scale;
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

            _content = CreateContent(_mapArea, MapSize);

            RectTransform mapRt = UIBuild.Node("Map", _content);
            UIBuild.Stretch(mapRt);
            _mapImage = mapRt.gameObject.AddComponent<RawImage>();
            _mapImage.raycastTarget = false;
            _mapImage.texture = _mapTexture != null ? _mapTexture : EmptyTexture();

            _zoneRing = UIBuild.Img("ZoneRing", _content, new Color(0.35f, 0.75f, 1f, 0.95f));
            PlaceMapChild(_zoneRing.rectTransform);
            _zoneRing.sprite = RingSprite();
            _zoneRing.enabled = false;

            _poiLayer = UIBuild.Node("PoiLayer", _content);
            UIBuild.Stretch(_poiLayer);

            _teamLayer = UIBuild.Node("TeamLayer", _content);
            UIBuild.Stretch(_teamLayer);

            _routeLine = UIBuild.Img("RouteLine", _content, new Color(1f, 0.85f, 0.30f, 0.9f));
            PlaceMapChild(_routeLine.rectTransform);
            _routeLine.rectTransform.sizeDelta = new Vector2(10f, 3f);
            _routeLine.enabled = false;

            _playerArrow = UIBuild.Img("PlayerArrow", _content, Color.white);
            _playerArrow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _playerArrow.rectTransform.anchoredPosition = Vector2.zero;
            _playerArrow.rectTransform.sizeDelta = new Vector2(16f, 16f);
            _playerArrow.sprite = ArrowSprite();
            _playerArrow.enabled = false;

            BuildBorder();
            BuildWarningRow();
            BuildFullMap();
        }

        private static RectTransform CreateContent(RectTransform area, float size)
        {
            RectTransform content = UIBuild.Node("Content", area);
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(size, size);
            return content;
        }

        private void BuildFullMap()
        {
            RectTransform host = _canvasParent != null ? _canvasParent : _root.parent as RectTransform;
            if (host == null) return;

            _fullRoot = UIBuild.Node("FullMap", host);
            UIBuild.Place(_fullRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(FullMapSize, FullMapSize));

            Image frame = UIBuild.Img("Frame", _fullRoot, new Color(0.03f, 0.03f, 0.04f, 0.96f));
            UIBuild.Stretch(frame.rectTransform);

            RectTransform mapArea = UIBuild.Node("MapArea", _fullRoot);
            UIBuild.Stretch(mapArea, FullMapBorder, FullMapBorder, FullMapBorder, FullMapBorder);
            mapArea.gameObject.AddComponent<RectMask2D>();

            float inner = FullMapSize - FullMapBorder * 2f;
            _fullContent = CreateContent(mapArea, inner);

            RectTransform mapRt = UIBuild.Node("Map", _fullContent);
            UIBuild.Stretch(mapRt);
            _fullImage = mapRt.gameObject.AddComponent<RawImage>();
            _fullImage.raycastTarget = false;
            _fullImage.texture = _mapTexture != null ? _mapTexture : EmptyTexture();

            _fullZoneRing = UIBuild.Img("ZoneRing", _fullContent, new Color(0.35f, 0.75f, 1f, 0.95f));
            PlaceMapChild(_fullZoneRing.rectTransform);
            _fullZoneRing.sprite = RingSprite();
            _fullZoneRing.enabled = false;

            _fullPoiLayer = UIBuild.Node("PoiLayer", _fullContent);
            UIBuild.Stretch(_fullPoiLayer);

            _fullTeamLayer = UIBuild.Node("TeamLayer", _fullContent);
            UIBuild.Stretch(_fullTeamLayer);

            _fullArrow = UIBuild.Img("PlayerArrow", _fullContent, Color.white);
            _fullArrow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _fullArrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _fullArrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _fullArrow.rectTransform.anchoredPosition = Vector2.zero;
            _fullArrow.rectTransform.sizeDelta = new Vector2(28f, 28f);
            _fullArrow.sprite = ArrowSprite();
            _fullArrow.enabled = false;

            _fullRoot.gameObject.SetActive(false);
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

        private void OnDestroy()
        {
            if (_fullRoot != null) Destroy(_fullRoot.gameObject);
        }

        private void Update()
        {
            if (!_visible) return;

            // Polled before the 10 Hz gate: wasPressedThisFrame only stays true for one frame.
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame) ToggleFullMap();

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
            if (generated && !_poiBuilt)
            {
                _poiBuilt = true;
                BuildPoiLabels(island, _poiLayer, MapSize, 11);
            }
            if (generated && _fullRoot != null && !_fullPoiBuilt)
            {
                _fullPoiBuilt = true;
                BuildPoiLabels(island, _fullPoiLayer, FullMapSize - FullMapBorder * 2f, 16);
            }

            MatchDirector director = MatchDirector.Instance;
            PlayerNet local = director != null ? director.LocalPlayer : null;
            ZoneController zone = ZoneController.Instance;

            UpdateRouteLine();
            UpdatePlayerArrow(local, _playerArrow);
            UpdateTeamMarkers(local, director, _teamLayer, _teamDots, MapSize, 8f);
            UpdateZone(local, zone, generated);
            if (_fullOpen) RefreshFullMap();
        }

        private void UpdateRouteLine()
        {
            if (_routeLine == null) return;
            var flight = FlightController.Instance;
            bool show = flight != null && (flight.Active.Value || (MatchDirector.Instance != null && MatchDirector.Instance.LobbyPhase.Value));
            if (!show)
            {
                if (_routeLine.enabled) _routeLine.enabled = false;
                return;
            }
            Vector2 a = WorldToMap(flight.Start.Value.x, flight.Start.Value.z, MapSize);
            Vector2 b = WorldToMap(flight.End.Value.x, flight.End.Value.z, MapSize);
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1f) { _routeLine.enabled = false; return; }
            _routeLine.enabled = true;
            _routeLine.rectTransform.anchoredPosition = (a + b) * 0.5f;
            _routeLine.rectTransform.sizeDelta = new Vector2(len, 3f);
            _routeLine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private void RefreshFullMap()
        {
            if (_fullRoot == null || _fullImage == null) return;

            IslandGenerator island = IslandGenerator.Instance;
            bool generated = island != null && island.Pois != null && island.Pois.Count > 0;
            if (_mapTexture == null && generated) BuildMapTexture(island);
            if (generated && !_fullPoiBuilt)
            {
                _fullPoiBuilt = true;
                BuildPoiLabels(island, _fullPoiLayer, FullMapSize - FullMapBorder * 2f, 16);
            }

            Texture2D want = _mapTexture != null ? _mapTexture : EmptyTexture();
            if (!ReferenceEquals(_fullImage.texture, want)) _fullImage.texture = want;

            MatchDirector director = MatchDirector.Instance;
            PlayerNet local = director != null ? director.LocalPlayer : null;
            ZoneController zone = ZoneController.Instance;

            UpdatePlayerArrow(local, _fullArrow);
            UpdateTeamMarkers(local, director, _fullTeamLayer, _fullTeamDots, FullMapSize - FullMapBorder * 2f, 12f);
            UpdateZoneRing(_fullZoneRing, zone, generated, FullMapSize - FullMapBorder * 2f);
        }

        private void UpdatePlayerArrow(PlayerNet local, Image arrow)
        {
            if (arrow == null) return;
            bool hasPlayer = local != null;
            if (arrow.enabled != hasPlayer) arrow.enabled = hasPlayer;
            if (!hasPlayer) return;

            float yaw = 0f;
            if (local.Cam != null) yaw = local.Cam.YawDeg;
            arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -yaw);
        }

        private void UpdateTeamMarkers(PlayerNet local, MatchDirector director, RectTransform layer, List<Image> dots, float size, float dotSize)
        {
            int used = 0;
            if (layer != null && local != null && director != null)
            {
                int team = local.TeamId.Value;
                if (team != 0)
                {
                    var players = director.Players;
                    for (int i = 0; i < players.Count; i++)
                    {
                        PlayerNet p = players[i];
                        if (p == null || p == local || !p.IsAlive) continue;
                        if (p.TeamId.Value != team) continue;

                        Image dot = AcquireTeamDot(dots, layer, dotSize);
                        Vector2 pos = WorldToMap(p.transform.position.x, p.transform.position.z, size);
                        float pad = dotSize * 0.5f;
                        pos.x = Mathf.Clamp(pos.x, pad, size - pad);
                        pos.y = Mathf.Clamp(pos.y, pad, size - pad);
                        dot.rectTransform.anchoredPosition = pos;
                        if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                        used++;
                    }
                }
            }

            for (int i = used; i < dots.Count; i++)
            {
                if (dots[i] != null && dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false);
            }
        }

        private static Image AcquireTeamDot(List<Image> dots, RectTransform layer, float dotSize)
        {
            for (int i = dots.Count - 1; i >= 0; i--)
            {
                if (dots[i] == null) dots.RemoveAt(i);
            }

            for (int i = 0; i < dots.Count; i++)
            {
                if (dots[i] != null && !dots[i].gameObject.activeSelf) return dots[i];
            }

            Image dot = UIBuild.Img("TeamDot" + dots.Count, layer, new Color(0.25f, 0.95f, 0.35f, 1f));
            dot.sprite = TeamDotSprite();
            dot.raycastTarget = false;
            PlaceMapChild(dot.rectTransform);
            dot.rectTransform.sizeDelta = new Vector2(dotSize, dotSize);
            dots.Add(dot);
            return dot;
        }

        private static Sprite TeamDotSprite()
        {
            if (_teamDotSprite != null) return _teamDotSprite;

            const int size = 8;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    bool on = dx * dx + dy * dy <= 3.4f * 3.4f;
                    pixels[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _teamDotSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _teamDotSprite;
        }

        private static void UpdateZoneRing(Image ring, ZoneController zone, bool generated, float size)
        {
            if (ring == null) return;
            bool hasZone = zone != null && generated;
            if (ring.enabled != hasZone) ring.enabled = hasZone;
            if (!hasZone) return;

            Vector3 center = zone.Center.Value;
            float radius = Mathf.Max(0f, zone.Radius.Value);
            float diameter = radius * 2f / GameInfo.MapSizeMeters * size;
            ring.rectTransform.sizeDelta = new Vector2(diameter, diameter);
            ring.rectTransform.anchoredPosition = WorldToMap(center.x, center.z, size);
        }

        private void UpdateZone(PlayerNet local, ZoneController zone, bool generated)
        {
            UpdateZoneRing(_zoneRing, zone, generated, MapSize);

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

        private void BuildPoiLabels(IslandGenerator island, RectTransform layer, float size, int fontSize)
        {
            List<PoiInfo> pois = island.Pois;
            if (pois == null || layer == null) return;

            float limit = size - 10f;
            for (int i = 0; i < pois.Count; i++)
            {
                PoiInfo poi = pois[i];
                string label = poi.Name ?? "";
                Text t = UIBuild.Label("Poi" + i, layer, label, fontSize, Color.white, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                PlaceMapChild(t.rectTransform);
                Vector2 p = WorldToMap(poi.Center.x, poi.Center.z, size);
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

        private static Vector2 WorldToMap(float wx, float wz, float size)
        {
            float half = GameInfo.MapSizeMeters * 0.5f;
            float u = (wx + half) / GameInfo.MapSizeMeters * size;
            float v = (wz + half) / GameInfo.MapSizeMeters * size;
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
