using System;
using System.IO;
using Beatitude.Gameplay.Player;
using Beatitude.Infrastructure.Bootstrapper;
using Beatitude.Infrastructure.DI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using VContainer.Unity;
using CameraSettingsAsset = Beatitude.Gameplay.Camera.CameraSettings;
using IsometricCamera = Beatitude.Gameplay.Camera.IsometricCameraController;

namespace Beatitude.EditorTools
{
    /// <summary>
    /// One-shot, idempotent project bootstrap that creates the Unity-side content that cannot be
    /// authored as plain C#: URP pipeline asset, player/input settings, placeholder art,
    /// the Main scene with its VContainer lifetime-scope hierarchy, and Build Settings.
    /// </summary>
    /// <remarks>
    /// Run from the menu (<c>Beatitude/Setup/Run Project Setup</c>) or headless:
    /// <c>Unity -batchmode -projectPath . -executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.RunFromCommandLine -quit</c>.
    /// Commit everything it generates (Assets/_Project/Scenes, Assets/_Project/Settings,
    /// Assets/_Project/Art/Sprites, ProjectSettings/*).
    /// </remarks>
    [InitializeOnLoad]
    public static class BeatitudeProjectSetup
    {
        [MenuItem("Beatitude/Build/Development player for active mobile target")]
        public static void BuildDevelopmentPlayer()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.Android && target != BuildTarget.iOS)
                throw new BuildFailedException("Select Android or iOS before building a mobile player.");

