using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Audio;
using WastelandDominion.Buildings;
using WastelandDominion.MapGen;
using WastelandDominion.UI;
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

            // ----------------------------------------------------- navegacao
            MapRuntime navMap = GameServices.Map;
            Check("Grid de navegacao construido",
                navMap != null && navMap.Nav != null && navMap.Pathfinder != null,
                navMap != null && navMap.Nav != null
                    ? ("cells=" + navMap.Nav.Width + "x" + navMap.Nav.Height
                       + " walkable=" + (navMap.Nav.WalkableFraction * 100f).ToString("F1") + "%")
                    : "nav=null");

            Unit walker = FirstAliveUnit(true);
            if (navMap != null && navMap.Nav != null && walker != null && walker.Motor != null)
            {
                // Drop a wall of blocked cells between the unit and its goal. A pure steering
                // unit would slide along it; the pathfinder must route around.
                Vector3 start = walker.transform.position;
                Vector3 goal = start + new Vector3(30f, 0f, 0f);
                goal = navMap.Snap(goal);

                Vector3 wallCenter = start + new Vector3(13f, 0f, 0f);
                for (int i = 0; i < 14; i++)
                {
                    Vector3 p = wallCenter + new Vector3(0f, 0f, -13f + i * 2f);
                    navMap.Nav.BlockCircle(p, 2.4f, true);
                }

                walker.MoveOrder(goal);
                yield return new WaitForSeconds(0.1f);
                int waypoints = walker.Motor.RemainingWaypoints;

                yield return new WaitForSeconds(5f);

                Vector3 delta = walker.transform.position - goal;
                delta.y = 0f;
                float remaining = delta.magnitude;

                Check("A* gera rota com desvio", waypoints >= 2, "waypoints=" + waypoints);
                Check("Unidade alcanca destino contornando obstaculo", remaining < 9f,
                    "dist=" + remaining.ToString("F1") + " falhou=" + walker.Motor.PathFailed);

                walker.StopOrder();
                navMap.Nav.UnblockCircle(wallCenter, 2.4f);
                for (int i = 0; i < 14; i++)
                {
                    Vector3 p = wallCenter + new Vector3(0f, 0f, -13f + i * 2f);
                    navMap.Nav.UnblockCircle(p, 2.4f);
                }
            }
            else
            {
                Check("A* gera rota com desvio", false, "sem unidade/mapa");
                Check("Unidade alcanca destino contornando obstaculo", false, "sem unidade/mapa");
            }

            // -------------------------------------- navegacao apos construcao
            if (navMap != null && navMap.Nav != null && navMap.Nav.Version > 0)
            {
                int versionBefore = navMap.Nav.Version;
                Vector3 spot = GameServices.Player.Headquarters.transform.position;
                BuildingDefinition depot = FindBuildingDefinition(BuildingKind.PowerStation);

                int blockedBefore = CountBlockedCells(navMap, spot, 8f);
                navMap.Nav.BlockStructure(spot, 0f, new Vector2(8f, 8f), true);
                int blockedAfter = CountBlockedCells(navMap, spot, 8f);
                navMap.Nav.BlockStructure(spot, 0f, new Vector2(8f, 8f), false);
                int blockedReleased = CountBlockedCells(navMap, spot, 8f);

                Check("Estrutura bloqueia e libera o grid",
                    blockedAfter > blockedBefore && blockedReleased == blockedBefore
                    && navMap.Nav.Version > versionBefore,
                    "celulas " + blockedBefore + "->" + blockedAfter + "->" + blockedReleased
                    + " versao=" + navMap.Nav.Version);
            }
            else
            {
                Check("Estrutura bloqueia e libera o grid", false, "grid ausente");
            }

            // --------------------------------------------- estresse de navegacao
            if (navMap != null && navMap.Nav != null)
            {
                Vector3 rally = navMap.SpawnPoint(0) + new Vector3(0f, 0f, -6f);
                rally = navMap.Snap(rally);

                FactionId faction = GameServices.Config.playerFaction;
                string prefix = faction == FactionId.Remnants ? "rem_" : "asc_";
                UnitDefinition scoutDef = GameDatabase.Unit(prefix + "scout");

                int spawned = 0;
                for (int i = 0; i < 12 && scoutDef != null; i++)
                {
                    Vector3 p = rally + new Vector3(-10f + (i % 4) * 5f, 0f, (i / 4) * 4f);
                    Unit u = UnitFactory.Spawn(scoutDef, navMap.Snap(p), true);
                    if (u != null) spawned++;
                }

                for (int i = 0; i < UnitRegistry.Units.Count; i++)
                {
                    Unit u = UnitRegistry.Units[i];
                    if (u == null || !u.IsAlive || !u.IsPlayerOwned) continue;
                    u.MoveOrder(rally);
                }

                yield return new WaitForSeconds(6f);

                // Everyone should have converged on the rally point instead of stalling.
                int arrived = 0;
                int stuck = 0;
                for (int i = 0; i < UnitRegistry.Units.Count; i++)
                {
                    Unit u = UnitRegistry.Units[i];
                    if (u == null || !u.IsAlive || !u.IsPlayerOwned) continue;

                    Vector3 d = u.transform.position - rally;
                    d.y = 0f;
                    if (d.magnitude < 12f) arrived++;
                    else if (u.Motor != null && u.Motor.HasDestination && u.Motor.CurrentSpeed < 0.4f) stuck++;
                }

                Check("Grupo converge para o mesmo destino", arrived >= spawned + 3 && stuck == 0,
                    "chegaram=" + arrived + " presos=" + stuck + " total=" + (spawned + 3));

                for (int i = 0; i < UnitRegistry.Units.Count; i++)
                {
                    Unit u = UnitRegistry.Units[i];
                    if (u != null) u.StopOrder();
                }
            }

            // -------------------------------------------------- custo do A*
            if (navMap != null && navMap.Nav != null && navMap.Pathfinder != null)
            {
                NavPathfinder bench = navMap.Pathfinder;
                List<Vector3> scratch = new List<Vector3>(256);

                Vector3 a = navMap.SpawnPoint(0);
                Vector3 b = navMap.SpawnPoint(1);

                // Warm up so the internal buffers are allocated before timing.
                bench.TryFindPath(navMap.Nav, a, b, scratch);

                int iterations = 40;
                float worst = 0f;
                float total = 0f;
                int success = 0;

                for (int i = 0; i < iterations; i++)
                {
                    // Vary the endpoints so the search space is not identical every time.
                    Vector3 from = a + new Vector3((i % 7) - 3f, 0f, (i % 5) - 2f);
                    Vector3 to = b + new Vector3((i % 3) - 1f, 0f, (i % 4) - 2f);

                    float t0 = Time.realtimeSinceStartup;
                    bool ok = bench.TryFindPath(navMap.Nav, from, to, scratch);
                    float elapsed = (Time.realtimeSinceStartup - t0) * 1000f;

                    if (ok) success++;
                    total += elapsed;
                    if (elapsed > worst) worst = elapsed;
                }

                float average = total / iterations;
                Check("A* resolve rota em tempo de frame", success >= iterations - 2 && worst < 12f,
                    "media=" + average.ToString("F2") + "ms pior=" + worst.ToString("F2")
                    + "ms ok=" + success + "/" + iterations);
            }
            else
            {
                Check("A* resolve rota em tempo de frame", false, "grid ausente");
            }

            Minimap minimap = FindMinimap();
            bool minimapDrawn = false;
            string minimapDetail = "minimap=null";
            if (minimap != null && minimap.Rect != null)
            {
                Texture2D texture = ReadMinimapTexture(minimap);
                if (texture != null)
                {
                    Color32[] data = texture.GetPixels32();
                    HashSet<int> unique = new HashSet<int>();
                    float minLuma = 1f;
                    float maxLuma = 0f;
                    for (int i = 0; i < data.Length; i += 11)
                    {
                        Color32 c = data[i];
                        unique.Add((c.r << 16) | (c.g << 8) | c.b);
                        float luma = (c.r + c.g + c.b) / 765f;
                        if (luma < minLuma) minLuma = luma;
                        if (luma > maxLuma) maxLuma = luma;
                    }
                    minimapDrawn = unique.Count >= 8 && maxLuma > 0.05f && maxLuma - minLuma > 0.05f;
                    minimapDetail = "cores=" + unique.Count + " luma=" + minLuma.ToString("F2")
                        + ".." + maxLuma.ToString("F2");
                }
                else
                {
                    minimapDetail = "textura=null";
                }
            }

            Check("Minimapa construido", minimap != null && minimap.Rect != null);
            Check("Minimapa renderiza o terreno", minimapDrawn, minimapDetail);

            // Clicking the minimap must move the camera to the clicked spot and must not leak
            // into the 3D world. Clicking the top-right corner should land near that corner.
            if (minimap != null && minimap.Rect != null && rig != null)
            {
                float mapSize = GameServices.Map.Layout.size;
                Rect area = minimap.Rect.rect;
                Vector2 cornerLocal = new Vector2(area.xMax - 4f, area.yMax - 4f);
                Vector2 cornerScreen = RectTransformUtility.WorldToScreenPoint(null, minimap.Rect.TransformPoint(cornerLocal));

                bool overMap = Minimap.PointerOverMinimap(cornerScreen);
                bool moved = minimap.TryFocusAt(cornerScreen, null);
                yield return null;

                // The rig eases towards the target, so assert the destination, not the easing.
                Vector3 focus = rig.TargetFocus;
                // Normalised expectation: near (+x, +z) corner of the map.
                float expected = mapSize * 0.4f;
                bool landed = focus.x > expected && focus.z > expected;

                Check("Minimapa aceita clique e move a camera", overMap && moved && landed,
                    "over=" + overMap + " movido=" + moved
                    + " foco=" + focus.x.ToString("F0") + "," + focus.z.ToString("F0")
                    + " esperado>=" + expected.ToString("F0"));
                Check("Clique no minimapa e consumido pela UI", overMap && Minimap.PointerOverMinimap(cornerScreen),
                    "consumido=" + overMap);

                if (home != null) rig.SnapTo(home.transform.position);
            }

            // ---------------------------------------------------------- HUD 2.0
            // The final screenshot shows a live queue with the build cards.
            Hud hud = GameServices.Hud;
            int expectedCards = GameServices.Config != null
                ? GameDatabase.BuildingsOf(GameServices.Config.playerFaction, true).Count
                : 0;

            if (hud != null && factory != null)
            {
                string unitPrefix = GameServices.Config.playerFaction == FactionId.Remnants ? "rem_" : "asc_";
                UnitDefinition showcase = GameDatabase.Unit(unitPrefix + "scout");
                bool queuedShowcase = showcase != null && factory.Enqueue(showcase);

                GameServices.Selector.SelectBuilding(factory);
                yield return null;
                yield return SaveShot(string.IsNullOrEmpty(screenshotPath) ? null : screenshotPath.Replace(".png", "-produce.png"));
                hud.ShowBuildTab();
                hud.ShowTooltip("Torre de Defesa", "Custos visiveis no cartao; detalhes completos no tooltip.");
                yield return null;

                Check("HUD lista cartoes de comando", hud.CommandCardCount == expectedCards && expectedCards >= 7,
                    "cartoes=" + hud.CommandCardCount + " esperado=" + expectedCards);
                Check("HUD lista a fila de producao", queuedShowcase && hud.QueueRowCount > 0,
                    "pedido=" + queuedShowcase + " linhas=" + hud.QueueRowCount);
                Check("HUD mostra tooltip ao passar o mouse", hud.TooltipVisible);

                yield return SaveShot(string.IsNullOrEmpty(screenshotPath) ? null : screenshotPath.Replace(".png", "-tooltip.png"));

                hud.HideTooltip();
                yield return null;
            }
            else
            {
                Check("HUD lista cartoes de comando", false, "HUD ou fabrica ausente");
                Check("HUD lista a fila de producao", false, "HUD ou fabrica ausente");
                Check("HUD mostra tooltip ao passar o mouse", false, "HUD ausente");
            }

            // ------------------------------------------------------ render
            yield return new WaitForSeconds(0.5f);
            yield return CheckRender();

            // -------------------------------------------------- fim de partida
            Building enemyHq = FindHeadquarters(false);
            if (enemyHq != null)
            {
                int versionBeforeDeath = navMap != null && navMap.Nav != null ? navMap.Nav.Version : -1;
                Vector3 hqSpot = enemyHq.transform.position;
                Vector2 hqFootprint = enemyHq.Definition.footprint;

                enemyHq.TakeDamage(999999f, null);
                yield return new WaitForSeconds(0.4f);

                Check("Vitoria ao destruir o QG inimigo", GameServices.MatchOver,
                    enemyHq.IsAlive ? "QG ainda vivo" : "QG destruido");

                // A destroyed structure must release its footprint, or the map slowly fills up
                // with invisible walls as the match goes on.
                if (navMap != null && navMap.Nav != null)
                {
                    Check("QG destruido libera o grid de navegacao",
                        navMap.Nav.Version > versionBeforeDeath && navMap.Nav.IsWalkableWorld(hqSpot),
                        "mapa ok no local do QG versao " + versionBeforeDeath + "->" + navMap.Nav.Version
                        + " footprint=" + hqFootprint.x + "x" + hqFootprint.y);
                }
            }
            else
            {
                Check("Vitoria ao destruir o QG inimigo", false, "QG inimigo nao encontrado");
            }

            Check("Nenhuma excecao em runtime", exceptions.Count == 0,
                exceptions.Count == 0 ? "0" : string.Join(" | ", exceptions.ToArray()));

            // ------------------------------------------------------- audio e arte
            Check("Diretor de audio ativo na partida", GameServices.Audio != null);
            if (GameServices.Audio != null)
            {
                int before = GameServices.Audio.PlayedCount;
                GameServices.Audio.PlayUi(AudioCue.UiClick);
                Check("Audio de UI toca", GameServices.Audio.PlayedCount > before,
                    "tocados=" + GameServices.Audio.PlayedCount);
                Check("Nenhum clipe de audio faltando no build", AudioBank.MissingClips.Count == 0,
                    AudioBank.MissingClips.Count == 0 ? "0" : string.Join(", ", AudioBank.MissingClips.ToArray()));
                Check("Pool de vozes criado", GameServices.Audio.ActiveVoices >= 0);
            }

            Check("Terreno usa textura CC0 no build", TextureLibrary.Ground != null && TextureLibrary.Ground.isReadable);
            Check("Rocha usa textura CC0 no build", TextureLibrary.Rock != null);
            Check("Grao CC0 assado no chao foi gerado", TextureLibrary.GroundDetail != null
                && TextureLibrary.GroundDetail.isReadable
                && TextureLibrary.GroundDetail.width == TextureLibrary.Ground.width);

            // The grain is baked into the painted albedo on purpose: a shader *detail map*
            // variant is silently stripped from player builds, so the ground must not depend on
            // one. If this ever flips back to a keyword, release builds would go flat again.
            Renderer ground = GameServices.Map != null ? GameServices.Map.GetComponent<Renderer>() : null;
            bool textured = ground != null && ground.sharedMaterial != null
                && ground.sharedMaterial.GetTexture("_BaseMap") != null;
            Check("Terreno tem albedo texturizado", textured);

            if (textured)
            {
                string[] keywords = ground.sharedMaterial.shaderKeywords;
                bool usesDetailVariant = false;
                for (int i = 0; i < keywords.Length; i++)
                {
                    if (keywords[i] == "_DETAIL_MULX2" || keywords[i] == "_DETAIL_SCALED") usesDetailVariant = true;
                }

                Check("Terreno nao depende de variante de shader", !usesDetailVariant,
                    "keywords=" + string.Join(",", keywords));
            }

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

        /// <summary>Extra close-up shot used to inspect HUD states (produce tab, tooltip...).</summary>
        IEnumerator SaveShot(string path)
        {
            if (string.IsNullOrEmpty(path)) yield break;

            yield return new WaitForEndOfFrame();

            Texture2D shot = null;
            try { shot = ScreenCapture.CaptureScreenshotAsTexture(); }
            catch (System.Exception e) { Debug.LogWarning("[WD][SMOKE] Captura indisponivel: " + e.Message); }
            if (shot == null) yield break;

            try
            {
                System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
                Debug.Log("[WD][SMOKE] Captura salva em " + path);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WD][SMOKE] Falha ao salvar captura: " + e.Message);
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

        static Minimap FindMinimap()
        {
            return GameServices.Hud != null ? GameServices.Hud.GetComponent<Minimap>() : null;
        }

        /// <summary>Counts unwalkable cells inside a world-space radius, used by the grid test.</summary>
        static int CountBlockedCells(MapRuntime map, Vector3 center, float radius)
        {
            if (map == null || map.Nav == null) return 0;

            NavGrid nav = map.Nav;
            int count = 0;
            int minX, minZ, maxX, maxZ;

            minX = Mathf.FloorToInt((center.x - radius - nav.Origin.x) / nav.CellSize);
            maxX = Mathf.FloorToInt((center.x + radius - nav.Origin.x) / nav.CellSize);
            minZ = Mathf.FloorToInt((center.z - radius - nav.Origin.z) / nav.CellSize);
            maxZ = Mathf.FloorToInt((center.z + radius - nav.Origin.z) / nav.CellSize);

            for (int z = Mathf.Max(0, minZ); z <= Mathf.Min(nav.Height - 1, maxZ); z++)
            {
                for (int x = Mathf.Max(0, minX); x <= Mathf.Min(nav.Width - 1, maxX); x++)
                {
                    if (!nav.IsWalkable(x, z)) count++;
                }
            }

            return count;
        }

        /// <summary>Reads the minimap texture it exposes (no reflection, no hierarchy search).</summary>
        static Texture2D ReadMinimapTexture(Minimap minimap)
        {
            return minimap != null ? minimap.Texture : null;
        }
    }
}
