using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.MapGen
{
    /// <summary>Static list of blocking props, used by unit steering and building placement.</summary>
    public static class ObstacleRegistry
    {
        public static readonly List<Obstacle> All = new List<Obstacle>();

        public static void Register(Obstacle obstacle)
        {
            if (obstacle != null && !All.Contains(obstacle)) All.Add(obstacle);
        }

        public static void Unregister(Obstacle obstacle)
        {
            All.Remove(obstacle);
        }

        public static void Clear()
        {
            All.Clear();
        }
    }
}
