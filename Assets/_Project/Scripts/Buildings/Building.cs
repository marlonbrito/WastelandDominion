using System;
using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Core;
using WastelandDominion.Fx;
using WastelandDominion.MapGen;
using WastelandDominion.Units;

namespace WastelandDominion.Buildings
{
    public class ProductionOrder
    {
        public UnitDefinition Definition;
        public float Total;
        public float Remaining;
        public float Progress { get { return Total <= 0f ? 1f : 1f - Mathf.Clamp01(Remaining / Total); } }
    }

    /// <summary>Structures: construction, power, defence and production.</summary>
    public class Building : MonoBehaviour, ITargetable
    {
        public BuildingDefinition Definition;
        public FactionId Faction;
        public bool IsPlayerOwned;
        public float Health;

        // Explicit interface wiring: the public fields stay simple, the interface is satisfied.
        FactionId ITargetable.Faction { get { return Faction; } }
        bool ITargetable.IsPlayerOwned { get { return IsPlayerOwned; } }

        public bool Constructed { get; private set; }
        public float ConstructionRemaining { get; private set; }
        public float ConstructionTotal { get; private set; }
        public float BuildFraction
        {
            get { return ConstructionTotal <= 0f ? 1f : 1f - Mathf.Clamp01(ConstructionRemaining / ConstructionTotal); }
        }

        public OilNode OilNode { get; set; }
        public Transform TurretRig;
        public Transform Muzzle;
        public HealthBar Bar;
        public SelectionRing Ring;
        public bool Selected { get; private set; }
        public Vector3 RallyPoint { get; set; }
        public readonly List<ProductionOrder> Queue = new List<ProductionOrder>();
        public const int MaxQueue = 5;

        public static event Action<Building> AnyBuildingDied;

        Weapon weapon;
        Transform visualRoot;
        ITargetable target;
        float nextFireTime;
        bool dead;

        public BuildingDefinition Def { get { return Definition; } }
        public float MaxHealth { get { return Definition != null ? Definition.maxHealth : 1000f; } }
        public bool IsAlive { get { return !dead && Health > 0f; } }
        public Vector3 AimPoint { get { return transform.position + Vector3.up * (Definition != null ? Definition.height * 0.5f : 2f); } }
        public Transform Root { get { return transform; } }
        public float HealthFraction { get { return Mathf.Clamp01(Health / Mathf.Max(1f, MaxHealth)); } }
        public bool IsDefense { get { return Definition != null && Definition.IsDefense; } }
        public bool IsProducer { get { return Definition != null && Definition.IsProducer; } }
        public bool IsOilRig { get { return Definition != null && Definition.kind == BuildingKind.OilRig; } }
        public bool IsHeadquarters { get { return Definition != null && Definition.kind == BuildingKind.Headquarters; } }
        public int PowerOutput { get { return Definition != null ? Definition.powerOutput : 0; } }
        public int PowerDraw { get { return Definition != null ? Definition.powerCost : 0; } }

        public void Setup(BuildingDefinition definition, FactionId faction, bool playerOwned, bool instant, Transform visual)
        {
            Definition = definition;
            Faction = faction;
            IsPlayerOwned = playerOwned;
            Health = definition.maxHealth;
            name = definition.displayName;
            visualRoot = visual;

            ConstructionTotal = instant ? 0.01f : definition.buildTime;
            ConstructionRemaining = instant ? 0f : definition.buildTime;
            Constructed = instant;
            if (instant) ConstructionRemaining = 0f;

            if (visualRoot != null && !instant) visualRoot.localScale = new Vector3(1f, 0.12f, 1f);

            // Reserve the footprint so units path around the structure instead of through it.
            RegisterNavigationBlock(true);

            if (definition.IsDefense)
            {
                weapon = new Weapon
                {
                    Spec = definition.weapon,
                    Turret = TurretRig,
                    Muzzle = Muzzle,
                    Barrel = null,
                    Faction = faction,
                    Owner = gameObject,
                    TracerColor = Palette.FactionEnergy(faction)
                };
            }

            Bar = HealthBar.Attach(transform, Mathf.Max(3f, definition.footprint.x * 0.9f), definition.height + 1.6f);
            Bar.SetFraction(1f);
            Bar.SetVisible(false);

            Ring = SelectionRing.Attach(transform, Mathf.Max(2f, definition.footprint.x * 0.55f), Palette.UiGood, true);
            Ring.SetVisible(false);

            Vector3 offset = (Vector3.zero - transform.position);
            offset.y = 0f;
            RallyPoint = transform.position + (offset.sqrMagnitude > 1f ? offset.normalized : Vector3.forward) * (definition.footprint.x * 0.8f + 3f);

            UnitRegistry.Register(this);
        }

