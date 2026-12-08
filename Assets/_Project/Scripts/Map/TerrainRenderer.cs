using UnityEngine;
using UnityEngine.Rendering;
using WastelandDominion.Core;

namespace WastelandDominion.MapGen
{
    /// <summary>Turns a MapLayout into a mesh, a collider and a painted albedo texture.</summary>
    public static class TerrainRenderer
    {
        public static MapRuntime Build(MapLayout layout, Transform parent)
        {
            GameObject root = new GameObject("Battlefield");
            root.transform.SetParent(parent, false);

            Mesh mesh = BuildMesh(layout);
            MeshFilter filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            Texture2D albedo = PaintAlbedo(layout);
            // Grain is baked into the albedo (see PaintAlbedo). A shader *detail map* was tried
            // first: the keyword is reported on the runtime material but the variant is stripped
            // from the player build, so it silently rendered nothing. Baking is one texture, no
            // keywords, and at this camera height 1024 px already resolves ~14 cm per texel.
            renderer.sharedMaterial = MaterialLibrary.Textured(albedo, 0.06f);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            MeshCollider collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;

            GameObject propRootObject = new GameObject("Props");
            propRootObject.transform.SetParent(root.transform, false);

            MapRuntime runtime = root.AddComponent<MapRuntime>();
            runtime.Initialise(layout, propRootObject.transform);

            PropFactory.BuildProps(layout, propRootObject.transform);
            PropFactory.BuildOilMarkers(layout, propRootObject.transform);

            return runtime;
        }

        static Mesh BuildMesh(MapLayout layout)
        {
            int res = layout.resolution;
            int side = res + 1;
            Vector3[] vertices = new Vector3[side * side];
            Vector2[] uvs = new Vector2[side * side];
            int[] triangles = new int[res * res * 6];

            float half = layout.size * 0.5f;
            float step = layout.size / res;

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    int index = z * side + x;
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    vertices[index] = new Vector3(wx, layout.heights[x, z], wz);
                    uvs[index] = new Vector2((float)x / res, (float)z / res);
                }
            }

            int t = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;

                    triangles[t++] = i0;
                    triangles[t++] = i2;
                    triangles[t++] = i1;

                    triangles[t++] = i1;
                    triangles[t++] = i2;
                    triangles[t++] = i3;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "BattlefieldMesh";
            mesh.indexFormat = side * side > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Texture2D PaintAlbedo(MapLayout layout)
        {
            const int size = 1024;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            texture.name = "BattlefieldAlbedo";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;

            Color[] pixels = new Color[size * size];
            float half = layout.size * 0.5f;
            int seed = layout.seed;

            // Real CC0 grain from ambientCG (Ground102), baked straight into the paint. The
            // source is already a calibrated grayscale detail map, so multiplying it in does not
            // shift the biome hue -- the procedural palette stays in control of colour.
            Texture2D grain = TextureLibrary.GroundDetail;
            Color[] grainPixels = null;
            int grainSize = 0;
            if (grain != null && grain.isReadable)
            {
                grainPixels = grain.GetPixels();
                grainSize = grain.width;
            }

            // ~22 m per tile: the photo's features land at roughly their real-world scale, which
            // is what reads at RTS distance. Higher tiling just minifies away into flat grey.
            const float tileMeters = 22f;
            float tilesAcross = layout.size / tileMeters;

            for (int y = 0; y < size; y++)
            {
                float vz = (float)y / (size - 1);
                float wz = vz * layout.size - half;

                for (int x = 0; x < size; x++)
                {
                    float vx = (float)x / (size - 1);
                    float wx = vx * layout.size - half;

                    float height = layout.HeightAt(wx, wz);
                    float slope = layout.SlopeAt(wx, wz);

                    float macro = Noise.Fbm(wx * 0.02f, wz * 0.02f, seed + 400, 3);
                    // Two well separated octaves: a soft dune-like drift plus a little grit.
                    // (A single high frequency octave aliases into visible moire at grazing angles.)
                    float grainNoise = Noise.Value(wx * 0.62f, wz * 0.62f, seed + 90) * 0.72f
                                     + Noise.Value(wx * 1.7f, wz * 1.7f, seed + 91) * 0.28f;

                    Color sand = Color.Lerp(Palette.SandDark, Palette.SandLight, macro);
                    sand *= 0.94f + grainNoise * 0.12f;

                    // Rock appears on steep ground.
                    float rockBlend = Mathf.Clamp01((slope - 0.28f) * 2.2f);
                    Color rock = Color.Lerp(Palette.Rock, Palette.Rock * 1.25f, grainNoise);
                    Color color = Color.Lerp(sand, rock, rockBlend);

                    // The carved river bed is darker and cooler.
                    if (height < 3.4f)
                    {
                        float dry = Mathf.Clamp01((3.4f - height) / 2.2f);
                        color = Color.Lerp(color, Palette.DryRiver * (0.85f + grainNoise * 0.2f), dry * 0.75f);
                    }

                    // Oil staining around deposits.
                    for (int i = 0; i < layout.oilNodes.Count; i++)
                    {
                        Vector3 node = layout.oilNodes[i].position;
                        float dx = wx - node.x;
                        float dz = wz - node.z;
                        float d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d < 7f)
                        {
                            float stain = Mathf.SmoothStep(1f, 0f, d / 7f) * 0.85f;
                            color = Color.Lerp(color, Palette.OilStain, stain);
                        }
                    }

                    // Subtle darkening toward the canyon rim.
                    color *= 0.92f + Mathf.Clamp01(height / 22f) * 0.12f;

                    // Multiply the CC0 grain, normalised around 1 so it adds surface detail
                    // without changing the biome colour. Bilinear sampling keeps the fine
                    // pebbles from aliasing into noise when the map is resampled.
                    if (grainPixels != null)
                    {
                        float gu = vx * tilesAcross * grainSize;
                        float gv = vz * tilesAcross * grainSize;

                        int gx0 = Mathf.FloorToInt(gu);
                        int gy0 = Mathf.FloorToInt(gv);
                        float fx = gu - gx0;
                        float fy = gv - gy0;
                        int gx1 = gx0 + 1;
                        int gy1 = gy0 + 1;

                        gx0 = ((gx0 % grainSize) + grainSize) % grainSize;
                        gx1 = ((gx1 % grainSize) + grainSize) % grainSize;
                        gy0 = ((gy0 % grainSize) + grainSize) % grainSize;
                        gy1 = ((gy1 % grainSize) + grainSize) % grainSize;

                        float g00 = grainPixels[gy0 * grainSize + gx0].r;
                        float g10 = grainPixels[gy0 * grainSize + gx1].r;
                        float g01 = grainPixels[gy1 * grainSize + gx0].r;
                        float g11 = grainPixels[gy1 * grainSize + gx1].r;

                        float sample = Mathf.Lerp(
                            Mathf.Lerp(g00, g10, fx),
                            Mathf.Lerp(g01, g11, fx), fy);

                        // Detail pixels live in [0.18, 0.82]; map that to a 0.72..1.34
                        // brightness multiplier: visible grain, no crushed shadow.
                        float detail = 0.72f + (Mathf.Clamp(sample, 0.18f, 0.82f) - 0.18f) * 0.96875f;
                        color *= detail;
                    }

                    color.r = Mathf.Clamp01(color.r);
                    color.g = Mathf.Clamp01(color.g);
                    color.b = Mathf.Clamp01(color.b);
                    color.a = 1f;

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }
    }
}
