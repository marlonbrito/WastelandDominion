using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Buildings;
using WastelandDominion.Core;
using WastelandDominion.MapGen;
using WastelandDominion.Units;

namespace WastelandDominion.AI
{
    /// <summary>Hostile commander: builds economy, produces armies and launches timed attacks.</summary>
    public class EnemyAI : MonoBehaviour
    {
        public Building Headquarters;
        public bool PlayerSide;

        Economy wallet;
        float produceTimer;
        float buildTimer;
        float attackTimer;

        readonly List<Building> producers = new List<Building>();
        readonly List<Unit> army = new List<Unit>();

        float ProduceInterval
        {
            get
            {
                switch (GameServices.Config.difficulty)
                {
                    case Difficulty.Facil: return 7.5f;
                    case Difficulty.Dificil: return 3.2f;
                    default: return 5f;
                }
            }
        }

        float BuildInterval
        {
            get
            {
                switch (GameServices.Config.difficulty)
                {
                    case Difficulty.Facil: return 22f;
                    case Difficulty.Dificil: return 10f;
                    default: return 15f;
                }
            }
        }

        float WaveThreshold
        {
            get
            {
                switch (GameServices.Config.difficulty)
                {
                    case Difficulty.Facil: return 3f;
                    case Difficulty.Dificil: return 7f;
                    default: return 5f;
                }
            }
        }

        public void Setup(bool playerSide, Building headquarters, Economy economy)
        {
            PlayerSide = playerSide;
            Headquarters = headquarters;
            wallet = economy;

            produceTimer = 4f;
            buildTimer = 6f;
            attackTimer = 25f;
        }

        public void RegisterBuilding(Building building)
        {
            if (building == null || building.IsPlayerOwned != PlayerSide) return;
            if (building.IsProducer && !producers.Contains(building)) producers.Add(building);
            if (building.IsHeadquarters) Headquarters = building;
        }

        void Update()
        {
            if (GameServices.MatchOver) return;
            if (Headquarters == null || !Headquarters.IsAlive) return;

            float dt = Time.deltaTime;

            produceTimer -= dt;
            buildTimer -= dt;
            attackTimer -= dt;

            RefreshLists();

            if (buildTimer <= 0f)
            {
                buildTimer = BuildInterval;
                TryBuild();
            }

            if (produceTimer <= 0f)
            {
                produceTimer = ProduceInterval;
                TryProduce();
            }

            if (attackTimer <= 0f)
            {
                attackTimer = 30f;
                TryAttack();
            }
        }

