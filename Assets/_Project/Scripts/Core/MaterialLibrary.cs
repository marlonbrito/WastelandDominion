using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WastelandDominion.Core
{
    /// <summary>Creates and caches URP materials. Colours are never shared between instances.</summary>
    public static class MaterialLibrary
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader litShader;
        static Shader unlitShader;

        static Shader LitShader
        {
            get
            {
                if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (litShader == null) litShader = Shader.Find("Standard");
                return litShader;
            }
        }

        static Shader UnlitShader
        {
            get
            {
                if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
                return unlitShader;
            }
        }

        static string Key(Color c, float smoothness, float metallic)
        {
            return "lit_" + ColorUtility.ToHtmlStringRGBA(c) + "_" + smoothness.ToString("F2") + "_" + metallic.ToString("F2");
        }

        public static Material Lit(Color color, float smoothness = 0.15f, float metallic = 0f, bool cache = true)
        {
            string key = Key(color, smoothness, metallic);
            if (cache)
            {
                Material cached;
                if (Cache.TryGetValue(key, out cached) && cached != null) return cached;
            }

            Material material = new Material(LitShader);
            material.name = key;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            material.enableInstancing = true;

            if (cache) Cache[key] = material;
            return material;
        }

        public static Material Unlit(Color color, bool cache = true)
        {
            string key = "unlit_" + ColorUtility.ToHtmlStringRGBA(color);
            Material cached;
            if (cache && Cache.TryGetValue(key, out cached) && cached != null) return cached;

            Material material = new Material(UnlitShader);
            material.name = key;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (cache) Cache[key] = material;
            return material;
        }

        public static Material UnlitTransparent(Color color)
        {
            Material material = new Material(UnlitShader);
            material.name = "unlit_transparent";
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            return material;
        }

        public static Material Textured(Texture2D albedo, float smoothness = 0.1f)
        {
            Material material = new Material(LitShader);
            material.name = albedo != null ? albedo.name : "textured";
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            return material;
        }

        /// <summary>
        /// Albedo texture multiplied by a tint. _BaseColor still works without any extra
        /// shader keyword, so no variant can be stripped from the build.
        /// </summary>
        public static Material Textured(Texture2D albedo, Color tint, float smoothness, float tiling)
        {
            Material material = Textured(albedo, smoothness);
            material.name = (albedo != null ? albedo.name : "textured") + "_" + ColorUtility.ToHtmlStringRGB(tint);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            return material;
        }

        public static void Clear()
        {
            Cache.Clear();
        }
    }
}