        public void SetSelected(bool value)
        {
            Selected = value;
            if (Ring != null) Ring.SetVisible(value);
            if (Bar != null) Bar.SetVisible(value || Health < MaxHealth || !Constructed);
        }

        /// <summary>Adds or removes this structure's footprint from the navigation grid.</summary>
        void RegisterNavigationBlock(bool blocked)
        {
            MapRuntime map = GameServices.Map;
            if (map == null || map.Nav == null || Definition == null) return;

            map.Nav.BlockStructure(transform.position, transform.eulerAngles.y, Definition.footprint, blocked);

            // Every structure change can invalidate planned routes around it.
            if (blocked) UnitRegistry.InvalidatePaths();
        }

        void Update()
        {
            if (!IsAlive) return;
            float dt = Time.deltaTime;

            if (!Constructed)
            {
                ConstructionRemaining -= dt;
                float fraction = BuildFraction;
                if (visualRoot != null)
                {
                    visualRoot.localScale = new Vector3(1f, Mathf.Max(0.12f, fraction), 1f);
                }
                if (Bar != null) Bar.SetFraction(Mathf.Clamp01(fraction * 0.5f));

                if (ConstructionRemaining <= 0f)
                {
                    CompleteConstruction();
                }
                return;
            }

            if (IsDefense) UpdateDefence(dt);
            if (IsProducer) UpdateProduction(dt);

            if (Bar != null) Bar.SetFraction(HealthFraction);
        }

        void CompleteConstruction()
        {
            Constructed = true;
            ConstructionRemaining = 0f;
            if (visualRoot != null)
            {
                visualRoot.localScale = Vector3.one;
            }
            if (Bar != null)
            {
                Bar.SetFraction(HealthFraction);
                Bar.SetVisible(false);
            }
            ExplosionFx.Spawn(transform.position + Vector3.up * 1f, 1.4f, new Color(0.9f, 0.85f, 0.6f));
            if (IsPlayerOwned) Sfx.Confirm();

            if (IsPlayerOwned && GameServices.Hud != null) GameServices.Hud.Toast(Definition.displayName + ": " + Strings.BuildingComplete);
        }

        void UpdateDefence(float dt)
        {
            if (weapon == null) return;

            if (target == null || !target.IsAlive)
            {
                target = UnitRegistry.FindNearestTarget(transform.position, Faction, weapon.Range);
            }

            if (target == null)
            {
                if (TurretRig != null) TurretRig.localRotation = Quaternion.RotateTowards(TurretRig.localRotation, Quaternion.identity, 40f * dt);
                return;
            }

            Vector3 aim = target.AimPoint;
            weapon.AimAt(aim, 150f, dt);

            Vector3 flat = aim - transform.position;
            flat.y = 0f;
            if (flat.magnitude <= weapon.Range && Time.time >= nextFireTime)
            {
                if (weapon.TryFire(target)) nextFireTime = Time.time + 0.05f;
            }
        }

