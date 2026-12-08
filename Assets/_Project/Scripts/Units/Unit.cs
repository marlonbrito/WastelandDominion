using System;
using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Core;
using WastelandDominion.Fx;
using WastelandDominion.MapGen;

namespace WastelandDominion.Units
{
    /// <summary>Combat unit brain: orders, target acquisition, firing and death.</summary>
    public class Unit : MonoBehaviour, ITargetable
    {
        public enum Order
        {
            None,
            Move,
            AttackMove,
            Attack
        }

        public UnitDefinition Definition;
        public FactionId Faction;
        public bool IsPlayerOwned;
        public float Health;

        // Explicit interface wiring: the public fields stay simple, the interface is satisfied.
        FactionId ITargetable.Faction { get { return Faction; } }
        bool ITargetable.IsPlayerOwned { get { return IsPlayerOwned; } }

        public UnitMotor Motor;
        public Weapon Weapon;
        public VehicleRig Rig;
        public HealthBar Bar;
        public SelectionRing Ring;

        public Order CurrentOrder { get; private set; }
        public ITargetable Target { get; private set; }
        public bool Selected { get; private set; }

        public static event Action<Unit> Died;

        Vector3 orderPoint;
        bool dead;
        float fireFeedbackTimer;
        float lastDamageTime;

        public float MaxHealth { get { return Definition != null ? Definition.maxHealth : 100f; } }
        public bool IsAlive { get { return !dead && Health > 0f; } }
        public Vector3 AimPoint { get { return transform.position + Vector3.up * 1.1f; } }
        public Transform Root { get { return transform; } }
        public float HealthFraction { get { return Mathf.Clamp01(Health / Mathf.Max(1f, MaxHealth)); } }
        public float VisionRange { get { return Definition != null ? Definition.visionRange : 24f; } }
        public bool RecentlyDamaged { get { return Time.time - lastDamageTime < 6f; } }

        public void Setup(UnitDefinition definition, FactionId faction, bool playerOwned)
        {
            Definition = definition;
            Faction = faction;
            IsPlayerOwned = playerOwned;
            Health = definition.maxHealth;
            name = definition.displayName;

            Motor = gameObject.AddComponent<UnitMotor>();
            Motor.Speed = definition.speed;
            Motor.TurnSpeed = definition.turnSpeed;
            Motor.Radius = definition.radius;
            Motor.BodyHeight = 0f;

            Rig = VehicleBuilder.Build(definition, transform);

            if (definition.CanShoot)
            {
                Weapon = new Weapon
                {
                    Spec = definition.weapon,
                    Turret = Rig.Turret,
                    Muzzle = Rig.Muzzle,
                    Barrel = Rig.Barrel,
                    Faction = faction,
                    Owner = gameObject,
                    TracerColor = Palette.FactionEnergy(faction)
                };
            }

            Bar = HealthBar.Attach(transform, 2.4f + definition.radius * 0.4f, 2.6f + definition.radius * 0.5f);
            Bar.SetFraction(1f);
            Bar.SetVisible(false);

            Ring = SelectionRing.Attach(transform, definition.radius + 0.45f, Palette.UiGood);

            UnitRegistry.Register(this);
        }

        public void SetSelected(bool value)
        {
            Selected = value;
            if (Ring != null) Ring.SetVisible(value);
            if (Bar != null) Bar.SetVisible(value || Health < MaxHealth || RecentlyDamaged);
        }

        public void MoveOrder(Vector3 point)
        {
            if (!IsAlive) return;
            CurrentOrder = Order.Move;
            orderPoint = point;
            Target = null;
            if (Motor != null) Motor.SetDestination(point);
            if (Bar != null) Bar.SetVisible(Health < MaxHealth || Selected);
        }

        public void AttackMoveOrder(Vector3 point)
        {
            if (!IsAlive) return;
            CurrentOrder = Order.AttackMove;
            orderPoint = point;
            Target = null;
            if (Motor != null) Motor.SetDestination(point);
        }

        public void AttackOrder(ITargetable newTarget)
        {
            if (!IsAlive || newTarget == null || !newTarget.IsAlive) return;
            if (newTarget.Faction == Faction) return;

            CurrentOrder = Order.Attack;
            Target = newTarget;
            if (Motor != null && Weapon != null) Motor.SetDestination(newTarget.AimPoint);
        }

