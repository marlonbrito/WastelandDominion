using System;
using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>Resources for one side: oil, scrap and the power balance of its base.</summary>
    public class Economy : MonoBehaviour
    {
        public bool PlayerSide;
        public int Oil;
        public int Scrap;

        public event Action Changed;

        MatchConfig config;
        float incomeTimer;
        float passiveScrapTimer;

        public int OilRigs
        {
            get
            {
                int count = 0;
                for (int i = 0; i < UnitRegistry.Buildings.Count; i++)
                {
                    var b = UnitRegistry.Buildings[i];
                    if (b != null && b.IsAlive && b.Constructed && b.IsPlayerOwned == PlayerSide && b.IsOilRig) count++;
                }
                return count;
            }
        }

        public int Refineries
        {
            get
            {
                int count = 0;
                for (int i = 0; i < UnitRegistry.Buildings.Count; i++)
                {
                    var b = UnitRegistry.Buildings[i];
                    if (b != null && b.IsAlive && b.Constructed && b.IsPlayerOwned == PlayerSide && b.Definition.kind == BuildingKind.Refinery) count++;
                }
                return count;
            }
        }

        public int PowerOutput
        {
            get
            {
                int total = 0;
                for (int i = 0; i < UnitRegistry.Buildings.Count; i++)
                {
                    var b = UnitRegistry.Buildings[i];
                    if (b != null && b.IsAlive && b.Constructed && b.IsPlayerOwned == PlayerSide) total += b.PowerOutput;
                }
                return total;
            }
        }

        public int PowerDraw
        {
            get
            {
                int total = 0;
                for (int i = 0; i < UnitRegistry.Buildings.Count; i++)
                {
                    var b = UnitRegistry.Buildings[i];
                    if (b != null && b.IsAlive && b.Constructed && b.IsPlayerOwned == PlayerSide) total += b.PowerDraw;
                }
                return total;
            }
        }

        public int PowerBalance { get { return PowerOutput - PowerDraw; } }

        public float IncomeMultiplier
        {
            get { return 1f + Mathf.Min(3, Refineries) * 0.25f; }
        }

        public void Setup(bool playerSide, MatchConfig matchConfig)
        {
            PlayerSide = playerSide;
            config = matchConfig;
            Oil = matchConfig.startingOil;
            Scrap = matchConfig.startingScrap;
            if (!playerSide)
            {
                Oil = Mathf.RoundToInt(matchConfig.startingOil * 0.85f);
                Scrap = Mathf.RoundToInt(matchConfig.startingScrap * 0.8f);
            }
            Notify();
        }

        void Update()
        {
            if (config == null) return;

            float speed = Mathf.Max(0.1f, config.gameSpeed);
            float dt = Time.deltaTime * speed;

            incomeTimer += dt;
            if (incomeTimer >= config.IncomeInterval)
            {
                incomeTimer -= config.IncomeInterval;
                int rigs = OilRigs;
                int income = Mathf.RoundToInt(rigs * config.OilIncomePerRig * IncomeMultiplier);
                if (!PlayerSide)
                {
                    income = Mathf.RoundToInt(income * AiIncomeFactor(config.difficulty));
                }
                if (income != 0) AddOil(income);
            }

            passiveScrapTimer += dt;
            if (passiveScrapTimer >= 4f)
            {
                passiveScrapTimer -= 4f;
                AddScrap(2 + Refineries);
            }
        }

        static float AiIncomeFactor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Facil: return 0.8f;
                case Difficulty.Dificil: return 1.25f;
                default: return 1f;
            }
        }

        public void AddOil(int amount)
        {
            Oil = Mathf.Max(0, Oil + amount);
            Notify();
        }

        public void AddScrap(int amount)
        {
            Scrap = Mathf.Max(0, Scrap + amount);
            Notify();
        }

        public bool CanAfford(int oil, int scrap, out string failure)
        {
            failure = null;
            if (config != null && config.unlimitedResources && PlayerSide) return true;
            if (Oil < oil)
            {
                failure = Strings.NotEnoughOil + " (" + oil + ")";
                return false;
            }
            if (Scrap < scrap)
            {
                failure = Strings.NotEnoughScrap + " (" + scrap + ")";
                return false;
            }
            return true;
        }

        public bool Spend(int oil, int scrap)
        {
            string failure;
            if (!CanAfford(oil, scrap, out failure)) return false;

            if (config != null && config.unlimitedResources && PlayerSide) return true;

            Oil -= oil;
            Scrap -= scrap;
            Notify();
            return true;
        }

        public void Refund(int oil, int scrap)
        {
            Oil += oil;
            Scrap += scrap;
            Notify();
        }

        void Notify()
        {
            if (Changed != null) Changed();
        }
    }
}
