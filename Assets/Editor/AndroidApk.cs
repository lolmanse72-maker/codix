using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidApk {
    [MenuItem("Otliv/Build Android ARM64")]
    public static void Build(){
        var android=NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android,"com.lolmanse72.otliv");
        PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCodeGeneration(android,Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
        PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.bundleVersion="0.7.0";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.Android.useCustomKeystore=false;
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        Directory.CreateDirectory("Builds");
        var r=BuildPipeline.BuildPlayer(new[]{"Assets/Otliv.unity"},"Builds/Otliv.apk",BuildTarget.Android,BuildOptions.None);
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception("APK build failed");
    }
}
