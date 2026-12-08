using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Fx
{
    public class ExplosionFx : MonoBehaviour
    {
        float age;
        float duration = 0.55f;
        float radius = 3f;
        Color color;
        Transform sphere;
        Transform ring;
        Light flash;
        readonly List<Transform> debris = new List<Transform>();
        readonly List<Vector3> debrisVelocity = new List<Vector3>();

        public static void Spawn(Vector3 position, float radius, Color color)
        {
            GameObject go = new GameObject("Explosion");
            go.transform.position = position;
            ExplosionFx fx = go.AddComponent<ExplosionFx>();
            fx.Initialise(radius, color);
        }

        void Initialise(float size, Color tint)
        {
            radius = Mathf.Max(1f, size);
            color = tint;

            GameObject sphereObject = Primitive.Create(PrimitiveType.Sphere, "Flash", transform, MaterialLibrary.Unlit(Color.Lerp(tint, Color.white, 0.35f)));
            sphereObject.transform.localScale = Vector3.one * radius * 0.5f;
            sphere = sphereObject.transform;

            GameObject ringObject = new GameObject("Shockwave");
            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MeshFilter filter = ringObject.AddComponent<MeshFilter>();
            filter.sharedMesh = RingMesh.Get();
            MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.UnlitTransparent(new Color(tint.r, tint.g, tint.b, 0.55f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring = ringObject.transform;

            GameObject lightObject = new GameObject("FlashLight");
            lightObject.transform.SetParent(transform, false);
            flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = tint;
            flash.range = radius * 4f;
            flash.intensity = 8f;

            int pieces = 7;
            for (int i = 0; i < pieces; i++)
            {
                GameObject piece = Primitive.Create(PrimitiveType.Cube, "Debris", transform, MaterialLibrary.Lit(Palette.Rust * 0.8f, 0.2f, 0.3f));
                piece.transform.localScale = Vector3.one * Random.Range(0.12f, 0.3f);
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.6f, 1.3f), Random.Range(-1f, 1f)).normalized;
                debris.Add(piece.transform);
                debrisVelocity.Add(dir * Random.Range(4f, 9f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            float t = Mathf.Clamp01(age / duration);

            if (sphere != null)
            {
                sphere.localScale = Vector3.one * Mathf.Lerp(radius * 0.4f, radius * 1.5f, Mathf.Sqrt(t));
                Renderer renderer = sphere.GetComponent<Renderer>();
                if (renderer != null && renderer.material.HasProperty("_BaseColor"))
                {
                    Color c = Color.Lerp(Color.white, color, t);
                    c.a = 1f - t;
                    renderer.material.SetColor("_BaseColor", c);
                }
            }

            if (ring != null)
            {
                ring.localScale = Vector3.one * Mathf.Lerp(radius * 0.6f, radius * 2.6f, Mathf.Sqrt(t));
            }

            if (flash != null)
            {
                flash.intensity = Mathf.Lerp(8f, 0f, t);
            }

            for (int i = 0; i < debris.Count; i++)
            {
                if (debris[i] == null) continue;
                debrisVelocity[i] += Vector3.down * 22f * dt;
                debris[i].position += debrisVelocity[i] * dt;
            }

            if (age >= duration) Destroy(gameObject);
        }
    }

    public static class RingMesh
    {
        static Mesh cached;
        static Mesh thinCached;

        public static Mesh Get()
        {
            return Build(0.55f, ref cached, "Ring");
        }

        /// <summary>Thin outline used for large footprints (structures).</summary>
        public static Mesh GetThin()
        {
            return Build(0.9f, ref thinCached, "ThinRing");
        }

        static Mesh Build(float innerRadius, ref Mesh cache, string name)
        {
            if (cache != null) return cache;

            const int segments = 48;
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();

            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices.Add(new Vector3(cos * innerRadius, sin * innerRadius, 0f));
                vertices.Add(new Vector3(cos, sin, 0f));
            }

            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 1);
                triangles.Add(b + 1); triangles.Add(b + 2); triangles.Add(b + 3);
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            cache = mesh;
            return cache;
        }
    }
}
