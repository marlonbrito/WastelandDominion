using UnityEngine;

namespace WastelandDominion.MapGen
{
    /// <summary>Radius based obstacle used by simple steering avoidance.</summary>
    public class Obstacle : MonoBehaviour
    {
        public float radius = 2f;
        public bool blocksUnits = true;

        void OnEnable()
        {
            ObstacleRegistry.Register(this);
        }

        void OnDisable()
        {
            ObstacleRegistry.Unregister(this);
        }
    }
}
