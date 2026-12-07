#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OfflineBR.EditorTools
{
    /// <summary>
    /// Headless CI Build Script invoked by GitHub Actions (game-ci/unity-builder@v4)
    /// to auto-generate the OfflineIsland scene, configure iOS IL2CPP ARM64 PlayerSettings,
    /// and export the Xcode project ready for unsigned IPA packaging on macOS.
    /// </summary>
    public static class OfflineBRBuildScript
    {
        public static void BuildiOS()
        {
            Debug.Log("[OfflineBRBuildScript] Starting headless iOS Xcode export...");

            // 1. Switch active target to iOS and ensure scene exists cleanly
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            string scenePath = "Assets/Scenes/OfflineIsland.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("OfflineBR_Bootstrap");
            boot.AddComponent<AutoSceneBootstrap>();
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            // 2. Configure iOS PlayerSettings (ARM64, IL2CPP, Landscape, Unsigned CI-safe)
            PlayerSettings.companyName = "OfflineBR";
            PlayerSettings.productName = "OfflineBR";
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.iOS.buildNumber = "2";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.offlinebr.island");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1); // 1 = ARM64
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.stripEngineCode = false; // Keep Standard shader + CreatePrimitive + AudioClip intact

            // Ensure Standard & Unlit/Color shaders are always included on iOS
            EnsureAlwaysIncludedShaders();

            // 3. Resolve output path from GameCI -customBuildPath argument
            string buildPath = GetArg("-customBuildPath");
            if (string.IsNullOrEmpty(buildPath))
                buildPath = Path.Combine("build", "iOS", "OfflineBR");

            Directory.CreateDirectory(buildPath);
            Debug.Log("[OfflineBRBuildScript] Exporting iOS Xcode project to: " + buildPath);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = buildPath,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("[OfflineBRBuildScript] iOS build failed: " + report.summary.result + " (errors=" + report.summary.totalErrors + ")");
            }

            Debug.Log("[OfflineBRBuildScript] iOS Xcode export SUCCEEDED! Output size: " + report.summary.totalSize + " bytes.");
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            var graphicsObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsObj == null || graphicsObj.Length == 0) return;

            var so = new SerializedObject(graphicsObj[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            // Include lightweight mobile shaders (avoids Standard shader 30,000+ variant CI explosion!)
            string[] required = { "Mobile/Diffuse", "Legacy Shaders/Transparent/Diffuse", "Unlit/Color", "Sprites/Default" };
            foreach (string shaderName in required)
            {
                Shader sh = Shader.Find(shaderName);
                if (sh == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == sh) { exists = true; break; }
                }
                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }
    }
}
#endif
