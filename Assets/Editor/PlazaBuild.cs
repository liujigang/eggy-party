using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Unity 编辑器和命令行的构建入口，负责准备场景、应用标识和各平台构建选项。</summary>
public static class PlazaBuild
{
    const string PathName="Assets/Plaza/CloudPlaza.unity";
    const string GameName="蛋仔派对";
    const string BundleId="com.ljg.eggyparty";

    /// <summary>仅在场景文件缺失时新建场景。每次构建前统一设置场景列表、应用信息、横屏方向和桌面窗口。</summary>
    [MenuItem(GameName+"/准备场景")]
    public static void Prepare()
    {
        if(!File.Exists(PathName))
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject(GameName).AddComponent<Plaza>();
            EditorSceneManager.SaveScene(scene,PathName);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PathName,true)};
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Bunny.png");
        if(icon) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon},IconKind.Any);
        PlayerSettings.companyName="CloudPier";
        PlayerSettings.productName=GameName;
        PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,BundleId);
        PlayerSettings.iOS.targetOSVersionString="15.0";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true;
        PlayerSettings.allowedAutorotateToLandscapeRight=true;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
    }

    /// <summary>使用准备好的广场场景构建到指定路径。构建失败时抛出异常，让命令行任务返回失败。</summary>
    static void Build(BuildTarget platform,string output,BuildOptions options=BuildOptions.None)
    {
        Directory.CreateDirectory("build");
        var report=BuildPipeline.BuildPlayer(new[]{PathName},output,platform,options);
        if(report.summary.result!=BuildResult.Succeeded)
            throw new Exception("Build failed: "+report.summary.result);
    }

    /// <summary>构建普通 macOS 应用，输出到 build 目录。</summary>
    public static void Mac()
    {
        Prepare();
        Build(BuildTarget.StandaloneOSX,"build/"+GameName+".app");
    }

    /// <summary>构建独立的 macOS 开发版，供带有 -plaza-test 参数的自动化测试使用。</summary>
    public static void MacTest()
    {
        Prepare();
        Build(BuildTarget.StandaloneOSX,"build/Test/"+GameName+".app",BuildOptions.Development);
    }

    /// <summary>构建 Android APK。默认使用 ARM64 和 IL2CPP，可通过环境变量切换架构或生成独立测试包。</summary>
    public static void Android()
    {
        Prepare();
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.Android.useCustomKeystore=false;
        // PLAZA_ARM64 设为 0 时改用 ARMv7 和 Mono，架构与脚本后端必须一起切换。
        bool arm64=Environment.GetEnvironmentVariable("PLAZA_ARM64")!="0";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,arm64?ScriptingImplementation.IL2CPP:ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures=arm64?AndroidArchitecture.ARM64:AndroidArchitecture.ARMv7;
        if(Environment.GetEnvironmentVariable("PLAZA_ANDROID_TEST")!="1")
        {
            Build(BuildTarget.Android,"build/"+GameName+".apk");
            return;
        }
        // PLAZA_ANDROID_TEST=1 时临时使用独立包名，允许测试版与普通版并存。即使构建失败也要恢复原设置。
        try
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,BundleId+".adaptive");
            PlayerSettings.productName=GameName+"·性能测试";
            Build(BuildTarget.Android,"build/"+GameName+"-adaptive.apk");
        }
        finally
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,BundleId);
            PlayerSettings.productName=GameName;
        }
    }

    /// <summary>导出用于后续签名和编译的 iOS 工程到 build/iOS。</summary>
    public static void IOS()
    {
        Prepare();
        Build(BuildTarget.iOS,"build/iOS");
    }
}
