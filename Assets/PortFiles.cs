using UnityEngine;
using System.IO;
using System.IO.Compression;

public static class PortFiles {
    public static string Root { get; private set; }
    public static void Prepare(){
        Root=Application.streamingAssetsPath;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Single APK, flat StreamingAssets. Keep the existing binary readers off jar: URLs.
        Root=Path.Combine(Application.persistentDataPath,"PortData");
        string version=Path.Combine(Root,".complete");
        if(File.Exists(version) && File.ReadAllText(version)==Application.buildGUID)return;
        Directory.CreateDirectory(Root);
        File.Delete(version);
        using(var source=File.OpenRead(Application.dataPath))
        using(var zip=new ZipArchive(source,ZipArchiveMode.Read)){
            foreach(var e in zip.Entries){
                if(e.Name.Length==0 || e.FullName!="assets/"+e.Name || e.Name==".." || e.Name==".")continue;
                string ext=Path.GetExtension(e.Name).ToLowerInvariant();
                if(ext!=".bin" && ext!=".json" && ext!=".png" && ext!=".jpg" && ext!=".jpeg")continue;
                using(var input=e.Open())
                using(var output=File.Create(Path.Combine(Root,e.Name)))input.CopyTo(output);
            }
        }
        if(!File.Exists(Path.Combine(Root,"story.json")))throw new InvalidDataException("Missing story.json in APK");
        File.WriteAllText(version,Application.buildGUID);
#endif
    }
}
