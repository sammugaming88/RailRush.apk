using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using RailRush.Core;

namespace RailRush.EditorTools
{
    /// <summary>
    /// One-click project setup: creates the URP pipeline asset and assigns it,
    /// writes the bootstrap scene, registers it in Build Settings and configures
    /// Android (IL2CPP, ARM64, landscape, linear colour). Everything is done from
    /// code so the delivered project has no hand-edited YAML to get out of sync.
    /// </summary>
    public static class RailRushSetup
    {
        public const string ScenePath = "Assets/_RailRush/Scenes/Main.unity";
        public const string SettingsFolder = "Assets/_RailRush/Settings";
        const string PipelineAssetPath = SettingsFolder + "/RailRushURP.asset";
        const string RendererAssetPath = SettingsFolder + "/RailRushRenderer.asset";

        [MenuItem("RailRush/1. Setup Project (Stage 1)", priority = 1)]
        public static void SetupAll()
        {
            EnsureFolders();
            EnsureUrpPipeline();
            EnsureScene();
            ConfigureAndroidPlayer();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RailRush] Stage 1 setup complete. Open " + ScenePath + " and press Play.");
        }

        [MenuItem("RailRush/Setup: scene only", priority = 20)]
        public static void SetupSceneOnly()
        {
            EnsureFolders();
            EnsureScene();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("RailRush/Setup: Android player settings only", priority = 21)]
        public static void SetupAndroidOnly()
        {
            ConfigureAndroidPlayer();
        }

        // ------------------------------------------------------------------
        // First run
        // ------------------------------------------------------------------

        [InitializeOnLoadMethod]
        static void FirstRun()
        {
            EditorApplication.delayCall += TryFirstRunSetup;
        }

        static void TryFirstRunSetup()
        {
            try
            {
                if (File.Exists(ScenePath)) return;

                Scene active = SceneManager.GetActiveScene();
                if (!string.IsNullOrEmpty(active.path) || active.isDirty) return;

                EnsureFolders();
                EnsureUrpPipeline();
                EnsureScene();
                Debug.Log("[RailRush] Created the bootstrap scene on first run. Use RailRush > 1. Setup Project to also apply the Android build settings.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] First-run setup could not finish: " + e.Message);
            }
        }

