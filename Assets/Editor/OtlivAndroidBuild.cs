using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class OtlivAndroidBuild
{
    // Unity Build Automation: Advanced settings -> Pre-export method.
    public static void ConfigureAndroid(){
        AndroidTextureBake.Prepare();
        EditorUserBuildSettings.buildAppBundle=false;
        PlayerSettings.Android.splitApplicationBinary=false;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.otliv.lastferry");
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
    }

    [MenuItem("Otliv/Build Android APK (ARM64)")]
    public static void Build(){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            throw new BuildFailedException("Install Android Build Support, SDK & NDK Tools and OpenJDK for 6000.3.30f1.");
        ConfigureAndroid();
        PlayerSettings.Android.useCustomKeystore=false;

        const string apk="Builds/Android/Otliv-Play01-arm64.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(apk));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Otliv.unity"}, locationPathName=apk, target=BuildTarget.Android,
            options=BuildOptions.None
        });
        if(report.summary.result!=BuildResult.Succeeded||!File.Exists(apk))
            throw new BuildFailedException("Android build failed: "+report.summary.result);
        Debug.Log("APK: "+apk);
    }
}
