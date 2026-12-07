using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Buildings;
using WastelandDominion.MapGen;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>
    /// Self-check that runs inside the player build when the executable is launched with "-smoke".
    /// It boots a real match, exercises economy, movement, combat, production and the enemy AI,
    /// grabs a frame to detect a black screen or magenta (stripped) shaders, then exits with a
    /// process exit code: 0 = all good, 1 = failures.
    /// </summary>
    public static class SmokeTest
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            bool requested = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-smoke") { requested = true; break; }
            }
            if (!requested) return;

            GameObject go = new GameObject("SmokeTest");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<SmokeTestDriver>();
        }
    }

    public class SmokeTestDriver : MonoBehaviour
    {
        int passed;
        int failed;
        float startedAt;
        bool finished;
        string screenshotPath;

        void Start()
        {
            startedAt = Time.realtimeSinceStartup;
            screenshotPath = ReadArgument("-shot");
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            StartCoroutine(Run());
        }

        static string ReadArgument(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
        }

        readonly List<string> exceptions = new List<string>();

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception) return;
            if (exceptions.Count < 6) exceptions.Add(message);
            Debug.Log("[WD][SMOKE] EXCECAO: " + message);
        }

        void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++;
            else failed++;

            string suffix = string.IsNullOrEmpty(detail) ? string.Empty : " :: " + detail;
            Debug.Log("[WD][SMOKE] " + (ok ? "PASS " : "FAIL ") + name + suffix);
        }

        IEnumerator Run()
        {
            // Watchdog: never leave a hung test process behind.
            StartCoroutine(Watchdog());
            Time.timeScale = 8f;

            // Let the bootstrap finish building the match.
            yield return new WaitForSeconds(0.35f);

            Camera camera = GameServices.Camera;
            Check("Camera principal criada", camera != null && camera.GetComponent<RtsCamera>() != null);
            Check("Mapa procedural gerado", GameServices.Map != null && GameServices.Map.OilNodes.Count >= 6,
                GameServices.Map != null ? ("oilNodes=" + GameServices.Map.OilNodes.Count) : "map=null");
            Check("HUD construido", GameServices.Hud != null);
            Check("Servicos de partida ligados", GameServices.Economy != null && GameServices.AiEconomy != null
                && GameServices.Selector != null && GameServices.Player != null && GameServices.EnemyAI != null);

            int playerBuildings = CountBuildings(true);
            int enemyBuildings = CountBuildings(false);
            int playerUnits = CountUnits(true);
            int enemyUnits = CountUnits(false);

            Check("Bases iniciais (jogador)", playerBuildings >= 3 && GameServices.Player.Headquarters != null,
                "buildings=" + playerBuildings);
            Check("Bases iniciais (IA)", enemyBuildings >= 3, "buildings=" + enemyBuildings);
            Check("Exercito inicial", playerUnits >= 3 && enemyUnits >= 3,
                "player=" + playerUnits + " enemy=" + enemyUnits);

            MapRuntime runtime = GameServices.Map;
            if (runtime != null)
            {
                Check("Props do mapa gerados", runtime.Layout.props.Count >= 150,
                    "count=" + runtime.Layout.props.Count
                    + " obstaculos=" + ObstacleRegistry.All.Count);
            }

            // Wide shot for visual QA, then back to the player's base.
            RtsCamera rig = camera != null ? camera.GetComponent<RtsCamera>() : null;
            Building home = GameServices.Player != null ? GameServices.Player.Headquarters : null;
            if (rig != null)
            {
                // The cursor sits in a screen corner on an unattended run; edge scrolling would
                // push the camera to the map border and invalidate the screenshots.
                rig.EdgeScrollEnabled = false;
                rig.SetZoom(rig.MaxDistance);
                rig.SnapTo(Vector3.zero);
                yield return SaveOverviewShot();
                rig.SetZoom(52f);
                if (home != null) rig.SnapTo(home.transform.position);
            }

            // ------------------------------------------------------------ economia
            int oilBefore = GameServices.Economy.Oil;
            yield return new WaitForSeconds(6f);
            int oilAfter = GameServices.Economy.Oil;
            Check("Renda de petroleo", oilAfter > oilBefore,
                "antes=" + oilBefore + " depois=" + oilAfter);

            // ------------------------------------------------------- movimento
            Unit mover = FirstAliveUnit(true);
            if (mover != null)
            {
                Vector3 start = mover.transform.position;
                Vector3 destination = start + new Vector3(18f, 0f, 0f);
                MapRuntime map = GameServices.Map;
                if (map != null) destination = map.Snap(destination);
                mover.MoveOrder(destination);

                yield return new WaitForSeconds(3.5f);

                float travelled = Vector3.Distance(start, mover.transform.position);
                Check("Unidade se move", travelled > 4f, "dist=" + travelled.ToString("F1"));
                mover.StopOrder();
            }
            else
            {
                Check("Unidade se move", false, "sem unidade do jogador");
            }

            // --------------------------------------------------------- combate
            if (mover != null && mover.IsAlive)
            {
                MapRuntime map = GameServices.Map;
                Vector3 spot = mover.transform.position + new Vector3(9f, 0f, 4f);
                if (map != null) spot = map.Snap(spot);

                FactionId enemyFaction = GameServices.Config.enemyFaction;
                string prefix = enemyFaction == FactionId.Remnants ? "rem_" : "asc_";
                UnitDefinition dummyDef = GameDatabase.Unit(prefix + "scout");
                Unit dummy = UnitFactory.Spawn(dummyDef, spot, false);
                float dummyHealth = dummy != null ? dummy.Health : 0f;

                yield return new WaitForSeconds(0.5f);

                if (dummy != null)
                {
                    mover.AttackOrder(dummy);
                    yield return new WaitForSeconds(6f);

                    float after = dummy.IsAlive ? dummy.Health : 0f;
                    Check("Combate causa dano", after < dummyHealth - 0.5f,
                        "antes=" + dummyHealth.ToString("F0") + " depois=" + after.ToString("F0"));

                    if (dummy != null && dummy.IsAlive) dummy.TakeDamage(9999f, null);
                }
                else
                {
                    Check("Combate causa dano", false, "unidade de teste nao spawnou");
                }
            }

            // ------------------------------------------------------- producao
            Building factory = FirstProducer(true);
            if (factory != null)
            {
                FactionId playerFaction = GameServices.Config.playerFaction;
                string prefix = playerFaction == FactionId.Remnants ? "rem_" : "asc_";
                UnitDefinition tankDef = GameDatabase.Unit(prefix + "tank");

                int tanksBefore = CountUnitsOfId(true, tankDef.id);
                int scrapBefore = GameServices.Economy.Scrap;
                bool queued = tankDef != null && factory.Enqueue(tankDef);

                Check("Fila de producao aceita pedido", queued,
                    factory.Definition.displayName + " queue=" + factory.Queue.Count);

                float waited = 0f;
                while (factory.Queue.Count > 0 && waited < 40f)
                {
                    yield return new WaitForSeconds(1f);
                    waited += 1f;
                }

                int tanksAfter = CountUnitsOfId(true, tankDef.id);
                Check("Producao entrega veiculo", waited < 40f && tanksAfter > tanksBefore,
                    "tanks " + tanksBefore + "->" + tanksAfter + " em " + waited.ToString("F0") + "s");

                GameServices.Economy.AddScrap(Mathf.Max(0, scrapBefore - GameServices.Economy.Scrap));
            }
            else
            {
                Check("Producao entrega veiculo", false, "sem fabrica do jogador");
            }

            // ----------------------------------------------------- construcao
            BuildPlacer placer = GameServices.Placer;
            Building baseHq = GameServices.Player != null ? GameServices.Player.Headquarters : null;
            if (placer != null && baseHq != null)
            {
                BuildingDefinition towerDef = FindBuildingDefinition(BuildingKind.DefenseTower);
                int buildingsBefore = CountBuildings(true);
                int oilBeforeBuild = GameServices.Economy.Oil;

                bool placed = false;
                if (towerDef != null)
                {
                    placer.Begin(towerDef);
                    float[] radii = { 8f, 9.5f, 11f, 13f, 15f, 18f, 21f, 24f, 27f, 30f, 33f };
                    for (int ring = 0; ring < radii.Length && !placed; ring++)
                    {
                        for (int step = 0; step < 16 && !placed; step++)
                        {
                            float angle = step * 22.5f * Mathf.Deg2Rad;
                            Vector3 spot = baseHq.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radii[ring];
                            placed = placer.TryPlaceAt(spot);
                        }
                    }
                    if (!placed) placer.Cancel();
                }

                Check("Construcao valida e cobrada",
                    placed && CountBuildings(true) > buildingsBefore && GameServices.Economy.Oil < oilBeforeBuild,
                    "placed=" + placed + " active=" + placer.Active + " over=" + GameServices.MatchOver
                    + " motivo=" + placer.LastReason
                    + " oil=" + oilBeforeBuild + "->" + GameServices.Economy.Oil);
            }
            else
            {
                Check("Construcao valida e cobrada", false, "sem BuildPlacer/QG");
            }

            // ----------------------------------------------------------- IA
            int enemyBefore = CountBuildings(false);
            int enemyUnitsBefore = CountUnits(false);
            int enemyPeak = enemyUnitsBefore;
            bool sawProduction = false;

            float observed = 0f;
            while (observed < 25f)
            {
                yield return new WaitForSeconds(0.5f);
                observed += 0.5f;

                int alive = CountUnits(false);
                if (alive > enemyPeak) enemyPeak = alive;
                if (!sawProduction && HasActiveProductionQueue(false)) sawProduction = true;
            }

            int enemyAfter = CountBuildings(false);

            Check("IA expande a base", enemyAfter > enemyBefore,
                "buildings " + enemyBefore + "->" + enemyAfter);
            Check("IA produz unidades", enemyPeak > enemyUnitsBefore || sawProduction,
                "peak=" + enemyPeak + " (base " + enemyUnitsBefore + ") fila=" + sawProduction);

            // ------------------------------------------------------ render
            yield return new WaitForSeconds(0.5f);
            yield return CheckRender();

            // -------------------------------------------------- fim de partida
            Building enemyHq = FindHeadquarters(false);
            if (enemyHq != null)
            {
                enemyHq.TakeDamage(999999f, null);
                yield return new WaitForSeconds(0.4f);
                Check("Vitoria ao destruir o QG inimigo", GameServices.MatchOver,
                    enemyHq.IsAlive ? "QG ainda vivo" : "QG destruido");
            }
            else
            {
                Check("Vitoria ao destruir o QG inimigo", false, "QG inimigo nao encontrado");
            }

            Check("Nenhuma excecao em runtime", exceptions.Count == 0,
                exceptions.Count == 0 ? "0" : string.Join(" | ", exceptions.ToArray()));

            Finish();
        }

        IEnumerator SaveOverviewShot()
        {
            if (string.IsNullOrEmpty(screenshotPath)) yield break;

            yield return new WaitForEndOfFrame();

            Texture2D shot = null;
            try { shot = ScreenCapture.CaptureScreenshotAsTexture(); }
            catch (System.Exception e) { Debug.LogWarning("[WD][SMOKE] Overview indisponivel: " + e.Message); }
            if (shot == null) yield break;

            string path = screenshotPath.Replace(".png", "-overview.png");
            try
            {
                System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
                Debug.Log("[WD][SMOKE] Overview salvo em " + path);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WD][SMOKE] Falha ao salvar overview: " + e.Message);
            }
            Destroy(shot);
        }

        IEnumerator CheckRender()
        {
            Camera cam = GameServices.Camera;
            RtsCamera rig = cam != null ? cam.GetComponent<RtsCamera>() : null;
            if (cam != null && rig != null)
            {
                Debug.Log("[WD][SMOKE] Camera pos=" + cam.transform.position.ToString("F1")
                    + " focus=" + rig.Focus.ToString("F1") + " dist=" + rig.Distance.ToString("F0"));
            }

            yield return new WaitForEndOfFrame();

            Texture2D shot = null;
            try
            {
                shot = ScreenCapture.CaptureScreenshotAsTexture();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WD][SMOKE] Screenshot indisponivel: " + e.Message);
            }

            if (shot == null || shot.width < 64 || shot.height < 64)
            {
                Check("Render produz imagem", false, "screenshot indisponivel");
                yield break;
            }

            int samples = 0;
            float brightness = 0f;
            int magenta = 0;

            for (int y = 0; y < shot.height; y += 17)
            {
                for (int x = 0; x < shot.width; x += 17)
                {
                    Color c = shot.GetPixel(x, y);
                    brightness += (c.r + c.g + c.b) / 3f;
                    samples++;
                    if (c.r > 0.55f && c.b > 0.55f && c.g < 0.3f) magenta++;
                }
            }

            brightness /= Mathf.Max(1, samples);
            float magentaRatio = (float)magenta / Mathf.Max(1, samples);

            Check("Render nao esta preto", brightness > 0.02f, "luma=" + brightness.ToString("F3"));
            Check("Shaders nao estao rosa", magentaRatio < 0.08f,
                "magenta=" + (magentaRatio * 100f).ToString("F1") + "% res=" + shot.width + "x" + shot.height);

            if (!string.IsNullOrEmpty(screenshotPath))
            {
                try
                {
                    System.IO.File.WriteAllBytes(screenshotPath, shot.EncodeToPNG());
                    Debug.Log("[WD][SMOKE] Screenshot salvo em " + screenshotPath);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[WD][SMOKE] Falha ao salvar screenshot: " + e.Message);
                }
            }

            Destroy(shot);
        }

        IEnumerator Watchdog()
        {
            while (!finished)
            {
                yield return null;
                if (Time.realtimeSinceStartup - startedAt > 180f)
                {
                    Debug.LogError("[WD][SMOKE] FAIL watchdog: teste excedeu 180s");
                    Finish(1);
                    yield break;
                }
            }
        }

        void Finish(int forceCode = -1)
        {
            if (finished) return;
            finished = true;

            int code = forceCode >= 0 ? forceCode : (failed == 0 ? 0 : 1);
            Debug.Log("[WD][SMOKE] RESULTADO: " + passed + " passaram, " + failed + " falharam (exit " + code + ")");

            if (Application.isEditor)
            {
                Debug.LogWarning("[WD][SMOKE] Rodando no editor: feche manualmente.");
                return;
            }

            Application.Quit(code);
        }

        // ------------------------------------------------------------- helpers
        static int CountBuildings(bool playerSide)
        {
            int count = 0;
            List<Building> list = UnitRegistry.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b != null && b.IsAlive && b.IsPlayerOwned == playerSide) count++;
            }
            return count;
        }

        static int CountUnits(bool playerSide)
        {
            int count = 0;
            List<Unit> list = UnitRegistry.Units;
            for (int i = 0; i < list.Count; i++)
            {
                Unit u = list[i];
                if (u != null && u.IsAlive && u.IsPlayerOwned == playerSide) count++;
            }
            return count;
        }

        static int CountUnitsOfId(bool playerSide, string id)
        {
            int count = 0;
            List<Unit> list = UnitRegistry.Units;
            for (int i = 0; i < list.Count; i++)
            {
                Unit u = list[i];
                if (u != null && u.IsAlive && u.IsPlayerOwned == playerSide
                    && u.Definition != null && u.Definition.id == id) count++;
            }
            return count;
        }

        static Unit FirstAliveUnit(bool playerSide)
        {
            List<Unit> list = UnitRegistry.Units;
            for (int i = 0; i < list.Count; i++)
            {
                Unit u = list[i];
                if (u != null && u.IsAlive && u.IsPlayerOwned == playerSide) return u;
            }
            return null;
        }

        static Building FirstProducer(bool playerSide)
        {
            List<Building> list = UnitRegistry.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b != null && b.IsAlive && b.Constructed && b.IsProducer
                    && b.IsPlayerOwned == playerSide) return b;
            }
            return null;
        }

        static Building FindHeadquarters(bool playerSide)
        {
            List<Building> list = UnitRegistry.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b != null && b.IsAlive && b.IsHeadquarters
                    && b.IsPlayerOwned == playerSide) return b;
            }
            return null;
        }

        static BuildingDefinition FindBuildingDefinition(BuildingKind kind)
        {
            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(GameServices.Config.playerFaction, true);
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].kind == kind) return definitions[i];
            }
            return null;
        }

        static bool HasActiveProductionQueue(bool playerSide)
        {
            List<Building> list = UnitRegistry.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                Building b = list[i];
                if (b != null && b.IsAlive && b.IsPlayerOwned == playerSide && b.Queue.Count > 0) return true;
            }
            return false;
        }
    }
}