        // ------------------------------------------------------------------
        // Folders and scene
        // ------------------------------------------------------------------

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder)) AssetDatabase.CreateFolder("Assets/_RailRush", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/_RailRush/Scenes")) AssetDatabase.CreateFolder("Assets/_RailRush", "Scenes");
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject bootstrap = new GameObject("GameBootstrap");
                bootstrap.AddComponent<GameBootstrap>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ------------------------------------------------------------------
        // URP pipeline asset (reflection so the project still compiles if the
        // package is missing - it then simply stays on the built-in pipeline)
        // ------------------------------------------------------------------

        static void EnsureUrpPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                AddAlwaysIncludedShaders();
                return;
            }

            Type pipelineType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            Type rendererDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");

            if (pipelineType == null || rendererDataType == null)
            {
                Debug.LogWarning("[RailRush] URP package not found. Install 'Universal RP' from Package Manager, then run RailRush > 1. Setup Project again. The game still runs on the built-in pipeline.");
                return;
            }

            try
            {
                RenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineAssetPath);

                if (pipeline == null)
                {
                    ScriptableObject rendererData = ScriptableObject.CreateInstance(rendererDataType);
                    rendererData.name = "RailRushRenderer";
                    AssetDatabase.CreateAsset(rendererData, RendererAssetPath);

                    // UniversalRenderPipelineAsset.Create(rendererData) - found by shape so
                    // this file never needs a compile-time reference to the URP assembly.
                    MethodInfo create = null;
                    MethodInfo[] candidates = pipelineType.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    for (int i = 0; i < candidates.Length; i++)
                    {
                        if (candidates[i].Name != "Create") continue;
                        if (candidates[i].GetParameters().Length != 1) continue;
                        create = candidates[i];
                        break;
                    }

                    if (create == null)
                    {
                        Debug.LogWarning("[RailRush] Could not create a URP asset automatically. Create one from Assets > Create > Rendering and assign it in Project Settings > Graphics.");
                        return;
                    }

                    pipeline = create.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                    if (pipeline == null) return;

                    pipeline.name = "RailRushURP";
                    AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
                }

                GraphicsSettings.defaultRenderPipeline = pipeline;

                int previousQuality = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                QualitySettings.SetQualityLevel(previousQuality, false);

                TunePipelineAsset(pipeline);
                AddAlwaysIncludedShaders();
                AssetDatabase.SaveAssets();
                Debug.Log("[RailRush] URP pipeline asset created and assigned.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] URP setup failed: " + e.Message + " The game falls back to the built-in pipeline.");
            }
        }

        static void TunePipelineAsset(RenderPipelineAsset pipeline)
        {
            try
            {
                SerializedObject so = new SerializedObject(pipeline);
                SetFloatIfPresent(so, "m_ShadowDistance", 70f);
                SetIntIfPresent(so, "m_ShadowCascadeCount", 2);
                SetIntIfPresent(so, "m_MSAA", 2);
                SetBoolIfPresent(so, "m_SupportsHDR", true);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            catch (Exception e)
            {
                Debug.Log("[RailRush] Pipeline asset kept at default quality settings: " + e.Message);
            }
        }

        static void SetFloatIfPresent(SerializedObject so, string propertyName, float value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null && property.propertyType == SerializedPropertyType.Float) property.floatValue = value;
        }

        static void SetIntIfPresent(SerializedObject so, string propertyName, int value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null && property.propertyType == SerializedPropertyType.Integer) property.intValue = value;
        }

        static void SetBoolIfPresent(SerializedObject so, string propertyName, bool value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null && property.propertyType == SerializedPropertyType.Boolean) property.boolValue = value;
        }

        /// <summary>Keeps runtime Shader.Find() working in an IL2CPP build.</summary>
        static void AddAlwaysIncludedShaders()
        {
            string[] shaderNames =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Simple Lit",
                "Skybox/Procedural",
                "Unlit/Color",
                "Standard"
            };

            try
            {
                UnityEngine.Object[] graphicsSettingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
                if (graphicsSettingsAssets == null || graphicsSettingsAssets.Length == 0) return;

                SerializedObject so = new SerializedObject(graphicsSettingsAssets[0]);
                SerializedProperty array = so.FindProperty("m_AlwaysIncludedShaders");
                if (array == null) return;

                for (int s = 0; s < shaderNames.Length; s++)
                {
                    Shader shader = Shader.Find(shaderNames[s]);
                    if (shader == null) continue;

                    bool present = false;
                    for (int i = 0; i < array.arraySize; i++)
                    {
                        if (array.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                        {
                            present = true;
                            break;
                        }
                    }
                    if (present) continue;

                    array.InsertArrayElementAtIndex(array.arraySize);
                    array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = shader;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] Could not update Always Included Shaders: " + e.Message);
            }
        }

        // ------------------------------------------------------------------
        // Android player settings
        // ------------------------------------------------------------------

        public static void ConfigureAndroidPlayer()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            ApplyAndroidPlayerSettings();
        }

        /// <summary>
        /// Writes the Android player settings without touching the active platform,
        /// so it is safe to call from a build preprocessor (which is how a headless
        /// Cloud Build gets IL2CPP, ARM64 and landscape without a local setup run).
        /// </summary>
        public static void ApplyAndroidPlayerSettings()
        {
            try
            {
                PlayerSettings.companyName = "TGK Studio";
                PlayerSettings.productName = "Rail Rush";
                PlayerSettings.colorSpace = ColorSpace.Linear;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tgkstudio.railrush");
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.Android.bundleVersionCode = 1;

                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                PlayerSettings.SetMobileMTRendering(BuildTargetGroup.Android, true);

                PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

                QualitySettings.shadowDistance = 70f;
                QualitySettings.shadowCascades = 2;

                AssetDatabase.SaveAssets();
                Debug.Log("[RailRush] Android player settings applied: IL2CPP, ARM64 only, landscape, GLES3, min API 24.");
            }
            catch (Exception e)
            {
                Debug.LogError("[RailRush] Could not apply every Android setting: " + e.Message + " Apply the rest by hand from Player Settings.");
            }
        }
    }
}
