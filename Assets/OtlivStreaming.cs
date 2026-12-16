using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// The Android build is a single APK: Unity places StreamingAssets under assets/.
internal sealed class PackagedFiles : IDisposable
{
    readonly FileStream file;
    readonly ZipArchive zip;
    readonly string prefix;
    internal PackagedFiles(string path,string prefix="assets/"){
        this.prefix=prefix;
        file=File.OpenRead(path);
        try { zip=new ZipArchive(file,ZipArchiveMode.Read); }
        catch { file.Dispose(); throw; }
    }
    internal bool Has(string name)=>zip.GetEntry(prefix+name)!=null;
    internal Stream Open(string name){
        var member=zip.GetEntry(prefix+name);
        if(member==null)throw new FileNotFoundException("Missing packaged game asset",name);
        return member.Open();
    }
    public void Dispose()=>zip.Dispose();
}

internal static class OtlivStreaming
{
    static PackagedFiles apk;
    static PackagedFiles Apk {
        get {
            if(apk!=null)return apk;
            const string start="jar:";
            var url=Application.streamingAssetsPath;
            int divider=url.IndexOf("!/",StringComparison.Ordinal);
            if(!url.StartsWith(start,StringComparison.Ordinal)||divider<0)
                throw new IOException("Unexpected Android StreamingAssets path.");
            var package=new Uri(url.Substring(start.Length,divider-start.Length));
            if(!package.IsFile)throw new IOException("Expected a local APK.");
            apk=new PackagedFiles(package.LocalPath,url.Substring(divider+2).TrimEnd('/')+"/");
            Application.quitting+=Close;
            return apk;
        }
    }
    static void Close(){apk?.Dispose();apk=null;Application.quitting-=Close;}
    static string Disk(string name)=>Path.Combine(Application.streamingAssetsPath,name);
    internal static bool Has(string name)=>Application.platform==RuntimePlatform.Android?Apk.Has(name):File.Exists(Disk(name));
    internal static Stream Open(string name)=>Application.platform==RuntimePlatform.Android?Apk.Open(name):File.OpenRead(Disk(name));
    internal static byte[] Bytes(string name){
        if(Application.platform!=RuntimePlatform.Android)return File.ReadAllBytes(Disk(name));
        using(var source=Open(name))
        using(var buffer=new MemoryStream()){source.CopyTo(buffer);return buffer.ToArray();}
    }
    internal static string Text(string name){using(var r=new StreamReader(Open(name)))return r.ReadToEnd();}
}
