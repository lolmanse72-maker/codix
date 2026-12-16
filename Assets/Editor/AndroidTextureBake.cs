using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

internal static class AndroidTextureBake
{
    const string AssetRoot="Assets/StreamingAssets";
    const string MobileRoot=AssetRoot+"/android-mats";
    const string Stamp=MobileRoot+"/generated-v1.txt";
    const int MaxSide=1024;

    internal static void Prepare(){
        if(File.Exists(Stamp))return;
        Directory.CreateDirectory(MobileRoot);
        var names=new HashSet<string>(StringComparer.Ordinal);
        for(int chapter=0;chapter<3;chapter++){
            string path=Path.Combine(AssetRoot,$"level{chapter}.json");
            var level=JsonUtility.FromJson<PortWorld.Level>(File.ReadAllText(path));
            foreach(var s in level.objects){
                if(s.detail.water)continue;
                var name=s.detail.a;
                if(string.IsNullOrEmpty(name)&&s.tex>=0)name=$"t{s.tex}.png";
                if(!string.IsNullOrEmpty(name))names.Add(name);
            }
        }
        int resized=0;
        foreach(var name in names){
            if(Path.GetFileName(name)!=name)throw new BuildFailedException("Invalid texture name: "+name);
            var input=new Texture2D(2,2,TextureFormat.RGBA32,false);
            Texture2D output=null;
            try {
                if(!input.LoadImage(File.ReadAllBytes(Path.Combine(AssetRoot,name))))
                    throw new BuildFailedException("Cannot decode texture: "+name);
                int w=input.width,h=input.height, side=Math.Max(w,h);
                if(side<=MaxSide)continue;
                int nw=Math.Max(1,(int)Math.Round((double)w*MaxSide/side)),
                    nh=Math.Max(1,(int)Math.Round((double)h*MaxSide/side));
                var original=input.GetPixels32();
                var scaled=new Color32[nw*nh];
                for(int y=0;y<nh;y++)
                    for(int x=0;x<nw;x++){
                        int y0=y*h/nh,y1=(y+1)*h/nh,x0=x*w/nw,x1=(x+1)*w/nw;
                        int r=0,g=0,b=0,a=0,samples=(x1-x0)*(y1-y0);
                        for(int sy=y0;sy<y1;sy++)for(int sx=x0;sx<x1;sx++){
                            var pixel=original[sy*w+sx];r+=pixel.r;g+=pixel.g;b+=pixel.b;a+=pixel.a;
                        }
                        scaled[y*nw+x]=new Color32((byte)(r/samples),(byte)(g/samples),(byte)(b/samples),(byte)(a/samples));
                    }
                output=new Texture2D(nw,nh,TextureFormat.RGBA32,false);
                output.SetPixels32(scaled);
                output.Apply(false);
                bool jpeg=name.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".jpeg",StringComparison.OrdinalIgnoreCase);
                var data=jpeg?output.EncodeToJPG(88):output.EncodeToPNG();
                if(data==null || data.Length==0)throw new BuildFailedException("Cannot encode mobile texture: "+name);
                File.WriteAllBytes(Path.Combine(MobileRoot,name),data);
                resized++;
            } finally {
                UnityEngine.Object.DestroyImmediate(input);
                if(output) UnityEngine.Object.DestroyImmediate(output);
            }
        }
        if(resized==0)throw new BuildFailedException("Expected source texture maps were not found.");
        File.WriteAllText(Stamp,resized.ToString());
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("Prepared Android textures: "+resized);
    }
}
