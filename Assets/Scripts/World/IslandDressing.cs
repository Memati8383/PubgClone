using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Rng = System.Random;

namespace PubgClone
{
    /// <summary>
    /// Fills the island outside the POI discs with merged-mesh vegetation and drops a prop set
    /// into every POI. Each variant collapses into ONE mesh + ONE MaterialCache material, so the
    /// whole dressing costs a fixed handful of renderers regardless of instance count.
    /// No colliders: dressing must never block movement.
    /// </summary>
    public static class IslandDressing
    {
        private const float SeaLevelClearance = 5f;   // vegetation only where terrain clears the water line
        private const float PoiClearance = 6f;        // keeps trunks off the flattened POI rim
        private const float MapEdgeMargin = 14f;      // terrain clamp inside SampleHeight starts at 0.01
        private const float GoldenAngle = 2.39996323f;
        private const float FullTurn = 6.2831853f;
        private const float TrunkSink = 0.15f;
        private const float GoldenFraction = 0.6180339887f;

        private enum Kind
        {
            Trunk = 0,
            FoliageA,
            FoliageB,
            FoliageC,
            RockA,
            RockB,
            Bush,
            ContainerBlue,
            ContainerRed,
            Watchtower,
            Tent,
            Sandbag,
            Barrel,
            Count,
        }

        private sealed class Bucket
        {
            public Mesh Variant;
            public Material Material;
            public Matrix4x4 Local = Matrix4x4.identity;
            public bool IsModel;
            public GameObject Prefab;
            public readonly List<Matrix4x4> Instances = new List<Matrix4x4>(128);
        }

        private struct Part
        {
            public Mesh Source;
            public Matrix4x4 Local;
        }

        // Merged meshes outlive Build() because the MeshRenderer points at them; the next
        // Build() (or a fresh Generate()) reclaims them before allocation.
        private static readonly List<Mesh> _owned = new List<Mesh>(16);
        private static Mesh _cubeSrc;
        private static Mesh _cylinderSrc;
        private static Mesh _sphereSrc;

        private static Mesh CubeSrc => _cubeSrc != null ? _cubeSrc : (_cubeSrc = PrimitiveMesh(PrimitiveType.Cube));
        private static Mesh CylinderSrc => _cylinderSrc != null ? _cylinderSrc : (_cylinderSrc = PrimitiveMesh(PrimitiveType.Cylinder));
        private static Mesh SphereSrc => _sphereSrc != null ? _sphereSrc : (_sphereSrc = PrimitiveMesh(PrimitiveType.Sphere));

        /// <summary>
        /// Builds all dressing under <paramref name="parent"/> and returns the dressing root.
        /// Deterministic for a given seed and height sampler.
        /// </summary>
        public static Transform Build(Transform parent, int seed, List<PoiInfo> pois, System.Func<float, float, float> sampleHeight)
        {
            DestroyOwned();

            GameObject rootObject = new GameObject("Dressing");
            Transform root = rootObject.transform;
            root.SetParent(parent, false);

            if (sampleHeight == null) sampleHeight = (x, z) => 0f;
            if (pois == null) pois = new List<PoiInfo>();

            Rng rng = new Rng(unchecked(seed * 73856093) ^ 0x2E5A17);
            float limit = GameInfo.MapSizeMeters * 0.5f - MapEdgeMargin;

            EnsurePrimitiveSources();

            Bucket[] buckets = new Bucket[(int)Kind.Count];
            for (int i = 0; i < buckets.Length; i++) buckets[i] = new Bucket();

            HashSet<Mesh> temps = new HashSet<Mesh>();

            Mesh cone = BuildConeMesh(8);
            temps.Add(cone);
            Mesh prism = BuildPrismMesh();
            temps.Add(prism);
            Mesh lowSphere = BuildLowSphere(8, 6);
            temps.Add(lowSphere);

            ConfigureBuckets(buckets, cone, prism, lowSphere, temps);
            ApplyModelOverrides(buckets);

            PlaceVegetation(buckets, rng, pois, sampleHeight, limit);
            PlaceProps(buckets, rng, pois, sampleHeight, limit);

            for (int i = 0; i < buckets.Length; i++)
            {
                Emit(root, buckets[i]);
                if (buckets[i].Variant != null) temps.Add(buckets[i].Variant);
            }

            foreach (Mesh temp in temps)
            {
                if (temp != null) DestroyTracked(temp);
            }

            return root;
        }

