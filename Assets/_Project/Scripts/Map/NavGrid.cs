using UnityEngine;

namespace WastelandDominion.MapGen
{
    /// <summary>
    /// Uniform walkability grid baked from the terrain and the static props. Dynamic occupants
    /// (buildings) use a reference counter per cell so overlapping footprints can be released
    /// individually when a structure is destroyed.
    /// </summary>
    public class NavGrid
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize { get; private set; }

        /// <summary>World position of the minimum corner of cell (0,0).</summary>
        public Vector3 Origin { get; private set; }

        /// <summary>Slope above this is treated as a cliff and never walked.</summary>
        public float MaxSlope = 0.55f;

        /// <summary>Extra room reserved around static props so units do not clip them.</summary>
        public float StaticPadding = 0.8f;

        public int Version { get; private set; }
        public int CellCount { get { return Width * Height; } }

        // 0 = permanently blocked (terrain or static prop), >0 = traversal cost multiplier.
        float[] cost;
        int[] occupants;

        float halfSize;

        public void Build(MapLayout layout, float cellSize)
        {
            CellSize = Mathf.Max(1f, cellSize);
            Width = Mathf.Max(1, Mathf.RoundToInt(layout.size / CellSize));
            Height = Width;
            halfSize = layout.size * 0.5f;
            Origin = new Vector3(-halfSize, 0f, -halfSize);

            cost = new float[Width * Height];
            occupants = new int[Width * Height];

            float edgeMargin = CellSize * 0.5f + 1.5f;

            for (int z = 0; z < Height; z++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Vector3 center = CellCenter(x, z);
                    float slope = layout.SlopeAt(center.x, center.z);
                    bool walkable = slope <= MaxSlope
                        && Mathf.Abs(center.x) <= halfSize - edgeMargin
                        && Mathf.Abs(center.z) <= halfSize - edgeMargin;

                    // Gentle slopes cost a little more so units prefer flat ground.
                    cost[z * Width + x] = walkable ? 1f + slope * 1.2f : 0f;
                }
            }

