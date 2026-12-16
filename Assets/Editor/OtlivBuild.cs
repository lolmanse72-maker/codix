using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class OtlivBuild
{
    [MenuItem("Otliv/Validate desktop graphics")]
    public static void ValidateDesktop(){
        foreach(var target in new[]{BuildTarget.StandaloneWindows64,BuildTarget.StandaloneLinux64}){
            bool win=target==BuildTarget.StandaloneWindows64;
            var apis=PlayerSettings.GetGraphicsAPIs(target);
            if(PlayerSettings.GetUseDefaultGraphicsAPIs(target) || apis.Length!=2 ||
               DesktopGraphics.Match(apis[0],win)!=1 || DesktopGraphics.Match(apis[1],win)!=2 ||
               DesktopGraphics.Flag(1,win)!="-force-vulkan" ||
               DesktopGraphics.Flag(2,win)!=(win?"-force-d3d11":"-force-glcore"))
                throw new Exception("Invalid desktop graphics configuration for "+target);
            Debug.Log(target+" graphics validated: "+apis[0]+" / "+apis[1]);
        }
    }
    [MenuItem("Otliv/Validate project")]
    public static void Validate(){
        ValidateDesktop();
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Otliv.unity");
        if(!UnityEngine.Object.FindFirstObjectByType<Otliv>()) throw new Exception("Missing scene entry point");
        foreach(var sky in new[]{"sunrise_2k","overcast_2k"})
            if(!Resources.Load<Texture2D>(sky)) throw new Exception("Missing panorama: "+sky);
        foreach(var name in new[]{"Harbour","PortSky","Tide"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Shader error: "+name);
        }
        for(int i=0;i<3;i++){
            var data=JsonUtility.FromJson<PortWorld.Level>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,$"level{i}.json")));
            foreach(var surface in data.objects){
                var d=surface.detail;
                if(d==null)throw new Exception("Run Tools/finish.py first");
                if(d.high && !File.Exists(Path.Combine(Application.streamingAssetsPath,"h"+surface.mesh+".bin")))
                    throw new Exception("Missing HD model "+surface.mesh);
                foreach(string map in new[]{d.a,d.n,d.r})
                    if(!string.IsNullOrEmpty(map) && !File.Exists(Path.Combine(Application.streamingAssetsPath,map)))
                        throw new Exception("Missing texture "+map);
            }
            if(data.boxes.Length<1 || data.objects.Length<1 || data.targets.Length!=4) throw new Exception("Invalid chapter "+i);
        }
        Debug.Log("Otliv: entry point, shaders and chapter data validated.");
    }
    [MenuItem("Otliv/Build Windows x64")]
    public static void Windows(){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
            throw new Exception("Install Windows Build Support in Unity Hub.");
        PlayerSettings.bundleVersion="0.7.1";
        Directory.CreateDirectory("Builds/Windows");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Otliv.unity"},"Builds/Windows/Otliv.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed");
    }
}
