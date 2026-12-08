using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.Units
{
    /// <summary>Unit/building selection ring drawn flat on the ground.</summary>
    public class SelectionRing : MonoBehaviour
    {
        MeshRenderer ringRenderer;

        public static SelectionRing Attach(Transform parent, float radius, Color color, bool thin = false)
        {
            GameObject go = new GameObject("SelectionRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = thin ? Fx.RingMesh.GetThin() : Fx.RingMesh.Get();

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Unlit(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            SelectionRing ring = go.AddComponent<SelectionRing>();
            ring.ringRenderer = renderer;
            ring.SetVisible(false);
            return ring;
        }

        public void SetVisible(bool value)
        {
            if (ringRenderer != null) ringRenderer.enabled = value;
        }

        public void SetColor(Color color)
        {
            if (ringRenderer != null && ringRenderer.sharedMaterial != null)
            {
                ringRenderer.sharedMaterial = MaterialLibrary.Unlit(color, false);
            }
        }
    }
}
