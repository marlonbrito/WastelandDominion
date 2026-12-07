using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    /// <summary>
    /// Moves a unit along an A* path, falling back to direct steering for short hops.
    /// Paths are requested from the shared <see cref="NavPathfinder"/> and refreshed when the
    /// destination changes or when the unit drifts too far from the plan.
    /// </summary>
    public class UnitMotor : MonoBehaviour
    {
        public float Speed = 7f;
        public float TurnSpeed = 240f;
        public float Radius = 1.2f;
        public float Acceleration = 18f;

        /// <summary>Below this distance a straight line is used instead of asking for a path.</summary>
        public float DirectMoveRange = 14f;

        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float BodyHeight = 0f;

        /// <summary>Number of waypoints left in the current path (0 = direct steering).</summary>
        public int RemainingWaypoints { get { return waypoints.Count - waypointIndex; } }

        /// <summary>True when the last path request could not find a route to the destination.</summary>
        public bool PathFailed { get; private set; }

        Vector3 velocity;
        float yaw;

        readonly List<Vector3> waypoints = new List<Vector3>(32);
        int waypointIndex;
        Vector3 pathDestination;
        float nextRepathTime;
        bool hasPath;
        int pathGridVersion = -1;

        /// <summary>Minimum seconds between two path requests for the same motor.</summary>
        public float RepathInterval = 0.35f;

        public void SetDestination(Vector3 point)
        {
            Destination = point;
            HasDestination = true;
            PathFailed = false;
            RequestPath(point, false);
        }

        public void Stop()
        {
            HasDestination = false;
            CurrentSpeed = 0f;
            hasPath = false;
            waypoints.Clear();
            waypointIndex = 0;
        }

        public void Teleport(Vector3 point)
        {
            transform.position = point;
            Destination = point;
            HasDestination = false;
            hasPath = false;
            waypoints.Clear();
            waypointIndex = 0;
        }

        /// <summary>Forces a path recomputation, e.g. after a structure blocked the route.</summary>
        public void Repath()
        {
            if (!HasDestination) return;
            RequestPath(Destination, true);
        }

        /// <summary>
        /// Marks the current plan as outdated (the nav grid changed). The next Update re-plans
        /// with the repath cooldown, so a wave of buildings does not stampede the pathfinder.
        /// </summary>
        public void MarkPathStale()
        {
            if (!HasDestination) return;
            pathGridVersion = -1;
        }

        void RequestPath(Vector3 point, bool force)
        {
            MapRuntime map = GameServices.Map;
            if (map == null || map.Nav == null || map.Pathfinder == null)
            {
                hasPath = false;
                return;
            }

            if (!force && Time.time < nextRepathTime)
            {
                // Still inside the cooldown: keep the old plan if it leads to the same place.
                if (hasPath && (pathDestination - point).sqrMagnitude < 0.25f) return;
            }

            nextRepathTime = Time.time + RepathInterval;

            Vector3 from = transform.position;
            float direct = Vector3.Distance(from, point);

            if (direct <= DirectMoveRange && map.HasLineOfSight(from, point))
            {
                hasPath = false;
                waypoints.Clear();
                waypointIndex = 0;
                PathFailed = false;
                return;
            }

            pathGridVersion = map.Nav.Version;

            // Long trips are aimed at a walkable cell; the exact clicked point is usually fine
            // but may sit inside a prop radius.
            if (!map.Pathfinder.TryFindPath(map.Nav, from, point, waypoints))
            {
                hasPath = false;
                waypoints.Clear();
                waypointIndex = 0;
                PathFailed = true;
                return;
            }

            waypointIndex = 0;
            hasPath = waypoints.Count > 0;
            pathDestination = point;
            PathFailed = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 desired = Vector3.zero;
            bool arrived = true;

            if (HasDestination)
            {
                Vector3 toTarget = Destination - transform.position;
                toTarget.y = 0f;

                if (toTarget.magnitude < 0.6f)
                {
                    HasDestination = false;
                    hasPath = false;
                    waypoints.Clear();
                }
                else
                {
                    arrived = false;
                    desired = SeekWaypoint(toTarget);
                }
            }

            // Separation from other units and static obstacles keeps the mob readable.
            Vector3 separation = ComputeSeparation();

            Vector3 steering = desired + separation * 1.25f;
            if (steering.sqrMagnitude > 1f) steering.Normalize();

            Vector3 targetVelocity = steering * Speed;
            velocity = Vector3.MoveTowards(velocity, targetVelocity, Acceleration * dt);

            // When blocked by other units, crawl instead of shoving through them.
            if (arrived && separation.sqrMagnitude > 0.2f) velocity = steering * Speed * 0.5f;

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

        /// <summary>Returns the direction to steer, consuming waypoints as they are reached.</summary>
        Vector3 SeekWaypoint(Vector3 toTarget)
        {
            MapRuntime map = GameServices.Map;

            // The grid changed under our feet (building placed or destroyed): re-plan in place.
            if (map != null && map.Nav != null && pathGridVersion != map.Nav.Version
                && Time.time >= nextRepathTime)
            {
                RequestPath(Destination, true);
                if (!hasPath)
                {
                    Vector3 fallback = Destination - transform.position;
                    fallback.y = 0f;
                    return fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.zero;
                }
            }

            if (!hasPath)
            {
                return toTarget.normalized;
            }

            float reach = Mathf.Max(1.2f, Radius * 0.9f);

            while (waypointIndex < waypoints.Count)
            {
                Vector3 delta = waypoints[waypointIndex] - transform.position;
                delta.y = 0f;
                if (delta.magnitude > reach) return delta.normalized;
                waypointIndex++;
            }

            hasPath = false;
            return toTarget.normalized;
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
