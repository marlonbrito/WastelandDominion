using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Buildings
{
    /// <summary>Builds faction styled structures out of primitives and wires them up.</summary>
    public static class BuildingFactory
    {
        public static Building Create(BuildingDefinition definition, FactionId faction, Vector3 position, bool playerOwned, bool instant, float yawDegrees)
        {
            GameObject root = new GameObject(definition.displayName);
            MapRuntime map = GameServices.Map;
            if (map != null) position = map.Snap(position);

            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            Transform turret = null;
            Transform muzzle = null;

            switch (definition.kind)
            {
                case BuildingKind.Headquarters:
                    BuildHeadquarters(visual.transform, definition, faction);
                    break;
                case BuildingKind.OilRig:
                    BuildOilRig(visual.transform, definition, faction);
                    break;
                case BuildingKind.Refinery:
                    BuildRefinery(visual.transform, definition, faction);
                    break;
                case BuildingKind.VehicleFactory:
                    BuildFactory(visual.transform, definition, faction);
                    break;
                case BuildingKind.Barracks:
                    BuildBarracks(visual.transform, definition, faction);
                    break;
                case BuildingKind.PowerStation:
                    BuildPowerStation(visual.transform, definition, faction);
                    break;
                case BuildingKind.DefenseTower:
                    turret = BuildDefenseTower(visual.transform, definition, faction, out muzzle);
                    break;
                case BuildingKind.HeavyTurret:
                    turret = BuildHeavyTurret(visual.transform, definition, faction, out muzzle);
                    break;
            }

            Building building = root.AddComponent<Building>();

            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(definition.footprint.x, definition.height, definition.footprint.y);
            collider.center = new Vector3(0f, definition.height * 0.5f, 0f);

            building.TurretRig = turret;
            building.Muzzle = muzzle;
            building.Setup(definition, faction, playerOwned, instant, visual.transform);

            return building;
        }

        static Material Body(FactionId faction)
        {
            return MaterialLibrary.Lit(Palette.FactionBody(faction), 0.2f, 0.35f);
        }

        static Material Dark(FactionId faction)
        {
            return MaterialLibrary.Lit(Palette.FactionDark(faction), 0.15f, 0.45f);
        }

        static Material Accent(FactionId faction)
        {
            return MaterialLibrary.Lit(Palette.FactionAccent(faction), 0.45f, 0.25f);
        }

        static readonly Material Concrete = MaterialLibrary.Lit(new Color(0.44f, 0.41f, 0.36f), 0.06f);
        static readonly Material Plastic = MaterialLibrary.Lit(new Color(0.18f, 0.18f, 0.19f), 0.2f);
        static readonly Material GlassMaterial = MaterialLibrary.Lit(Palette.Glass, 0.65f, 0.25f);
        static readonly Material Glow = MaterialLibrary.Unlit(new Color(1f, 0.72f, 0.28f));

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

        static void BuildHeadquarters(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material accent = Accent(faction);

            Part(PrimitiveType.Cube, "Plinth", parent, Concrete, new Vector3(0f, 0.4f, 0f), new Vector3(9f, 0.8f, 9f), Vector3.zero);
            Part(PrimitiveType.Cube, "MainBlock", parent, body, new Vector3(0f, 2.4f, 0f), new Vector3(7f, 3.8f, 7f), Vector3.zero);
            Part(PrimitiveType.Cube, "Roof", parent, dark, new Vector3(0f, 4.45f, 0f), new Vector3(7.4f, 0.5f, 7.4f), Vector3.zero);

            // Command dome.
            Part(PrimitiveType.Sphere, "Dome", parent, dark, new Vector3(-1.6f, 4.7f, -1.6f), new Vector3(3.4f, 2.6f, 3.4f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "DomeBase", parent, body, new Vector3(-1.6f, 4.6f, -1.6f), new Vector3(3.6f, 0.2f, 3.6f), Vector3.zero);

            // Windows.
            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cube, "Window", parent, GlassMaterial, new Vector3(0f, 2.9f, side * 3.52f), new Vector3(4.4f, 0.8f, 0.08f), Vector3.zero);
                Part(PrimitiveType.Cube, "WindowSide", parent, GlassMaterial, new Vector3(side * 3.52f, 2.9f, 0f), new Vector3(0.08f, 0.8f, 4.4f), Vector3.zero);
            }

            Part(PrimitiveType.Cube, "Door", parent, accent, new Vector3(0f, 1.5f, 3.55f), new Vector3(2.2f, 2.2f, 0.15f), Vector3.zero);

            // Silo and comms mast.
            Part(PrimitiveType.Cylinder, "Silo", parent, Concrete, new Vector3(2.9f, 3.3f, 2.7f), new Vector3(1.5f, 2.6f, 1.5f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Mast", parent, dark, new Vector3(-3.1f, 6.4f, 2.8f), new Vector3(0.16f, 3.2f, 0.16f), Vector3.zero);
            Part(PrimitiveType.Sphere, "Beacon", parent, Glow, new Vector3(-3.1f, 8.1f, 2.8f), Vector3.one * 0.45f, Vector3.zero);

            Part(PrimitiveType.Cube, "Stripe", parent, accent, new Vector3(0f, 4.45f, 3.72f), new Vector3(7.4f, 0.22f, 0.12f), Vector3.zero);

            if (faction == FactionId.Remnants)
            {
                for (int i = 0; i < 4; i++)
                {
                    Part(PrimitiveType.Cylinder, "Barrel", parent, MaterialLibrary.Lit(Palette.Rust, 0.25f, 0.4f),
                        new Vector3(-4.1f + i * 0.9f, 0.9f, -4.2f + (i % 2) * 0.7f), new Vector3(0.55f, 0.55f, 0.55f), Vector3.zero);
                }
                Part(PrimitiveType.Cube, "ScrapPlate", parent, MaterialLibrary.Lit(Palette.Rust, 0.2f, 0.5f),
                    new Vector3(2.6f, 3.4f, 3.55f), new Vector3(1.6f, 1.8f, 0.1f), new Vector3(0f, 0f, 7f));
            }
            else
            {
                Part(PrimitiveType.Cylinder, "EnergyRing", parent, Accent(faction), new Vector3(0f, 6.1f, 0f), new Vector3(2.2f, 0.08f, 2.2f), Vector3.zero);
                Part(PrimitiveType.Cylinder, "Spire", parent, accent, new Vector3(0f, 5.6f, 0f), new Vector3(0.5f, 1.2f, 0.5f), Vector3.zero);
            }
        }

        static void BuildOilRig(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material rust = MaterialLibrary.Lit(Palette.Rust, 0.22f, 0.45f);

            Part(PrimitiveType.Cube, "Platform", parent, Concrete, new Vector3(0f, 0.35f, 0f), new Vector3(4.6f, 0.7f, 4.6f), Vector3.zero);

            // Derrick legs and cross bracing.
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 45f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(1.6f, 0f, 0f);
                Part(PrimitiveType.Cube, "Leg", parent, dark, offset + new Vector3(0f, 3.4f, 0f), new Vector3(0.22f, 6f, 0.22f), new Vector3(0f, 0f, 0f));
            }

            for (int level = 0; level < 3; level++)
            {
                float y = 1.6f + level * 1.7f;
                float width = 3.2f - level * 0.55f;
                for (int side = 0; side < 2; side++)
                {
                    Part(PrimitiveType.Cube, "BraceX", parent, rust, new Vector3(0f, y, side == 0 ? width * 0.5f : -width * 0.5f), new Vector3(width, 0.1f, 0.1f), new Vector3(0f, 0f, 18f));
                    Part(PrimitiveType.Cube, "BraceZ", parent, rust, new Vector3(side == 0 ? width * 0.5f : -width * 0.5f, y, 0f), new Vector3(0.1f, 0.1f, width), new Vector3(18f, 0f, 0f));
                }
            }

            Part(PrimitiveType.Cube, "Crown", parent, body, new Vector3(0f, 7f, 0f), new Vector3(2.2f, 0.35f, 2.2f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Drum", parent, dark, new Vector3(0f, 7.4f, 0f), new Vector3(0.8f, 0.4f, 0.8f), Vector3.zero);

            // Pump jack on the platform.
            Part(PrimitiveType.Cube, "PumpBase", parent, dark, new Vector3(1.35f, 0.85f, 1.2f), new Vector3(1.5f, 0.4f, 1.0f), Vector3.zero);
            Part(PrimitiveType.Cube, "PumpBeam", parent, body, new Vector3(1.35f, 1.9f, 1.2f), new Vector3(0.35f, 0.35f, 2.6f), new Vector3(-16f, 28f, 0f));
            Part(PrimitiveType.Cube, "Counterweight", parent, rust, new Vector3(0.75f, 2.15f, 2.25f), new Vector3(0.7f, 0.7f, 0.5f), Vector3.zero);
        }

        static void BuildRefinery(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material metal = MaterialLibrary.Lit(Palette.Metal, 0.35f, 0.6f);

            Part(PrimitiveType.Cube, "Pad", parent, Concrete, new Vector3(0f, 0.25f, 0f), new Vector3(6.2f, 0.5f, 6.2f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "TankA", parent, MaterialLibrary.Lit(new Color(0.55f, 0.52f, 0.45f), 0.35f, 0.5f),
                new Vector3(-1.5f, 2.4f, 0.6f), new Vector3(2.5f, 2.0f, 2.5f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "TankB", parent, MaterialLibrary.Lit(new Color(0.48f, 0.44f, 0.38f), 0.3f, 0.5f),
                new Vector3(1.6f, 1.9f, -0.9f), new Vector3(2.0f, 1.6f, 2.0f), Vector3.zero);

            Part(PrimitiveType.Cube, "Pipe", parent, metal, new Vector3(0f, 1.2f, 2.2f), new Vector3(4.4f, 0.22f, 0.22f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Chimney", parent, dark, new Vector3(2.3f, 3.4f, 2.3f), new Vector3(0.5f, 3.0f, 0.5f), Vector3.zero);

            Part(PrimitiveType.Cube, "Control", parent, body, new Vector3(-2.0f, 1.3f, -2.1f), new Vector3(1.6f, 1.8f, 1.4f), Vector3.zero);
            Part(PrimitiveType.Cube, "ControlWindow", parent, GlassMaterial, new Vector3(-2.0f, 1.9f, -1.35f), new Vector3(1.2f, 0.6f, 0.08f), Vector3.zero);

            Part(PrimitiveType.Cylinder, "Flare", parent, Glow, new Vector3(2.3f, 6.6f, 2.3f), Vector3.one * 0.28f, Vector3.zero);
        }

        static void BuildFactory(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material accent = Accent(faction);
            Material metal = MaterialLibrary.Lit(Palette.Metal, 0.35f, 0.6f);

            Part(PrimitiveType.Cube, "Pad", parent, Concrete, new Vector3(0f, 0.25f, 0f), new Vector3(7.4f, 0.5f, 6.4f), Vector3.zero);
            Part(PrimitiveType.Cube, "Hangar", parent, body, new Vector3(0f, 2.6f, -0.3f), new Vector3(6.4f, 4.2f, 5.0f), Vector3.zero);
            Part(PrimitiveType.Cube, "Roof", parent, dark, new Vector3(0f, 4.85f, -0.3f), new Vector3(6.8f, 0.35f, 5.4f), Vector3.zero);
            Part(PrimitiveType.Cube, "RoofSlope", parent, dark, new Vector3(0f, 5.15f, -0.3f), new Vector3(6.6f, 0.3f, 4.4f), new Vector3(4f, 0f, 0f));

            Part(PrimitiveType.Cube, "Door", parent, dark, new Vector3(0f, 1.9f, 2.25f), new Vector3(4.6f, 3.4f, 0.2f), Vector3.zero);
            Part(PrimitiveType.Cube, "DoorFrame", parent, accent, new Vector3(0f, 3.75f, 2.3f), new Vector3(4.9f, 0.3f, 0.3f), Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Part(PrimitiveType.Cube, "DoorRib", parent, metal, new Vector3(-1.8f + i * 1.2f, 1.9f, 2.36f), new Vector3(0.12f, 3.2f, 0.06f), Vector3.zero);
            }

            Part(PrimitiveType.Cylinder, "Chimney", parent, dark, new Vector3(-2.4f, 5.6f, -1.9f), new Vector3(0.55f, 2.4f, 0.55f), Vector3.zero);

            // Gantry crane.
            Part(PrimitiveType.Cube, "CranePost", parent, metal, new Vector3(2.9f, 3.2f, -2.4f), new Vector3(0.3f, 6.4f, 0.3f), Vector3.zero);
            Part(PrimitiveType.Cube, "CraneArm", parent, metal, new Vector3(1.5f, 6.3f, -2.4f), new Vector3(3.2f, 0.25f, 0.25f), Vector3.zero);
            Part(PrimitiveType.Cube, "CraneHook", parent, accent, new Vector3(0.2f, 5.2f, -2.4f), new Vector3(0.12f, 1.6f, 0.12f), Vector3.zero);

            Part(PrimitiveType.Cube, "Crate", parent, MaterialLibrary.Lit(Palette.Rust, 0.2f, 0.3f), new Vector3(-3.0f, 1.0f, 2.0f), new Vector3(1.2f, 1.2f, 1.2f), Vector3.zero);
        }

        static void BuildBarracks(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material accent = Accent(faction);

            Part(PrimitiveType.Cube, "Base", parent, body, new Vector3(0f, 1.6f, 0f), new Vector3(4.8f, 3.2f, 4.8f), Vector3.zero);
            Part(PrimitiveType.Cube, "Roof", parent, dark, new Vector3(0f, 3.35f, 0f), new Vector3(5.2f, 0.3f, 5.2f), Vector3.zero);
            Part(PrimitiveType.Cube, "Door", parent, accent, new Vector3(0f, 1.3f, 2.45f), new Vector3(1.5f, 2.3f, 0.12f), Vector3.zero);

            for (int i = 0; i < 3; i++)
            {
                Part(PrimitiveType.Cube, "Slit", parent, GlassMaterial, new Vector3(-1.4f + i * 1.4f, 2.2f, 2.45f), new Vector3(0.7f, 0.35f, 0.06f), Vector3.zero);
            }

            // Sandbag line.
            for (int i = 0; i < 7; i++)
            {
                Part(PrimitiveType.Cube, "Sandbag", parent, MaterialLibrary.Lit(new Color(0.5f, 0.45f, 0.31f), 0.05f),
                    new Vector3(-3.4f + i * 0.75f, 0.3f, 3.4f + (i % 2) * 0.15f),
                    new Vector3(0.7f, 0.4f, 0.45f),
                    new Vector3(0f, i * 6f, 0f));
            }

            Part(PrimitiveType.Cylinder, "Pole", parent, dark, new Vector3(2.6f, 4.6f, -2.2f), new Vector3(0.08f, 2.2f, 0.08f), Vector3.zero);
            Part(PrimitiveType.Cube, "Flag", parent, accent, new Vector3(3.25f, 5.4f, -2.2f), new Vector3(1.2f, 0.7f, 0.05f), Vector3.zero);
        }

        static void BuildPowerStation(Transform parent, BuildingDefinition definition, FactionId faction)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material metal = MaterialLibrary.Lit(Palette.Metal, 0.35f, 0.6f);

            Part(PrimitiveType.Cube, "Base", parent, Concrete, new Vector3(0f, 0.3f, 0f), new Vector3(5.2f, 0.6f, 5.2f), Vector3.zero);
            Part(PrimitiveType.Cube, "Turbine", parent, body, new Vector3(0f, 1.8f, 0f), new Vector3(3.6f, 2.4f, 3.2f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "CellA", parent, dark, new Vector3(-1.8f, 4.2f, -1.4f), new Vector3(1.9f, 1.9f, 1.9f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "CellB", parent, dark, new Vector3(1.8f, 4.0f, -1.4f), new Vector3(1.6f, 1.7f, 1.6f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "CellCapA", parent, metal, new Vector3(-1.8f, 5.2f, -1.4f), new Vector3(1.4f, 0.15f, 1.4f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "CellCapB", parent, metal, new Vector3(1.8f, 4.9f, -1.4f), new Vector3(1.2f, 0.15f, 1.2f), Vector3.zero);
            Part(PrimitiveType.Cube, "Pipes", parent, metal, new Vector3(0f, 2.6f, 1.7f), new Vector3(3.2f, 0.2f, 0.2f), Vector3.zero);

            Part(PrimitiveType.Cylinder, "Insulator", parent, dark, new Vector3(2.6f, 3.0f, 1.9f), new Vector3(0.18f, 1.4f, 0.18f), Vector3.zero);
            Part(PrimitiveType.Sphere, "Charge", parent, MaterialLibrary.Unlit(Palette.FactionEnergy(faction)), new Vector3(0f, 3.4f, 0f), Vector3.one * 0.35f, Vector3.zero);
        }

        static Transform BuildDefenseTower(Transform parent, BuildingDefinition definition, FactionId faction, out Transform muzzle)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material accent = Accent(faction);

            Part(PrimitiveType.Cube, "Pad", parent, Concrete, new Vector3(0f, 0.2f, 0f), new Vector3(3.6f, 0.4f, 3.6f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Shaft", parent, body, new Vector3(0f, 3.2f, 0f), new Vector3(1.1f, 2.9f, 1.1f), Vector3.zero);

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 45f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(1.0f, 0f, 0f);
                Part(PrimitiveType.Cube, "Strut", parent, dark, offset + new Vector3(0f, 1.2f, 0f), new Vector3(0.15f, 2.0f, 0.15f), new Vector3(0f, 0f, i % 2 == 0 ? 12f : -12f));
            }

            GameObject head = new GameObject("Head");
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 6.2f, 0f);

            Part(PrimitiveType.Cylinder, "HeadBase", head.transform, dark, Vector3.zero, new Vector3(1.6f, 0.35f, 1.6f), Vector3.zero);
            Part(PrimitiveType.Cube, "HeadBox", head.transform, body, new Vector3(0f, 0.55f, 0f), new Vector3(1.3f, 0.9f, 1.5f), Vector3.zero);
            Part(PrimitiveType.Cube, "HeadPlate", head.transform, accent, new Vector3(0f, 0.75f, 0.78f), new Vector3(1.0f, 0.5f, 0.1f), Vector3.zero);

            Part(PrimitiveType.Cylinder, "Gun", head.transform, MaterialLibrary.Lit(Palette.Metal, 0.4f, 0.7f),
                new Vector3(-0.28f, 0.55f, 1.0f), new Vector3(0.12f, 0.8f, 0.12f), new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Cylinder, "Gun2", head.transform, MaterialLibrary.Lit(Palette.Metal, 0.4f, 0.7f),
                new Vector3(0.28f, 0.55f, 1.0f), new Vector3(0.12f, 0.8f, 0.12f), new Vector3(90f, 0f, 0f));

            GameObject muzzleObject = new GameObject("Muzzle");
            muzzleObject.transform.SetParent(head.transform, false);
            muzzleObject.transform.localPosition = new Vector3(0f, 0.55f, 1.9f);
            muzzle = muzzleObject.transform;

            return head.transform;
        }

        static Transform BuildHeavyTurret(Transform parent, BuildingDefinition definition, FactionId faction, out Transform muzzle)
        {
            Material body = Body(faction);
            Material dark = Dark(faction);
            Material accent = Accent(faction);

            Part(PrimitiveType.Cylinder, "Bunker", parent, Concrete, new Vector3(0f, 1.1f, 0f), new Vector3(4.6f, 1.1f, 4.6f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Ring", parent, accent, new Vector3(0f, 2.15f, 0f), new Vector3(3.8f, 0.16f, 3.8f), Vector3.zero);

            GameObject head = new GameObject("Head");
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 3.0f, 0f);

            Part(PrimitiveType.Cube, "Housing", head.transform, body, new Vector3(0f, 0.4f, 0f), new Vector3(2.6f, 1.3f, 3.0f), Vector3.zero);
            Part(PrimitiveType.Cube, "Armor", head.transform, dark, new Vector3(0f, 0.9f, -0.3f), new Vector3(2.9f, 0.4f, 3.2f), Vector3.zero);

            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cylinder, "Cannon", head.transform, MaterialLibrary.Lit(Palette.Metal, 0.45f, 0.75f),
                    new Vector3(side * 0.65f, 0.5f, 2.1f), new Vector3(0.22f, 1.9f, 0.22f), new Vector3(90f, 0f, 0f));
                Part(PrimitiveType.Cylinder, "Brake", head.transform, accent,
                    new Vector3(side * 0.65f, 0.5f, 3.9f), new Vector3(0.32f, 0.16f, 0.32f), new Vector3(90f, 0f, 0f));
            }

            GameObject muzzleObject = new GameObject("Muzzle");
            muzzleObject.transform.SetParent(head.transform, false);
            muzzleObject.transform.localPosition = new Vector3(0f, 0.5f, 4.1f);
            muzzle = muzzleObject.transform;

            return head.transform;
        }
    }
}
