using UnityEngine;
using UnityEngine.EventSystems;
using WastelandDominion.Buildings;
using WastelandDominion.MapGen;

namespace WastelandDominion.Core
{
    /// <summary>Classic RTS camera: WASD, edge scrolling, wheel zoom, middle-drag rotation.</summary>
    public class RtsCamera : MonoBehaviour
    {
        public Vector3 Focus = Vector3.zero;
        public float Distance = 52f;
        // 225 looks at the south-west base from inside the map; at 45 the camera would sit
        // outside the canyon rim and the cliff would block the player's own base.
        public float Yaw = 225f;
        public float Pitch = 52f;

        public float MinDistance = 20f;
        public float MaxDistance = 88f;
        public float MoveSpeed = 42f;
        public float EdgeMargin = 8f;
        public bool EdgeScrollEnabled = true;

        Vector3 targetFocus;
        float targetDistance;
        Vector3 lastMousePosition;
        bool dragging;

        void Start()
        {
            targetFocus = Focus;
            targetDistance = Distance;
            ApplyTransform();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            HandleKeyboard(dt);
            HandleEdgeScroll(dt);
            HandleZoom();
            HandleRotation();
            HandleFocusHotkeys();

            Focus = Vector3.Lerp(Focus, targetFocus, 1f - Mathf.Exp(-12f * dt));
            Distance = Mathf.Lerp(Distance, targetDistance, 1f - Mathf.Exp(-10f * dt));

            Focus = ClampFocus(Focus);
            targetFocus = ClampFocus(targetFocus);
            ApplyTransform();
        }

        void HandleKeyboard(float dt)
        {
            Vector3 input = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) input.z += 1f;
            if (Input.GetKey(KeyCode.S)) input.z -= 1f;
            if (Input.GetKey(KeyCode.A)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D)) input.x += 1f;

            if (input.sqrMagnitude > 0.001f)
            {
                Quaternion rotation = Quaternion.Euler(0f, Yaw, 0f);
                Vector3 move = rotation * input.normalized;
                float speed = MoveSpeed * Mathf.Lerp(0.7f, 1.6f, Mathf.InverseLerp(MinDistance, MaxDistance, Distance));
                targetFocus += move * speed * dt;
            }
        }

        void HandleEdgeScroll(float dt)
        {
            if (!EdgeScrollEnabled) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector3 mouse = Input.mousePosition;
            Vector3 input = Vector3.zero;

            if (mouse.x < EdgeMargin) input.x -= 1f;
            if (mouse.x > Screen.width - EdgeMargin) input.x += 1f;
            if (mouse.y < EdgeMargin) input.z -= 1f;
            if (mouse.y > Screen.height - EdgeMargin) input.z += 1f;

            if (input.sqrMagnitude > 0.001f)
            {
                Quaternion rotation = Quaternion.Euler(0f, Yaw, 0f);
                Vector3 move = rotation * input.normalized;
                float speed = MoveSpeed * 0.9f * Mathf.Lerp(0.7f, 1.6f, Mathf.InverseLerp(MinDistance, MaxDistance, Distance));
                targetFocus += move * speed * dt;
            }
        }

        void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.01f) return;
            targetDistance = Mathf.Clamp(targetDistance - scroll * 8f, MinDistance, MaxDistance);
        }

        void HandleRotation()
        {
            if (Input.GetMouseButtonDown(2))
            {
                dragging = true;
                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(2)) dragging = false;

            if (dragging && Input.GetMouseButton(2))
            {
                Vector3 delta = Input.mousePosition - lastMousePosition;
                lastMousePosition = Input.mousePosition;
                Yaw += delta.x * 0.22f;
                Pitch = Mathf.Clamp(Pitch - delta.y * 0.18f, 32f, 74f);
            }

            // Q/E rotate in 45 degree steps.
            if (Input.GetKeyDown(KeyCode.Q)) Yaw -= 45f;
            if (Input.GetKeyDown(KeyCode.E)) Yaw += 45f;
        }

        void HandleFocusHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.H))
            {
                PlayerController player = GameServices.Player;
                if (player != null && player.Headquarters != null)
                {
                    FocusOn(player.Headquarters.transform.position);
                }
            }
        }

        /// <summary>Point the camera is gliding towards (Focus catches up smoothly).</summary>
        public Vector3 TargetFocus { get { return targetFocus; } }

        public void FocusOn(Vector3 point)
        {
            point.y = 0f;
            targetFocus = point;
        }

        public void SnapTo(Vector3 point)
        {
            point.y = 0f;
            targetFocus = point;
            Focus = point;
            targetDistance = Distance;
            ApplyTransform();
        }

        public void SetZoom(float distance)
        {
            Distance = Mathf.Clamp(distance, MinDistance, MaxDistance);
            targetDistance = Distance;
        }

        Vector3 ClampFocus(Vector3 point)
        {
            MapRuntime map = GameServices.Map;
            float half = map != null ? map.HalfSize - 6f : 60f;
            point.x = Mathf.Clamp(point.x, -half, half);
            point.z = Mathf.Clamp(point.z, -half, half);
            point.y = 0f;
            return point;
        }

        void ApplyTransform()
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 position = Focus - rotation * Vector3.forward * Distance;

            MapRuntime map = GameServices.Map;
            if (map != null)
            {
                float ground = map.HeightAt(position.x, position.z);
                if (position.y < ground + 5f) position.y = ground + 5f;
            }

            transform.position = position;
            transform.rotation = rotation;
        }
    }
}
