using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.Units
{
    /// <summary>Anything a weapon can shoot at (units and structures).</summary>
    public interface ITargetable
    {
        bool IsAlive { get; }
        FactionId Faction { get; }
        bool IsPlayerOwned { get; }
        Vector3 AimPoint { get; }
        Transform Root { get; }
        void TakeDamage(float amount, GameObject source);
    }

    /// <summary>Cheap global registry so units can find neighbours without physics queries.</summary>
    public static class UnitRegistry
    {
        public static readonly List<Unit> Units = new List<Unit>();
        public static readonly List<Buildings.Building> Buildings = new List<Buildings.Building>();

        public static void Register(Unit unit)
        {
            if (!Units.Contains(unit)) Units.Add(unit);
        }

        public static void Unregister(Unit unit)
        {
            Units.Remove(unit);
        }

        public static void Register(Buildings.Building building)
        {
            if (!Buildings.Contains(building)) Buildings.Add(building);
        }

        public static void Unregister(Buildings.Building building)
        {
            Buildings.Remove(building);
        }

        public static void Clear()
        {
            Units.Clear();
            Buildings.Clear();
        }

        /// <summary>
        /// Flags every motor so the next update re-plans its route. Called when the navigation
        /// grid changes (a structure is built or destroyed).
        /// </summary>
        public static void InvalidatePaths()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit == null || unit.Motor == null) continue;
                unit.Motor.MarkPathStale();
            }
        }

        public static Unit FindNearestEnemy(Vector3 position, FactionId faction, float maxRange)
        {
            Unit best = null;
            float bestSqr = maxRange * maxRange;

            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit == null || !unit.IsAlive || unit.Faction == faction) continue;
                float sqr = (unit.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = unit;
                }
            }

            return best;
        }

        public static Buildings.Building FindNearestEnemyBuilding(Vector3 position, FactionId faction, float maxRange)
        {
            Buildings.Building best = null;
            float bestSqr = maxRange * maxRange;

            for (int i = 0; i < Buildings.Count; i++)
            {
                Buildings.Building building = Buildings[i];
                if (building == null || !building.IsAlive || building.Faction == faction) continue;
                float sqr = (building.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = building;
                }
            }

            return best;
        }

        public static ITargetable FindNearestTarget(Vector3 position, FactionId faction, float maxRange)
        {
            Unit unit = FindNearestEnemy(position, faction, maxRange);
            if (unit != null) return unit;

            Buildings.Building building = FindNearestEnemyBuilding(position, faction, maxRange);
            if (building != null) return building;

            return null;
        }
    }
}
