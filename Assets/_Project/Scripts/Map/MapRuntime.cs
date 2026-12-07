using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.MapGen
{
    /// <summary>Runtime access to the generated battlefield.</summary>
    public class MapRuntime : MonoBehaviour
    {
        public MapLayout Layout { get; private set; }
        public Transform PropRoot { get; private set; }

        /// <summary>Walkability grid used by pathfinding and the minimap.</summary>
        public NavGrid Nav { get; private set; }

        /// <summary>Shared A* instance. Requests are resolved one at a time in Update order.</summary>
        public NavPathfinder Pathfinder { get; private set; }

        public void Initialise(MapLayout layout, Transform propRoot)
        {
            Layout = layout;
            PropRoot = propRoot;
            GameServices.Map = this;
        }

        /// <summary>
        /// Bakes the navigation grid. Must run after the props exist, because static props are
        /// stamped into the grid as permanent blocks.
        /// </summary>
        public void BuildNavigation(float cellSize)
        {
            Nav = new NavGrid();
            Nav.Build(Layout, cellSize);
            Pathfinder = new NavPathfinder();
        }

        public float Size { get { return Layout != null ? Layout.size : 140f; } }
        public float HalfSize { get { return Size * 0.5f; } }
        public List<OilNode> OilNodes { get { return Layout.oilNodes; } }

        public float HeightAt(float x, float z)
        {
            if (Layout == null) return 0f;
            return Layout.HeightAt(x, z);
        }

        public Vector3 Snap(Vector3 position)
        {
            if (Layout == null) return position;
            position.y = HeightAt(position.x, position.z);
            return position;
        }

        public float SlopeAt(Vector3 position)
        {
            if (Layout == null) return 0f;
            return Layout.SlopeAt(position.x, position.z);
        }

        public Vector3 ClampToMap(Vector3 position, float margin)
        {
            float half = HalfSize - margin;
            position.x = Mathf.Clamp(position.x, -half, half);
            position.z = Mathf.Clamp(position.z, -half, half);
            return position;
        }

        public Vector3 SpawnPoint(int index)
        {
            if (Layout == null || Layout.spawnPoints.Length == 0) return Vector3.zero;
            return Layout.spawnPoints[Mathf.Clamp(index, 0, Layout.spawnPoints.Length - 1)];
        }

        /// <summary>True when a straight line between two world points is clear of blockers.</summary>
        public bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            return Pathfinder != null && Pathfinder.HasLineOfSight(Nav, from, to);
        }

        /// <summary>Nearest walkable world position, or the point itself when nothing is found.</summary>
        public Vector3 NearestWalkable(Vector3 point, int maxRadiusCells)
        {
            if (Nav == null) return point;

            int x, z;
            if (!Nav.WorldToCell(point, out x, out z)) return point;

            int nx, nz;
            if (!Nav.TryFindNearestWalkable(x, z, maxRadiusCells, out nx, out nz)) return point;

            Vector3 center = Nav.CellCenter(nx, nz);
            center.y = HeightAt(center.x, center.z);
            return center;
        }

        public OilNode NearestFreeOil(Vector3 from, float maxDistance)
        {
            OilNode best = null;
            float bestDistance = maxDistance;
            for (int i = 0; i < OilNodes.Count; i++)
            {
                OilNode node = OilNodes[i];
                if (node.taken) continue;
                float d = Vector3.Distance(from, node.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = node;
                }
            }
            return best;
        }

        public OilNode OilNodeAt(Vector3 position, float radius)
        {
            for (int i = 0; i < OilNodes.Count; i++)
            {
                OilNode node = OilNodes[i];
                Vector3 delta = node.position - position;
                delta.y = 0f;
                if (delta.sqrMagnitude <= radius * radius) return node;
            }
            return null;
        }
    }
}
