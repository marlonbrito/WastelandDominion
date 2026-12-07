using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    public class VehicleRig
    {
        public Transform Turret;
        public Transform Barrel;
        public Transform Muzzle;
    }

    /// <summary>
    /// Builds readable low-poly vehicles out of primitives. Two silhouettes per role so the
    /// factions read instantly: Remnants = welded, exposed, asymmetrical; Ascendants = smooth, angular.
    /// </summary>
    public static class VehicleBuilder
    {
        public static VehicleRig Build(UnitDefinition def, Transform parent)
        {
            VehicleRig rig = new VehicleRig();

            switch (def.style)
            {
                case VehicleStyle.Buggy:
                    BuildBuggy(def, parent, rig);
                    break;
                case VehicleStyle.HeavyTank:
                    BuildTank(def, parent, rig);
                    break;
                case VehicleStyle.RocketArtillery:
                    BuildArtillery(def, parent, rig);
                    break;
                case VehicleStyle.Squad:
                    BuildSquad(def, parent, rig);
                    break;
            }

            return rig;
        }

        static Material Body(UnitDefinition def)
        {
            return MaterialLibrary.Lit(Palette.FactionBody(def.faction), 0.28f, 0.55f);
        }

        static Material Dark(UnitDefinition def)
        {
            return MaterialLibrary.Lit(Palette.FactionDark(def.faction), 0.2f, 0.4f);
        }

        static Material Accent(UnitDefinition def)
        {
            return MaterialLibrary.Lit(Palette.FactionAccent(def.faction), 0.4f, 0.2f);
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Material material, Vector3 position, Vector3 scale, Vector3 euler)
        {
            GameObject go = Primitive.Create(type, name, parent, material);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            return go;
        }

        static void Wheels(Transform parent, UnitDefinition def, float spacing, float radius, float width)
        {
            Material rubber = MaterialLibrary.Lit(Palette.Rubber, 0.12f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    Part(PrimitiveType.Cylinder, "Wheel", parent, rubber,
                        new Vector3(side * width, radius, -spacing + i * spacing * 2f),
                        new Vector3(radius * 2f, 0.22f, radius * 2f),
                        new Vector3(0f, 0f, 90f));
                }
            }
        }

        static void BuildBuggy(UnitDefinition def, Transform parent, VehicleRig rig)
        {
            Material body = Body(def);
            Material dark = Dark(def);

            Part(PrimitiveType.Cube, "Hull", parent, body, new Vector3(0f, 0.85f, 0f), new Vector3(2.1f, 0.55f, 3.5f), Vector3.zero);
            Part(PrimitiveType.Cube, "Skid", parent, dark, new Vector3(0f, 0.55f, 1.55f), new Vector3(2.0f, 0.3f, 0.5f), new Vector3(-12f, 0f, 0f));

            // Exposed roll cage.
            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cube, "Cage", parent, dark, new Vector3(side * 0.95f, 1.55f, -0.4f), new Vector3(0.1f, 1.1f, 0.1f), new Vector3(10f, 0f, 0f));
            }
            Part(PrimitiveType.Cube, "CageTop", parent, dark, new Vector3(0f, 2.05f, -0.5f), new Vector3(2.0f, 0.1f, 0.1f), Vector3.zero);

            Wheels(parent, def, 1.35f, 0.62f, 1.05f);

            GameObject turret = new GameObject("Turret");
            turret.transform.SetParent(parent, false);
            turret.transform.localPosition = new Vector3(0f, 1.15f, 0.85f);
            rig.Turret = turret.transform;

            Part(PrimitiveType.Cylinder, "Mount", turret.transform, dark, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.18f, 0.5f), Vector3.zero);

            GameObject gun = Part(PrimitiveType.Cylinder, "Gun", turret.transform, MaterialLibrary.Lit(Palette.Metal, 0.35f, 0.6f),
                new Vector3(0f, 0.55f, 0.55f), new Vector3(0.11f, 0.65f, 0.11f), new Vector3(90f, 0f, 0f));
            rig.Barrel = gun.transform;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(turret.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.55f, 1.25f);
            rig.Muzzle = muzzle.transform;

            Part(PrimitiveType.Cube, "Bumper", parent, Accent(def), new Vector3(0f, 0.9f, 1.85f), new Vector3(2.2f, 0.18f, 0.25f), Vector3.zero);
            Part(PrimitiveType.Sphere, "Lamp", parent, MaterialLibrary.Unlit(new Color(1f, 0.85f, 0.4f)), new Vector3(0.6f, 1.05f, 1.8f), Vector3.one * 0.22f, Vector3.zero);
        }

        static void BuildTank(UnitDefinition def, Transform parent, VehicleRig rig)
        {
            Material body = Body(def);
            Material dark = Dark(def);
            Material accent = Accent(def);

            // Tracks.
            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cube, "Track", parent, MaterialLibrary.Lit(Palette.Rubber, 0.15f),
                    new Vector3(side * 1.55f, 0.62f, 0f), new Vector3(0.65f, 0.9f, 5.1f), Vector3.zero);
                Part(PrimitiveType.Cube, "Skirt", parent, dark,
                    new Vector3(side * 1.55f, 1.15f, 0f), new Vector3(0.28f, 0.7f, 4.6f), Vector3.zero);
            }

            Part(PrimitiveType.Cube, "Hull", parent, body, new Vector3(0f, 1.2f, 0f), new Vector3(2.6f, 0.9f, 4.9f), Vector3.zero);
            Part(PrimitiveType.Cube, "Glacis", parent, body, new Vector3(0f, 1.1f, 2.35f), new Vector3(2.6f, 0.8f, 1.1f), new Vector3(38f, 0f, 0f));
            Part(PrimitiveType.Cube, "RearPlate", parent, dark, new Vector3(0f, 1.25f, -2.5f), new Vector3(2.4f, 0.9f, 0.2f), Vector3.zero);

            // Storage bins and exhausts for the Remnants look.
            Part(PrimitiveType.Cube, "Stowage", parent, accent, new Vector3(0f, 1.8f, -1.2f), new Vector3(1.9f, 0.35f, 1.3f), Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cylinder, "Exhaust", parent, MaterialLibrary.Lit(Palette.Metal, 0.4f, 0.7f),
                    new Vector3(side * 1.05f, 1.85f, -2.0f), new Vector3(0.14f, 1.0f, 0.14f), new Vector3(90f, 0f, 0f));
            }

            GameObject turret = new GameObject("Turret");
            turret.transform.SetParent(parent, false);
            turret.transform.localPosition = new Vector3(0f, 1.75f, -0.25f);
            rig.Turret = turret.transform;

            Part(PrimitiveType.Cylinder, "TurretBase", turret.transform, dark, new Vector3(0f, 0.1f, 0f), new Vector3(2.0f, 0.14f, 2.0f), Vector3.zero);
            Part(PrimitiveType.Cube, "TurretBody", turret.transform, body, new Vector3(0f, 0.5f, 0.05f), new Vector3(2.0f, 0.7f, 2.3f), Vector3.zero);
            Part(PrimitiveType.Cube, "Mantlet", turret.transform, accent, new Vector3(0f, 0.55f, 1.2f), new Vector3(0.9f, 0.55f, 0.5f), Vector3.zero);

            GameObject barrel = Part(PrimitiveType.Cylinder, "Barrel", turret.transform, MaterialLibrary.Lit(Palette.Metal, 0.45f, 0.75f),
                new Vector3(0f, 0.55f, 2.2f), new Vector3(0.16f, 1.5f, 0.16f), new Vector3(90f, 0f, 0f));
            rig.Barrel = barrel.transform;

            Part(PrimitiveType.Cylinder, "MuzzleBrake", barrel.transform.parent, accent,
                new Vector3(0f, 0.55f, 3.45f), new Vector3(0.24f, 0.18f, 0.24f), new Vector3(90f, 0f, 0f));

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(turret.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.55f, 3.6f);
            rig.Muzzle = muzzle.transform;

            Part(PrimitiveType.Cube, "Antenna", turret.transform, dark, new Vector3(-0.85f, 1.15f, -0.6f), new Vector3(0.05f, 1.4f, 0.05f), new Vector3(0f, 0f, -8f));
        }

        static void BuildArtillery(UnitDefinition def, Transform parent, VehicleRig rig)
        {
            Material body = Body(def);
            Material dark = Dark(def);
            Material accent = Accent(def);

            Part(PrimitiveType.Cube, "Chassis", parent, dark, new Vector3(0f, 0.75f, 0f), new Vector3(2.4f, 0.55f, 5.4f), Vector3.zero);
            Part(PrimitiveType.Cube, "Cab", parent, body, new Vector3(0f, 1.3f, 1.7f), new Vector3(2.2f, 1.3f, 1.6f), Vector3.zero);
            Part(PrimitiveType.Cube, "Windshield", parent, MaterialLibrary.Lit(Palette.Glass, 0.6f, 0.2f),
                new Vector3(0f, 1.55f, 2.5f), new Vector3(1.9f, 0.55f, 0.12f), new Vector3(0f, 0f, 0f));

            Wheels(parent, def, 1.9f, 0.66f, 1.2f);
            Part(PrimitiveType.Cube, "Bed", parent, body, new Vector3(0f, 1.05f, -1.6f), new Vector3(2.3f, 0.45f, 2.4f), Vector3.zero);

            GameObject turret = new GameObject("Turret");
            turret.transform.SetParent(parent, false);
            turret.transform.localPosition = new Vector3(0f, 1.55f, -1.6f);
            rig.Turret = turret.transform;

            Part(PrimitiveType.Cylinder, "Ring", turret.transform, accent, new Vector3(0f, 0.1f, 0f), new Vector3(1.4f, 0.1f, 1.4f), Vector3.zero);

            // Rocket pod: 2x3 launch tubes.
            for (int row = 0; row < 2; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    Part(PrimitiveType.Cylinder, "Tube", turret.transform, MaterialLibrary.Lit(Palette.Metal, 0.3f, 0.65f),
                        new Vector3(-0.45f + column * 0.45f, 0.75f + row * 0.42f, 0.1f),
                        new Vector3(0.2f, 0.85f, 0.2f),
                        new Vector3(28f, 0f, 0f));
                }
            }
            Part(PrimitiveType.Cube, "PodFrame", turret.transform, body, new Vector3(0f, 0.95f, 0.05f), new Vector3(1.6f, 1.0f, 0.35f), new Vector3(28f, 0f, 0f));

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(turret.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 1.35f, 1.35f);
            rig.Muzzle = muzzle.transform;
            rig.Barrel = turret.transform;

            Part(PrimitiveType.Cube, "SpareWheel", parent, MaterialLibrary.Lit(Palette.Rubber, 0.1f),
                new Vector3(0f, 1.5f, -2.95f), new Vector3(0.9f, 0.9f, 0.25f), Vector3.zero);
        }

        static void BuildSquad(UnitDefinition def, Transform parent, VehicleRig rig)
        {
            Material body = Body(def);
            Material dark = Dark(def);
            Material accent = Accent(def);

            Vector3[] offsets =
            {
                new Vector3(-0.55f, 0f, 0.45f),
                new Vector3(0.55f, 0f, 0.15f),
                new Vector3(0f, 0f, -0.55f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject soldier = new GameObject("Soldier" + i);
                soldier.transform.SetParent(parent, false);
                soldier.transform.localPosition = offsets[i];
                soldier.transform.localRotation = Quaternion.Euler(0f, i * 25f - 20f, 0f);

                Part(PrimitiveType.Capsule, "Torso", soldier.transform, body, new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.5f, 0.34f), Vector3.zero);
                Part(PrimitiveType.Sphere, "Head", soldier.transform, accent, new Vector3(0f, 1.55f, 0f), Vector3.one * 0.32f, Vector3.zero);
                Part(PrimitiveType.Cube, "Backpack", soldier.transform, dark, new Vector3(0f, 1.0f, -0.28f), new Vector3(0.4f, 0.5f, 0.22f), Vector3.zero);
                Part(PrimitiveType.Cube, "Legs", soldier.transform, dark, new Vector3(0f, 0.42f, 0f), new Vector3(0.3f, 0.6f, 0.28f), Vector3.zero);
                Part(PrimitiveType.Cube, "Rifle", soldier.transform, MaterialLibrary.Lit(Palette.Metal, 0.3f, 0.5f),
                    new Vector3(0.18f, 1.05f, 0.32f), new Vector3(0.09f, 0.09f, 0.85f), Vector3.zero);
            }

            GameObject turret = new GameObject("Aim");
            turret.transform.SetParent(parent, false);
            turret.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            rig.Turret = turret.transform;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(parent, false);
            muzzle.transform.localPosition = new Vector3(0f, 1.1f, 1.0f);
            rig.Muzzle = muzzle.transform;

            Part(PrimitiveType.Cube, "Marker", parent, accent, new Vector3(0f, 0.06f, 0f), new Vector3(1.7f, 0.02f, 1.7f), Vector3.zero);
        }
    }
}
