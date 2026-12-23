using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace PubgClone
{
    public enum BuildingKind { House = 0, Warehouse = 1, Tower = 2 }

    public struct BuildingInfo
    {
        public GameObject Root;
        public Mesh Mesh;
        public float Width;
        public float Depth;
        public float Height;
        public float WallThickness;
    }

    /// <summary>
    /// Enterable blockout building: Cube primitives merged into ONE mesh via Mesh.CombineMeshes,
    /// plus a handful of static BoxColliders on the same GameObject. Own your returned mesh.
    /// </summary>
    public static class BuildingFactory
    {
        public const float FloorTopHeight = 0.2f;

        private const float WallThickness = 0.3f;
        private const float RoofThickness = 0.25f;
        private const float DoorWidth = 1.4f;
        private const float DoorHeight = 2.2f;
        private const float WindowWidth = 1.2f;
        private const float WindowHeight = 1.2f;
        private const float DoorFrameWidth = 0.12f;
        private const float DoorFrameProtrusion = 0.06f;

        private struct BoxPart
        {
            public Vector3 Center;
            public Vector3 Size;
        }

        private struct Opening
        {
            public float Start;   // along-wall coordinate relative to wall start
            public float End;
            public float Bottom;  // local Y
            public float Top;
        }

        private static Mesh _cubeMesh;
        private static Material _material;

        public static BuildingInfo Create(Transform parent, BuildingKind kind, Vector3 groundPosition, float yawDegrees, Rng rng)
        {
            float width;
            float depth;
            float height;
            float windowSill;
            switch (kind)
            {
                case BuildingKind.Warehouse:
                    width = 11f + (float)rng.NextDouble() * 3f;    // 11 .. 14 m
                    depth = 8f + (float)rng.NextDouble() * 2f;     // 8 .. 10 m
                    height = 4.8f + (float)rng.NextDouble() * 0.6f;
                    windowSill = 1.6f;
                    break;
                case BuildingKind.Tower:
                    width = 6f + (float)rng.NextDouble() * 1.5f;   // 6 .. 7.5 m
                    depth = 6f + (float)rng.NextDouble() * 1.5f;
                    height = 6.8f + (float)rng.NextDouble() * 0.9f;
                    windowSill = 1.5f;
                    break;
                default:
                    width = 6.5f + (float)rng.NextDouble() * 3.5f; // 6.5 .. 10 m
                    depth = 6f + (float)rng.NextDouble() * 3f;     // 6 .. 9 m
                    height = 3.2f + (float)rng.NextDouble() * 0.3f;
                    windowSill = 1.0f;
                    break;
            }

            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float x0 = -halfW;
            float x1 = halfW;
            float z0 = -halfD;
            float z1 = halfD;
            float wallBottom = FloorTopHeight;
            float wallTop = height;
            float wallHeight = wallTop - wallBottom;

            List<BoxPart> parts = new List<BoxPart>(40);
            List<BoxPart> colliders = new List<BoxPart>(10);

            BoxPart floor = new BoxPart
            {
                Center = new Vector3(0f, FloorTopHeight * 0.5f, 0f),
                Size = new Vector3(width, FloorTopHeight, depth),
            };
            parts.Add(floor);
            colliders.Add(floor);

            // Front (south) wall: door gap plus an optional offset window.
            float maxDoorOffset = Mathf.Max(0f, halfW - 2.0f);
            float doorOffset = ((float)rng.NextDouble() * 2f - 1f) * maxDoorOffset;
            float doorU0 = halfW + doorOffset - DoorWidth * 0.5f;
            float doorU1 = doorU0 + DoorWidth;
            float doorTop = wallBottom + DoorHeight;

            float windowBottom = FloorTopHeight + windowSill;
            float windowTop = windowBottom + WindowHeight;

            int totalWindows = rng.Next(2, 5); // 2 .. 4
            bool southWindow = width >= 8f && totalWindows >= 3;
            int remaining = totalWindows - (southWindow ? 1 : 0);
            int northCount = (remaining >= 3 && width >= 9.5f) ? 2 : 1;
            remaining -= northCount;
            int eastCount = remaining > 0 ? 1 : 0;
            remaining -= eastCount;
            int westCount = remaining > 0 ? 1 : 0;

            List<Opening> southOpenings = new List<Opening>(3);
            southOpenings.Add(new Opening { Start = doorU0, End = doorU1, Bottom = wallBottom, Top = doorTop });
            if (southWindow)
            {
                // Put the window on whichever side of the door has room.
                float wu = doorOffset >= 0f
                    ? halfW + doorOffset - DoorWidth * 0.5f - 0.35f - WindowWidth * 0.5f
                    : halfW + doorOffset + DoorWidth * 0.5f + 0.35f + WindowWidth * 0.5f;
                if (wu - WindowWidth * 0.5f < 0.45f || wu + WindowWidth * 0.5f > width - 0.45f)
                {
                    wu = doorOffset >= 0f
                        ? halfW + doorOffset + DoorWidth * 0.5f + 0.35f + WindowWidth * 0.5f
                        : halfW + doorOffset - DoorWidth * 0.5f - 0.35f - WindowWidth * 0.5f;
                }
                if (wu - WindowWidth * 0.5f >= 0.45f && wu + WindowWidth * 0.5f <= width - 0.45f)
                {
                    southOpenings.Add(new Opening
                    {
                        Start = wu - WindowWidth * 0.5f,
                        End = wu + WindowWidth * 0.5f,
                        Bottom = windowBottom,
                        Top = windowTop,
                    });
                }
            }

            float sideLength = depth - 2f * WallThickness;
            List<Opening> northOpenings = MakeWindowOpenings(width, northCount, windowBottom, windowTop);
            List<Opening> eastOpenings = MakeWindowOpenings(sideLength, eastCount, windowBottom, windowTop);
            List<Opening> westOpenings = MakeWindowOpenings(sideLength, westCount, windowBottom, windowTop);

            AddWall(parts, southOpenings, new Vector3(x0, 0f, z0 + WallThickness * 0.5f), true, width, WallThickness, wallBottom, wallTop);
            AddWall(parts, northOpenings, new Vector3(x0, 0f, z1 - WallThickness * 0.5f), true, width, WallThickness, wallBottom, wallTop);
            AddWall(parts, eastOpenings, new Vector3(x1 - WallThickness * 0.5f, 0f, z0 + WallThickness), false, sideLength, WallThickness, wallBottom, wallTop);
            AddWall(parts, westOpenings, new Vector3(x0 + WallThickness * 0.5f, 0f, z0 + WallThickness), false, sideLength, WallThickness, wallBottom, wallTop);

            // Door frame: two jambs + lintel protruding slightly past both wall faces.
            float frameDepth = WallThickness + DoorFrameProtrusion * 2f;
            float xDoor0 = x0 + doorU0;
            float xDoor1 = x0 + doorU1;
            float zFront = z0 + WallThickness * 0.5f;
            float doorMidY = wallBottom + DoorHeight * 0.5f;
            float frameHeight = wallBottom + DoorHeight;
            parts.Add(new BoxPart
            {
                Center = new Vector3(xDoor0 - DoorFrameWidth * 0.5f, doorMidY, zFront),
                Size = new Vector3(DoorFrameWidth, DoorHeight, frameDepth),
            });
            parts.Add(new BoxPart
            {
                Center = new Vector3(xDoor1 + DoorFrameWidth * 0.5f, doorMidY, zFront),
                Size = new Vector3(DoorFrameWidth, DoorHeight, frameDepth),
            });
            parts.Add(new BoxPart
            {
                Center = new Vector3((xDoor0 + xDoor1) * 0.5f, frameHeight + DoorFrameWidth * 0.5f, zFront),
                Size = new Vector3(xDoor1 - xDoor0 + DoorFrameWidth * 2f, DoorFrameWidth, frameDepth),
            });

            // Roof stays its own distinct part (overhang slab), merged into the single building mesh.
            BoxPart roof = new BoxPart
            {
                Center = new Vector3(0f, height + RoofThickness * 0.5f, 0f),
                Size = new Vector3(width + 0.5f, RoofThickness, depth + 0.5f),
            };
            parts.Add(roof);
            colliders.Add(roof);

            // Simple colliders: full walls except the front, which is split around the door gap.
            float midY = (wallBottom + wallTop) * 0.5f;
            colliders.Add(new BoxPart
            {
                Center = new Vector3(0f, midY, z1 - WallThickness * 0.5f),
                Size = new Vector3(width, wallHeight, WallThickness),
            });
            colliders.Add(new BoxPart
            {
                Center = new Vector3((x0 + xDoor0) * 0.5f, midY, zFront),
                Size = new Vector3(xDoor0 - x0, wallHeight, WallThickness),
            });
            colliders.Add(new BoxPart
            {
                Center = new Vector3((xDoor1 + x1) * 0.5f, midY, zFront),
                Size = new Vector3(x1 - xDoor1, wallHeight, WallThickness),
            });
            colliders.Add(new BoxPart
            {
                Center = new Vector3((xDoor0 + xDoor1) * 0.5f, (doorTop + wallTop) * 0.5f, zFront),
                Size = new Vector3(xDoor1 - xDoor0, wallTop - doorTop, WallThickness),
            });
            colliders.Add(new BoxPart
            {
                Center = new Vector3(x1 - WallThickness * 0.5f, midY, 0f),
                Size = new Vector3(WallThickness, wallHeight, sideLength),
            });
            colliders.Add(new BoxPart
            {
                Center = new Vector3(x0 + WallThickness * 0.5f, midY, 0f),
                Size = new Vector3(WallThickness, wallHeight, sideLength),
            });

            Mesh mesh = BuildMesh(parts, kind);
            GameObject root = new GameObject("Building_" + kind);
            root.transform.SetParent(parent, false);
            root.transform.position = groundPosition;
            root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            root.layer = GameInfo.LayerWorld;

            MeshFilter filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = GetBuildingMaterial();

            for (int i = 0; i < colliders.Count; i++)
            {
                BoxCollider box = root.AddComponent<BoxCollider>();
                box.center = colliders[i].Center;
                box.size = colliders[i].Size;
            }

            return new BuildingInfo
            {
                Root = root,
                Mesh = mesh,
                Width = width,
                Depth = depth,
                Height = height,
                WallThickness = WallThickness,
            };
        }

        private static List<Opening> MakeWindowOpenings(float wallLength, int count, float bottom, float top)
        {
            List<Opening> openings = new List<Opening>(count);
            if (count <= 0) return openings;
            float minCenter = WindowWidth * 0.5f + 0.5f;
            float maxCenter = wallLength - WindowWidth * 0.5f - 0.5f;
            if (maxCenter < minCenter) return openings;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (i + 0.5f) / count;
                float center = Mathf.Clamp(wallLength * t, minCenter, maxCenter);
                openings.Add(new Opening
                {
                    Start = center - WindowWidth * 0.5f,
                    End = center + WindowWidth * 0.5f,
                    Bottom = bottom,
                    Top = top,
                });
            }
            return openings;
        }

        private static void AddWall(List<BoxPart> parts, List<Opening> openings, Vector3 start, bool alongX, float length, float thickness, float yBottom, float yTop)
        {
            openings.Sort((a, b) => a.Start.CompareTo(b.Start));
            float cursor = 0f;
            for (int i = 0; i < openings.Count; i++)
            {
                Opening o = openings[i];
                float oStart = Mathf.Clamp(o.Start, 0f, length);
                float oEnd = Mathf.Clamp(o.End, 0f, length);
                if (oStart > cursor) AddWallBox(parts, start, alongX, thickness, cursor, oStart, yBottom, yTop);
                if (o.Bottom > yBottom) AddWallBox(parts, start, alongX, thickness, oStart, oEnd, yBottom, o.Bottom);
                if (o.Top < yTop) AddWallBox(parts, start, alongX, thickness, oStart, oEnd, o.Top, yTop);
                if (oEnd > cursor) cursor = oEnd;
            }
            if (cursor < length) AddWallBox(parts, start, alongX, thickness, cursor, length, yBottom, yTop);
        }

        private static void AddWallBox(List<BoxPart> parts, Vector3 start, bool alongX, float thickness, float u0, float u1, float v0, float v1)
        {
            float uLen = u1 - u0;
            float vLen = v1 - v0;
            if (uLen <= 0.001f || vLen <= 0.001f) return;
            float uMid = (u0 + u1) * 0.5f;
            float vMid = (v0 + v1) * 0.5f;
            Vector3 center = start + new Vector3(alongX ? uMid : 0f, vMid, alongX ? 0f : uMid);
            Vector3 size = alongX ? new Vector3(uLen, vLen, thickness) : new Vector3(thickness, vLen, uLen);
            parts.Add(new BoxPart { Center = center, Size = size });
        }

        private static Mesh BuildMesh(List<BoxPart> parts, BuildingKind kind)
        {
            Mesh cube = GetCubeMesh();
            CombineInstance[] combine = new CombineInstance[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                BoxPart p = parts[i];
                combine[i].mesh = cube;
                combine[i].transform = Matrix4x4.TRS(p.Center, Quaternion.identity, p.Size);
                combine[i].subMeshIndex = 0;
            }
            Mesh mesh = new Mesh { name = "Building_" + kind + "_Mesh" };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh GetCubeMesh()
        {
            if (_cubeMesh != null) return _cubeMesh;
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.SetActive(false);
            _cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(temp);
            else Object.DestroyImmediate(temp);
            return _cubeMesh;
        }

        private static Material GetBuildingMaterial()
        {
            if (_material != null) return _material;
            Material seeded = Resources.Load<Material>("DefaultLit");
            Shader shader = seeded != null ? seeded.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Standard");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            Material material = new Material(shader) { name = "BuildingBlockout" };
            Color tint = new Color(0.62f, 0.60f, 0.56f, 1f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            _material = material;
            return _material;
        }
    }
}
