using UnityEngine;
using WastelandDominion.Buildings;
using WastelandDominion.AI;
using WastelandDominion.UI;

namespace WastelandDominion.Core
{
    /// <summary>
    /// Global service locator. Deliberately tiny: one place that knows about the active
    /// match so systems do not need serialized references (everything is built at runtime).
    /// </summary>
    public static class GameServices
    {
        public static MatchConfig Config { get; set; }
        public static MapGen.MapRuntime Map { get; set; }
        public static Economy Economy { get; set; }
        public static Economy AiEconomy { get; set; }
        public static Selector Selector { get; set; }
        public static CommandSystem Commands { get; set; }
        public static Hud Hud { get; set; }
        public static BuildPlacer Placer { get; set; }
        public static PlayerController Player { get; set; }
        public static EnemyAI EnemyAI { get; set; }
        public static Camera Camera { get; set; }
        public static bool MatchOver { get; set; }

        public static Economy WalletFor(bool playerSide)
        {
            return playerSide ? Economy : AiEconomy;
        }

        public static WastelandDominion.Audio.AudioDirector Audio { get; set; }

        public static void Reset()
        {
            Config = null;
            Map = null;
            Economy = null;
            AiEconomy = null;
            Selector = null;
            Commands = null;
            Hud = null;
            Placer = null;
            Player = null;
            EnemyAI = null;
            Audio = null;
            MatchOver = false;
        }
    }
}
