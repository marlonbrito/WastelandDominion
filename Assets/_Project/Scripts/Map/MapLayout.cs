using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.MapGen
{
    public enum PropKind
    {
        Rock,
        Boulder,
        Ruin,
        Wreck,
        DeadTree,
        Barrel
    }

    public class PropSpec
    {
        public PropKind kind;
        public Vector3 position;
        public float yaw;
        public float scale = 1f;
    }

    public class OilNode
    {
        public Vector3 position;
        public bool taken;
        public GameObject marker;
        public Transform owner;
    }

    /// <summary>Pure data description of a generated battlefield.</summary>
    public class MapLayout
    {
        public int seed;
        public float size = 140f;
        public int resolution = 160;
        public float[,] heights;
        public Vector3[] spawnPoints;
        public List<OilNode> oilNodes = new List<OilNode>();
        public List<PropSpec> props = new List<PropSpec>();

        public float CellSize
        {
            get { return size / resolution; }
        }

        public float HeightAt(float worldX, float worldZ)
        {
            float half = size * 0.5f;
            float fx = (worldX + half) / size * resolution;
            float fz = (worldZ + half) / size * resolution;
            return HeightAtCell(fx, fz);
        }

        public float HeightAtCell(float fx, float fz)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, resolution - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, resolution - 1);
            int x1 = Mathf.Min(x0 + 1, resolution);
            int z1 = Mathf.Min(z0 + 1, resolution);

            float tx = Mathf.Clamp01(fx - x0);
            float tz = Mathf.Clamp01(fz - z0);

            float a = Mathf.Lerp(heights[x0, z0], heights[x1, z0], tx);
            float b = Mathf.Lerp(heights[x0, z1], heights[x1, z1], tx);
            return Mathf.Lerp(a, b, tz);
        }

        public float SlopeAt(float worldX, float worldZ)
        {
            float d = CellSize;
            float hL = HeightAt(worldX - d, worldZ);
            float hR = HeightAt(worldX + d, worldZ);
            float hD = HeightAt(worldX, worldZ - d);
            float hU = HeightAt(worldX, worldZ + d);
            float dx = (hR - hL) / (2f * d);
            float dz = (hU - hD) / (2f * d);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public Vector3 Snap(Vector3 position)
        {
            position.y = HeightAt(position.x, position.z);
            return position;
        }

        public bool InsideBounds(Vector3 position, float margin)
        {
            float half = size * 0.5f - margin;
            return Mathf.Abs(position.x) <= half && Mathf.Abs(position.z) <= half;
        }
    }

    /// <summary>Generates the battlefield: heights, spawns, oil fields and props.</summary>
    public static class MapGenerator
    {
        public static MapLayout Generate(int seed, float size, int resolution)
        {
            MapLayout map = new MapLayout();
            map.seed = seed;
            map.size = size;
            map.resolution = resolution;
            map.heights = new float[resolution + 1, resolution + 1];

            System.Random rng = new System.Random(seed);
            float half = size * 0.5f;

            // Spawns mirrored across the centre so both players get identical terrain quality.
            float spawnDistance = size * 0.32f;
            Vector3[] spawns = new Vector3[2];
            spawns[0] = new Vector3(-spawnDistance, 0f, -spawnDistance * 0.85f);
            spawns[1] = new Vector3(spawnDistance, 0f, spawnDistance * 0.85f);
            map.spawnPoints = spawns;

            float baseHeight = 3.2f;

            for (int z = 0; z <= resolution; z++)
            {
                for (int x = 0; x <= resolution; x++)
                {
                    float wx = (float)x / resolution * size - half;
                    float wz = (float)z / resolution * size - half;
                    float nx = (wx + half) / size;
                    float nz = (wz + half) / size;

                    // Rolling dunes + ridges.
                    float dunes = Noise.Fbm(nx * 3.1f, nz * 3.1f, seed, 5) * 7.5f;
                    float ridges = Noise.Ridged(nx * 2.2f, nz * 2.2f, seed + 91, 4) * 4.5f;
                    float detail = Noise.Fbm(nx * 12f, nz * 12f, seed + 17, 3) * 0.6f;
                    float h = baseHeight + dunes * 0.55f + ridges * 0.45f + detail;

                    // Dry river bed cutting diagonally across the map.
                    float riverLine = Mathf.Sin((nx * 2.2f + 0.4f) * Mathf.PI) * 0.13f;
                    float riverDistance = Mathf.Abs(nz - (0.42f + riverLine));
                    if (riverDistance < 0.075f)
                    {
                        float carve = Mathf.SmoothStep(0f, 1f, 1f - riverDistance / 0.075f);
                        h -= carve * 3.4f;
                    }

                    // Canyon rim: the map is a basin surrounded by cliffs.
                    float border = Mathf.Max(Mathf.Abs(nx * 2f - 1f), Mathf.Abs(nz * 2f - 1f));
                    float rim = Noise.SmoothRange(0.74f, 0.98f, border);
                    h += rim * 16f;

                    // Flatten the starting areas.
                    for (int s = 0; s < spawns.Length; s++)
                    {
                        float dx = wx - spawns[s].x;
                        float dz = wz - spawns[s].z;
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        float flat = Noise.SmoothRange(26f, 9f, dist);
                        h = Mathf.Lerp(h, baseHeight, flat);
                    }

                    map.heights[x, z] = h;
                }
            }

            // Snap spawn heights to the flattened plateau.
            for (int i = 0; i < spawns.Length; i++)
            {
                spawns[i].y = map.HeightAt(spawns[i].x, spawns[i].z);
            }

            PlaceOil(map, rng);
            PlaceProps(map, rng);
            return map;
        }

        static void PlaceOil(MapLayout map, System.Random rng)
        {
            float half = map.size * 0.5f;
            List<Vector3> points = new List<Vector3>();

            // Two deposits close to each base (guaranteed economy) mirrored per player.
            for (int player = 0; player < 2; player++)
            {
                Vector3 origin = map.spawnPoints[player];
                Vector3 away = (origin - Vector3.zero).normalized;

                for (int i = 0; i < 2; i++)
                {
                    Vector3 side = new Vector3(-away.z, 0f, away.x) * (i == 0 ? -1f : 1f);
                    Vector3 p = origin + side * 15f + away * 4f;
                    p = ClampInside(p, half, 12f);
                    points.Add(map.Snap(p));
                }
            }

            // Contested centre field: four deposits, mirrored in pairs.
            for (int i = 0; i < 2; i++)
            {
                float angle = i * Mathf.PI;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 16f;
                Vector3 pA = ClampInside(new Vector3(offset.x, 0f, offset.z), half, 16f);
                Vector3 pB = ClampInside(new Vector3(-offset.x, 0f, -offset.z), half, 16f);
                points.Add(map.Snap(pA));
                points.Add(map.Snap(pB));
            }

            // One extra far deposit per player to reward expansion.
            for (int player = 0; player < 2; player++)
            {
                Vector3 origin = map.spawnPoints[player];
                Vector3 dir = (origin - Vector3.zero).normalized;
                Vector3 rot = new Vector3(-dir.z, 0f, dir.x);
                Vector3 p = ClampInside(origin + dir * 26f + rot * 20f, half, 14f);
                points.Add(map.Snap(p));
            }

            for (int i = 0; i < points.Count; i++)
            {
                for (int j = i + 1; j < points.Count; j++)
                {
                    if (Vector3.Distance(points[i], points[j]) < 9f)
                    {
                        points.RemoveAt(j);
                        j--;
                    }
                }
            }

            for (int i = 0; i < points.Count; i++)
            {
                OilNode node = new OilNode();
                node.position = points[i];
                node.position.y = map.HeightAt(node.position.x, node.position.z);
                map.oilNodes.Add(node);
            }
        }

        static Vector3 ClampInside(Vector3 p, float half, float margin)
        {
            p.x = Mathf.Clamp(p.x, -half + margin, half - margin);
            p.z = Mathf.Clamp(p.z, -half + margin, half - margin);
            return p;
        }

        static void PlaceProps(MapLayout map, System.Random rng)
        {
            float half = map.size * 0.5f;
            int boulders = 46;
            int rocks = 120;
            int ruins = 14;
            int wrecks = 16;
            int trees = 34;
            int barrels = 24;

            for (int i = 0; i < boulders; i++) AddProp(map, rng, PropKind.Boulder, half, 14f, 0.9f, 2.2f);
            for (int i = 0; i < rocks; i++) AddProp(map, rng, PropKind.Rock, half, 10f, 0.4f, 1.1f);
            for (int i = 0; i < ruins; i++) AddProp(map, rng, PropKind.Ruin, half, 18f, 0.8f, 1.3f);
            for (int i = 0; i < wrecks; i++) AddProp(map, rng, PropKind.Wreck, half, 18f, 0.9f, 1.2f);
            for (int i = 0; i < trees; i++) AddProp(map, rng, PropKind.DeadTree, half, 12f, 0.7f, 1.5f);
            for (int i = 0; i < barrels; i++) AddProp(map, rng, PropKind.Barrel, half, 20f, 0.8f, 1.2f);
        }

        static void AddProp(MapLayout map, System.Random rng, PropKind kind, float half, float margin, float minScale, float maxScale)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (half - margin);
                float z = (float)(rng.NextDouble() * 2.0 - 1.0) * (half - margin);
                Vector3 p = new Vector3(x, 0f, z);

                if (map.SlopeAt(x, z) > 0.55f) continue;
                if (IsNearSpawn(map, p, 16f)) continue;
                if (IsNearOil(map, p, 7f)) continue;

                PropSpec spec = new PropSpec();
                spec.kind = kind;
                spec.position = map.Snap(p);
                spec.yaw = (float)rng.NextDouble() * 360f;
                spec.scale = Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
                map.props.Add(spec);
                return;
            }
        }

        static bool IsNearSpawn(MapLayout map, Vector3 p, float radius)
        {
            for (int i = 0; i < map.spawnPoints.Length; i++)
            {
                Vector3 s = map.spawnPoints[i];
                float dx = p.x - s.x;
                float dz = p.z - s.z;
                if (dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }

        static bool IsNearOil(MapLayout map, Vector3 p, float radius)
        {
            for (int i = 0; i < map.oilNodes.Count; i++)
            {
                Vector3 o = map.oilNodes[i].position;
                float dx = p.x - o.x;
                float dz = p.z - o.z;
                if (dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }
    }
}
