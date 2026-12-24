using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace PubgClone
{
    public struct PoiInfo
    {
        public string Name;
        public Vector3 Center;
        public float Radius;
    }

    /// <summary>
    /// Procedural 600 m island: runtime terrain, five POIs, merged-mesh buildings, grounded loot and spawn data.
    /// Deterministic per seed (System.Random only), idempotent Generate().
    /// </summary>
    public class IslandGenerator : MonoBehaviour
    {
        public static IslandGenerator Instance { get; private set; }

        public List<PoiInfo> Pois { get; private set; } = new List<PoiInfo>();
        public List<Vector3> SpawnPoints { get; private set; } = new List<Vector3>();
        public List<Vector3> LootSpots { get; private set; } = new List<Vector3>();
        public List<Vector3> BotWaypoints { get; private set; } = new List<Vector3>();

        public static float MapHalf => GameInfo.MapSizeMeters * 0.5f;

        private const int HeightmapResolution = 257;
        private const float TerrainHeight = 140f;
        public const float SeaLevel = 3f;
        private const float SpawnHeightAboveGround = 30f;
        private const float LootHeightAboveGround = 0.5f;
        private const float GoldenAngle = 2.39996323f;
        private const float FullTurn = 6.2831853f;
        private const int SpawnPointsPerPoi = 6;
        private const int WaypointsPerPoi = 12;
        private const int RingLootPerPoi = 4;

        private struct NoiseField
        {
            public float O1;
            public float O2;
            public float O3;
            public float O4;
        }

        private struct PoiAnchor
        {
            public string Name;
            public Vector2 Position;
            public float Radius;
        }

        private Terrain _terrain;
        private TerrainData _terrainData;
        private GameObject _terrainGo;
        private Transform _root;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _materials = new List<Material>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Clears any previous world and rebuilds it from the seed. Same seed -> same map.</summary>
        public void Generate(int seed)
        {
            ClearWorld();

            Rng rng = new Rng(seed);
            BuildPois(rng);

            NoiseField field = new NoiseField
            {
                O1 = NextFloat(rng, 0f, 500f),
                O2 = NextFloat(rng, 0f, 500f),
                O3 = NextFloat(rng, 0f, 500f),
                O4 = NextFloat(rng, 0f, 500f),
            };

            float[] plateau = new float[Pois.Count];
            for (int i = 0; i < Pois.Count; i++)
            {
                PoiInfo poi = Pois[i];
                plateau[i] = Mathf.Max(RawHeight01(poi.Center.x, poi.Center.z, field) * TerrainHeight, SeaLevel + 3f);
            }

            BuildTerrain(field, plateau);

            for (int i = 0; i < Pois.Count; i++)
            {
                PoiInfo poi = Pois[i];
                poi.Center = new Vector3(poi.Center.x, SampleHeight(poi.Center.x, poi.Center.z), poi.Center.z);
                Pois[i] = poi;
            }

            _root = new GameObject("IslandRuntime").transform;
            Transform buildings = new GameObject("Buildings").transform;
            buildings.SetParent(_root, false);

            PlaceBuildings(buildings, rng);
            PlacePoiPoints(rng);
            MinimapPanel.InvalidateMap();
            IslandDressing.Build(_root, seed, Pois, SampleHeight);
            VehicleUaz.SpawnAll(_root, Pois, SampleHeight);
            CreateOcean();
            CreateStagingIsland();
        }

        public readonly List<Vector3> StagingPoints = new List<Vector3>();

        /// <summary>Small waiting island off the main map: the pre-match lobby happens here.</summary>
        private void CreateStagingIsland()
        {
            StagingPoints.Clear();
            Vector3 center = new Vector3(0f, 3.2f, -430f);
            var isl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            isl.name = "StagingIsland";
            isl.transform.SetParent(_root, false);
            isl.transform.position = center;
            isl.transform.localScale = new Vector3(46f, 1f, 46f);
            isl.layer = GameInfo.LayerWorld;
            var r = isl.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = MaterialCache.Get(new Color(0.26f, 0.36f, 0.20f));

            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                StagingPoints.Add(new Vector3(Mathf.Cos(a) * 9f, 4.25f, center.z + Mathf.Sin(a) * 9f));
            }
        }

        /// <summary>Sea around the island: everything past the map edge is water.</summary>
        private void CreateOcean()
        {
            var cfg = VisualConfig.Load();
            if (cfg != null && cfg.seaModel != null)
            {
                // Sea part pack mesh: 4 x 2 units of wave surface, tiled out to a 9 km square.
                var sea = Instantiate(cfg.seaModel, _root);
                sea.name = "Ocean";
                sea.transform.localPosition = new Vector3(-75000f, SeaLevel, 0f);
                sea.transform.localRotation = Quaternion.identity;
                sea.transform.localScale = new Vector3(75000f, 150f, 150000f);   // 300 km: edge lives past the far clip
                sea.layer = GameInfo.LayerWorld;

                // Flat safety slab under the wave mesh: no gap can ever show sky instead of water.
                var slab = GameObject.CreatePrimitive(PrimitiveType.Plane);
                slab.name = "OceanSlab";
                var slabCol = slab.GetComponent<Collider>();
                if (slabCol != null) DestroyTracked(slabCol);
                slab.transform.SetParent(_root, false);
                slab.transform.localPosition = new Vector3(0f, SeaLevel - 0.6f, 0f);
                slab.transform.localScale = new Vector3(40000f, 1f, 40000f);   // 400 km
                slab.layer = GameInfo.LayerWorld;
                var slabR = slab.GetComponent<Renderer>();
                if (slabR != null)
                {
                    var seaR = sea.GetComponentInChildren<Renderer>();
                    if (seaR != null && seaR.sharedMaterial != null) slabR.sharedMaterial = seaR.sharedMaterial;
                    else slabR.sharedMaterial = MaterialCache.Get(new Color(0.08f, 0.26f, 0.38f));
                    slabR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Ocean";
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyTracked(col);
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(0f, SeaLevel, 0f);
            go.transform.localScale = new Vector3(900f, 1f, 900f);   // 9 km across
            go.layer = GameInfo.LayerWorld;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialCache.Get(new Color(0.055f, 0.20f, 0.30f));
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>World-space Y of the terrain at (x, z); 0 when no terrain exists.</summary>
        public float SampleHeight(float x, float z)
        {
            if (_terrain == null || _terrain.terrainData == null) return 0f;
            float limit = MapHalf - 0.01f;
            x = Mathf.Clamp(x, -limit, limit);
            z = Mathf.Clamp(z, -limit, limit);
            return _terrain.SampleHeight(new Vector3(x, 0f, z)) + _terrain.transform.position.y;
        }

        private void ClearWorld()
        {
            DestroyTracked(_root != null ? _root.gameObject : null);
            _root = null;

            for (int i = 0; i < _meshes.Count; i++) DestroyTracked(_meshes[i]);
            _meshes.Clear();
            for (int i = 0; i < _materials.Count; i++) DestroyTracked(_materials[i]);
            _materials.Clear();

            DestroyTracked(_terrainGo);
            _terrainGo = null;
            _terrain = null;
            DestroyTracked(_terrainData);
            _terrainData = null;
            DestroyTracked(_terrainLayer);
            _terrainLayer = null;

            Pois.Clear();
            SpawnPoints.Clear();
            LootSpots.Clear();
            BotWaypoints.Clear();
        }

        private static void DestroyTracked(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private void BuildPois(Rng rng)
        {
            PoiAnchor[] anchors = new PoiAnchor[]
            {
                new PoiAnchor { Name = "Askeri Us", Position = new Vector2(-132f, -114f), Radius = 59f },
                new PoiAnchor { Name = "Liman", Position = new Vector2(141f, -81f), Radius = 53f },
                new PoiAnchor { Name = "Koy", Position = new Vector2(0f, 33f), Radius = 46f },
                new PoiAnchor { Name = "Fabrika", Position = new Vector2(-117f, 123f), Radius = 52f },
                new PoiAnchor { Name = "Tepe", Position = new Vector2(114f, 129f), Radius = 42f },
            };
            const float MinPoiDistance = 108f;
            const float MapMargin = 40f;
            const float Jitter = 16f;

            for (int i = 0; i < anchors.Length; i++)
            {
                PoiAnchor a = anchors[i];
                float radius = Mathf.Clamp(a.Radius + NextFloat(rng, -6f, 6f), 60f, 110f);
                Vector2 chosen = a.Position;
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    Vector2 candidate = a.Position + new Vector2(NextFloat(rng, -Jitter, Jitter), NextFloat(rng, -Jitter, Jitter));
                    if (Mathf.Abs(candidate.x) + radius > MapHalf - MapMargin) continue;
                    if (Mathf.Abs(candidate.y) + radius > MapHalf - MapMargin) continue;
                    bool clear = true;
                    for (int j = 0; j < Pois.Count; j++)
                    {
                        Vector2 other = new Vector2(Pois[j].Center.x, Pois[j].Center.z);
                        if ((candidate - other).sqrMagnitude < MinPoiDistance * MinPoiDistance)
                        {
                            clear = false;
                            break;
                        }
                    }
                    if (clear)
                    {
                        chosen = candidate;
                        break;
                    }
                }
                Pois.Add(new PoiInfo { Name = a.Name, Center = new Vector3(chosen.x, 0f, chosen.y), Radius = radius });
            }
        }

        private float RawHeight01(float x, float z, NoiseField field)
        {
            float radial = Mathf.Sqrt(x * x + z * z) / MapHalf;
            float island = 1f - Smooth01((radial - 0.62f) / 0.33f);
            float n1 = Mathf.PerlinNoise(x * 0.0035f + field.O1, z * 0.0035f + field.O2);
            float n2 = Mathf.PerlinNoise(x * 0.0095f + field.O3, z * 0.0095f + field.O4);
            float n3 = Mathf.PerlinNoise(x * 0.0230f + field.O2, z * 0.0230f + field.O1);
            float fbm = n1 * 0.58f + n2 * 0.28f + n3 * 0.14f;
            // Interior lowland floor sits just above sea level; island mask drops edges below it.
            float lowland = SeaLevel / TerrainHeight - 0.004f;
            return (lowland + Mathf.Pow(fbm, 1.25f) * 0.18f) * island;
        }

        private void BuildTerrain(NoiseField field, float[] plateau)
        {
            float step = GameInfo.MapSizeMeters / (HeightmapResolution - 1);
            float[,] heights = new float[HeightmapResolution, HeightmapResolution];

            for (int z = 0; z < HeightmapResolution; z++)
            {
                float wz = -MapHalf + z * step;
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float wx = -MapHalf + x * step;
                    float y = RawHeight01(wx, wz, field) * TerrainHeight;

                    // Flatten each POI disc toward its plateau so building bases sit level.
                    for (int p = 0; p < Pois.Count; p++)
                    {
                        PoiInfo poi = Pois[p];
                        float dx = wx - poi.Center.x;
                        float dz = wz - poi.Center.z;
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        float inner = poi.Radius * 0.72f;
                        float outer = poi.Radius * 1.18f;
                        if (dist < outer)
                        {
                            float w = 1f - Smooth01((dist - inner) / (outer - inner));
                            y = Mathf.Lerp(y, plateau[p], w);
                        }
                    }

                    heights[z, x] = Mathf.Clamp01(y / TerrainHeight);
                }
            }

            TerrainData data = new TerrainData();
            data.heightmapResolution = HeightmapResolution;
            data.size = new Vector3(GameInfo.MapSizeMeters, TerrainHeight, GameInfo.MapSizeMeters);
            data.SetHeights(0, 0, heights);

            // Without a terrain layer the URP terrain shader has nothing to sample and the whole
            // island renders blown-out white in a player build. One procedural grass layer fixes it.
            _terrainLayer = CreateTerrainLayer();
            data.terrainLayers = new[] { _terrainLayer };
            _terrainData = data;

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.layer = GameInfo.LayerWorld;
            go.transform.position = new Vector3(-MapHalf, 0f, -MapHalf);
            go.transform.rotation = Quaternion.identity;
            _terrainGo = go;

            Terrain terrain = go.GetComponent<Terrain>();
            if (terrain == null) terrain = go.AddComponent<Terrain>();
            terrain.terrainData = data;
            // In a player build the default template is Hidden/InternalErrorShader, not null,
            // so a plain null check never replaces it and the whole island renders magenta.
            string currentShader = terrain.materialTemplate != null && terrain.materialTemplate.shader != null
                ? terrain.materialTemplate.shader.name
                : "";
            if (terrain.materialTemplate == null || currentShader.Contains("InternalError"))
            {
                Material terrainMat = CreateTerrainMaterial();
                if (terrainMat != null)
                {
                    _materials.Add(terrainMat);
                    terrain.materialTemplate = terrainMat;
                }
            }
            TerrainCollider collider = go.GetComponent<TerrainCollider>();
            if (collider == null) collider = go.AddComponent<TerrainCollider>();
            collider.terrainData = data;
            terrain.Flush();
            _terrain = terrain;
        }

        private TerrainLayer _terrainLayer;

        private static TerrainLayer CreateTerrainLayer()
        {
            var tex = ProceduralTextures.Grass(512);
            return new TerrainLayer
            {
                diffuseTexture = tex,
                tileSize = new Vector2(7f, 7f),
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = Vector4.one,
            };
        }

        private static Material CreateTerrainMaterial()
        {
            // Resources asset pins the terrain shader into the player build; Shader.Find alone
            // returns null there and the whole island turns magenta.
            Material seeded = Resources.Load<Material>("DefaultTerrain");
            Shader shader = seeded != null ? seeded.shader : null;
            if (shader == null || !shader.isSupported) shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Nature/Terrain/Diffuse");
            if (shader == null || !shader.isSupported) return null;
            Material material = new Material(shader) { name = "IslandTerrain" };
            Color tint = Color.white;   // let the layer texture carry the colour
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            return material;
        }

        private void PlaceBuildings(Transform parent, Rng rng)
        {
            const float DiscFraction = 0.9f;
            for (int p = 0; p < Pois.Count; p++)
            {
                PoiInfo poi = Pois[p];
                int count = Mathf.Clamp(Mathf.RoundToInt(poi.Radius * 0.62f), 40, 58);
                float phase = NextFloat(rng, 0f, FullTurn);

                // Golden-angle spiral spreads buildings evenly without rejection sampling.
                for (int i = 0; i < count; i++)
                {
                    float t = (i + 0.5f) / count;
                    float radial = Mathf.Sqrt(t) * poi.Radius * DiscFraction + NextFloat(rng, -2.5f, 2.5f);
                    float angle = i * GoldenAngle + phase + NextFloat(rng, -0.18f, 0.18f);
                    float x = Mathf.Clamp(poi.Center.x + Mathf.Cos(angle) * radial, -MapHalf + 80f, MapHalf - 80f);
                    float z = Mathf.Clamp(poi.Center.z + Mathf.Sin(angle) * radial, -MapHalf + 80f, MapHalf - 80f);
                    float groundY = SampleHeight(x, z) - 0.03f;

                    BuildingKind kind = PickKind(poi.Name, rng);
                    float yaw = NextFloat(rng, 0f, 360f);
                    BuildingInfo info = BuildingFactory.Create(parent, kind, new Vector3(x, groundY, z), yaw, rng);
                    _meshes.Add(info.Mesh);
                    AddInteriorLoot(info, rng);
                }
            }
        }

        private void AddInteriorLoot(BuildingInfo info, Rng rng)
        {
            int lootCount = 1 + rng.Next(0, 2);
            float halfX = Mathf.Max(0.6f, info.Width * 0.5f - info.WallThickness - 0.7f);
            float halfZ = Mathf.Max(0.6f, info.Depth * 0.5f - info.WallThickness - 0.7f);
            float lootY = info.Root.transform.position.y + BuildingFactory.FloorTopHeight + LootHeightAboveGround;
            for (int i = 0; i < lootCount; i++)
            {
                Vector3 local = new Vector3(NextFloat(rng, -halfX, halfX), 0f, NextFloat(rng, -halfZ, halfZ));
                Vector3 world = info.Root.transform.TransformPoint(local);
                world.y = lootY;
                LootSpots.Add(world);
            }
        }

        private void PlacePoiPoints(Rng rng)
        {
            for (int p = 0; p < Pois.Count; p++)
            {
                PoiInfo poi = Pois[p];
                float phase = NextFloat(rng, 0f, FullTurn);

                for (int i = 0; i < SpawnPointsPerPoi; i++)
                {
                    float angle = phase + FullTurn * i / SpawnPointsPerPoi + NextFloat(rng, -0.2f, 0.2f);
                    float radius = poi.Radius + NextFloat(rng, 12f, 30f);
                    float x = poi.Center.x + Mathf.Cos(angle) * radius;
                    float z = poi.Center.z + Mathf.Sin(angle) * radius;
                    SpawnPoints.Add(new Vector3(x, SampleHeight(x, z) + SpawnHeightAboveGround, z));
                }

                for (int i = 0; i < WaypointsPerPoi; i++)
                {
                    float t = (i + 0.5f) / WaypointsPerPoi;
                    float angle = i * GoldenAngle + phase + NextFloat(rng, -0.12f, 0.12f);
                    float radius = poi.Radius * (0.35f + 0.68f * Mathf.Sqrt(t)) + NextFloat(rng, -2f, 2f);
                    float x = poi.Center.x + Mathf.Cos(angle) * radius;
                    float z = poi.Center.z + Mathf.Sin(angle) * radius;
                    BotWaypoints.Add(new Vector3(x, SampleHeight(x, z) + 0.1f, z));
                }
                BotWaypoints.Add(new Vector3(poi.Center.x, SampleHeight(poi.Center.x, poi.Center.z) + 0.1f, poi.Center.z));

                for (int i = 0; i < RingLootPerPoi; i++)
                {
                    float angle = phase + FullTurn * i / RingLootPerPoi + NextFloat(rng, -0.35f, 0.35f);
                    float radius = poi.Radius * NextFloat(rng, 0.25f, 0.85f);
                    float x = poi.Center.x + Mathf.Cos(angle) * radius;
                    float z = poi.Center.z + Mathf.Sin(angle) * radius;
                    LootSpots.Add(new Vector3(x, SampleHeight(x, z) + LootHeightAboveGround, z));
                }
            }
        }

        private static BuildingKind PickKind(string poiName, Rng rng)
        {
            double r = rng.NextDouble();
            switch (poiName)
            {
                case "Askeri Us":
                    return r < 0.38 ? BuildingKind.Warehouse : (r < 0.70 ? BuildingKind.House : BuildingKind.Tower);
                case "Liman":
                    return r < 0.65 ? BuildingKind.Warehouse : (r < 0.95 ? BuildingKind.House : BuildingKind.Tower);
                case "Koy":
                    return r < 0.82 ? BuildingKind.House : (r < 0.94 ? BuildingKind.Warehouse : BuildingKind.Tower);
                case "Fabrika":
                    return r < 0.70 ? BuildingKind.Warehouse : (r < 0.90 ? BuildingKind.House : BuildingKind.Tower);
                default:
                    return r < 0.45 ? BuildingKind.Tower : (r < 0.92 ? BuildingKind.House : BuildingKind.Warehouse);
            }
        }

        private static float NextFloat(Rng rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