        void UpdateProduction(float dt)
        {
            for (int i = Queue.Count - 1; i >= 0; i--)
            {
                if (Queue[i] == null || Queue[i].Definition == null)
                {
                    Queue.RemoveAt(i);
                    continue;
                }
            }

            if (Queue.Count == 0) return;

            ProductionOrder order = Queue[0];
            order.Remaining -= dt;

            if (order.Remaining <= 0f)
            {
                Queue.RemoveAt(0);
                if (order.Definition != null) SpawnProduced(order.Definition);
            }
        }

        void SpawnProduced(UnitDefinition definition)
        {
            Vector3 spawn = transform.position + transform.forward * 0f;
            Vector3 direction = RallyPoint - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
            direction.Normalize();

            spawn += direction * (Mathf.Max(Definition.footprint.x, Definition.footprint.y) * 0.75f + definition.radius);
            spawn.y = 0f;

            Unit unit = UnitFactory.Spawn(definition, spawn, IsPlayerOwned);
            if (unit != null)
            {
                unit.MoveOrder(RallyPoint);
            }
        }

        public bool CanEnqueue(UnitDefinition definition, out string failure)
        {
            failure = null;
            if (!Constructed) { failure = "Estrutura em construção"; return false; }
            if (!IsProducer) { failure = "Esta estrutura não produz unidades"; return false; }
            if (definition == null) { failure = "Unidade inválida"; return false; }
            if (Queue.Count >= MaxQueue) { failure = "Fila cheia"; return false; }
            if (!Definition.producesUnitIds.Contains(definition.id)) { failure = "Unidade não disponível aqui"; return false; }
            if (!GameServices.WalletFor(IsPlayerOwned).CanAfford(definition.oilCost, definition.scrapCost, out failure)) return false;
            return true;
        }

        public bool Enqueue(UnitDefinition definition)
        {
            string failure;
            if (!CanEnqueue(definition, out failure))
            {
                if (GameServices.Hud != null && IsPlayerOwned) GameServices.Hud.ToastError(failure);
                return false;
            }

            GameServices.WalletFor(IsPlayerOwned).Spend(definition.oilCost, definition.scrapCost);

            ProductionOrder order = new ProductionOrder();
            order.Definition = definition;
            order.Total = Mathf.Max(0.5f, definition.buildTime);
            order.Remaining = order.Total;
            Queue.Add(order);
            return true;
        }

        public void CancelQueueItem(int index)
        {
            if (index < 0 || index >= Queue.Count) return;

            ProductionOrder order = Queue[index];
            if (order.Definition != null)
            {
                GameServices.WalletFor(IsPlayerOwned).Refund(order.Definition.oilCost, order.Definition.scrapCost);
            }
            Queue.RemoveAt(index);
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (!IsAlive) return;

            Health -= amount;
            if (Bar != null) Bar.SetVisible(true);

            if (Health <= 0f) Die();
        }

        void Die()
        {
            if (dead) return;
            dead = true;
            Health = 0f;

            RegisterNavigationBlock(false);
            UnitRegistry.Unregister(this);
            if (OilNode != null)
            {
                OilNode.taken = false;
                OilNode.owner = null;
            }

            ExplosionFx.Spawn(transform.position + Vector3.up * 1.5f, 6f, new Color(1f, 0.55f, 0.2f));
            Sfx.BuildingDestroyed(transform.position);

            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;

            if (Ring != null) Ring.SetVisible(false);
            if (Bar != null) Destroy(Bar.gameObject);

            if (AnyBuildingDied != null) AnyBuildingDied(this);

            StartCoroutine(DeathRoutine());
        }

        System.Collections.IEnumerator DeathRoutine()
        {
            float t = 0f;
            Vector3 start = transform.position;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 2.2f);
                transform.position = start + Vector3.down * (k * 2.2f);
                if (UnityEngine.Random.value < 0.08f)
                {
                    ExplosionFx.Spawn(transform.position + UnityEngine.Random.insideUnitSphere * 3f + Vector3.up * 2f, 2f, new Color(1f, 0.5f, 0.15f));
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
