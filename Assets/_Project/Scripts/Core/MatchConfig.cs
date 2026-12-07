using System;
using UnityEngine;

namespace WastelandDominion.Core
{
    public enum FactionId
    {
        Remnants = 0,
        Ascendants = 1
    }

    public enum Difficulty
    {
        Facil = 0,
        Normal = 1,
        Dificil = 2
    }

    [Serializable]
    public class MatchConfig
    {
        public int seed = 12345;
        public float mapSize = 140f;
        public FactionId playerFaction = FactionId.Remnants;
        public FactionId enemyFaction = FactionId.Ascendants;
        public Difficulty difficulty = Difficulty.Normal;

        public int startingOil = 1500;
        public int startingScrap = 500;

        public bool fogOfWar = false;
        public bool unlimitedResources = false;
        public float gameSpeed = 1f;

        public float OilIncomePerRig = 25f;
        public float IncomeInterval = 5f;

        public static MatchConfig CreateDefault()
        {
            MatchConfig config = new MatchConfig();
            config.seed = UnityEngine.Random.Range(1, 999999);
            return config;
        }
    }

    /// <summary>Central colour palette for the whole prototype (industrial wasteland).</summary>
    public static class Palette
    {
        // Terrain
        public static readonly Color SandLight = new Color(0.78f, 0.65f, 0.44f);
        public static readonly Color SandDark = new Color(0.55f, 0.43f, 0.28f);
        public static readonly Color Rock = new Color(0.36f, 0.31f, 0.26f);
        public static readonly Color DryRiver = new Color(0.47f, 0.42f, 0.34f);
        public static readonly Color OilStain = new Color(0.13f, 0.11f, 0.09f);

        // Remnants - rusted, improvised
        public static readonly Color RemnantsBody = new Color(0.55f, 0.32f, 0.16f);
        public static readonly Color RemnantsDark = new Color(0.28f, 0.23f, 0.18f);
        public static readonly Color RemnantsAccent = new Color(0.85f, 0.63f, 0.22f);

        // Ascendants - cold teal steel
        public static readonly Color AscendantsBody = new Color(0.20f, 0.38f, 0.42f);
        public static readonly Color AscendantsDark = new Color(0.13f, 0.18f, 0.22f);
        public static readonly Color AscendantsAccent = new Color(0.35f, 0.85f, 0.85f);

        // Shared
        public static readonly Color Metal = new Color(0.30f, 0.30f, 0.32f);
        public static readonly Color Rubber = new Color(0.10f, 0.10f, 0.11f);
        public static readonly Color Glass = new Color(0.16f, 0.22f, 0.24f);
        public static readonly Color Rust = new Color(0.42f, 0.24f, 0.12f);

        // Energy / UI
        public static readonly Color Laser = new Color(1f, 0.35f, 0.20f);
        public static readonly Color Plasma = new Color(0.35f, 0.95f, 0.95f);
        public static readonly Color UiBackground = new Color(0.07f, 0.06f, 0.05f, 0.92f);
        public static readonly Color UiPanel = new Color(0.13f, 0.11f, 0.09f, 0.95f);
        public static readonly Color UiBorder = new Color(0.72f, 0.47f, 0.16f, 1f);
        public static readonly Color UiText = new Color(0.92f, 0.88f, 0.78f, 1f);
        public static readonly Color UiTextDim = new Color(0.62f, 0.58f, 0.50f, 1f);
        public static readonly Color UiGood = new Color(0.55f, 0.85f, 0.45f, 1f);
        public static readonly Color UiBad = new Color(0.90f, 0.35f, 0.28f, 1f);

        public static Color FactionBody(FactionId faction)
        {
            return faction == FactionId.Remnants ? RemnantsBody : AscendantsBody;
        }

        public static Color FactionDark(FactionId faction)
        {
            return faction == FactionId.Remnants ? RemnantsDark : AscendantsDark;
        }

        public static Color FactionAccent(FactionId faction)
        {
            return faction == FactionId.Remnants ? RemnantsAccent : AscendantsAccent;
        }

        public static Color FactionEnergy(FactionId faction)
        {
            return faction == FactionId.Remnants ? Laser : Plasma;
        }
    }
}
