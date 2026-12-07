using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WastelandDominion.Buildings;
using WastelandDominion.Core;
using WastelandDominion.MapGen;
using WastelandDominion.Units;

namespace WastelandDominion.UI
{
    /// <summary>
    /// Minimap drawn from the navigation grid: terrain shading from terrain height, blockers in
    /// dark grey, units and structures per faction colour, oil deposits as amber dots, plus the
    /// camera footprint and a click-to-focus behaviour.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        /// <summary>Resolution of the terrain layer; units are drawn on top of it every frame.</summary>
        const int TerrainResolution = 160;

        /// <summary>Time between combat layers refreshes (units move continuously).</summary>
        const float RefreshInterval = 0.1f;

        RawImage image;
        Texture2D texture;
        Color32[] pixels;
        Color32[] terrainLayer;

        MapRuntime map;
        RtsCamera rig;
        RectTransform rect;

        /// <summary>Active minimap of the current match (null before the HUD is built).</summary>
        public static Minimap Instance { get; private set; }

        /// <summary>Camera used for UI raycasts; null for a screen-space overlay canvas.</summary>
        Canvas canvas;

        float nextRefresh;
        int lastNavVersion = -1;

        /// <summary>
        /// True when the mouse is over the minimap. Centralised here so selection, orders and
        /// placement all agree and a map jump never leaks into the 3D world.
        /// </summary>
        public static bool PointerOverMinimap(Vector2 screenPosition)
        {
            if (Instance == null) return false;
            Camera uiCamera = Instance.canvas != null && Instance.canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? Instance.canvas.worldCamera
                : null;
            return Instance.ContainsPointer(screenPosition, uiCamera);
        }

        public void Build(Transform parent, Vector2 anchoredPosition, Vector2 size)
        {
            Instance = this;
            canvas = GetComponentInParent<Canvas>();

            GameObject go = new GameObject("Minimap", typeof(RectTransform), typeof(RawImage), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);

            rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            texture = new Texture2D(TerrainResolution, TerrainResolution, TextureFormat.RGBA32, false);
            texture.name = "MinimapTexture";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            image = go.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = true;

            CanvasGroup group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;

            pixels = new Color32[TerrainResolution * TerrainResolution];
            terrainLayer = new Color32[pixels.Length];
        }

        void Start()
        {
            map = GameServices.Map;
            Camera camera = GameServices.Camera;
            if (camera != null) rig = camera.GetComponent<RtsCamera>();

            BakeTerrain();
        }

        void Update()
        {
            if (map == null) map = GameServices.Map;
            if (map == null || map.Nav == null) return;

            if (rig == null)
            {
                Camera camera = GameServices.Camera;
                if (camera != null) rig = camera.GetComponent<RtsCamera>();
            }

            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshInterval;

            // Structures change the grid; refresh the static layer only when it actually changed.
            if (map.Nav.Version != lastNavVersion && terrainLayer != null)
            {
                BakeTerrain();
            }

            Redraw();
        }

        // ------------------------------------------------------------ painting

        void BakeTerrain()
        {
            if (map == null || map.Layout == null || map.Nav == null) return;

            MapLayout layout = map.Layout;
            NavGrid nav = map.Nav;
            lastNavVersion = nav.Version;

            float size = layout.size;
            float half = size * 0.5f;

            for (int y = 0; y < TerrainResolution; y++)
            {
                // Texture rows go bottom to top, world Z goes -half to +half.
                float wz = -half + (y + 0.5f) / TerrainResolution * size;

                for (int x = 0; x < TerrainResolution; x++)
                {
                    float wx = -half + (x + 0.5f) / TerrainResolution * size;

                    float height = layout.HeightAt(wx, wz);
                    float slope = layout.SlopeAt(wx, wz);

                    Color color = Color.Lerp(Palette.SandDark, Palette.SandLight,
                        Mathf.InverseLerp(2f, 14f, height));

                    float rockBlend = Mathf.Clamp01((slope - 0.28f) * 2.2f);
                    color = Color.Lerp(color, Palette.Rock, rockBlend);

                    // Blocked cells (props, cliffs, structures) read as dark obstacles.
                    int nx, nz;
                    if (nav.WorldToCell(new Vector3(wx, 0f, wz), out nx, out nz) && !nav.IsWalkable(nx, nz))
                    {
                        color = Color.Lerp(color, new Color(0.18f, 0.15f, 0.13f), 0.55f);
                    }

                    // Oil deposits get a warm halo so the economy targets stand out.
                    for (int i = 0; i < layout.oilNodes.Count; i++)
                    {
                        Vector3 node = layout.oilNodes[i].position;
                        float dx = wx - node.x;
                        float dz = wz - node.z;
                        if (dx * dx + dz * dz < 49f)
                        {
                            color = Color.Lerp(color, Palette.OilStain, 0.75f);
                        }
                    }

                    terrainLayer[y * TerrainResolution + x] = color;
                }
            }
        }

        void Redraw()
        {
            System.Array.Copy(terrainLayer, pixels, pixels.Length);

            DrawOilNodes();
            DrawBuildings();
            DrawUnits();
            DrawCameraFrame();

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }

