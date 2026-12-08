using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.Core
{
    /// <summary>
    /// CC0 texture set (ambientCG, see CREDITS.md) loaded from Resources and configured at
    /// runtime. Nothing depends on the importer defaults, so the same code path works in the
    /// editor and in the player build.
    /// </summary>
    public static class TextureLibrary
    {
        public const string GroundAlbedoPath = "Art/GroundAlbedo";
        public const string RockAlbedoPath = "Art/RockAlbedo";

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Ground { get { return Load(GroundAlbedoPath, TextureWrapMode.Repeat); } }
        public static Texture2D Rock { get { return Load(RockAlbedoPath, TextureWrapMode.Repeat); } }

        static Texture2D _groundDetail;

        /// <summary>
        /// Grayscale, contrast-normalised version of the CC0 ground photo, used as the
        /// terrain's multiplied detail map. The source shot's own luminance is nearly flat
        /// (a smooth sand photo), so used raw it reads as a plain tint. Stretching it to the
        /// full range gives the shader's 2x detail term real local variation while leaving the
        /// biome hue to the painted albedo.
        /// </summary>
        public static Texture2D GroundDetail
        {
            get
            {
                if (_groundDetail != null) return _groundDetail;
                Texture2D source = Ground;
                if (source == null) return null;
                _groundDetail = BuildDetail(source);
                return _groundDetail;
            }
        }

        public static bool Available { get { return Ground != null && Rock != null; } }

        /// <summary>
        /// Derives a detail map from a colour photo: luminance in, grayscale out, normalised to
        /// [0.18, 0.82] so the shader's 2x multiply lands near 1.0 with strong variation.
        /// </summary>
        static Texture2D BuildDetail(Texture2D source)
        {
            if (!source.isReadable)
            {
                // ArtImportSettings should always make Resources/Art readable; if it did not,
                // skip the grain rather than returning a borrowed asset Clear() would destroy.
                Debug.LogWarning("[WD][ART] textura de chao ilegivel; grao desativado");
                return null;
            }

            Color[] pixels = source.GetPixels();

            float min = 1f;
            float max = 0f;
            for (int i = 0; i < pixels.Length; i++)
            {
                float l = pixels[i].r * 0.299f + pixels[i].g * 0.587f + pixels[i].b * 0.114f;
                if (l < min) min = l;
                if (l > max) max = l;
            }

            float range = Mathf.Max(max - min, 0.0001f);
            for (int i = 0; i < pixels.Length; i++)
            {
                float l = pixels[i].r * 0.299f + pixels[i].g * 0.587f + pixels[i].b * 0.114f;
                float n = Mathf.Clamp01((l - min) / range);
                float v = 0.18f + n * 0.64f;
                pixels[i] = new Color(v, v, v, 1f);
            }

            Texture2D detail = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, false);
            detail.name = "GroundDetail";
            detail.wrapMode = TextureWrapMode.Repeat;
            detail.filterMode = FilterMode.Trilinear;
            detail.anisoLevel = 4;
            detail.SetPixels(pixels);
            detail.Apply(true, false);
            return detail;
        }

        public static Texture2D Load(string path, TextureWrapMode wrap)
        {
            Texture2D cached;
            if (Cache.TryGetValue(path, out cached) && cached != null) return cached;

            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                // Not fatal: terrain falls back to the procedural paint.
                Debug.LogWarning("[WD][ART] textura ausente: Resources/" + path);
                Cache[path] = null;
                return null;
            }

            texture.wrapMode = wrap;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            texture.Apply(true, false);

            Cache[path] = texture;
            return texture;
        }

        public static void Clear()
        {
            Cache.Clear();

            // The detail map is generated at runtime (not a Resources asset), so it must be
            // destroyed explicitly when the match is torn down, or every restart leaks one.
            if (_groundDetail != null) UnityEngine.Object.Destroy(_groundDetail);
            _groundDetail = null;
        }
    }
}
