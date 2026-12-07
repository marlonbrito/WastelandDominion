using System;
using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.Core
{
    public enum UnitRole
    {
        Scout,
        Tank,
        Infantry,
        Artillery
    }

    public enum VehicleStyle
    {
        Buggy,
        HeavyTank,
        Squad,
        RocketArtillery
    }

    public enum BuildingKind
    {
        Headquarters,
        OilRig,
        Refinery,
        VehicleFactory,
        Barracks,
        PowerStation,
        DefenseTower,
        HeavyTurret
    }

    [Serializable]
    public class WeaponSpec
    {
        public float damage = 15f;
        public float range = 12f;
        public float cooldown = 1f;
        /// <summary>0 = hitscan style instant impact.</summary>
        public float projectileSpeed = 60f;
        public float splashRadius = 0f;
        public float muzzleHeight = 1.2f;

        public bool IsSplash { get { return splashRadius > 0.5f; } }
    }

    [Serializable]
    public class UnitDefinition
    {
        public string id;
        public string displayName;
        public string description;
        public FactionId faction;
        public UnitRole role;
        public VehicleStyle style;

        public float maxHealth = 100f;
        public float speed = 7f;
        public float turnSpeed = 240f;
        public float radius = 1.2f;
        public float visionRange = 24f;

        public WeaponSpec weapon = new WeaponSpec();

        public int oilCost = 100;
        public int scrapCost = 0;
        public float buildTime = 8f;
        public int powerCost = 0;

        public bool CanShoot { get { return weapon != null && weapon.damage > 0f; } }
    }

    [Serializable]
    public class BuildingDefinition
    {
        public string id;
        public string displayName;
        public string description;
        public FactionId faction;
        public BuildingKind kind;

        public float maxHealth = 1000f;
        public Vector2 footprint = new Vector2(5f, 5f);
        public float height = 4f;

        public int oilCost = 200;
        public int scrapCost = 0;
        public float buildTime = 12f;
        public int powerCost = 0;
        public int powerOutput = 0;

        public WeaponSpec weapon;
        public List<string> producesUnitIds = new List<string>();
        public bool IsDefense { get { return weapon != null && weapon.damage > 0f; } }
        public bool IsProducer { get { return producesUnitIds != null && producesUnitIds.Count > 0; } }
    }

    public static class GameDatabase
    {
        public static readonly Dictionary<string, UnitDefinition> Units = new Dictionary<string, UnitDefinition>();
        public static readonly Dictionary<string, BuildingDefinition> Buildings = new Dictionary<string, BuildingDefinition>();

        static GameDatabase()
        {
            BuildUnits(FactionId.Remnants);
            BuildUnits(FactionId.Ascendants);
            BuildBuildings(FactionId.Remnants);
            BuildBuildings(FactionId.Ascendants);
        }

        public static UnitDefinition Unit(string id)
        {
            UnitDefinition def;
            return Units.TryGetValue(id, out def) ? def : null;
        }

        public static BuildingDefinition Building(string id)
        {
            BuildingDefinition def;
            return Buildings.TryGetValue(id, out def) ? def : null;
        }

        public static List<UnitDefinition> UnitsOf(FactionId faction)
        {
            List<UnitDefinition> result = new List<UnitDefinition>();
            foreach (UnitDefinition def in Units.Values)
            {
                if (def.faction == faction) result.Add(def);
            }
            result.Sort((a, b) => a.oilCost.CompareTo(b.oilCost));
            return result;
        }

        public static List<BuildingDefinition> BuildingsOf(FactionId faction, bool buildableOnly)
        {
            List<BuildingDefinition> result = new List<BuildingDefinition>();
            foreach (BuildingDefinition def in Buildings.Values)
            {
                if (def.faction != faction) continue;
                if (buildableOnly && def.kind == BuildingKind.Headquarters) continue;
                result.Add(def);
            }
            result.Sort((a, b) => a.oilCost.CompareTo(b.oilCost));
            return result;
        }

        public static string HeadquartersId(FactionId faction)
        {
            return faction == FactionId.Remnants ? "rem_hq" : "asc_hq";
        }

        private static void BuildUnits(FactionId faction)
        {
            bool rem = faction == FactionId.Remnants;
            string prefix = rem ? "rem_" : "asc_";

            UnitDefinition scout = new UnitDefinition
            {
                id = prefix + "scout",
                displayName = rem ? "Dust Runner" : "Spectre",
                description = rem
                    ? "Buggy de reconhecimento feito com sucata. Rápido, frágil, barato."
                    : "Drone de reconhecimento antigravidade. Silencioso e veloz.",
                faction = faction,
                role = UnitRole.Scout,
                style = VehicleStyle.Buggy,
                maxHealth = 110f,
                speed = 11.5f,
                turnSpeed = 320f,
                radius = 1.1f,
                visionRange = 30f,
                weapon = new WeaponSpec { damage = 9f, range = 12f, cooldown = 0.55f, projectileSpeed = 80f, muzzleHeight = 0.9f },
                oilCost = 70,
                scrapCost = 0,
                buildTime = 5f
            };

            UnitDefinition tank = new UnitDefinition
            {
                id = prefix + "tank",
                displayName = rem ? "Scrapbreaker" : "Annihilator",
                description = rem
                    ? "Tanque pesado blindado com chapas soldadas. A espinha dorsal da linha de frente."
                    : "Tanque de assalto com blindagem composta e canhão de plasma.",
                faction = faction,
                role = UnitRole.Tank,
                style = VehicleStyle.HeavyTank,
                maxHealth = 280f,
                speed = 6.4f,
                turnSpeed = 150f,
                radius = 1.9f,
                visionRange = 26f,
                weapon = new WeaponSpec { damage = 24f, range = 11f, cooldown = 1.7f, projectileSpeed = 75f, muzzleHeight = 1.4f },
                oilCost = 140,
                scrapCost = 40,
                buildTime = 11f,
                powerCost = 5
            };

            UnitDefinition infantry = new UnitDefinition
            {
                id = prefix + "infantry",
                displayName = rem ? "Wasteland Riflemen" : "Vanguard Infantry",
                description = rem
                    ? "Esquadrão de três sobreviventes com fuzis improvisados."
                    : "Infantaria de elite com rifles de energia e sensores táticos.",
                faction = faction,
                role = UnitRole.Infantry,
                style = VehicleStyle.Squad,
                maxHealth = 150f,
                speed = 7.6f,
                turnSpeed = 420f,
                radius = 1.0f,
                visionRange = 24f,
                weapon = new WeaponSpec { damage = 7f, range = 13f, cooldown = 0.35f, projectileSpeed = 130f, muzzleHeight = 0.75f },
                oilCost = 55,
                scrapCost = 10,
                buildTime = 5f
            };

            UnitDefinition artillery = new UnitDefinition
            {
                id = prefix + "artillery",
                displayName = rem ? "Gravelstorm" : "Oblivion",
                description = rem
                    ? "Caminhão de foguetes de longo alcance montado com tubos de oleoduto."
                    : "Plataforma de cerco com mísseis guiados de antimatéria.",
                faction = faction,
                role = UnitRole.Artillery,
                style = VehicleStyle.RocketArtillery,
                maxHealth = 170f,
                speed = 5.2f,
                turnSpeed = 120f,
                radius = 1.7f,
                visionRange = 34f,
                weapon = new WeaponSpec { damage = 42f, range = 32f, cooldown = 3.6f, projectileSpeed = 42f, splashRadius = 4.5f, muzzleHeight = 1.7f },
                oilCost = 190,
                scrapCost = 70,
                buildTime = 15f,
                powerCost = 10
            };

            Register(scout);
            Register(tank);
            Register(infantry);
            Register(artillery);
        }

        private static void BuildBuildings(FactionId faction)
        {
            bool rem = faction == FactionId.Remnants;
            string prefix = rem ? "rem_" : "asc_";

            BuildingDefinition hq = new BuildingDefinition
            {
                id = prefix + "hq",
                displayName = rem ? "Quartel-General Remanescente" : "Núcleo Ascendente",
                description = "Sede da facção. Se cair, a partida termina.",
                faction = faction,
                kind = BuildingKind.Headquarters,
                maxHealth = 3200f,
                footprint = new Vector2(8f, 8f),
                height = 7f,
                oilCost = 0,
                scrapCost = 0,
                buildTime = 1f,
                powerOutput = 40,
                producesUnitIds = new List<string>()
            };

            BuildingDefinition rig = new BuildingDefinition
            {
                id = prefix + "rig",
                displayName = "Plataforma de Petróleo",
                description = "Extrai 25 de petróleo a cada 5 segundos. Só pode ser construída sobre um depósito.",
                faction = faction,
                kind = BuildingKind.OilRig,
                maxHealth = 700f,
                footprint = new Vector2(4.5f, 4.5f),
                height = 6.5f,
                oilCost = 200,
                scrapCost = 0,
                buildTime = 10f,
                powerCost = 2
            };

            BuildingDefinition refinery = new BuildingDefinition
            {
                id = prefix + "refinery",
                displayName = "Refinaria",
                description = "Aumenta em 25% a renda de cada plataforma conectada.",
                faction = faction,
                kind = BuildingKind.Refinery,
                maxHealth = 950f,
                footprint = new Vector2(6f, 6f),
                height = 5f,
                oilCost = 250,
                scrapCost = 60,
                buildTime = 14f,
                powerCost = 6
            };

            BuildingDefinition factory = new BuildingDefinition
            {
                id = prefix + "factory",
                displayName = rem ? "Oficina de Veículos" : "Forja de Guerra",
                description = "Produz veículos de combate.",
                faction = faction,
                kind = BuildingKind.VehicleFactory,
                maxHealth = 1300f,
                footprint = new Vector2(7f, 6f),
                height = 5.5f,
                oilCost = 300,
                scrapCost = 80,
                buildTime = 16f,
                powerCost = 8,
                producesUnitIds = new List<string> { prefix + "scout", prefix + "tank", prefix + "artillery" }
            };

            BuildingDefinition barracks = new BuildingDefinition
            {
                id = prefix + "barracks",
                displayName = "Quartel",
                description = "Treina infantaria.",
                faction = faction,
                kind = BuildingKind.Barracks,
                maxHealth = 850f,
                footprint = new Vector2(5f, 5f),
                height = 4f,
                oilCost = 200,
                scrapCost = 50,
                buildTime = 12f,
                powerCost = 4,
                producesUnitIds = new List<string> { prefix + "infantry" }
            };

            BuildingDefinition power = new BuildingDefinition
            {
                id = prefix + "power",
                displayName = "Estação de Energia",
                description = "Fornece 60 de energia para as estruturas da base.",
                faction = faction,
                kind = BuildingKind.PowerStation,
                maxHealth = 700f,
                footprint = new Vector2(5f, 5f),
                height = 6f,
                oilCost = 160,
                scrapCost = 40,
                buildTime = 10f,
                powerOutput = 60
            };

            BuildingDefinition tower = new BuildingDefinition
            {
                id = prefix + "tower",
                displayName = "Torre de Defesa",
                description = "Torre automática de médio alcance.",
                faction = faction,
                kind = BuildingKind.DefenseTower,
                maxHealth = 750f,
                footprint = new Vector2(3.5f, 3.5f),
                height = 7f,
                oilCost = 150,
                scrapCost = 25,
                buildTime = 9f,
                powerCost = 3,
                weapon = new WeaponSpec { damage = 18f, range = 23f, cooldown = 0.9f, projectileSpeed = 90f, muzzleHeight = 6f }
            };

            BuildingDefinition heavy = new BuildingDefinition
            {
                id = prefix + "heavyturret",
                displayName = "Torre Pesada",
                description = "Artilharia defensiva de longo alcance. Cara e devastadora.",
                faction = faction,
                kind = BuildingKind.HeavyTurret,
                maxHealth = 1150f,
                footprint = new Vector2(5f, 5f),
                height = 7.5f,
                oilCost = 280,
                scrapCost = 70,
                buildTime = 15f,
                powerCost = 8,
                weapon = new WeaponSpec { damage = 38f, range = 28f, cooldown = 1.9f, projectileSpeed = 80f, splashRadius = 2.5f, muzzleHeight = 6.5f }
            };

            Register(hq);
            Register(rig);
            Register(refinery);
            Register(factory);
            Register(barracks);
            Register(power);
            Register(tower);
            Register(heavy);
        }

        private static void Register(UnitDefinition def)
        {
            Units[def.id] = def;
        }

        private static void Register(BuildingDefinition def)
        {
            Buildings[def.id] = def;
        }
    }
}
