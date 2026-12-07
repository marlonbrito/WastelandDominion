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

        public void Initialise(MapLayout layout, Transform propRoot)
        {
            Layout = layout;
            PropRoot = propRoot;
            GameServices.Map = this;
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
