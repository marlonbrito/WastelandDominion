using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WastelandDominion.AI;
using WastelandDominion.Audio;
using WastelandDominion.Buildings;
using WastelandDominion.MapGen;
using WastelandDominion.UI;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>
    /// Entry point. Builds the entire match at runtime: lighting, terrain, bases, services and UI.
    /// Works from an empty scene, which keeps the repository free of binary scene data.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance;

        public MatchConfig Config;

        MapRuntime map;
        Building playerHeadquarters;
        Building enemyHeadquarters;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindFirstObjectByType<GameBootstrap>() != null) return;

            GameObject root = new GameObject("GameRoot");
            root.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            Instance = this;
            Config = MatchConfig.CreateDefault();
            ReadCommandLine();
        }

        void Start()
        {
            BuildMatch();
        }

        void ReadCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            bool seedProvided = false;
            bool smoke = false;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-seed" && i + 1 < args.Length)
                {
                    int parsed;
                    if (int.TryParse(args[i + 1], out parsed))
                    {
                        Config.seed = parsed;
                        seedProvided = true;
                    }
                }
                else if (args[i] == "-smoke")
                {
                    smoke = true;
                }
                else if (args[i] == "-mapsize" && i + 1 < args.Length)
                {
                    float parsed;
                    if (float.TryParse(args[i + 1], out parsed)) Config.mapSize = Mathf.Clamp(parsed, 80f, 220f);
                }
                else if (args[i] == "-difficulty" && i + 1 < args.Length)
                {
                    int parsed;
                    if (int.TryParse(args[i + 1], out parsed)) Config.difficulty = (Difficulty)Mathf.Clamp(parsed, 0, 2);
                }
                else if (args[i] == "-unlimited")
                {
                    Config.unlimitedResources = true;
                }
                else if (args[i] == "-nofog")
                {
                    Config.fogOfWar = false;
                }
            }

            // The self-test must be repeatable: fixed seed unless one was passed explicitly.
            if (smoke && !seedProvided) Config.seed = 20251207;
        }

        public void BuildMatch()
        {
            GameServices.Reset();
            UnitRegistry.Clear();
            ObstacleRegistry.Clear();

            Random.InitState(Config.seed);

            SetupLighting();
            Camera camera = SetupCamera();

            map = BuildMap();

            CreateServices(camera);
            SpawnBases();
            SpawnStartingArmies();

            if (GameServices.Hud != null)
            {
                GameServices.Hud.Toast("Partida iniciada — seed " + Config.seed);
            }

            RtsCamera rtsCamera = camera.GetComponent<RtsCamera>();
            if (rtsCamera != null && playerHeadquarters != null)
            {
                rtsCamera.SnapTo(playerHeadquarters.transform.position + new Vector3(6f, 0f, -6f));
            }
        }

        void SetupLighting()
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) Destroy(lights[i].gameObject);
            }

            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, true);
            sunObject.transform.rotation = Quaternion.Euler(48f, 34f, 0f);

            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.72f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.56f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.44f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.22f, 0.18f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.65f, 0.48f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 260f;

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.04f);
                sky.SetFloat("_SunSizeConvergence", 4f);
                sky.SetFloat("_AtmosphereThickness", 1.15f);
                sky.SetColor("_SkyTint", new Color(0.58f, 0.55f, 0.52f));
                sky.SetColor("_GroundColor", new Color(0.42f, 0.33f, 0.24f));
                sky.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = sky;
            }
        }

        Camera SetupCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.SetParent(null, true);
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.4f;
            camera.farClipPlane = 700f;
            camera.allowHDR = true;

            if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();

            RtsCamera controller = camera.GetComponent<RtsCamera>();
            if (controller == null) controller = camera.gameObject.AddComponent<RtsCamera>();

            GameServices.Camera = camera;
            return camera;
        }

        MapRuntime BuildMap()
        {
            MapLayout layout = MapGenerator.Generate(Config.seed, Config.mapSize, 160);

            GameObject mapRoot = new GameObject("World");
            mapRoot.transform.SetParent(transform, false);

            MapRuntime runtime = TerrainRenderer.Build(layout, mapRoot.transform);

            // The grid bakes slope and static props, so it must be built after the props exist.
            runtime.BuildNavigation(2f);
            return runtime;
        }

        void CreateServices(Camera camera)
        {
            Selector selector = gameObject.AddComponent<Selector>();
            CommandSystem commands = gameObject.AddComponent<CommandSystem>();
            BuildPlacer placer = gameObject.AddComponent<BuildPlacer>();
            PlayerController player = gameObject.AddComponent<PlayerController>();
            EnemyAI ai = gameObject.AddComponent<EnemyAI>();
            Hud hud = gameObject.AddComponent<Hud>();

            // Audio must exist before the HUD is built: buttons bind their click sound on creation.
            AudioDirector audio = AudioDirector.Create(transform);
            GameServices.Audio = audio;

            GameObject playerEconomyObject = new GameObject("PlayerEconomy");
            playerEconomyObject.transform.SetParent(transform, false);
            Economy playerEconomy = playerEconomyObject.AddComponent<Economy>();

            GameObject aiEconomyObject = new GameObject("AiEconomy");
            aiEconomyObject.transform.SetParent(transform, false);
            Economy aiEconomy = aiEconomyObject.AddComponent<Economy>();

            GameServices.Selector = selector;
            GameServices.Commands = commands;
            GameServices.Placer = placer;
            GameServices.Player = player;
            GameServices.EnemyAI = ai;
            GameServices.Hud = hud;
            GameServices.Economy = playerEconomy;
            GameServices.AiEconomy = aiEconomy;
            GameServices.Config = Config;

            playerEconomy.Setup(true, Config);
            aiEconomy.Setup(false, Config);

            hud.Build();
        }

        void SpawnBases()
        {
            FactionId playerFaction = Config.playerFaction;
            FactionId enemyFaction = Config.enemyFaction;

            Vector3 playerStart = map.SpawnPoint(0);
            Vector3 enemyStart = map.SpawnPoint(1);

            playerHeadquarters = CreateBaseWithInstantHQ(playerFaction, playerStart, true);
            enemyHeadquarters = CreateBaseWithInstantHQ(enemyFaction, enemyStart, false);

            GameServices.Player.RegisterBuilding(playerHeadquarters);
            GameServices.EnemyAI.Setup(false, enemyHeadquarters, GameServices.AiEconomy);

            // Give each side one working rig so income starts immediately.
            PlaceStartingRig(playerFaction, playerStart, true, playerHeadquarters);
            PlaceStartingRig(enemyFaction, enemyStart, false, enemyHeadquarters);

            // Factory so the player can produce right away.
            BuildingDefinition playerFactory = FindBuilding(playerFaction, BuildingKind.VehicleFactory);
            if (playerFactory != null)
            {
                Vector3 spot = playerStart + new Vector3(11f, 0f, 4f);
                Building factory = BuildingFactory.Create(playerFactory, playerFaction, map.Snap(spot), true, true, 0f);
                GameServices.Player.RegisterBuilding(factory);
            }

            BuildingDefinition enemyFactory = FindBuilding(enemyFaction, BuildingKind.VehicleFactory);
            if (enemyFactory != null)
            {
                Vector3 spot = enemyStart + new Vector3(-11f, 0f, -4f);
                Building factory = BuildingFactory.Create(enemyFactory, enemyFaction, map.Snap(spot), false, true, 180f);
                GameServices.EnemyAI.RegisterBuilding(factory);
            }
        }

        Building CreateBaseWithInstantHQ(FactionId faction, Vector3 position, bool playerOwned)
        {
            BuildingDefinition hqDefinition = GameDatabase.Building(GameDatabase.HeadquartersId(faction));
            float yaw = playerOwned ? 35f : 215f;
            return BuildingFactory.Create(hqDefinition, faction, position, playerOwned, true, yaw);
        }

        void PlaceStartingRig(FactionId faction, Vector3 origin, bool playerOwned, Building headquarters)
        {
            BuildingDefinition rigDefinition = FindBuilding(faction, BuildingKind.OilRig);
            if (rigDefinition == null) return;

            OilNode node = map.NearestFreeOil(origin, 30f);
            if (node == null) return;

            Building rig = BuildingFactory.Create(rigDefinition, faction, node.position, playerOwned, true, 0f);
            node.taken = true;
            node.owner = rig.transform;
            rig.OilNode = node;

            if (playerOwned) GameServices.Player.RegisterBuilding(rig);
            else GameServices.EnemyAI.RegisterBuilding(rig);
        }

        static BuildingDefinition FindBuilding(FactionId faction, BuildingKind kind)
        {
            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(faction, true);
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].kind == kind) return definitions[i];
            }
            return null;
        }

        void SpawnStartingArmies()
        {
            FactionId playerFaction = Config.playerFaction;
            FactionId enemyFaction = Config.enemyFaction;

            string playerPrefix = playerFaction == FactionId.Remnants ? "rem_" : "asc_";
            string enemyPrefix = enemyFaction == FactionId.Remnants ? "rem_" : "asc_";

            Vector3 playerStart = map.SpawnPoint(0);
            Vector3 enemyStart = map.SpawnPoint(1);

            SpawnSquad(playerPrefix + "scout", playerStart + new Vector3(4f, 0f, -9f), true, 3f);
            SpawnSquad(playerPrefix + "scout", playerStart + new Vector3(-3f, 0f, -10f), true, -2f);
            SpawnSquad(playerPrefix + "infantry", playerStart + new Vector3(1f, 0f, -13f), true, 0f);

            SpawnSquad(enemyPrefix + "scout", enemyStart + new Vector3(-4f, 0f, 9f), false, 3f);
            SpawnSquad(enemyPrefix + "scout", enemyStart + new Vector3(3f, 0f, 10f), false, -2f);
            SpawnSquad(enemyPrefix + "infantry", enemyStart + new Vector3(-1f, 0f, 13f), false, 0f);
        }

        void SpawnSquad(string unitId, Vector3 position, bool playerOwned, float yaw)
        {
            UnitDefinition definition = GameDatabase.Unit(unitId);
            if (definition == null) return;

            Unit unit = UnitFactory.Spawn(definition, map.Snap(position), playerOwned);
            if (unit != null) unit.transform.rotation = Quaternion.Euler(0f, yaw + 180f * (playerOwned ? 0f : 1f), 0f);
        }

        public static void RestartMatch()
        {
            GameServices.Reset();
            UnitRegistry.Clear();
            ObstacleRegistry.Clear();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(scene.name);
            }
        }
    }
}
