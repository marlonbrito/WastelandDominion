using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Core;
using WastelandDominion.Fx;

namespace WastelandDominion.Units
{
    /// <summary>Weapon mount: aiming, cooldown and projectile spawning.</summary>
    public class Weapon
    {
        public WeaponSpec Spec;
        public Transform Turret;
        public Transform Muzzle;
        public Transform Barrel;
        public FactionId Faction;
        public GameObject Owner;
        public Color TracerColor;

        float nextFireTime;

        public float Range { get { return Spec != null ? Spec.range : 0f; } }
        public bool CanFire { get { return Spec != null && Spec.damage > 0f && Time.time >= nextFireTime; } }

        public void AimAt(Vector3 worldPoint, float turnSpeed, float dt)
        {
            if (Turret == null) return;

            Vector3 local = Turret.parent != null ? Turret.parent.InverseTransformPoint(worldPoint) : worldPoint;
            local -= Turret.localPosition;

            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Quaternion desired = Quaternion.Euler(0f, yaw, 0f);
            Turret.localRotation = Quaternion.RotateTowards(Turret.localRotation, desired, turnSpeed * dt);

            if (Barrel != null)
            {
                float distance = new Vector2(local.x, local.z).magnitude;
                float lift = Mathf.Clamp(distance * 0.35f, -4f, 14f);
                Quaternion barrelDesired = Quaternion.Euler(-lift, 0f, 0f);
                Barrel.localRotation = Quaternion.RotateTowards(Barrel.localRotation, barrelDesired, turnSpeed * 0.6f * dt);
            }
        }

        public bool TryFire(ITargetable target)
        {
            if (Spec == null || target == null || !target.IsAlive) return false;
            if (Time.time < nextFireTime) return false;

            nextFireTime = Time.time + Spec.cooldown;

            Vector3 origin = Muzzle != null ? Muzzle.position : (Owner != null ? Owner.transform.position + Vector3.up * Spec.muzzleHeight : Vector3.zero);

            // Sound and projectile spawn from the same origin, so the report is never detached
            // from what the player sees. Cooldown repeats are rate-limited inside the director.
            Sfx.WeaponFired(Spec, Faction, origin);

            if (Spec.projectileSpeed <= 0.01f)
            {
                ApplyDamage(target, Spec.damage);
                Tracer.Spawn(origin, target.AimPoint, TracerColor, 0.18f);
            }
            else
            {
                Projectile.Spawn(origin, target, Spec, TracerColor, Owner, Faction);
            }

            return true;
        }

        void ApplyDamage(ITargetable target, float amount)
        {
            target.TakeDamage(amount, Owner);
        }
    }
}
