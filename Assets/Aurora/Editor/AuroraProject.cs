using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Aurora.Editor
{
    internal static class AuroraProject
    {
        const string Flight = "Assets/Aurora/Scenes/AuroraFlight.unity";
        const string Station = "Assets/Aurora/Scenes/AuroraStation.unity";
        static readonly string[] WindowsScenes = {Flight, Station};

        [MenuItem("Aurora/Prepare project")]
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Aurora/Scenes");
            Directory.CreateDirectory("Assets/Aurora/Settings");
            EnsureScene<AuroraFlight>(Flight, "Aurora / Futurift Flight");
            EnsureScene<AuroraStation>(Station, "Aurora / The Last Signal");
            EditorBuildSettings.scenes = WindowsScenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();

            PlayerSettings.companyName = "Aurora Studio";
            PlayerSettings.productName = "Aurora Beacon";
            PlayerSettings.bundleVersion = "1.2.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "ru.aurora.beacon");
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] {GraphicsDeviceType.Direct3D11});
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            var project = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (project)
            {
                var serialized = new SerializedObject(project);
                var input = serialized.FindProperty("activeInputHandler");
                if (input != null) input.intValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            ConfigureXr(BuildTargetGroup.Standalone, "OpenXRCompositionLayersFeature", "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile",
                "ValveIndexControllerProfile", "HTCViveControllerProfile", "MicrosoftMotionControllerProfile");
            const string palettePath = "Assets/Aurora/Resources/Aurora/Pulse Palette.asset";
            if (!File.Exists(palettePath)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PulsePalette>(), palettePath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Flight);
            Debug.Log("AURORA PROJECT READY");
        }

        static void ConfigureXr(BuildTargetGroup target, params string[] featureNames)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget settings))
            {
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, "Assets/Aurora/Settings/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            }
            if (!settings.HasSettingsForBuildTarget(target)) settings.CreateDefaultSettingsForBuildTarget(target);
            if (!settings.HasManagerSettingsForBuildTarget(target)) settings.CreateDefaultManagerSettingsForBuildTarget(target);
            var general = settings.SettingsForBuildTarget(target);
            var manager = settings.ManagerSettingsForBuildTarget(target);
            if (!XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, target) &&
                !manager.activeLoaders.Any(loader => loader is OpenXRLoader))
                throw new BuildFailedException($"OpenXR loader unavailable for {target}");
            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(settings);

            FeatureHelpers.RefreshFeatures(target);
            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            openXr.renderMode = OpenXRSettings.RenderMode.MultiPass;
            foreach (var featureName in featureNames)
            {
                var feature = openXr.GetFeatures().FirstOrDefault(item => item.GetType().Name == featureName);
                if (!feature) throw new BuildFailedException($"Feature unavailable for {target}: {featureName}");
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
            EditorUtility.SetDirty(openXr);
        }

        static void EnsureScene<T>(string path, string name) where T : MonoBehaviour
        {
            if (File.Exists(path)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            new GameObject(name).AddComponent<T>();
            EditorSceneManager.SaveScene(scene, path);
        }

        public static void CheckAndBuildWindows()
        {
            Prepare();
            AuroraChecks.Run();
            BuildWindows();
        }

        [MenuItem("Aurora/Build Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, WindowsScenes, "Builds/Futurift v2/AuroraBeacon.exe");
        }

        static void Build(BuildTarget target, string[] scenes, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target}: {result.summary.result}, errors {result.summary.totalErrors}");
            Debug.Log($"AURORA BUILD SUCCESS {target} {result.summary.totalSize} bytes: {path}");
        }
    }
}








