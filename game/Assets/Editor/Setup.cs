// Project settings by code. Run through tools/unity.ps1 -Task Setup. Both methods can run again without harm.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

public static class Setup
{
    public const string MainScene = "Assets/Main.unity";
    const string PipelinePath = "Assets/Settings/Pipeline.asset", RendererPath = "Assets/Settings/Renderer.asset";

    static readonly string[] Features =
    {
        "com.unity.openxr.feature.input.oculustouch",
        "com.unity.openxr.feature.input.metaquestplus",
        "com.unity.openxr.feature.input.handtrackingsubsystem",
        "com.unity.openxr.feature.input.handinteraction",
        "com.unity.openxr.feature.input.metahandtrackingaim"
    };

    public static void Run()
    {
        try
        {
            Player();
            Pipeline();
            OpenXr();
            Scene();
            AssetDatabase.SaveAssets();
            Debug.Log("CM SETUP DONE");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("CM SETUP FAILED " + e); EditorApplication.Exit(4); }
    }

    /// TextMeshPro base files. The import ends later than this call, so Unity must not get -quit.
    public static void Text()
    {
        if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) { Debug.Log("CM TEXT DONE (was there)"); EditorApplication.Exit(0); return; }
        AssetDatabase.importPackageCompleted += name => { AssetDatabase.SaveAssets(); Debug.Log("CM TEXT DONE " + name); EditorApplication.Exit(0); };
        AssetDatabase.importPackageFailed += (name, error) => { Debug.LogError("CM TEXT FAILED " + error); EditorApplication.Exit(4); };
        string package = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        if (!File.Exists(package)) { Debug.LogError("CM TEXT FAILED no file " + package); EditorApplication.Exit(4); return; }
#pragma warning disable CS0618   // this call is the one that was tested in batchmode
        AssetDatabase.ImportPackage(package, false);
#pragma warning restore CS0618
    }

    static void Player()
    {
        PlayerSettings.companyName = "Conditions Met";
        PlayerSettings.productName = "Conditions Met";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "game.conditionsmet");
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;

        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        settings.FindProperty("activeInputHandler").intValue = 1;   // new input system; valid after a restart of Unity
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Pipeline()
    {
        Folder("Assets", "Settings");
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
            ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
        }
        renderer.renderingMode = RenderingMode.ForwardPlus;
        EditorUtility.SetDirty(renderer);

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        pipeline.msaaSampleCount = 4;
        pipeline.supportsHDR = false;               // no full-screen effects, see DESIGN.md 14
        pipeline.supportsCameraDepthTexture = false;
        pipeline.supportsCameraOpaqueTexture = false;
        pipeline.renderScale = 1;
        pipeline.shadowDistance = 250;
        pipeline.shadowCascadeCount = 2;
        pipeline.useSRPBatcher = true;
        // These have no public setter. The lamp of the bedroom throws a shadow, and the sun has soft edges (DESIGN.md 14).
        var asset = new SerializedObject(pipeline);
        asset.FindProperty("m_SoftShadowsSupported").boolValue = true;
        asset.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
        asset.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
        asset.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;     // six sides of 1024 for one lamp
        asset.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);

        GraphicsSettings.defaultRenderPipeline = pipeline;
        // Fog is switched on by code and the one scene has none, so Unity would leave the fog shaders out of the build.
        var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        graphics.FindProperty("m_FogStripping").intValue = 1;         // custom: keep what follows
        graphics.FindProperty("m_FogKeepLinear").boolValue = true;
        graphics.FindProperty("m_FogKeepExp").boolValue = true;
        graphics.FindProperty("m_FogKeepExp2").boolValue = true;
        graphics.FindProperty("m_InstancingStripping").intValue = 2;  // keep all
        graphics.ApplyModifiedPropertiesWithoutUndo();
        int level = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = null;  // all levels use the default above
            QualitySettings.vSyncCount = 0;
        }
        QualitySettings.SetQualityLevel(level, false);
    }

    static void OpenXr()
    {
        const BuildTargetGroup group = BuildTargetGroup.Standalone;
        Folder("Assets", "XR");
        Folder("Assets/XR", "Settings");
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget per))
        {
            per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, per, true);
        }
        if (!per.HasSettingsForBuildTarget(group)) per.CreateDefaultSettingsForBuildTarget(group);
        if (!per.HasManagerSettingsForBuildTarget(group)) per.CreateDefaultManagerSettingsForBuildTarget(group);

        // The package makes its settings file only through this hidden method. Without the file a build fails.
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings")).First(t => t != null);
        type.GetMethod("GetOrCreateInstance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        var manager = per.ManagerSettingsForBuildTarget(group);
        if (!XRPackageMetadataStore.IsLoaderAssigned("UnityEngine.XR.OpenXR.OpenXRLoader", group)
            && !XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group))
            throw new Exception("The OpenXR loader could not be assigned");

        // The game starts OpenXR itself (DESIGN.md 15.5), so tests and flat mode never start the headset software.
        var general = per.SettingsForBuildTarget(group);
        general.InitManagerOnStart = false;
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(per);

        FeatureHelpers.RefreshFeatures(group);
        foreach (string id in Features)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
            if (feature == null) throw new Exception("Missing OpenXR feature " + id);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        openXr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        EditorUtility.SetDirty(openXr);
    }

    static void Scene()
    {
        if (!File.Exists(MainScene))
        {
            // By name, so this file does not depend on CM.App.
            var app = Type.GetType("CM.App.GameApp, CM.App") ?? throw new Exception("CM.App.GameApp not found");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameApp").AddComponent(app);
            if (!EditorSceneManager.SaveScene(scene, MainScene)) throw new Exception("Main scene was not saved");
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
    }

    static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