        void Plot(int x, int y, Color color, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int px = x + dx;
                    int py = y + dy;
                    if (px < 0 || py < 0 || px >= TerrainResolution || py >= TerrainResolution) continue;
                    if (dx * dx + dy * dy > radius * radius + 1) continue;
                    pixels[py * TerrainResolution + px] = color;
                }
            }
        }

        bool WorldToPixel(Vector3 world, out int x, out int y)
        {
            float size = map.Layout.size;
            float half = size * 0.5f;

            x = Mathf.RoundToInt((world.x + half) / size * (TerrainResolution - 1));
            y = Mathf.RoundToInt((world.z + half) / size * (TerrainResolution - 1));

            return x >= 0 && y >= 0 && x < TerrainResolution && y < TerrainResolution;
        }

        void DrawOilNodes()
        {
            List<OilNode> nodes = map.OilNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                int x, y;
                if (!WorldToPixel(nodes[i].position, out x, out y)) continue;
                Plot(x, y, nodes[i].taken ? new Color(0.55f, 0.5f, 0.45f) : new Color(1f, 0.7f, 0.2f), 1);
            }
        }

        void DrawBuildings()
        {
            List<Building> buildings = UnitRegistry.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building == null || !building.IsAlive) continue;

                int x, y;
                if (!WorldToPixel(building.transform.position, out x, out y)) continue;

                Color color = building.IsPlayerOwned
                    ? new Color(0.55f, 0.92f, 0.5f)
                    : new Color(0.95f, 0.32f, 0.28f);

                if (!building.Constructed) color *= 0.7f;
                Plot(x, y, color, 1);
            }
        }

        void DrawUnits()
        {
            List<Unit> units = UnitRegistry.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null || !unit.IsAlive) continue;

                int x, y;
                if (!WorldToPixel(unit.transform.position, out x, out y)) continue;

                Color color = unit.IsPlayerOwned
                    ? new Color(0.85f, 1f, 0.85f)
                    : new Color(1f, 0.6f, 0.55f);

                Plot(x, y, color, 0);
            }
        }

        void DrawCameraFrame()
        {
            if (rig == null || map == null) return;

            // Approximate the visible footprint as a yaw-aligned rectangle around the focus.
            // A ring of dots reads as a weapon range indicator, which is misleading.
            Vector3 focus = rig.Focus;
            float halfWidth = Mathf.Clamp(rig.Distance * 0.78f, 8f, 62f);
            float halfDepth = Mathf.Clamp(rig.Distance * 0.46f, 5f, 38f);

            float yawRad = rig.Yaw * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad));
            Vector3 forward = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));

            Color frame = new Color32(255, 252, 235, 255);

            int steps = 24;

            // Top and bottom edges.
            for (int i = 0; i <= steps; i++)
            {
                float t = (i / (float)steps) * 2f - 1f;
                Vector3 a = focus + right * (t * halfWidth) + forward * halfDepth;
                Vector3 b = focus + right * (t * halfWidth) - forward * halfDepth;
                PlotWorld(a, frame);
                PlotWorld(b, frame);
            }

            // Left and right edges.
            for (int i = 0; i <= steps; i++)
            {
                float t = (i / (float)steps) * 2f - 1f;
                Vector3 a = focus - right * halfWidth + forward * (t * halfDepth);
                Vector3 b = focus + right * halfWidth + forward * (t * halfDepth);
                PlotWorld(a, frame);
                PlotWorld(b, frame);
            }
        }

        void PlotWorld(Vector3 world, Color color)
        {
            int x, y;
            if (!WorldToPixel(world, out x, out y)) return;
            pixels[y * TerrainResolution + x] = color;
        }

        // ------------------------------------------------------------- input

        /// <summary>Called by the HUD; converts a click inside the minimap rect into a camera jump.</summary>
        public bool TryFocusAt(Vector2 screenPosition, Camera uiCamera)
        {
            if (rect == null || map == null) return false;

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, uiCamera, out local))
                return false;

            Rect area = rect.rect;
            // ScreenPointToLocalPointInRectangle succeeds for points outside the rect too, so
            // the bounds have to be checked explicitly or every click on screen would recentre.
            if (!area.Contains(local)) return false;

            Vector2 normalized = new Vector2(
                Mathf.Clamp01((local.x - area.xMin) / area.width),
                Mathf.Clamp01((local.y - area.yMin) / area.height));

            float size = map.Layout.size;

            Vector3 world = new Vector3(
                (normalized.x - 0.5f) * size,
                0f,
                (normalized.y - 0.5f) * size);

            world = map.ClampToMap(world, 6f);
            world.y = map.HeightAt(world.x, world.z);

            if (rig != null) rig.FocusOn(world);
            return true;
        }

        /// <summary>World radius covered by the minimap, used by the HUD hit test.</summary>
        public RectTransform Rect { get { return rect; } }

        /// <summary>Backing texture, exposed so the self-test can verify the terrain was painted.</summary>
        public Texture2D Texture { get { return texture; } }

        /// <summary>
        /// True when the pointer is over the minimap. Other systems (selection, orders, placement)
        /// must ignore the click so a map jump does not also select whatever hides behind it.
        /// </summary>
        public bool ContainsPointer(Vector2 screenPosition, Camera uiCamera)
        {
            if (rect == null) return false;

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, uiCamera, out local))
                return false;

            return rect.rect.Contains(local);
        }
    }
}
