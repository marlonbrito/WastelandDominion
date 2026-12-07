using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    /// <summary>Creates fully wired units.</summary>
    public static class UnitFactory
    {
        public static Unit Spawn(UnitDefinition definition, Vector3 position, bool playerOwned)
        {
            if (definition == null) return null;

            GameObject root = new GameObject(definition.displayName);
            MapRuntime map = GameServices.Map;
            if (map != null) position = map.Snap(position);

            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Unit unit = root.AddComponent<Unit>();
            unit.Setup(definition, definition.faction, playerOwned);

            // Units are clickable as a whole; the visual children carry no colliders.
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.radius = Mathf.Max(0.7f, definition.radius);
            collider.height = 2.6f;
            collider.center = new Vector3(0f, 1.1f, 0f);

            return unit;
        }
    }
}