            string folder = Path.Combine("Builds", target.ToString(), DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                if (target == BuildTarget.Android)
                {
                    EditorUserBuildSettings.buildAppBundle = false;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { MainScenePath },
                    target = target,
                    locationPathName = Path.Combine(folder, target == BuildTarget.Android ? "Beatitude.apk" : "Xcode"),
                    options = BuildOptions.Development
                });
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new BuildFailedException($"Beatitude development build failed. See {folder} and Editor.log.");
                Debug.Log($"Beatitude development player created in {folder}");
            }
            finally
            {
                if (target == BuildTarget.Android)
                {
                    EditorUserBuildSettings.buildAppBundle = previousBundle;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
                }
            }
        }

        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string SpritesFolder = "Assets/_Project/Art/Sprites";
        private const string UrpAssetPath = SettingsFolder + "/Beatitude_URP.asset";
        private const string UrpRendererPath = SettingsFolder + "/Beatitude_URP_Renderer.asset";
        private const string CameraSettingsPath = SettingsFolder + "/CameraSettings.asset";
        private const string OrbSpritePath = SpritesFolder + "/PlaceholderOrb.png";
        private const string ApplicationId = "com.hemu1808.beatitude";
        private const string PromptedKey = "Beatitude.ProjectSetup.Prompted";

        static BeatitudeProjectSetup()
        {
            if (Application.isBatchMode)
            {
#if UNITY_ANDROID
                // Only the Android AAB workflow supplies signing credentials. Leave local APKs alone.
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-beatitudeAndroidBundle") >= 0)
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    UnityEditor.Android.UserBuildSettings.DebugSymbols.level =
                        Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                    UnityEditor.Android.UserBuildSettings.DebugSymbols.format =
                        Unity.Android.Types.DebugSymbolFormat.IncludeInBundle | Unity.Android.Types.DebugSymbolFormat.Zip;
                }
#endif
                return;
            }

            EditorApplication.delayCall += PromptIfSceneMissing;
        }

        private static void PromptIfSceneMissing()
        {
            if (File.Exists(MainScenePath) || SessionState.GetBool(PromptedKey, false))
            {
                return;
            }

            SessionState.SetBool(PromptedKey, true);
            if (EditorUtility.DisplayDialog(
                    "Beatitude setup",
                    "The Main scene, URP asset and project settings have not been generated yet.\n\nRun the Beatitude project setup now?",
                    "Run setup",
                    "Later"))
            {
                Run();
            }
        }

        /// <summary>Entry point for <c>-executeMethod</c> in CI / batch mode.</summary>
        public static void RunFromCommandLine()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Runs every setup step. Safe to run repeatedly.</summary>
        [MenuItem("Beatitude/Setup/Run Project Setup")]
        public static void Run()
        {
            EnsureFolder(ScenesFolder);
            EnsureFolder(SettingsFolder);
            EnsureFolder(SpritesFolder);

            bool restartRequired = ConfigurePlayerSettings();
            ConfigureRenderPipeline();
            var cameraSettings = EnsureCameraSettings();
            var orbSprite = EnsureOrbSprite();
            BuildMainScene(cameraSettings, orbSprite);
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BeatitudeProjectSetup] Setup complete. Commit Assets/_Project/{Scenes,Settings,Art} and ProjectSettings/.");
            if (restartRequired && !Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Beatitude setup",
                    "Active Input Handling was switched to the new Input System. Restart the Unity Editor for it to take effect.",
                    "OK");
            }
        }

        private static bool ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "Beatitude";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ApplicationId);

            // Google Play requires 64-bit; IL2CPP is required for ARM64.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Gameplay uses UnityEngine.InputSystem sensors exclusively (0 = old, 1 = new, 2 = both).
            bool changed = false;
            var playerSettingsObjects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (playerSettingsObjects != null && playerSettingsObjects.Length > 0)
            {
                var serialized = new SerializedObject(playerSettingsObjects[0]);
                var handler = serialized.FindProperty("activeInputHandler");
                if (handler != null && handler.intValue != 1)
                {
                    handler.intValue = 1;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }

            return changed;
        }

        private static void ConfigureRenderPipeline()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                const string urpPackagePath = "Packages/com.unity.render-pipelines.universal";
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    urpPackagePath + "/Runtime/Data/PostProcessData.asset");
                ResourceReloader.TryReloadAllNullIn(rendererData, urpPackagePath);
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
                urp = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urp;

            int originalLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }

            QualitySettings.SetQualityLevel(originalLevel, false);
        }

        private static CameraSettingsAsset EnsureCameraSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CameraSettingsAsset>(CameraSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<CameraSettingsAsset>();
                AssetDatabase.CreateAsset(settings, CameraSettingsPath);
            }

            return settings;
        }

        private static Sprite EnsureOrbSprite()
        {
            if (!File.Exists(OrbSpritePath))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
                float radius = size * 0.5f - 1f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x, y), center);
                        float alpha = Mathf.Clamp01(radius - distance); // 1px anti-aliased edge
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                texture.Apply();
                File.WriteAllBytes(OrbSpritePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(OrbSpritePath, ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(OrbSpritePath) is TextureImporter importer &&
                importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 128f; // orb = 1 world unit = 1 maze cell
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(OrbSpritePath);
        }

        private static void BuildMainScene(CameraSettingsAsset cameraSettings, Sprite orbSprite)
        {
            if (File.Exists(MainScenePath))
            {
                Debug.Log($"[BeatitudeProjectSetup] {MainScenePath} already exists; leaving it untouched.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Root scope: application-wide services, state machine, MessagePipe brokers ---
            var bootstrapperGo = new GameObject("[GameBootstrapper]");
            var bootstrapper = bootstrapperGo.AddComponent<GameBootstrapper>();
            // Start in the Sanctuary menu.
            SetSerialized(bootstrapper, "_skipToGameplay", p => p.boolValue = false);

            var projectScopeGo = new GameObject("[ProjectLifetimeScope]");
            var projectScope = projectScopeGo.AddComponent<ProjectLifetimeScope>();
            // autoInjectGameObjects is protected in VContainer, so assign it through serialization.
            SetSerialized(projectScope, "autoInjectGameObjects", p =>
            {
                p.arraySize = 1;
                p.GetArrayElementAtIndex(0).objectReferenceValue = bootstrapperGo;
            });

            // --- Gameplay scope: renderer factory, level lifecycle, player, camera ---
            var gameplayScopeGo = new GameObject("[GameplayLifetimeScope]");
            var gameplayScope = gameplayScopeGo.AddComponent<GameplayLifetimeScope>();
            gameplayScope.parentReference = ParentReference.Create<ProjectLifetimeScope>();
            SetSerialized(gameplayScope, "_cameraSettings", p => p.objectReferenceValue = cameraSettings);

            // --- UI scope: screens + navigator ---
            var uiScopeGo = new GameObject("[UILifetimeScope]");
            var uiScope = uiScopeGo.AddComponent<UILifetimeScope>();
            uiScope.parentReference = ParentReference.Create<ProjectLifetimeScope>();
            var document = uiScopeGo.GetComponent<UIDocument>();
            document.panelSettings = Resources.Load<PanelSettings>("Sanctuary/Panel");
            document.visualTreeAsset = Resources.Load<VisualTreeAsset>("Sanctuary/Sanctuary");

            // --- Player orb ---
            var playerGo = new GameObject("Player");
            var orbRenderer = playerGo.AddComponent<SpriteRenderer>();
            orbRenderer.sprite = orbSprite;
            orbRenderer.sortingOrder = 10;
            var visuals = playerGo.AddComponent<PlayerVisuals>();
            SetSerialized(visuals, "_orbRenderer", p => p.objectReferenceValue = orbRenderer);
            playerGo.AddComponent<PlayerAnimator>();
            playerGo.AddComponent<PlayerController>();

            // --- Camera ---
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<UnityEngine.Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.96f, 0.93f, 0.89f, 1f); // pastel sand
            camera.transform.position = new Vector3(0f, 0f, -12f);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<UniversalAdditionalCameraData>();
            var isoCamera = cameraGo.AddComponent<IsometricCamera>();
            SetSerialized(isoCamera, "_settings", p => p.objectReferenceValue = cameraSettings);

            // --- Light (used by Mode3D mesh renderer) ---
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            if (!EditorSceneManager.SaveScene(scene, MainScenePath))
            {
                throw new InvalidOperationException($"Failed to save {MainScenePath}");
            }
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }

        private static void SetSerialized(UnityEngine.Object target, string propertyName, Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning($"[BeatitudeProjectSetup] {target.GetType().Name}.{propertyName} not found; skipping.");
                return;
            }

            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