        void RefreshLists()
        {
            producers.RemoveAll(b => b == null || !b.IsAlive || !b.Constructed);

            army.Clear();
            var units = UnitRegistry.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null || !unit.IsAlive) continue;
                if (unit.IsPlayerOwned != PlayerSide) continue;
                army.Add(unit);
            }
        }

        void TryProduce()
        {
            if (producers.Count == 0) return;

            Building producer = producers[Random.Range(0, producers.Count)];
            if (producer.Queue.Count >= 2) return;

            List<UnitDefinition> options = new List<UnitDefinition>();
            for (int i = 0; i < producer.Definition.producesUnitIds.Count; i++)
            {
                UnitDefinition definition = GameDatabase.Unit(producer.Definition.producesUnitIds[i]);
                if (definition == null) continue;

                string failure;
                if (producer.CanEnqueue(definition, out failure)) options.Add(definition);
            }

            if (options.Count == 0) return;

            // Mix: mostly tanks with scouts and artillery support.
            int roll = Random.Range(0, 100);
            UnitDefinition chosen = options[0];
            for (int i = 0; i < options.Count; i++)
            {
                UnitDefinition candidate = options[i];
                if (candidate.role == UnitRole.Tank && roll < 55) chosen = candidate;
                else if (candidate.role == UnitRole.Scout && roll >= 55 && roll < 80) chosen = candidate;
                else if (candidate.role == UnitRole.Artillery && roll >= 80) chosen = candidate;
                else if (candidate.role == UnitRole.Infantry && roll >= 80) chosen = candidate;
            }

            producer.Enqueue(chosen);
        }

        void TryBuild()
        {
            if (wallet == null) return;

            Vector3 basePosition = Headquarters.transform.position;

            // 1. Oil economy: claim a free deposit near the base.
            var map = GameServices.Map;
            if (map != null)
            {
                int ownedRigs = wallet.OilRigs;
                if (ownedRigs < 3)
                {
                    OilNode node = map.NearestFreeOil(basePosition, 55f);
                    if (node != null)
                    {
                        BuildingDefinition rig = FindDefinition(BuildingKind.OilRig);
                        if (rig != null && wallet.CanAfford(rig.oilCost, rig.scrapCost, out _))
                        {
                            if (wallet.Spend(rig.oilCost, rig.scrapCost))
                            {
                                Building created = BuildingFactory.Create(rig, GameServices.Config.enemyFaction, node.position, PlayerSide, false, Random.Range(0f, 360f));
                                node.taken = true;
                                node.owner = created.transform;
                                created.OilNode = node;
                                RegisterBuilding(created);
                                return;
                            }
                        }
                    }
                }
            }

            // 2. Keep producers alive.
            if (!HasBuilding(BuildingKind.VehicleFactory))
            {
                if (TryPlace(BuildingKind.VehicleFactory, basePosition, 14f)) return;
            }

            // 3. Power balance.
            if (wallet.PowerBalance < 10)
            {
                if (TryPlace(BuildingKind.PowerStation, basePosition, 16f)) return;
            }

            // 4. Defensive towers.
            int towers = CountBuilding(BuildingKind.DefenseTower) + CountBuilding(BuildingKind.HeavyTurret);
            if (towers < 4)
            {
                if (TryPlace(towers % 3 == 2 ? BuildingKind.HeavyTurret : BuildingKind.DefenseTower, basePosition, 20f)) return;
            }

            // 5. Barracks for infantry pressure.
            if (!HasBuilding(BuildingKind.Barracks))
            {
                TryPlace(BuildingKind.Barracks, basePosition, 15f);
            }
        }

        bool TryPlace(BuildingKind kind, Vector3 basePosition, float radius)
        {
            BuildingDefinition definition = FindDefinition(kind);
            if (definition == null) return false;
            if (!wallet.CanAfford(definition.oilCost, definition.scrapCost, out _)) return false;

            for (int attempt = 0; attempt < 14; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(radius * 0.6f, radius);
                Vector3 candidate = basePosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

                var map = GameServices.Map;
                if (map == null) return false;
                if (!map.Layout.InsideBounds(candidate, 8f)) continue;
                if (map.SlopeAt(candidate) > 0.35f) continue;
                if (!IsAreaFree(candidate, Mathf.Max(definition.footprint.x, definition.footprint.y))) continue;

                if (!wallet.Spend(definition.oilCost, definition.scrapCost)) return false;

                Building created = BuildingFactory.Create(definition, GameServices.Config.enemyFaction, candidate, PlayerSide, false, Random.Range(0f, 360f));
                RegisterBuilding(created);
                return true;
            }

            return false;
        }

        bool IsAreaFree(Vector3 point, float size)
        {
            float radius = size * 0.5f + 1.5f;
            var buildings = UnitRegistry.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building == null || !building.IsAlive) continue;
                Vector3 delta = building.transform.position - point;
                delta.y = 0f;
                float other = Mathf.Max(building.Definition.footprint.x, building.Definition.footprint.y) * 0.5f;
                if (delta.magnitude < radius + other) return false;
            }

            var units = UnitRegistry.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null || !unit.IsAlive) continue;
                if ((unit.transform.position - point).sqrMagnitude < radius * radius) return false;
            }

            return true;
        }

        bool HasBuilding(BuildingKind kind)
        {
            return CountBuilding(kind) > 0;
        }

        int CountBuilding(BuildingKind kind)
        {
            int count = 0;
            var buildings = UnitRegistry.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building == null || !building.IsAlive) continue;
                if (building.IsPlayerOwned == PlayerSide && building.Definition.kind == kind) count++;
            }
            return count;
        }

        BuildingDefinition FindDefinition(BuildingKind kind)
        {
            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(GameServices.Config.enemyFaction, true);
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].kind == kind) return definitions[i];
            }
            return null;
        }

        void TryAttack()
        {
            if (army.Count == 0) return;

            Building target = GameServices.Player != null ? GameServices.Player.Headquarters : null;
            Vector3 destination;
            if (target != null && target.IsAlive)
            {
                destination = target.transform.position;
            }
            else
            {
                destination = GameServices.Map != null ? GameServices.Map.SpawnPoint(0) : Vector3.zero;
            }

            List<Unit> attackers = new List<Unit>();
            for (int i = 0; i < army.Count; i++)
            {
                Unit unit = army[i];
                if (unit == null || !unit.IsAlive) continue;
                if (unit.CurrentOrder == Unit.Order.None) attackers.Add(unit);
            }

            if (attackers.Count < WaveThreshold) return;

            for (int i = 0; i < attackers.Count; i++)
            {
                Vector3 offset = Random.insideUnitSphere * 7f;
                offset.y = 0f;
                attackers[i].AttackMoveOrder(destination + offset);
            }

            if (GameServices.Hud != null)
            {
                GameServices.Hud.Toast("Inimigo lançando ataque com " + attackers.Count + " unidades");
                GameServices.Hud.FlashWarning();
            }
        }
    }
}
