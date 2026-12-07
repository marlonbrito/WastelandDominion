using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    public class UnitMotor : MonoBehaviour
    {
        public float Speed = 7f;
        public float TurnSpeed = 240f;
        public float Radius = 1.2f;
        public float Acceleration = 18f;

        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float BodyHeight = 0f;

        Vector3 velocity;
        float yaw;

        public void SetDestination(Vector3 point)
        {
            Destination = point;
            HasDestination = true;
        }

        public void Stop()
        {
            HasDestination = false;
            CurrentSpeed = 0f;
        }

        public void Teleport(Vector3 point)
        {
            transform.position = point;
            Destination = point;
            HasDestination = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 desired = Vector3.zero;

            if (HasDestination)
            {
                Vector3 toTarget = Destination - transform.position;
                toTarget.y = 0f;

                if (toTarget.magnitude < 0.6f)
                {
                    HasDestination = false;
                }
                else
                {
                    desired = toTarget.normalized;
                }
            }

            // Separation from other units and static obstacles keeps the mob readable.
            Vector3 separation = ComputeSeparation();

            Vector3 steering = desired + separation * 1.25f;
            if (steering.sqrMagnitude > 1f) steering.Normalize();

            Vector3 targetVelocity = steering * Speed;
            velocity = Vector3.MoveTowards(velocity, targetVelocity, Acceleration * dt);
            CurrentSpeed = velocity.magnitude;

            Vector3 next = transform.position + velocity * dt;

            MapRuntime map = GameServices.Map;
            if (map != null)
            {
                next = map.ClampToMap(next, 3f);
                next.y = map.HeightAt(next.x, next.z) + BodyHeight;
            }

            transform.position = next;

            if (velocity.sqrMagnitude > 0.05f)
            {
                float targetYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, TurnSpeed * dt);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        Vector3 ComputeSeparation()
        {
            Vector3 push = Vector3.zero;

            var units = UnitRegistry.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit other = units[i];
                if (other == null || other.Motor == null || other.Motor == this) continue;

                Vector3 delta = transform.position - other.transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                float minDistance = Radius + other.Motor.Radius;

                if (distance > 0.001f && distance < minDistance)
                {
                    push += delta.normalized * (minDistance - distance) / minDistance;
                }
            }

            // Obstacles are cached by the prop factory.
            var obstacles = WastelandDominion.MapGen.ObstacleRegistry.All;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (obstacle == null || !obstacle.blocksUnits) continue;

                Vector3 delta = transform.position - obstacle.transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                float minDistance = Radius + obstacle.radius;

                if (distance > 0.001f && distance < minDistance)
                {
                    push += delta.normalized * (minDistance - distance) / minDistance * 1.6f;
                }
            }

            return push;
        }
    }
}