            var obstacles = ObstacleRegistry.All;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle obstacle = obstacles[i];
                if (obstacle == null || !obstacle.blocksUnits) continue;
                BlockCircle(obstacle.transform.position, obstacle.radius + StaticPadding, true);
            }

            Version++;
        }

        // ------------------------------------------------------------- queries

        public bool InBounds(int x, int z)
        {
            return x >= 0 && z >= 0 && x < Width && z < Height;
        }

        public int Index(int x, int z)
        {
            return z * Width + x;
        }

        public void Coord(int index, out int x, out int z)
        {
            x = index % Width;
            z = index / Width;
        }

        public Vector3 CellCenter(int x, int z)
        {
            return new Vector3(
                Origin.x + (x + 0.5f) * CellSize,
                0f,
                Origin.z + (z + 0.5f) * CellSize);
        }

        public bool WorldToCell(Vector3 position, out int x, out int z)
        {
            x = Mathf.FloorToInt((position.x - Origin.x) / CellSize);
            z = Mathf.FloorToInt((position.z - Origin.z) / CellSize);
            return InBounds(x, z);
        }

        public bool IsWalkable(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            int index = z * Width + x;
            return cost[index] > 0f && occupants[index] == 0;
        }

        public bool IsWalkableWorld(Vector3 position)
        {
            int x, z;
            if (!WorldToCell(position, out x, out z)) return false;
            return IsWalkable(x, z);
        }

        /// <summary>Traversal multiplier for a walkable cell (1 = clear ground).</summary>
        public float CostAt(int x, int z)
        {
            if (!InBounds(x, z)) return 1f;
            float c = cost[z * Width + x];
            return c > 0f ? c : 1f;
        }

        public float WalkableFraction
        {
            get
            {
                if (cellCountValid == 0) return 0f;
                int walkable = 0;
                for (int i = 0; i < cost.Length; i++)
                {
                    if (cost[i] > 0f && occupants[i] == 0) walkable++;
                }
                return (float)walkable / cost.Length;
            }
        }

        int cellCountValid
        {
            get { return cost != null ? cost.Length : 0; }
        }

        /// <summary>Nearest walkable cell within maxRadius (BFS rings), or false.</summary>
        public bool TryFindNearestWalkable(int x, int z, int maxRadius, out int outX, out int outZ)
        {
            if (IsWalkable(x, z))
            {
                outX = x;
                outZ = z;
                return true;
            }

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        // Only the ring, not the filled square.
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dz) != radius) continue;

                        int cx = x + dx;
                        int cz = z + dz;
                        if (!IsWalkable(cx, cz)) continue;

                        outX = cx;
                        outZ = cz;
                        return true;
                    }
                }
            }

            outX = x;
            outZ = z;
            return false;
        }

        // ------------------------------------------------------------- blocking

        public void BlockCircle(Vector3 center, float radius, bool permanent)
        {
            if (cost == null) return;

            int minX = Mathf.FloorToInt((center.x - radius - Origin.x) / CellSize);
            int maxX = Mathf.FloorToInt((center.x + radius - Origin.x) / CellSize);
            int minZ = Mathf.FloorToInt((center.z - radius - Origin.z) / CellSize);
            int maxZ = Mathf.FloorToInt((center.z + radius - Origin.z) / CellSize);

            float radiusSqr = radius * radius;

            for (int z = Mathf.Max(0, minZ); z <= Mathf.Min(Height - 1, maxZ); z++)
            {
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(Width - 1, maxX); x++)
                {
                    Vector3 c = CellCenter(x, z);
                    float dx = c.x - center.x;
                    float dz = c.z - center.z;
                    if (dx * dx + dz * dz > radiusSqr) continue;

                    int index = z * Width + x;
                    if (permanent) cost[index] = 0f;
                    else occupants[index]++;
                }
            }

            if (!permanent) Version++;
        }

        public void UnblockCircle(Vector3 center, float radius)
        {
            if (cost == null) return;

            int minX = Mathf.FloorToInt((center.x - radius - Origin.x) / CellSize);
            int maxX = Mathf.FloorToInt((center.x + radius - Origin.x) / CellSize);
            int minZ = Mathf.FloorToInt((center.z - radius - Origin.z) / CellSize);
            int maxZ = Mathf.FloorToInt((center.z + radius - Origin.z) / CellSize);

            float radiusSqr = radius * radius;

            for (int z = Mathf.Max(0, minZ); z <= Mathf.Min(Height - 1, maxZ); z++)
            {
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(Width - 1, maxX); x++)
                {
                    Vector3 c = CellCenter(x, z);
                    float dx = c.x - center.x;
                    float dz = c.z - center.z;
                    if (dx * dx + dz * dz > radiusSqr) continue;

                    int index = z * Width + x;
                    if (occupants[index] > 0) occupants[index]--;
                }
            }

            Version++;
        }

        /// <summary>Blocks the oriented rectangle of a structure footprint.</summary>
        public void BlockStructure(Vector3 center, float yaw, Vector2 footprint, bool blocked)
        {
            if (cost == null) return;

            float halfX = footprint.x * 0.5f + 0.35f;
            float halfZ = footprint.y * 0.5f + 0.35f;
            float radius = Mathf.Sqrt(halfX * halfX + halfZ * halfZ);

            float yawRad = yaw * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yawRad);
            float sin = Mathf.Sin(yawRad);

            int minX = Mathf.FloorToInt((center.x - radius - Origin.x) / CellSize);
            int maxX = Mathf.FloorToInt((center.x + radius - Origin.x) / CellSize);
            int minZ = Mathf.FloorToInt((center.z - radius - Origin.z) / CellSize);
            int maxZ = Mathf.FloorToInt((center.z + radius - Origin.z) / CellSize);

            for (int z = Mathf.Max(0, minZ); z <= Mathf.Min(Height - 1, maxZ); z++)
            {
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(Width - 1, maxX); x++)
                {
                    Vector3 c = CellCenter(x, z);
                    float dx = c.x - center.x;
                    float dz = c.z - center.z;

                    // Inverse rotation into the structure's local frame.
                    float localX = dx * cos - dz * sin;
                    float localZ = dx * sin + dz * cos;

                    if (Mathf.Abs(localX) > halfX || Mathf.Abs(localZ) > halfZ) continue;

                    int index = z * Width + x;
                    if (blocked)
                    {
                        occupants[index]++;
                    }
                    else if (occupants[index] > 0)
                    {
                        occupants[index]--;
                    }
                }
            }

            Version++;
        }
    }
}
