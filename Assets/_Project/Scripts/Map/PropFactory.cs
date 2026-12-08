using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.MapGen
{
    public static class PropFactory
    {
        static readonly List<Mesh> RockVariants = new List<Mesh>();
        static readonly List<Material> RockMaterials = new List<Material>();

        public static void BuildProps(MapLayout layout, Transform parent)
        {
            for (int i = 0; i < layout.props.Count; i++)
            {
                PropSpec spec = layout.props[i];
                GameObject instance = Create(spec, parent, i);
                if (instance != null)
                {
                    instance.transform.SetParent(parent, true);
                }
            }
        }

        public static void BuildOilMarkers(MapLayout layout, Transform parent)
        {
            for (int i = 0; i < layout.oilNodes.Count; i++)
            {
                OilNode node = layout.oilNodes[i];
                GameObject marker = new GameObject("OilDeposit");
                marker.transform.SetParent(parent, false);
                marker.transform.position = node.position;

                GameObject pool = Primitive.Create(PrimitiveType.Cylinder, "Pool", marker.transform, MaterialLibrary.Lit(Palette.OilStain, 0.75f, 0.1f));
                pool.transform.localScale = new Vector3(7f, 0.06f, 7f);
                pool.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                DisableCollider(pool);

                // Rusted extraction frame so deposits read from a distance.
                GameObject frame = new GameObject("Frame");
                frame.transform.SetParent(marker.transform, false);

                for (int leg = 0; leg < 4; leg++)
                {
                    float angle = leg * 90f + 45f;
                    GameObject beam = Primitive.Create(PrimitiveType.Cube, "Leg", frame.transform, MaterialLibrary.Lit(Palette.Rust, 0.25f, 0.4f));
                    beam.transform.localScale = new Vector3(0.22f, 2.6f, 0.22f);
                    beam.transform.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(2.1f, 1.3f, 0f);
                    beam.transform.localRotation = Quaternion.Euler(0f, angle, 12f);
                    DisableCollider(beam);
                }

                GameObject cap = Primitive.Create(PrimitiveType.Cube, "Cap", frame.transform, MaterialLibrary.Lit(Palette.Metal, 0.35f, 0.6f));
                cap.transform.localScale = new Vector3(3.2f, 0.2f, 3.2f);
                cap.transform.localPosition = new Vector3(0f, 2.65f, 0f);
                DisableCollider(cap);

                GameObject beacon = Primitive.Create(PrimitiveType.Sphere, "Beacon", frame.transform, MaterialLibrary.Unlit(new Color(1f, 0.55f, 0.15f)));
                beacon.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
                beacon.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                DisableCollider(beacon);

                node.marker = marker;
            }
        }

        static GameObject Create(PropSpec spec, Transform parent, int index)
        {
            switch (spec.kind)
            {
                case PropKind.Rock:
                case PropKind.Boulder:
                    return CreateRock(spec, parent, index);
                case PropKind.Ruin:
                    return CreateRuin(spec, parent);
                case PropKind.Wreck:
                    return CreateWreck(spec, parent);
                case PropKind.DeadTree:
                    return CreateDeadTree(spec, parent);
                case PropKind.Barrel:
                    return CreateBarrel(spec, parent);
            }
            return null;
        }

        static GameObject CreateRock(PropSpec spec, Transform parent, int index)
        {
            GameObject go = new GameObject("Rock");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.position;
            go.transform.rotation = Quaternion.Euler(0f, spec.yaw, 0f);
            float scale = spec.scale * (spec.kind == PropKind.Boulder ? 2.6f : 1.4f);
            go.transform.localScale = new Vector3(scale, scale * Random.Range(0.6f, 1.1f), scale);

            int variant = index % 6;
            Mesh mesh = GetRockMesh(variant);

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = RockMaterial(spec, index);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            // No collider on props: they block units through ObstacleRegistry and must not
            // intercept selection raycasts aimed at units behind them.

            Obstacle obstacle = go.AddComponent<Obstacle>();
            obstacle.radius = scale * 0.85f;
            return go;
        }

        static GameObject CreateRuin(PropSpec spec, Transform parent)
        {
            GameObject go = new GameObject("Ruin");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.position;
            go.transform.rotation = Quaternion.Euler(0f, spec.yaw, 0f);
            go.transform.localScale = Vector3.one * spec.scale;

            Material concrete = MaterialLibrary.Lit(new Color(0.42f, 0.39f, 0.34f), 0.06f);
            Material rust = MaterialLibrary.Lit(Palette.Rust, 0.2f, 0.35f);

            int walls = Random.Range(2, 4);
            for (int i = 0; i < walls; i++)
            {
                GameObject wall = Primitive.Create(PrimitiveType.Cube, "Wall", go.transform, concrete);
                float width = Random.Range(2.5f, 5f);
                float height = Random.Range(1.2f, 3.4f);
                wall.transform.localScale = new Vector3(width, height, 0.5f);
                float angle = i * (360f / walls) + Random.Range(-12f, 12f);
                wall.transform.localRotation = Quaternion.Euler(Random.Range(-4f, 4f), angle, Random.Range(-5f, 5f));
                wall.transform.localPosition = wall.transform.localRotation * new Vector3(0f, height * 0.5f, 2.6f);
            }

            for (int i = 0; i < 5; i++)
            {
                GameObject rubble = Primitive.Create(PrimitiveType.Cube, "Rubble", go.transform, i % 2 == 0 ? concrete : rust);
                rubble.transform.localScale = new Vector3(Random.Range(0.4f, 1.3f), Random.Range(0.2f, 0.5f), Random.Range(0.4f, 1.3f));
                rubble.transform.localPosition = new Vector3(Random.Range(-2.5f, 2.5f), 0.15f, Random.Range(-2.5f, 2.5f));
                rubble.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(6f, 2f, 6f);

            Obstacle obstacle = go.AddComponent<Obstacle>();
            obstacle.radius = 3.4f * spec.scale;
            return go;
        }

        static GameObject CreateWreck(PropSpec spec, Transform parent)
        {
            GameObject go = new GameObject("Wreck");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.position;
            go.transform.rotation = Quaternion.Euler(Random.Range(-6f, 6f), spec.yaw, Random.Range(-8f, 8f));
            go.transform.localScale = Vector3.one * spec.scale;

            Material burnt = MaterialLibrary.Lit(new Color(0.16f, 0.14f, 0.12f), 0.18f, 0.3f);
            Material rust = MaterialLibrary.Lit(Palette.Rust, 0.2f, 0.25f);

            GameObject hull = Primitive.Create(PrimitiveType.Cube, "Hull", go.transform, burnt);
            hull.transform.localScale = new Vector3(2.6f, 0.9f, 4.4f);
            hull.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            GameObject turret = Primitive.Create(PrimitiveType.Cube, "Turret", go.transform, rust);
            turret.transform.localScale = new Vector3(1.6f, 0.7f, 1.9f);
            turret.transform.localPosition = new Vector3(0.2f, 1.3f, -0.3f);
            turret.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

            GameObject barrel = Primitive.Create(PrimitiveType.Cylinder, "Barrel", turret.transform, burnt);
            barrel.transform.localScale = new Vector3(0.16f, 1.5f, 0.16f);
            barrel.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            barrel.transform.localPosition = new Vector3(0f, 0.1f, 1.9f);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    GameObject wheel = Primitive.Create(PrimitiveType.Cylinder, "Wheel", go.transform, MaterialLibrary.Lit(Palette.Rubber));
                    wheel.transform.localScale = new Vector3(0.55f, 0.22f, 0.55f);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.transform.localPosition = new Vector3(side * 1.35f, 0.45f, -1.5f + i * 1.5f);
                }
            }

            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.7f, 0f);
            collider.size = new Vector3(3f, 1.4f, 5f);

            Obstacle obstacle = go.AddComponent<Obstacle>();
            obstacle.radius = 2.2f * spec.scale;
            return go;
        }

        static GameObject CreateDeadTree(PropSpec spec, Transform parent)
        {
            GameObject go = new GameObject("DeadTree");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.position;
            go.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), spec.yaw, Random.Range(-8f, 8f));
            go.transform.localScale = Vector3.one * spec.scale;

            Material wood = MaterialLibrary.Lit(new Color(0.22f, 0.17f, 0.12f), 0.05f);

            GameObject trunk = Primitive.Create(PrimitiveType.Cylinder, "Trunk", go.transform, wood);
            trunk.transform.localScale = new Vector3(0.32f, 1.9f, 0.32f);
            trunk.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            trunk.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-6f, 6f));

            for (int i = 0; i < 3; i++)
            {
                GameObject branch = Primitive.Create(PrimitiveType.Cylinder, "Branch", go.transform, wood);
                branch.transform.localScale = new Vector3(0.13f, 1.1f, 0.13f);
                branch.transform.localPosition = new Vector3(0f, 2.9f + i * 0.35f, 0f);
                branch.transform.localRotation = Quaternion.Euler(Random.Range(35f, 70f), i * 120f, 0f);
            }

            CapsuleCollider collider = go.AddComponent<CapsuleCollider>();
            collider.height = 4f;
            collider.radius = 0.4f;
            collider.center = new Vector3(0f, 2f, 0f);

            Obstacle obstacle = go.AddComponent<Obstacle>();
            obstacle.radius = 0.9f * spec.scale;
            return go;
        }

        static GameObject CreateBarrel(PropSpec spec, Transform parent)
        {
            GameObject go = new GameObject("Barrel");
            go.transform.SetParent(parent, false);
            go.transform.position = spec.position;
            go.transform.rotation = Quaternion.Euler(0f, spec.yaw, 0f);
            go.transform.localScale = Vector3.one * spec.scale;

            Material rust = MaterialLibrary.Lit(Palette.Rust, 0.3f, 0.45f);

            int count = Random.Range(1, 4);
            for (int i = 0; i < count; i++)
            {
                GameObject barrel = Primitive.Create(PrimitiveType.Cylinder, "Barrel", go.transform, rust);
                barrel.transform.localScale = new Vector3(0.55f, 0.6f, 0.55f);
                barrel.transform.localPosition = new Vector3(Random.Range(-0.9f, 0.9f), 0.6f, Random.Range(-0.9f, 0.9f));
                if (i > 1)
                {
                    barrel.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
                }
            }

            Obstacle obstacle = go.AddComponent<Obstacle>();
            obstacle.radius = 1.1f * spec.scale;
            return go;
        }

        static Mesh GetRockMesh(int variant)
        {
            while (RockVariants.Count <= variant)
            {
                RockVariants.Add(BuildIcoRock(RockVariants.Count));
            }
            return RockVariants[variant];
        }

        /// <summary>
        /// One material per rock variant, built from the CC0 rock albedo tinted a little
        /// differently each time. Sharing a single material would make every boulder in the
        /// map identical; three tinted variants keep the field from looking cloned.
        ///
        /// The tint hovers around white on purpose: the CC0 albedo already carries the stone
        /// colour, so a dark tint would multiply it into near-black (this was a real bug).
        /// </summary>
        static Material RockMaterial(PropSpec spec, int index)
        {
            int variant = index % 3;
            while (RockMaterials.Count <= variant)
            {
                // 1.0 = the texture as photographed; the spread only desaturates warm vs cool.
                Color[] tints =
                {
                    new Color(1.20f, 1.10f, 0.98f),
                    new Color(0.92f, 0.92f, 0.96f),
                    new Color(1.05f, 1.00f, 0.88f)
                };

                Material material = TextureLibrary.Rock != null
                    ? MaterialLibrary.Textured(TextureLibrary.Rock, tints[variant], 0.08f, 1.6f)
                    : MaterialLibrary.Lit(Palette.Rock, 0.08f, 0f);

                RockMaterials.Add(material);
            }

            return RockMaterials[variant];
        }

        static Mesh BuildIcoRock(int variant)
        {
            // Icosahedron, one subdivision, radial noise -> faceted boulder.
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(-1,  phi, 0), new Vector3( 1,  phi, 0), new Vector3(-1, -phi, 0), new Vector3( 1, -phi, 0),
                new Vector3(0, -1,  phi), new Vector3(0,  1,  phi), new Vector3(0, -1, -phi), new Vector3(0,  1, -phi),
                new Vector3( phi, 0, -1), new Vector3( phi, 0,  1), new Vector3(-phi, 0, -1), new Vector3(-phi, 0,  1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;

            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            List<Vector3> subdivided = new List<Vector3>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = verts[faces[i]];
                Vector3 b = verts[faces[i + 1]];
                Vector3 c = verts[faces[i + 2]];
                Vector3 ab = ((a + b) * 0.5f).normalized;
                Vector3 bc = ((b + c) * 0.5f).normalized;
                Vector3 ca = ((c + a) * 0.5f).normalized;

                subdivided.Add(a); subdivided.Add(ab); subdivided.Add(ca);
                subdivided.Add(b); subdivided.Add(bc); subdivided.Add(ab);
                subdivided.Add(c); subdivided.Add(ca); subdivided.Add(bc);
                subdivided.Add(ab); subdivided.Add(bc); subdivided.Add(ca);
            }

            int seed = variant * 9137 + 421;
            List<Vector3> finalVerts = new List<Vector3>(subdivided.Count);
            for (int i = 0; i < subdivided.Count; i++)
            {
                Vector3 v = subdivided[i];
                float n = Noise.Value(v.x * 2.2f + 5f, v.z * 2.2f + v.y * 1.7f, seed);
                float radius = 0.72f + n * 0.55f;
                v *= radius;
                v.y *= 0.78f;
                finalVerts.Add(v);
            }

            int[] triangles = new int[finalVerts.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            // Spherical UVs: the rock mesh had none, so any texture would sample a single texel.
            // There is one seam at -X, hidden by the facet noise and the small on-screen size.
            Vector2[] uvs = new Vector2[finalVerts.Count];
            for (int i = 0; i < finalVerts.Count; i++)
            {
                Vector3 v = finalVerts[i].normalized;
                uvs[i] = new Vector2(
                    Mathf.Atan2(v.z, v.x) / (2f * Mathf.PI) + 0.5f,
                    Mathf.Asin(Mathf.Clamp(v.y, -1f, 1f)) / Mathf.PI + 0.5f);
            }

            Mesh mesh = new Mesh();
            mesh.name = "Rock" + variant;
            mesh.SetVertices(finalVerts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void DisableCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
        }
    }

    /// <summary>Small helper to spawn primitives with material and no physics surprises.</summary>
    public static class Primitive
    {
        public static GameObject Create(PrimitiveType type, string name, Transform parent, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;

            // Visuals never carry physics: gameplay colliders are added on the root object only.
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            return go;
        }
    }
}
