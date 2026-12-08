using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;

namespace WastelandDominion.UI
{
    /// <summary>
    /// Procedural 64x64 silhouettes for the command cards, drawn once and cached. They keep the
    /// HUD free of external icon assets and match the flat, industrial art direction.
    /// </summary>
    public static class UiIcons
    {
        const int Size = 64;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Building(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.OilRig: return Get("rig", DrawRig);
                case BuildingKind.Refinery: return Get("refinery", DrawRefinery);
                case BuildingKind.VehicleFactory: return Get("factory", DrawFactory);
                case BuildingKind.Barracks: return Get("barracks", DrawBarracks);
                case BuildingKind.PowerStation: return Get("power", DrawPower);
                case BuildingKind.DefenseTower: return Get("tower", DrawTower);
                case BuildingKind.HeavyTurret: return Get("heavyturret", DrawHeavyTurret);
                default: return Get("hq", DrawBarracks);
            }
        }

        public static Sprite Unit(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Scout: return Get("scout", DrawScout);
                case UnitRole.Tank: return Get("tank", DrawTank);
                case UnitRole.Infantry: return Get("infantry", DrawInfantry);
                case UnitRole.Artillery: return Get("artillery", DrawArtillery);
                default: return Get("scout", DrawScout);
            }
        }

        // ------------------------------------------------------------------ icons

        static void DrawRig(Color32[] p)
        {
            Line(p, 18, 8, 32, 54, 3);
            Line(p, 46, 8, 32, 54, 3);
            Line(p, 23, 26, 41, 26, 2);
            Line(p, 26, 38, 38, 38, 2);
            Rect(p, 13, 4, 38, 5);
            Disc(p, 49, 12, 4);
        }

        static void DrawRefinery(Color32[] p)
        {
            Rect(p, 12, 8, 28, 22);
            Disc(p, 26, 32, 13);
            Rect(p, 40, 12, 6, 26);
            Rect(p, 46, 30, 8, 8);
            Rect(p, 10, 4, 34, 5);
        }

        static void DrawFactory(Color32[] p)
        {
            Rect(p, 8, 8, 38, 22);
            Triangle(p, 8, 30, 44, 30, 44, 46);
            Rect(p, 44, 34, 8, 16);
            Rect(p, 14, 8, 12, 12);
            Rect(p, 30, 16, 10, 6);
            Rect(p, 8, 4, 44, 5);
        }

        static void DrawBarracks(Color32[] p)
        {
            Rect(p, 10, 10, 44, 18);
            Triangle(p, 6, 28, 32, 52, 58, 28);
            Rect(p, 25, 10, 14, 12);
            Rect(p, 14, 18, 7, 6);
            Rect(p, 43, 18, 7, 6);
        }

        static void DrawPower(Color32[] p)
        {
            Line(p, 37, 56, 24, 32, 6);
            Line(p, 24, 32, 36, 32, 6);
            Line(p, 36, 32, 25, 8, 6);
            Rect(p, 16, 4, 32, 5);
        }

        static void DrawTower(Color32[] p)
        {
            Line(p, 18, 6, 29, 40, 3);
            Line(p, 46, 6, 35, 40, 3);
            Rect(p, 15, 4, 34, 5);
            Rect(p, 23, 38, 18, 6);
            Disc(p, 32, 48, 7);
            Line(p, 32, 50, 53, 56, 4);
        }

        static void DrawHeavyTurret(Color32[] p)
        {
            Rect(p, 10, 4, 44, 9);
            Rect(p, 16, 13, 32, 16);
            Rect(p, 22, 29, 16, 7);
            Line(p, 38, 26, 59, 26, 5);
            Line(p, 38, 34, 59, 40, 5);
        }

        static void DrawScout(Color32[] p)
        {
            Rect(p, 12, 22, 34, 9);
            Rect(p, 20, 31, 12, 8);
            Ring(p, 20, 19, 7, 3);
            Ring(p, 46, 19, 7, 3);
            Line(p, 45, 33, 52, 45, 2);
            Rect(p, 10, 26, 4, 4);
        }

        static void DrawTank(Color32[] p)
        {
            Rect(p, 8, 8, 48, 10);
            Rect(p, 12, 18, 40, 9);
            Rect(p, 22, 27, 18, 9);
            Line(p, 40, 31, 59, 31, 5);
            Rect(p, 18, 21, 4, 3);
            Rect(p, 26, 21, 4, 3);
            Rect(p, 34, 21, 4, 3);
            Rect(p, 42, 21, 4, 3);
        }

        static void DrawInfantry(Color32[] p)
        {
            Disc(p, 32, 49, 8);
            Rect(p, 27, 24, 10, 18);
            Line(p, 29, 24, 21, 7, 4);
            Line(p, 35, 24, 43, 7, 4);
            Line(p, 20, 37, 49, 30, 3);
            Rect(p, 46, 28, 7, 3);
        }

        static void DrawArtillery(Color32[] p)
        {
            Rect(p, 8, 14, 30, 10);
            Rect(p, 36, 14, 12, 14);
            Ring(p, 17, 12, 6, 2);
            Ring(p, 45, 12, 6, 2);
            Line(p, 14, 26, 34, 52, 3);
            Line(p, 21, 25, 41, 51, 3);
            Line(p, 28, 24, 48, 50, 3);
        }

        // -------------------------------------------------------------- raster

        static Sprite Get(string key, System.Action<Color32[]> paint)
        {
            Sprite cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            Color32[] pixels = new Color32[Size * Size];
            Color32 clear = new Color32(255, 255, 255, 0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            paint(pixels);

            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = "UiIcon_" + key;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "UiIcon_" + key;
            Cache[key] = sprite;
            return sprite;
        }

        static void Set(Color32[] p, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            p[y * Size + x] = new Color32(255, 255, 255, 255);
        }

        static void Rect(Color32[] p, int x, int y, int w, int h)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++) Set(p, xx, yy);
            }
        }

        static void Disc(Color32[] p, int cx, int cy, int radius)
        {
            int limit = radius * radius;
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y <= limit) Set(p, cx + x, cy + y);
                }
            }
        }

        static void Ring(Color32[] p, int cx, int cy, int outer, int inner)
        {
            int outerLimit = outer * outer;
            int innerLimit = inner * inner;
            for (int y = -outer; y <= outer; y++)
            {
                for (int x = -outer; x <= outer; x++)
                {
                    int d = x * x + y * y;
                    if (d <= outerLimit && d >= innerLimit) Set(p, cx + x, cy + y);
                }
            }
        }

        static void Line(Color32[] p, int x0, int y0, int x1, int y1, int thickness)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;

            while (true)
            {
                Disc(p, x0, y0, Mathf.Max(1, thickness / 2));
                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        static void Triangle(Color32[] p, int x0, int y0, int x1, int y1, int x2, int y2)
        {
            int minX = Mathf.Min(x0, Mathf.Min(x1, x2));
            int maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
            int minY = Mathf.Min(y0, Mathf.Min(y1, y2));
            int maxY = Mathf.Max(y0, Mathf.Max(y1, y2));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int w0 = Edge(x1, y1, x2, y2, x, y);
                    int w1 = Edge(x2, y2, x0, y0, x, y);
                    int w2 = Edge(x0, y0, x1, y1, x, y);

                    bool inside = (w0 >= 0 && w1 >= 0 && w2 >= 0)
                        || (w0 <= 0 && w1 <= 0 && w2 <= 0);
                    if (inside) Set(p, x, y);
                }
            }
        }

        static int Edge(int ax, int ay, int bx, int by, int px, int py)
        {
            return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        }
    }
}
