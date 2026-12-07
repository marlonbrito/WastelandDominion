using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.Units
{
    /// <summary>Floating health bar built from two quads. Billboards toward the camera.</summary>
    public class HealthBar : MonoBehaviour
    {
        public float Width = 2.2f;
        public float Height = 0.18f;
        public float OffsetY = 2.2f;

        Transform background;
        Transform fill;
        Material fillMaterial;
        Camera cam;
        bool visible = true;

        public static HealthBar Attach(Transform parent, float width, float offsetY)
        {
            GameObject go = new GameObject("HealthBar");
            go.transform.SetParent(parent, false);

            HealthBar bar = go.AddComponent<HealthBar>();
            bar.Width = width;
            bar.OffsetY = offsetY;
            bar.Build();
            return bar;
        }

        void Build()
        {
            Mesh quad = QuadMesh.Get();

            GameObject bgObject = new GameObject("Background");
            bgObject.transform.SetParent(transform, false);
            MeshFilter bgFilter = bgObject.AddComponent<MeshFilter>();
            bgFilter.sharedMesh = quad;
            MeshRenderer bgRenderer = bgObject.AddComponent<MeshRenderer>();
            bgRenderer.sharedMaterial = MaterialLibrary.Unlit(new Color(0.05f, 0.05f, 0.05f, 1f));
            bgRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            background = bgObject.transform;

            GameObject fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(transform, false);
            MeshFilter fillFilter = fillObject.AddComponent<MeshFilter>();
            fillFilter.sharedMesh = quad;
            MeshRenderer fillRenderer = fillObject.AddComponent<MeshRenderer>();
            fillMaterial = MaterialLibrary.Unlit(Color.green, false);
            fillRenderer.sharedMaterial = fillMaterial;
            fillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fill = fillObject.transform;

            cam = Camera.main;
        }

        public void SetVisible(bool value)
        {
            if (visible != value)
            {
                visible = value;
                if (background != null) background.gameObject.SetActive(value);
                if (fill != null) fill.gameObject.SetActive(value);
            }
        }

        public void SetFraction(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);

            if (background != null)
            {
                background.localScale = new Vector3(Width + 0.08f, Height + 0.06f, 1f);
                background.localPosition = Vector3.zero;
            }

            if (fill != null)
            {
                float w = Width * fraction;
                fill.localScale = new Vector3(Mathf.Max(0.0001f, w), Height, 1f);
                fill.localPosition = new Vector3(-(Width - w) * 0.5f, 0f, -0.01f);
            }

            if (fillMaterial != null)
            {
                Color color = fraction > 0.6f
                    ? new Color(0.45f, 0.85f, 0.35f)
                    : fraction > 0.3f
                        ? new Color(0.95f, 0.78f, 0.25f)
                        : new Color(0.9f, 0.3f, 0.22f);
                fillMaterial.color = color;
            }
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            transform.position = transform.parent.position + Vector3.up * OffsetY;
            transform.rotation = cam.transform.rotation;
        }
    }

    public static class QuadMesh
    {
        static Mesh cached;

        public static Mesh Get()
        {
            if (cached != null) return cached;

            Mesh mesh = new Mesh();
            mesh.name = "Quad";
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cached = mesh;
            return cached;
        }
    }
}
