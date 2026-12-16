#if UNITY_STANDALONE_WIN
using UnityEngine;
using System.Collections.Generic;
public sealed partial class Otliv {
    DeckView deck;
    readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
    readonly AudioSource[] channels=new AudioSource[16];
    int channel,take,stepIndex;
    AudioClip Clip(string name){
        if(!sounds.TryGetValue(name,out var clip)){
            clip=Resources.Load<AudioClip>("PC/"+name);
            if(!clip)clip=Resources.Load<AudioClip>(name);
            sounds[name]=clip;
        }
        return clip;
    }
    void Sound(string name,float volume,Vector3? location=null,float duration=0){
        var clip=Clip(name);
        if(!clip)return;
        int i=channel++%channels.Length;
        var a=channels[i];
        if(!a){
            a=channels[i]=new GameObject("Port audio "+i).AddComponent<AudioSource>();
            a.transform.SetParent(transform);a.dopplerLevel=0;a.minDistance=4;a.maxDistance=48;
        }
        a.Stop();a.clip=clip;a.spatialBlend=location.HasValue?.84f:0;
        a.transform.position=location??eye.transform.position;
        a.pitch=duration>0?Mathf.Clamp(clip.length/duration,.75f,1.5f):UnityEngine.Random.Range(.955f,1.045f);
        a.volume=volume;a.Play();
    }
    void Cue(string id){
        switch(id){
            case "fire":Sound("shot_"+Gear.style+"_"+(take++%3),Gear.mode=="auto"?.47f:.69f);break;
            case "reload":Sound("reload_"+Gear.style,.66f,null,Gear.reload);break;
            case "step":Sound("walk"+(stepIndex++%6),.46f);break;
            case "switch":Sound("equip",.41f);break;
            case "pickup":Sound("crate_open",.45f);break;
            default:Sound(id,.57f);break;
        }
    }
    struct Trace {
        public Vector3 from,to;
        public float age;
        public LineRenderer line;
    }
    readonly Trace[] streaks=new Trace[12];
    Material rayMat;
    int trace;
    void Streak(Vector3 end){
        int i=trace++%streaks.Length;
        var line=streaks[i].line;
        if(!line){
            line=new GameObject("Short light trail").AddComponent<LineRenderer>();
            line.transform.SetParent(transform);
            if(!rayMat){
                rayMat=new Material(Resources.Load<Shader>("PC/Streak"));
                rayMat.color=new Color(1,.73f,.36f,.78f);
            }
            line.sharedMaterial=rayMat;line.positionCount=2;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
        }
        Vector3 screen=deck.Viewport;
        var start=eye.ViewportToWorldPoint(new Vector3(screen.x,screen.y,.8f));
        line.enabled=true;
        streaks[i]=new Trace{from=start,to=end,line=line};
        DrawStreak(i,0);
    }
    void DrawStreak(int i,float dt){
        var s=streaks[i];if(!s.line || !s.line.enabled)return;
        streaks[i].age+=dt;
        float t=streaks[i].age/.087f;
        if(t>=1){s.line.enabled=false;return;}
        var d=s.to-s.from;
        float length=d.magnitude;
        float head=Mathf.Min(length,1.2f+t*length*1.24f);
        s.line.startWidth=.015f*(1-t);s.line.endWidth=.027f*(1-t);
        s.line.SetPosition(0,s.from+d.normalized*Mathf.Max(0,head-1.18f));
        s.line.SetPosition(1,s.from+d.normalized*head);
    }
    System.Collections.IEnumerator FallSound(PortWorld level,Vector3 at){
        yield return new WaitForSeconds(.77f);
        if(level && level==world)Sound("fall"+(take%4),.82f,at);
    }
    void OnDestroy(){if(rayMat)Destroy(rayMat);}
}
#endif
