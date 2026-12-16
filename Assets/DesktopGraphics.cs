using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;

public static class DesktopGraphics
{
    const string Key="Otliv.GraphicsAPI";
    const string Trial="Otliv.GraphicsTrial";
    public static bool Windows => Application.platform==RuntimePlatform.WindowsPlayer || Application.platform==RuntimePlatform.WindowsEditor;
    public static bool Available => Windows || Application.platform==RuntimePlatform.LinuxPlayer || Application.platform==RuntimePlatform.LinuxEditor;
    public static string Alternative => Windows?"Direct3D 11":"OpenGL Core";
    public static string Name(int i)=>i==1?"Vulkan":i==2?Alternative:"Авто";
    public static int Saved => Mathf.Clamp(PlayerPrefs.GetInt(Key,0),0,2);
    public static string Notice="";
    public static int Current => Match(SystemInfo.graphicsDeviceType,Windows);
    public static int Match(GraphicsDeviceType api,bool windows){
        if(api==GraphicsDeviceType.Vulkan)return 1;
        return api==(windows?GraphicsDeviceType.Direct3D11:GraphicsDeviceType.OpenGLCore)?2:0;
    }
    public static string Flag(int mode,bool windows){
        if(mode==1)return "-force-vulkan";
        if(mode==2)return windows?"-force-d3d11":"-force-glcore";
        return "";
    }
    static void Store(int mode){
        PlayerPrefs.SetInt(Key,mode);
        PlayerPrefs.DeleteKey(Trial);
        PlayerPrefs.Save();
    }
    // An interrupted trial must never cause a relaunch loop.
    public static bool Restore(){
        if(!Available || Application.isEditor)return false;
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"-otliv-reset")>=0){Store(0);return false;}
        int trial=PlayerPrefs.GetInt(Trial,0);
        if(trial!=0){
            bool ok=Array.IndexOf(args,"-otliv-trial")>=0 && Current==trial;
            Store(ok?trial:0);
            Notice=ok?"Активирован "+Name(trial):"Запуск не подтверждён. Восстановлен режим «Авто».";
            return false;
        }
        if(Array.Exists(args,a=>a.StartsWith("-force-",StringComparison.OrdinalIgnoreCase)) ||
           Array.IndexOf(args,"-otliv-trial")>=0 || Saved==0 || Saved==Current)return false;
        return Apply(Saved,null);
    }
    public static bool Apply(int mode,Action save){
        if(Application.isEditor || !Available || mode<0 || mode>2)return false;
        if(mode==0 || mode==Current){
            Store(mode);
            Notice=mode==0?"При следующем запуске Unity выберет API автоматически.":"Выбор сохранён.";
            return false;
        }
        try{
            save?.Invoke();
            string executable=Path.GetFullPath(Environment.GetCommandLineArgs()[0]);
            if(!File.Exists(executable))throw new FileNotFoundException();
            PlayerPrefs.SetInt(Trial,mode);
            PlayerPrefs.Save();
            var info=new System.Diagnostics.ProcessStartInfo(executable,Flag(mode,Windows)+" -otliv-trial"){
                UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(executable)
            };
            using(var child=System.Diagnostics.Process.Start(info)){
                if(child==null)throw new InvalidOperationException();
            }
            Application.Quit();
            return true;
        }catch(Exception ex){
            Store(0);
            Notice="Перезапуск не удался. Включён режим «Авто».";
            Debug.LogWarning(ex.Message);
            return false;
        }
    }
}