        public void StopOrder()
        {
            CurrentOrder = Order.None;
            Target = null;
            if (Motor != null) Motor.Stop();
        }

        void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;

            ValidateTarget();

            if (Weapon != null)
            {
                if (Target == null)
                {
                    ITargetable acquired = AcquireTarget();
                    if (acquired != null) Target = acquired;
                }

                if (Target != null)
                {
                    EngageTarget(dt);
                }
                else
                {
                    IdleBehaviour();
                }
            }
            else
            {
                IdleBehaviour();
            }

            if (Bar != null) Bar.SetFraction(HealthFraction);
        }

        void ValidateTarget()
        {
            if (Target == null) return;

            UnityEngine.Object targetObject = Target as UnityEngine.Object;
            if (targetObject == null || !Target.IsAlive)
            {
                Target = null;
                if (CurrentOrder == Order.Attack) CurrentOrder = Order.None;
            }
        }

        ITargetable AcquireTarget()
        {
            if (CurrentOrder == Order.AttackMove)
            {
                float range = Mathf.Max(VisionRange, Weapon != null ? Weapon.Range : VisionRange);
                return UnitRegistry.FindNearestTarget(transform.position, Faction, range);
            }

            if (CurrentOrder == Order.None || CurrentOrder == Order.Move)
            {
                // Defensive fire only: never chase while idle.
                float range = Weapon != null ? Weapon.Range * 1.05f : 0f;
                if (range <= 0f) return null;

                ITargetable target = UnitRegistry.FindNearestTarget(transform.position, Faction, range);
                if (target != null && CurrentOrder == Order.Move) return null;
                return target;
            }

            return null;
        }

        void EngageTarget(float dt)
        {
            Vector3 targetPosition = Target.AimPoint;
            Vector3 flat = targetPosition - transform.position;
            flat.y = 0f;
            float distance = flat.magnitude;
            float range = Weapon.Range;

            if (Weapon.Turret != null)
            {
                Weapon.AimAt(targetPosition, 260f, dt);
            }

            if (distance > range)
            {
                if (Motor != null)
                {
                    if (CurrentOrder == Order.None)
                    {
                        Target = null;
                        return;
                    }

                    Vector3 stopPoint = targetPosition - flat.normalized * (range * 0.82f);
                    Motor.SetDestination(stopPoint);
                }
                return;
            }

            if (Motor != null) Motor.Stop();

            if (Weapon.TryFire(Target))
            {
                fireFeedbackTimer = 0.08f;
                if (Bar != null && !Selected) Bar.SetVisible(true);
            }
        }

        void IdleBehaviour()
        {
            if (Motor == null) return;

            if (fireFeedbackTimer > 0f) fireFeedbackTimer -= Time.deltaTime;

            if (CurrentOrder == Order.Move || CurrentOrder == Order.AttackMove)
            {
                if (!Motor.HasDestination)
                {
                    CurrentOrder = Order.None;
                }
            }
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (!IsAlive) return;

            Health -= amount;
            lastDamageTime = Time.time;

            if (Bar != null && !Selected) Bar.SetVisible(true);

            if (Health <= 0f)
            {
                Die(source);
            }
        }

        void Die(GameObject source)
        {
            if (dead) return;
            dead = true;
            Health = 0f;

            UnitRegistry.Unregister(this);
            if (Motor != null)
            {
                Motor.Stop();
                Motor.enabled = false;
            }

            ExplosionFx.Spawn(transform.position + Vector3.up * 1.1f, 3.2f, Palette.FactionEnergy(Faction));
            ExplosionFx.Spawn(transform.position + Vector3.up * 0.6f, 2.1f, new Color(1f, 0.6f, 0.2f));
            Sfx.UnitDestroyed(transform.position);

            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;

            if (Ring != null) Ring.SetVisible(false);
            if (Bar != null) Destroy(Bar.gameObject);

            if (Died != null) Died(this);

            StartCoroutine(DeathRoutine());
        }

        System.Collections.IEnumerator DeathRoutine()
        {
            float t = 0f;
            Vector3 startPosition = transform.position;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 1.6f);
                transform.position = startPosition + Vector3.down * (k * 1.4f);
                transform.rotation = Quaternion.Euler(k * 22f, transform.rotation.eulerAngles.y, k * 12f);
                transform.localScale = Vector3.one * (1f - k * 0.35f);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
