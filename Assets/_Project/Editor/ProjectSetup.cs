using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WastelandDominion.EditorTools
{
    /// <summary>One-shot project configuration: folders, URP asset, player settings, scene and build list.</summary>
    public static class ProjectSetup
    {
        const string SettingsFolder = "Assets/_Project/Settings";
        const string ScenesFolder = "Assets/_Project/Scenes";
        const string ScenePath = ScenesFolder + "/Battlefield.unity";
        const string RendererPath = SettingsFolder + "/URP-Renderer.asset";
        const string PipelinePath = SettingsFolder + "/URP-Pipeline.asset";

        [MenuItem("Wasteland Dominion/Configurar Projeto")]
        public static void Configure()
        {
            EnsureFolders();
            ConfigurePlayerSettings();
            ConfigureInputHandling();
            ConfigureUrp();
            ConfigureQuality();
            EnsureScene();
            ConfigureAlwaysIncludedShaders();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WD] Projeto configurado: URP, cena Battlefield, player settings Windows x64.");
        }

        static void EnsureFolders()
        {
            string[] folders =
            {
                SettingsFolder,
                ScenesFolder,
                "Assets/_Project/Art",
                "Assets/_Project/Art/Materials",
                "Assets/_Project/Art/Models",
                "Assets/_Project/Art/Textures",
                "Assets/_Project/Audio",
                "Assets/_Project/Prefabs"
            };

            for (int i = 0; i < folders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(folders[i]))
                {
                    string parent = Path.GetDirectoryName(folders[i]).Replace('\\', '/');
                    string leaf = Path.GetFileName(folders[i]);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Wasteland Dominion";
            PlayerSettings.productName = "Wasteland Dominion";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.visibleInBackground = true;

            EditorSettings.serializationMode = SerializationMode.ForceText;
        }

        static void ConfigureInputHandling()
        {
            // We use the legacy Input API; make sure the project is not set to "Input System (New)" only.
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject settings = new SerializedObject(assets[0]);
            SerializedProperty handler = settings.FindProperty("activeInputHandler");
            if (handler != null)
            {
                handler.intValue = 0;
                settings.ApplyModifiedProperties();
                Debug.Log("[WD] activeInputHandler = 0 (legacy input).");
            }
        }

        static void ConfigureUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)
            {
                Debug.Log("[WD] URP já configurado.");
                return;
            }

            // The whole game is generated at runtime, so the pipeline asset is created here too.
            // If URP is unavailable we simply keep the built-in pipeline: MaterialLibrary falls
            // back to Standard/Unlit shaders and the game still runs.
            try
            {
                UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }

                UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline == null)
                {
                    pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                    AssetDatabase.CreateAsset(pipeline, PipelinePath);
                }

                GraphicsSettings.defaultRenderPipeline = pipeline;
                QualitySettings.renderPipeline = pipeline;
                EditorUtility.SetDirty(pipeline);
                Debug.Log("[WD] URP asset criado em " + PipelinePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[WD] Não foi possível configurar URP, seguindo com o pipeline padrão: " + exception.Message);
            }
        }

        /// <summary>
        /// Shaders looked up with Shader.Find at runtime are stripped from player builds unless
        /// they are listed in Graphics Settings. Everything in this project is built procedurally,
        /// so this list is what keeps the build from rendering magenta.
        /// </summary>
        static void ConfigureAlwaysIncludedShaders()
        {
            string[] candidates =
            {
                "Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader",
                "Packages/com.unity.render-pipelines.universal/Shaders/Unlit.shader",
                "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLit.shader"
            };

            Object graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            SerializedObject serialized = new SerializedObject(graphicsSettings);
            SerializedProperty list = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;

            for (int i = 0; i < candidates.Length; i++)
            {
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(candidates[i]);
                if (shader == null) continue;
                if (ContainsShader(list, shader)) continue;

                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                Debug.Log("[WD] Shader incluído no build: " + shader.name);
            }

            serialized.ApplyModifiedProperties();
        }

        static bool ContainsShader(SerializedProperty list, Shader shader)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return true;
            }
            return false;
        }

        static void ConfigureQuality()
        {
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
            QualitySettings.shadowDistance = 220f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 0;
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[WD] Cena criada: " + ScenePath);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }
    }
}
