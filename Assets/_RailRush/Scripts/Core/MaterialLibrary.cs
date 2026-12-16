using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailRush.Core
{
    /// <summary>
    /// Creates every material the game needs at runtime and caches it by key.
    /// Works on URP (project default) and falls back to the built-in Standard
    /// shader if the URP package is missing, so the project never shows magenta.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static partial class MaterialLibrary
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Shader litShader;
        static Shader unlitShader;

        public static bool UsingScriptableRenderPipeline
        {
            get { return GraphicsSettings.currentRenderPipeline != null; }
        }

        static Shader FindShader(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Shader shader = Shader.Find(names[i]);
                if (shader != null) return shader;
            }
            Debug.LogError("[RailRush] No usable shader found. Materials will render pink.");
            return null;
        }

        static Shader Lit
        {
            get
            {
                if (litShader == null)
                {
                    litShader = UsingScriptableRenderPipeline
                        ? FindShader("Universal Render Pipeline/Lit", "Standard")
                        : FindShader("Standard", "Universal Render Pipeline/Lit");
                }
                return litShader;
            }
        }

        static Shader Unlit
        {
            get
            {
                if (unlitShader == null)
                {
                    unlitShader = UsingScriptableRenderPipeline
                        ? FindShader("Universal Render Pipeline/Unlit", "Unlit/Color", "Standard")
                        : FindShader("Unlit/Color", "Universal Render Pipeline/Unlit", "Standard");
                }
                return unlitShader;
            }
        }

        /// <summary>Opaque lit material. Smoothness 0 = matte, 1 = mirror.</summary>
        public static Material Lit_Get(string key, Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            return Lit_Get(key, color, smoothness, metallic, null, 1f, 1f);
        }

        /// <summary>Lit material with a texture. Tiling is expressed per metre of mesh UV.</summary>
        public static Material Lit_Get(string key, Color color, float smoothness, float metallic,
                                       Texture2D texture, float tilingX, float tilingY)
        {
            Material existing;
            if (cache.TryGetValue(key, out existing) && existing != null) return existing;

            Material material = new Material(Lit);
            material.name = "RR_" + key;
            SetColor(material, color);
            SetFloat(material, "_Smoothness", "_Glossiness", smoothness);
            SetFloat(material, "_Metallic", "_Metallic", metallic);
            SetTexture(material, texture, tilingX, tilingY);
            cache[key] = material;
            return material;
        }

        static void SetTexture(Material material, Texture2D texture, float tilingX, float tilingY)
        {
            if (material == null || texture == null) return;
            Vector2 tiling = new Vector2(tilingX, tilingY);

            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", tiling);
            }
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", texture);
                material.SetTextureScale("_MainTex", tiling);
            }
        }

        /// <summary>Unlit material, used for HUD/emissive accents and the sky.</summary>
        public static Material Unlit_Get(string key, Color color)
        {
            Material existing;
            if (cache.TryGetValue(key, out existing) && existing != null) return existing;

            Material material = new Material(Unlit);
            material.name = "RR_" + key;
            SetColor(material, color);
            cache[key] = material;
            return material;
        }

        public static void SetColor(Material material, Color color)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        static void SetFloat(Material material, string primary, string fallback, float value)
        {
            if (material == null) return;
            if (material.HasProperty(primary)) material.SetFloat(primary, value);
            else if (material.HasProperty(fallback)) material.SetFloat(fallback, value);
        }

        public static void ClearCache()
        {
            cache.Clear();
            litShader = null;
            unlitShader = null;
        }
    }
}
