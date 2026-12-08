using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Core;
using WastelandDominion.Fx;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    /// <summary>Travelling ordnance. Hits its target, or splashes on arrival for artillery.</summary>
    public class Projectile : MonoBehaviour
    {
        ITargetable target;
        Vector3 aimPoint;
        Vector3 spawnPoint;
        float speed;
        float damage;
        float splashRadius;
        float age;
        Color color;
        GameObject owner;
        FactionId faction;
        bool arc;

        public static Projectile Spawn(Vector3 origin, ITargetable target, WeaponSpec spec, Color color, GameObject owner, FactionId faction)
        {
            GameObject go = new GameObject("Projectile");
            go.transform.position = origin;

            GameObject visual = Primitive.Create(PrimitiveType.Sphere, "Visual", go.transform, MaterialLibrary.Unlit(Color.Lerp(color, Color.white, 0.5f)));
            visual.transform.localScale = new Vector3(0.22f, 0.22f, spec.splashRadius > 0.5f ? 0.55f : 0.95f);
            Object.Destroy(visual.GetComponent<Collider>());

            GameObject lightObject = new GameObject("Glow");
            lightObject.transform.SetParent(go.transform, false);
            Light glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = color;
            glow.range = 3.5f;
            glow.intensity = 1.6f;

            Projectile projectile = go.AddComponent<Projectile>();
            projectile.Initialise(origin, target, spec, color, owner, faction);
            return projectile;
        }

        void Initialise(Vector3 origin, ITargetable target, WeaponSpec spec, Color color, GameObject owner, FactionId faction)
        {
            this.target = target;
            aimPoint = target != null ? target.AimPoint : origin;
            spawnPoint = origin;
            speed = Mathf.Max(12f, spec.projectileSpeed);
            damage = spec.damage;
            splashRadius = spec.splashRadius;
            this.color = color;
            this.owner = owner;
            this.faction = faction;
            arc = spec.splashRadius > 0.5f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;

            if (target != null && target.IsAlive) aimPoint = target.AimPoint;

            Vector3 toTarget = aimPoint - transform.position;
            float distance = toTarget.magnitude;
            float step = speed * dt;

            if (distance <= step + 0.35f || age > 8f)
            {
                transform.position = aimPoint;
                Impact();
                return;
            }

            Vector3 direction = toTarget / distance;
            transform.position += direction * step;

            if (arc)
            {
                float horizontal = new Vector2(transform.position.x - spawnPoint.x, transform.position.z - spawnPoint.z).magnitude;
                float totalHorizontal = Mathf.Max(1f, new Vector2(aimPoint.x - spawnPoint.x, aimPoint.z - spawnPoint.z).magnitude);
                float t = Mathf.Clamp01(horizontal / totalHorizontal);
                float baseY = Mathf.Lerp(spawnPoint.y, aimPoint.y, t);
                transform.position = new Vector3(transform.position.x, baseY + Mathf.Sin(t * Mathf.PI) * (totalHorizontal * 0.12f), transform.position.z);
            }

            transform.rotation = Quaternion.LookRotation(direction);

            // Ground impact for arcing shells.
            MapRuntime map = GameServices.Map;
            if (arc && map != null)
            {
                float ground = map.HeightAt(transform.position.x, transform.position.z);
                if (transform.position.y < ground + 0.15f)
                {
                    transform.position = new Vector3(transform.position.x, ground + 0.15f, transform.position.z);
                    Impact();
                }
            }
        }

        void Impact()
        {
            // One impact sound for the shell itself; the per-victim damage loop below would
            // otherwise fire a sound per entity caught in the blast.
            Sfx.Explosion(transform.position, splashRadius > 0.5f ? splashRadius : 1.1f);

            if (splashRadius > 0.5f)
            {
                ExplosionFx.Spawn(transform.position, splashRadius, color);

                var units = UnitRegistry.Units;
                for (int i = units.Count - 1; i >= 0; i--)
                {
                    Unit unit = units[i];
                    if (unit == null || !unit.IsAlive || unit.Faction == faction) continue;
                    float d = Vector3.Distance(unit.transform.position, transform.position);
                    if (d <= splashRadius)
                    {
                        float falloff = Mathf.Lerp(1f, 0.4f, d / splashRadius);
                        unit.TakeDamage(damage * falloff, owner);
                    }
                }

                var buildings = UnitRegistry.Buildings;
                for (int i = buildings.Count - 1; i >= 0; i--)
                {
                    var building = buildings[i];
                    if (building == null || !building.IsAlive || building.Faction == faction) continue;
                    float d = Vector3.Distance(building.transform.position, transform.position);
                    if (d <= splashRadius + 2f)
                    {
                        building.TakeDamage(damage * 0.85f, owner);
                    }
                }
            }
            else
            {
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(damage, owner);
                }

                ExplosionFx.Spawn(transform.position, 1.1f, color);
            }

            Destroy(gameObject);
        }
    }
}