        private static void ConfigureBuckets(Bucket[] buckets, Mesh cone, Mesh prism, Mesh lowSphere, HashSet<Mesh> temps)
        {
            Mesh trunkUnit = CombineParts("TrunkUnit", new List<Part>
            {
                CylinderBase(CylinderSrc, Vector3.zero, 0.5f, 1f),
            });
            temps.Add(trunkUnit);
            Assign(buckets, Kind.Trunk, trunkUnit, TrunkColor);

            Mesh foliageA = CombineParts("FoliageA", new List<Part>
            {
                SphereAt(SphereSrc, new Vector3(0f, 5.00f, 0f), 1.70f, 1.55f, 1.70f),
                SphereAt(SphereSrc, new Vector3(0.35f, 6.05f, -0.30f), 1.15f, 1.05f, 1.15f),
            });
            temps.Add(foliageA);
            Assign(buckets, Kind.FoliageA, foliageA, FoliageDark);

            Mesh foliageB = CombineParts("FoliageB", new List<Part>
            {
                ConeBase(cone, new Vector3(0f, 2.40f, 0f), 1.75f, 2.80f),
                ConeBase(cone, new Vector3(0f, 4.20f, 0f), 1.35f, 2.40f),
                ConeBase(cone, new Vector3(0f, 5.90f, 0f), 0.95f, 1.80f),
            });
            temps.Add(foliageB);
            Assign(buckets, Kind.FoliageB, foliageB, FoliageMid);

            Mesh foliageC = CombineParts("FoliageC", new List<Part>
            {
                ConeBase(cone, new Vector3(0f, 2.50f, 0f), 1.50f, 2.70f),
                SphereAt(SphereSrc, new Vector3(0f, 5.50f, 0f), 1.30f, 1.25f, 1.30f),
                SphereAt(SphereSrc, new Vector3(-0.30f, 6.40f, 0.25f), 0.75f, 0.70f, 0.75f),
            });
            temps.Add(foliageC);
            Assign(buckets, Kind.FoliageC, foliageC, FoliageOlive);

            Mesh rockA = CombineParts("RockA", new List<Part>
            {
                SphereAt(SphereSrc, new Vector3(0f, 0.42f, 0f), 0.95f, 0.55f, 0.85f),
                BoxAt(CubeSrc, new Vector3(0.35f, 0.28f, 0.20f), new Vector3(0.70f, 0.50f, 0.60f), 28f),
            });
            temps.Add(rockA);
            Assign(buckets, Kind.RockA, rockA, RockLight);

            Mesh rockB = CombineParts("RockB", new List<Part>
            {
                SphereAt(SphereSrc, new Vector3(0f, 0.50f, 0f), 0.85f, 0.68f, 0.80f),
                BoxAt(CubeSrc, new Vector3(-0.30f, 0.48f, 0.25f), new Vector3(1.10f, 0.95f, 0.90f), 41f),
            });
            temps.Add(rockB);
            Assign(buckets, Kind.RockB, rockB, RockDark);

            // Low-poly clumps keep the bush bucket's triangle count at a fraction of a primitive sphere pile.
            Mesh bush = CombineParts("Bush", new List<Part>
            {
                SphereAt(lowSphere, new Vector3(0f, 0.45f, 0f), 0.60f, 0.50f, 0.60f),
                SphereAt(lowSphere, new Vector3(0.45f, 0.35f, 0.15f), 0.42f, 0.38f, 0.42f),
                SphereAt(lowSphere, new Vector3(-0.35f, 0.32f, -0.30f), 0.38f, 0.34f, 0.38f),
            });
            temps.Add(bush);
            Assign(buckets, Kind.Bush, bush, BushGreen);

            Mesh container = CombineParts("Container", new List<Part>
            {
                BoxAt(CubeSrc, new Vector3(0f, 1.30f, 0f), new Vector3(6.00f, 2.60f, 2.40f)),
                BoxAt(CubeSrc, new Vector3(0f, 2.64f, 0f), new Vector3(6.10f, 0.10f, 2.50f)),
                BoxAt(CubeSrc, new Vector3(-2.92f, 1.30f, 0f), new Vector3(0.14f, 2.64f, 2.44f)),
                BoxAt(CubeSrc, new Vector3(2.92f, 1.30f, 0f), new Vector3(0.14f, 2.64f, 2.44f)),
            });
            temps.Add(container);
            Assign(buckets, Kind.ContainerBlue, container, ContainerBlueColor);
            Assign(buckets, Kind.ContainerRed, container, ContainerRedColor);

            Mesh tower = CombineParts("Watchtower", new List<Part>
            {
                BoxAt(CubeSrc, new Vector3(-1.30f, 1.70f, -1.30f), new Vector3(0.22f, 3.40f, 0.22f)),
                BoxAt(CubeSrc, new Vector3(1.30f, 1.70f, -1.30f), new Vector3(0.22f, 3.40f, 0.22f)),
                BoxAt(CubeSrc, new Vector3(-1.30f, 1.70f, 1.30f), new Vector3(0.22f, 3.40f, 0.22f)),
                BoxAt(CubeSrc, new Vector3(1.30f, 1.70f, 1.30f), new Vector3(0.22f, 3.40f, 0.22f)),
                BoxAt(CubeSrc, new Vector3(0f, 1.70f, -1.30f), new Vector3(2.60f, 0.12f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(0f, 1.70f, 1.30f), new Vector3(2.60f, 0.12f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(0f, 3.50f, 0f), new Vector3(3.60f, 0.20f, 3.60f)),
                BoxAt(CubeSrc, new Vector3(-1.70f, 4.10f, -1.70f), new Vector3(0.12f, 1.00f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(1.70f, 4.10f, -1.70f), new Vector3(0.12f, 1.00f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(-1.70f, 4.10f, 1.70f), new Vector3(0.12f, 1.00f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(1.70f, 4.10f, 1.70f), new Vector3(0.12f, 1.00f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(0f, 4.55f, -1.70f), new Vector3(3.50f, 0.10f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(0f, 4.55f, 1.70f), new Vector3(3.50f, 0.10f, 0.12f)),
                BoxAt(CubeSrc, new Vector3(-1.70f, 4.55f, 0f), new Vector3(0.12f, 0.10f, 3.50f)),
                BoxAt(CubeSrc, new Vector3(1.70f, 4.55f, 0f), new Vector3(0.12f, 0.10f, 3.50f)),
                BoxAt(CubeSrc, new Vector3(-1.55f, 4.70f, -1.55f), new Vector3(0.14f, 2.20f, 0.14f)),
                BoxAt(CubeSrc, new Vector3(1.55f, 4.70f, -1.55f), new Vector3(0.14f, 2.20f, 0.14f)),
                BoxAt(CubeSrc, new Vector3(-1.55f, 4.70f, 1.55f), new Vector3(0.14f, 2.20f, 0.14f)),
                BoxAt(CubeSrc, new Vector3(1.55f, 4.70f, 1.55f), new Vector3(0.14f, 2.20f, 0.14f)),
                BoxAt(CubeSrc, new Vector3(0f, 5.90f, 0f), new Vector3(4.40f, 0.18f, 4.40f)),
            });
            temps.Add(tower);
            Assign(buckets, Kind.Watchtower, tower, TowerWood);

            Assign(buckets, Kind.Tent, prism, TentCanvas);

            Mesh sandbag = CombineParts("SandbagWall", new List<Part>
            {
                BoxAt(CubeSrc, new Vector3(-0.92f, 0.21f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
                BoxAt(CubeSrc, new Vector3(0.00f, 0.21f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
                BoxAt(CubeSrc, new Vector3(0.92f, 0.21f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
                BoxAt(CubeSrc, new Vector3(-0.46f, 0.62f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
                BoxAt(CubeSrc, new Vector3(0.46f, 0.62f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
                BoxAt(CubeSrc, new Vector3(0.00f, 1.03f, 0f), new Vector3(0.88f, 0.42f, 0.50f)),
            });
            temps.Add(sandbag);
            Assign(buckets, Kind.Sandbag, sandbag, SandbagTan);

            Mesh barrel = CombineParts("Barrel", new List<Part>
            {
                CylinderBase(CylinderSrc, Vector3.zero, 0.32f, 1.12f),
                CylinderBase(CylinderSrc, new Vector3(0f, 0.38f, 0f), 0.345f, 0.08f),
                CylinderBase(CylinderSrc, new Vector3(0f, 0.72f, 0f), 0.345f, 0.08f),
            });
            temps.Add(barrel);
            Assign(buckets, Kind.Barrel, barrel, BarrelOlive);
        }

        private static void ApplyModelOverrides(Bucket[] buckets)
        {
            var cfg = VisualConfig.Load();
            if (cfg == null) return;
            // Trees ride on the three foliage buckets so all three variants get used.
            TryOverride(buckets, Kind.FoliageA, cfg.treeModel);
            TryOverride(buckets, Kind.FoliageB, cfg.treeModelB);
            TryOverride(buckets, Kind.FoliageC, cfg.treeModelC);
            TryOverride(buckets, Kind.RockA, cfg.rockModel);
            TryOverride(buckets, Kind.RockB, cfg.rockModel);
            TryOverride(buckets, Kind.Bush, cfg.bushModel);
            TryOverride(buckets, Kind.ContainerBlue, cfg.containerModel);
            TryOverride(buckets, Kind.ContainerRed, cfg.containerModel);
            TryOverride(buckets, Kind.Watchtower, cfg.watchtowerModel);
            TryOverride(buckets, Kind.Tent, cfg.tentModel);
            TryOverride(buckets, Kind.Barrel, cfg.barrelModel);
        }

        private static void TryOverride(Bucket[] buckets, Kind kind, GameObject prefab)
        {
            if (prefab == null) return;
            var mf = prefab.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return;
            var mr = mf.GetComponent<Renderer>();
            if (mr == null || mr.sharedMaterial == null) return;
            var bucket = buckets[(int)kind];
            bucket.Variant = mf.sharedMesh;
            bucket.Material = mr.sharedMaterial;
            bucket.Local = mf.transform.localToWorldMatrix;
            bucket.IsModel = true;
            bucket.Prefab = prefab;
        }

        private static void Assign(Bucket[] buckets, Kind kind, Mesh variant, Color color)
        {
            Bucket bucket = buckets[(int)kind];
            bucket.Variant = variant;
            Material material = MaterialCache.Get(color);
            // MaterialCache hands back shared materials; the instancing flag is safe to set there.
            if (material != null) material.enableInstancing = true;
            bucket.Material = material;
        }

        // ---------------------------------------------------------------- placement

        private static void PlaceVegetation(Bucket[] buckets, Rng rng, List<PoiInfo> pois, System.Func<float, float, float> sampleHeight, float limit)
        {
            int target = 250 + rng.Next(0, 151);
            int placed = 0;
            int attempts = 0;
            int maxAttempts = target * 40;

            Bucket trunk = buckets[(int)Kind.Trunk];
            Bucket foliageA = buckets[(int)Kind.FoliageA];
            Bucket foliageB = buckets[(int)Kind.FoliageB];
            Bucket foliageC = buckets[(int)Kind.FoliageC];
            Bucket rockA = buckets[(int)Kind.RockA];
            Bucket rockB = buckets[(int)Kind.RockB];
            Bucket bush = buckets[(int)Kind.Bush];

            while (placed < target && attempts < maxAttempts)
            {
                attempts++;
                float x = NextFloat(rng, -limit, limit);
                float z = NextFloat(rng, -limit, limit);
                float groundY = sampleHeight(x, z);
                if (groundY <= SeaLevelClearance) continue;
                if (IsInsidePoi(pois, x, z)) continue;

                double pick = rng.NextDouble();
                float yaw = NextFloat(rng, 0f, 360f);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                Vector3 basePos = new Vector3(x, groundY - TrunkSink, z);

                if (pick < 0.36)
                {
                    float s = NextFloat(rng, 0.85f, 1.10f);
                    AddTree(trunk, foliageA, basePos, rot, s, NextFloat(rng, 0.24f, 0.32f), 3.50f);
                }
                else if (pick < 0.56)
                {
                    float s = NextFloat(rng, 0.85f, 1.10f);
                    AddTree(trunk, foliageB, basePos, rot, s, NextFloat(rng, 0.21f, 0.28f), 3.60f);
                }
                else if (pick < 0.72)
                {
                    float s = NextFloat(rng, 0.85f, 1.10f);
                    AddTree(trunk, foliageC, basePos, rot, s, NextFloat(rng, 0.23f, 0.30f), 3.40f);
                }
                else if (pick < 0.80)
                {
                    float s = NextFloat(rng, 0.70f, 1.35f);
                    rockA.Instances.Add(Matrix4x4.TRS(new Vector3(x, groundY - 0.10f, z), rot, new Vector3(s, s, s)));
                }
                else if (pick < 0.90)
                {
                    float s = NextFloat(rng, 0.70f, 1.35f);
                    rockB.Instances.Add(Matrix4x4.TRS(new Vector3(x, groundY - 0.10f, z), rot, new Vector3(s, s, s)));
                }
                else
                {
                    float s = NextFloat(rng, 0.75f, 1.25f);
                    bush.Instances.Add(Matrix4x4.TRS(new Vector3(x, groundY - 0.05f, z), rot, new Vector3(s, s, s)));
                }

                placed++;
            }
        }

        private static void AddTree(Bucket trunk, Bucket foliage, Vector3 basePos, Quaternion rot, float scale, float radius, float height)
        {
            if (foliage.IsModel || trunk.IsModel)
            {
                // Real tree mesh: the foliage bucket carries the whole tree, trunk stays empty.
                Bucket target = foliage.IsModel ? foliage : trunk;
                target.Instances.Add(Matrix4x4.TRS(basePos, rot, Vector3.one * scale));
                return;
            }
            trunk.Instances.Add(Matrix4x4.TRS(basePos, rot, new Vector3(radius * 2f * scale, height * scale, radius * 2f * scale)));
            foliage.Instances.Add(Matrix4x4.TRS(basePos, rot, new Vector3(scale, scale, scale)));
        }

        private static void PlaceProps(Bucket[] buckets, Rng rng, List<PoiInfo> pois, System.Func<float, float, float> sampleHeight, float limit)
        {
            for (int p = 0; p < pois.Count; p++)
            {
                PoiInfo poi = pois[p];
                float phase = NextFloat(rng, 0f, FullTurn);
                int index = 0;

                int containers = 2 + rng.Next(0, 2); // 2..3
                for (int i = 0; i < containers; i++)
                {
                    Vector3 pos = PoiSpot(poi, phase, index++, sampleHeight, limit, 0.45f, 0.92f);
                    float yaw = Mathf.Round(NextFloat(rng, 0f, 360f) / 90f) * 90f;
                    Bucket target = buckets[(int)(i % 2 == 0 ? Kind.ContainerBlue : Kind.ContainerRed)];
                    target.Instances.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
                }

                for (int i = 0; i < 2; i++)
                {
                    Vector3 pos = PoiSpot(poi, phase, index++, sampleHeight, limit, 0.40f, 0.90f);
                    float yaw = NextFloat(rng, 0f, 360f);
                    buckets[(int)Kind.Watchtower].Instances.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
                }

                int tents = 3 + rng.Next(0, 2); // 3..4
                for (int i = 0; i < tents; i++)
                {
                    Vector3 pos = PoiSpot(poi, phase, index++, sampleHeight, limit, 0.35f, 0.90f);
                    float yaw = NextFloat(rng, 0f, 360f);
                    Vector3 scale = buckets[(int)Kind.Tent].IsModel
                        ? Vector3.one * NextFloat(rng, 0.85f, 1.15f)
                        : new Vector3(NextFloat(rng, 2.4f, 3.2f), NextFloat(rng, 1.8f, 2.2f), NextFloat(rng, 2.0f, 2.6f));
                    buckets[(int)Kind.Tent].Instances.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), scale));
                }

                int sandbags = 8 + rng.Next(0, 3); // 8..10
                for (int i = 0; i < sandbags; i++)
                {
                    Vector3 pos = PoiSpot(poi, phase, index++, sampleHeight, limit, 0.30f, 0.94f);
                    float yaw = NextFloat(rng, 0f, 360f);
                    buckets[(int)Kind.Sandbag].Instances.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
                }

                int barrels = 6 + rng.Next(0, 3); // 6..8
                for (int i = 0; i < barrels; i++)
                {
                    Vector3 pos = PoiSpot(poi, phase, index++, sampleHeight, limit, 0.30f, 0.94f);
                    float yaw = NextFloat(rng, 0f, 360f);
                    buckets[(int)Kind.Barrel].Instances.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
                }
            }
        }

        private static Vector3 PoiSpot(PoiInfo poi, float phase, int index, System.Func<float, float, float> sampleHeight, float limit, float minFraction, float maxFraction)
        {
            float angle = phase + index * GoldenAngle;
            float frac = index * GoldenFraction + phase / FullTurn;
            frac -= Mathf.Floor(frac);
            float radius = poi.Radius * Mathf.Lerp(minFraction, maxFraction, frac);
            float x = Mathf.Clamp(poi.Center.x + Mathf.Cos(angle) * radius, -limit, limit);
            float z = Mathf.Clamp(poi.Center.z + Mathf.Sin(angle) * radius, -limit, limit);
            return new Vector3(x, sampleHeight(x, z), z);
        }

        private static bool IsInsidePoi(List<PoiInfo> pois, float x, float z)
        {
            for (int i = 0; i < pois.Count; i++)
            {
                PoiInfo poi = pois[i];
                float dx = x - poi.Center.x;
                float dz = z - poi.Center.z;
                float keepOut = poi.Radius + PoiClearance;
                if (dx * dx + dz * dz < keepOut * keepOut) return true;
            }
            return false;
        }

        private static float NextFloat(Rng rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        // ---------------------------------------------------------------- emit

        private const int MaxChunkVertices = 48000;

        private static void Emit(Transform root, Bucket bucket)
        {
            if (bucket.Variant == null || bucket.Instances.Count == 0) return;

            if (bucket.Prefab != null)
            {
                // Imported meshes are not readable, so CombineMeshes refuses them. Instance the
                // prefab instead — same transform matrices, real materials.
                for (int i = 0; i < bucket.Instances.Count; i++)
                {
                    Matrix4x4 m = bucket.Instances[i] * bucket.Local;
                    var inst = Object.Instantiate(bucket.Prefab, root);
                    inst.transform.position = m.GetColumn(3);
                    inst.transform.rotation = m.rotation;
                    inst.transform.localScale = m.lossyScale;
                    inst.layer = GameInfo.LayerWorld;
                }
                return;
            }

            // Merged buckets used to become one mesh. Real prop meshes pushed a single bucket past
            // what the Mali Vulkan vertex buffer wants in one render pass, so emit in chunks.
            int perMesh = Mathf.Max(1, bucket.Variant.vertexCount);
            int perChunk = Mathf.Max(1, MaxChunkVertices / perMesh);
            for (int start = 0; start < bucket.Instances.Count; start += perChunk)
            {
                int count = Mathf.Min(perChunk, bucket.Instances.Count - start);
                CombineInstance[] combine = new CombineInstance[count];
                for (int i = 0; i < count; i++)
                {
                    combine[i].mesh = bucket.Variant;
                    combine[i].transform = bucket.Instances[start + i] * bucket.Local;
                }

                Mesh merged = new Mesh
                {
                    name = bucket.Variant.name + "_x" + count,
                    indexFormat = IndexFormat.UInt32,
                };
                merged.CombineMeshes(combine, true, true);
                merged.RecalculateBounds();
                _owned.Add(merged);

                GameObject go = new GameObject(bucket.Variant.name + (start == 0 ? "" : "_" + start));
                go.transform.SetParent(root, false);
                go.layer = GameInfo.LayerWorld;
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = bucket.Material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private static void DestroyOwned()
        {
            for (int i = 0; i < _owned.Count; i++) DestroyTracked(_owned[i]);
            _owned.Clear();
        }

        private static void DestroyTracked(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        // ---------------------------------------------------------------- mesh sources

        private static void EnsurePrimitiveSources()
        {
            // Primitive meshes come from the built-in resources; only the temp GO is thrown away.
            if (_cubeSrc == null) _cubeSrc = PrimitiveMesh(PrimitiveType.Cube);
            if (_cylinderSrc == null) _cylinderSrc = PrimitiveMesh(PrimitiveType.Cylinder);
            if (_sphereSrc == null) _sphereSrc = PrimitiveMesh(PrimitiveType.Sphere);
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            temp.SetActive(false);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            DestroyTracked(temp);
            return mesh;
        }

        private static Part BoxAt(Mesh cube, Vector3 center, Vector3 size, float yawDegrees = 0f)
        {
            return new Part
            {
                Source = cube,
                Local = Matrix4x4.TRS(center, Quaternion.Euler(0f, yawDegrees, 0f), size),
            };
        }

        private static Part SphereAt(Mesh sphere, Vector3 center, float radiusX, float radiusY, float radiusZ)
        {
            // Unity's sphere is 1 m across; scaling by 2*radius matches the radius convention used above.
            return new Part
            {
                Source = sphere,
                Local = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(radiusX * 2f, radiusY * 2f, radiusZ * 2f)),
            };
        }

        private static Part CylinderBase(Mesh cylinder, Vector3 baseCenter, float radius, float height)
        {
            // Unity's cylinder is 2 m tall (y in -1..1) and 1 m wide, so the scale halves Y.
            Vector3 center = new Vector3(baseCenter.x, baseCenter.y + height * 0.5f, baseCenter.z);
            return new Part
            {
                Source = cylinder,
                Local = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(radius * 2f, height * 0.5f, radius * 2f)),
            };
        }

        private static Part ConeBase(Mesh cone, Vector3 baseCenter, float radius, float height, float yawDegrees = 0f)
        {
            return new Part
            {
                Source = cone,
                Local = Matrix4x4.TRS(baseCenter, Quaternion.Euler(0f, yawDegrees, 0f), new Vector3(radius * 2f, height, radius * 2f)),
            };
        }

        private static Mesh CombineParts(string name, List<Part> parts)
        {
            CombineInstance[] combine = new CombineInstance[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                combine[i].mesh = parts[i].Source;
                combine[i].transform = parts[i].Local;
            }
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Unity ships no cone primitive; 8 segments is enough for the blockout silhouette.
        private static Mesh BuildConeMesh(int segments)
        {
            MeshBuilder builder = new MeshBuilder();
            Vector3 apex = new Vector3(0f, 1f, 0f);
            Vector3 baseCenter = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float a0 = FullTurn * i / segments;
                float a1 = FullTurn * (i + 1) / segments;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                Vector3 outward = new Vector3(p0.x + p1.x, 0.5f, p0.z + p1.z);
                builder.AddTriangle(p0, apex, p1, outward);
                builder.AddTriangle(baseCenter, p0, p1, Vector3.down);
            }
            return builder.ToMesh("Cone");
        }

        // Unit tent prism: 1 m wide (x), 1 m deep (z), ridge at y=1 running along z.
        private static Mesh BuildPrismMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f);
            Vector3 b = new Vector3(0.5f, 0f, -0.5f);
            Vector3 c = new Vector3(0.5f, 0f, 0.5f);
            Vector3 d = new Vector3(-0.5f, 0f, 0.5f);
            Vector3 e = new Vector3(0f, 1f, -0.5f);
            Vector3 f = new Vector3(0f, 1f, 0.5f);
            builder.AddQuad(b, c, f, e, new Vector3(0.7f, 0.7f, 0f));
            builder.AddQuad(d, a, e, f, new Vector3(-0.7f, 0.7f, 0f));
            builder.AddTriangle(a, b, e, Vector3.back);
            builder.AddTriangle(c, d, f, Vector3.forward);
            return builder.ToMesh("TentPrism");
        }

        private static Mesh BuildLowSphere(int segments, int rings)
        {
            MeshBuilder builder = new MeshBuilder();
            for (int r = 0; r < rings; r++)
            {
                float phi0 = Mathf.PI * r / rings;
                float phi1 = Mathf.PI * (r + 1) / rings;
                for (int s = 0; s < segments; s++)
                {
                    float a0 = FullTurn * s / segments;
                    float a1 = FullTurn * (s + 1) / segments;
                    Vector3 p00 = SpherePoint(a0, phi0);
                    Vector3 p10 = SpherePoint(a1, phi0);
                    Vector3 p01 = SpherePoint(a0, phi1);
                    Vector3 p11 = SpherePoint(a1, phi1);
                    Vector3 outward = (p00 + p10 + p01 + p11).normalized;
                    if (r == 0) builder.AddTriangle(p00, p01, p11, outward);
                    else if (r == rings - 1) builder.AddTriangle(p00, p10, p01, outward);
                    else
                    {
                        builder.AddTriangle(p00, p10, p11, outward);
                        builder.AddTriangle(p00, p11, p01, outward);
                    }
                }
            }
            return builder.ToMesh("LowSphere");
        }

        private static Vector3 SpherePoint(float azimuth, float phi)
        {
            float sinPhi = Mathf.Sin(phi);
            return new Vector3(sinPhi * Mathf.Cos(azimuth) * 0.5f, Mathf.Cos(phi) * 0.5f, sinPhi * Mathf.Sin(azimuth) * 0.5f);
        }

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<Vector4> _tangents = new List<Vector4>();
            private readonly List<int> _tris = new List<int>();

            public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                    normal = -normal;
                }
                if (normal.sqrMagnitude < 1e-10f) return;
                normal.Normalize();

                int baseIndex = _verts.Count;
                AddVertex(a, normal);
                AddVertex(b, normal);
                AddVertex(c, normal);
                _tris.Add(baseIndex);
                _tris.Add(baseIndex + 1);
                _tris.Add(baseIndex + 2);
            }

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                AddTriangle(a, b, c, outward);
                AddTriangle(a, c, d, outward);
            }

            private void AddVertex(Vector3 p, Vector3 n)
            {
                _verts.Add(p);
                _normals.Add(n);
                _uvs.Add(new Vector2(p.x + p.z, p.y));
                _tangents.Add(new Vector4(1f, 0f, 0f, 1f));
            }

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.SetTangents(_tangents);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ---------------------------------------------------------------- colours

        private static readonly Color TrunkColor = new Color(0.30f, 0.22f, 0.14f, 1f);
        private static readonly Color FoliageDark = new Color(0.14f, 0.31f, 0.13f, 1f);
        private static readonly Color FoliageMid = new Color(0.20f, 0.40f, 0.15f, 1f);
        private static readonly Color FoliageOlive = new Color(0.33f, 0.46f, 0.19f, 1f);
        private static readonly Color RockLight = new Color(0.44f, 0.44f, 0.42f, 1f);
        private static readonly Color RockDark = new Color(0.33f, 0.33f, 0.32f, 1f);
        private static readonly Color BushGreen = new Color(0.18f, 0.33f, 0.14f, 1f);
        private static readonly Color ContainerBlueColor = new Color(0.13f, 0.30f, 0.52f, 1f);
        private static readonly Color ContainerRedColor = new Color(0.55f, 0.16f, 0.13f, 1f);
        private static readonly Color TowerWood = new Color(0.34f, 0.28f, 0.20f, 1f);
        private static readonly Color TentCanvas = new Color(0.42f, 0.42f, 0.29f, 1f);
        private static readonly Color SandbagTan = new Color(0.50f, 0.45f, 0.31f, 1f);
        private static readonly Color BarrelOlive = new Color(0.23f, 0.31f, 0.21f, 1f);
    }
}
