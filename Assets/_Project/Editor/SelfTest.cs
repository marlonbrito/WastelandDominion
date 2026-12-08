using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Core;
using WastelandDominion.MapGen;

namespace WastelandDominion.EditorTools
{
    /// <summary>
    /// Headless sanity checks that do not need a running scene: map determinism, spawn flatness,
    /// economy arithmetic and database completeness. Run with -executeMethod.
    /// </summary>
    public static class SelfTest
    {
        static int failures;

        [MenuItem("Wasteland Dominion/Rodar verificação automática")]
        public static void Run()
        {
            failures = 0;

            CheckDatabase();
            CheckMapDeterminism();
            CheckSpawnFlatness();
            CheckOilPlacement();
            CheckEconomy();
            CheckNavigation();
            CheckAudioAndArt();

            if (failures == 0) Debug.Log("[WD][TEST] TODOS OS CHECKS PASSARAM");
            else Debug.LogError("[WD][TEST] " + failures + " CHECK(S) FALHARAM");

            if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static void Check(string name, bool condition, string detail = "")
        {
            if (condition)
            {
                Debug.Log("[WD][TEST] PASS " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            }
            else
            {
                failures++;
                Debug.LogError("[WD][TEST] FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            }
        }

        static void CheckDatabase()
        {
            List<UnitDefinition> remnants = GameDatabase.UnitsOf(FactionId.Remnants);
            List<UnitDefinition> ascendants = GameDatabase.UnitsOf(FactionId.Ascendants);
            Check("Remnants possuem 4 unidades", remnants.Count == 4, "count=" + remnants.Count);
            Check("Ascendants possuem 4 unidades", ascendants.Count == 4, "count=" + ascendants.Count);

            List<BuildingDefinition> playerBuildings = GameDatabase.BuildingsOf(FactionId.Remnants, true);
            Check("7 construções jogáveis por facção", playerBuildings.Count == 7, "count=" + playerBuildings.Count);

            bool costsPositive = true;
            for (int i = 0; i < playerBuildings.Count; i++)
            {
                if (playerBuildings[i].oilCost <= 0) costsPositive = false;
                if (playerBuildings[i].buildTime <= 0f) costsPositive = false;
            }
            Check("Todas as construções têm custo e tempo", costsPositive);
        }

        static void CheckMapDeterminism()
        {
            MapLayout a = MapGenerator.Generate(424242, 140f, 96);
            MapLayout b = MapGenerator.Generate(424242, 140f, 96);

            bool same = a.heights.GetLength(0) == b.heights.GetLength(0);
            if (same)
            {
                for (int x = 0; x < a.heights.GetLength(0) && same; x++)
                {
                    for (int z = 0; z < a.heights.GetLength(1); z++)
                    {
                        if (Mathf.Abs(a.heights[x, z] - b.heights[x, z]) > 0.0001f)
                        {
                            same = false;
                            break;
                        }
                    }
                }
            }
            Check("Mapa é determinístico para a mesma seed", same);

            MapLayout c = MapGenerator.Generate(999, 140f, 96);
            float maxDiff = 0f;
            for (int x = 0; x < a.heights.GetLength(0); x++)
            {
                for (int z = 0; z < a.heights.GetLength(1); z++)
                {
                    maxDiff = Mathf.Max(maxDiff, Mathf.Abs(a.heights[x, z] - c.heights[x, z]));
                }
            }
            Check("Seeds diferentes geram mapas diferentes", maxDiff > 0.01f,
                "maxDiff=" + maxDiff.ToString("F4") + " a[10,10]=" + a.heights[10, 10].ToString("F3") + " c[10,10]=" + c.heights[10, 10].ToString("F3"));
        }

        static void CheckSpawnFlatness()
        {
            MapLayout map = MapGenerator.Generate(7777, 140f, 96);
            bool flat = true;
            string detail = "";
            for (int i = 0; i < map.spawnPoints.Length; i++)
            {
                float slope = map.SlopeAt(map.spawnPoints[i].x, map.spawnPoints[i].z);
                if (slope > 0.18f)
                {
                    flat = false;
                    detail += "spawn" + i + " slope=" + slope.ToString("F3") + " ";
                }
            }
            Check("Áreas de spawn são planas", flat, detail);
        }

        static void CheckOilPlacement()
        {
            MapLayout map = MapGenerator.Generate(1234, 140f, 96);
            Check("Existem depósitos de petróleo", map.oilNodes.Count >= 6, "count=" + map.oilNodes.Count);

            bool spaced = true;
            for (int i = 0; i < map.oilNodes.Count; i++)
            {
                for (int j = i + 1; j < map.oilNodes.Count; j++)
                {
                    if (Vector3.Distance(map.oilNodes[i].position, map.oilNodes[j].position) < 8.5f) spaced = false;
                }
            }
            Check("Depósitos não se sobrepõem", spaced);

            bool inside = true;
            for (int i = 0; i < map.oilNodes.Count; i++)
            {
                if (!map.InsideBounds(map.oilNodes[i].position, 5f)) inside = false;
            }
            Check("Depósitos dentro dos limites", inside);
        }

        static void CheckNavigation()
        {
            MapLayout map = MapGenerator.Generate(424242, 140f, 96);
            ObstacleRegistry.Clear();

            NavGrid grid = new NavGrid();
            grid.Build(map, 2f);

            Check("Grid de navegação cobre o mapa", grid.Width > 0 && grid.Height == grid.Width
                && grid.Width * 2 >= (int)(map.size / 2f) - 2,
                "cells=" + grid.Width + "x" + grid.Height + " cellSize=" + grid.CellSize);

            float walkable = grid.WalkableFraction;
            Check("Grid tem área caminhável plausível", walkable > 0.35f && walkable < 0.95f,
                "walkable=" + (walkable * 100f).ToString("F1") + "%");

            NavPathfinder pathfinder = new NavPathfinder();
            List<Vector3> path = new List<Vector3>();

            Vector3 from = map.spawnPoints[0];
            Vector3 to = map.spawnPoints[1];
            bool found = pathfinder.TryFindPath(grid, from, to, path);

            Check("A* liga as duas bases", found && path.Count >= 2,
                "waypoints=" + path.Count + " expandidos=" + pathfinder.LastExpandedNodes);

            bool insideMap = true;
            for (int i = 0; i < path.Count; i++)
            {
                if (!map.InsideBounds(path[i], 1f)) insideMap = false;
            }
            Check("Caminho permanece dentro do mapa", found && insideMap);

            bool walkablePath = true;
            for (int i = 0; i < path.Count - 1 && walkablePath; i++)
            {
                if (!pathfinder.HasLineOfSight(grid, path[i], path[i + 1])) walkablePath = false;
            }
            Check("Segmentos do caminho têm linha de visão livre", found && walkablePath);

            // A wall of blocked cells must be routed around, not through.
            Vector3 wallCenter = map.spawnPoints[0] + (map.spawnPoints[1] - map.spawnPoints[0]) * 0.5f;
            NavGrid walled = new NavGrid();
            walled.Build(map, 2f);
            for (int i = 0; i < 18; i++)
            {
                Vector3 p = wallCenter + new Vector3(0f, 0f, -18f + i * 2f);
                walled.BlockCircle(p, 2.2f, true);
            }

            List<Vector3> around = new List<Vector3>();
            bool foundAround = new NavPathfinder().TryFindPath(walled, from, to, around);
            Check("A* contorna muro bloqueado", foundAround && around.Count >= 2,
                "waypoints=" + around.Count);

            // Every waypoint of the detour must stay clear of the wall band.
            bool clear = true;
            for (int i = 0; i < around.Count; i++)
            {
                Vector3 d = around[i] - wallCenter;
                if (Mathf.Abs(d.x) < 3f && Mathf.Abs(d.z) < 20f) clear = false;
            }
            Check("Rota desviada não cruza o muro", foundAround && clear);
        }

        static void CheckAudioAndArt()
        {
            AudioBank.Clear();
            int loaded = AudioBank.LoadAll();

            Check("Clipes de áudio carregam", loaded >= 20, "clips=" + loaded);
            Check("Nenhum clipe ausente", AudioBank.MissingClips.Count == 0,
                AudioBank.MissingClips.Count > 0 ? string.Join(", ", AudioBank.MissingClips.ToArray()) : "0");

            // Every gameplay cue must resolve to a concrete clip, not just exist in the table.
            bool everyCueResolves = true;
            string brokenCue = "";
            foreach (AudioCue cue in System.Enum.GetValues(typeof(AudioCue)))
            {
                if (!AudioBank.IsLoaded(cue))
                {
                    everyCueResolves = false;
                    brokenCue = cue.ToString();
                    break;
                }
            }
            Check("Todos os cues de jogo apontam para um clipe", everyCueResolves, brokenCue);

            Check("Terra tem textura CC0", TextureLibrary.Ground != null);
            Check("Rocha tem textura CC0", TextureLibrary.Rock != null);
            Check("Textura do terreno é legível em runtime",
                TextureLibrary.Ground != null && TextureLibrary.Ground.isReadable);

            AudioBank.Clear();
        }

        static void CheckEconomy()
        {            GameObject go = new GameObject("EconomyTest");
            try
            {
                Economy economy = go.AddComponent<Economy>();
                MatchConfig config = new MatchConfig();
                config.startingOil = 500;
                config.startingScrap = 100;
                economy.Setup(true, config);

                Check("Recursos iniciais aplicados", economy.Oil == 500 && economy.Scrap == 100);

                string failure;
                bool canAfford = economy.CanAfford(200, 50, out failure);
                Check("Pode pagar 200/50", canAfford, failure ?? "");

                economy.Spend(200, 50);
                Check("Débito correto", economy.Oil == 300 && economy.Scrap == 50, economy.Oil + "/" + economy.Scrap);

                bool blocked = !economy.CanAfford(1000, 0, out failure);
                Check("Bloqueia compra acima do saldo", blocked, failure ?? "");

                economy.Refund(200, 50);
                Check("Reembolso correto", economy.Oil == 500 && economy.Scrap == 100);

                economy.AddOil(25);
                Check("Renda de petróleo soma", economy.Oil == 525);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
