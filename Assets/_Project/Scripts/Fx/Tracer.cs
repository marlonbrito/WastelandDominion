using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Fx
{
    /// <summary>Short lived tracer built from a stretched cylinder (no particle shader dependency).</summary>
    public class Tracer : MonoBehaviour
    {
        public static void Spawn(Vector3 from, Vector3 to, Color color, float thickness)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.05f) return;

            GameObject go = new GameObject("Tracer");
            go.transform.position = from + delta * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta / length);

            GameObject visual = Primitive.Create(PrimitiveType.Cylinder, "Beam", go.transform, MaterialLibrary.Unlit(color));
            visual.transform.localScale = new Vector3(thickness, length * 0.5f, thickness);

            Object.Destroy(go, 0.07f);
        }
    }
}
