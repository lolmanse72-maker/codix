#if UNITY_STANDALONE_WIN
using UnityEngine;
using System.IO;
using System.Collections.Generic;

// PC-only presentation. Local coordinates are from the original artist's GLBs.
public sealed class DeckView : MonoBehaviour {
    const int Layer=28;
    static readonly Dictionary<string,string> surfaces=new Dictionary<string,string>{
        {"Forging","phosphate"},{"Guide","brushed"},{"Edge","brushed"},{"Anodized","coated"},
        {"Polymer","polymer"},{"Paint","phosphate"},{"Timber","timber"},{"Glove","leather"},
        {"GlovePad","rubber"},{"RainFabric05","sleeve052"},{"HumanSkin","skin05"},
        {"SleeveCuff","sleeve05"},{"Sling","canvas"},{"RainShell","canvas"}};
    readonly Dictionary<string,Texture2D> maps=new Dictionary<string,Texture2D>();
    readonly List<Object> modelObjects=new List<Object>();
    Camera overlay,main;
    Transform pivot,slide,insert,hand;
    string family;
    int optic;
    float lift,tip,phase,draw,zoom,kick,flash;
    public float Ads=>Mathf.SmoothStep(0,1,zoom);
    public int Optic=>optic;
    public Vector3 Viewport=>overlay.WorldToViewportPoint(End);
    public Vector3 End=>pivot.TransformPoint(0,.052f,tip);
    static string FileAt(string name)=>Path.Combine(PortFiles.Root,"Desktop",name);
    public void Setup(Camera eye){
        main=eye;main.cullingMask&=~(1<<Layer);
        overlay=new GameObject("First person").AddComponent<Camera>();
        overlay.transform.SetParent(main.transform,false);
        overlay.depth=main.depth+1;overlay.cullingMask=1<<Layer;
        overlay.clearFlags=CameraClearFlags.Depth;overlay.nearClipPlane=.028f;
        overlay.farClipPlane=3;overlay.fieldOfView=62;
        overlay.useOcclusionCulling=false;
    }
    void ClearModel(){
        if(pivot){pivot.gameObject.SetActive(false);Destroy(pivot.gameObject);}
        foreach(var item in modelObjects)Destroy(item);
        modelObjects.Clear();
    }
    void OnDestroy(){
        ClearModel();
        foreach(var m in maps.Values)Destroy(m);
        if(overlay)Destroy(overlay.gameObject);
    }
    Transform Part(string name){
        var t=new GameObject(name).transform;t.SetParent(pivot,false);return t;
    }
    static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    void Load(string style){
        ClearModel();family=style;draw=1;zoom=kick=0;
        pivot=new GameObject(style).transform;pivot.SetParent(overlay.transform,false);
        slide=Part("Action");insert=Part("Insert");hand=Part("Support");
        using(var r=new BinaryReader(File.OpenRead(FileAt(style+".bin")))){
            lift=r.ReadSingle();tip=r.ReadSingle();optic=r.ReadByte();
            while(r.BaseStream.Position<r.BaseStream.Length){
                string part=r.ReadString(),key=r.ReadString();
                var color=Read(r);
                int count=r.ReadInt32(),size=r.ReadInt32();
                var verts=new Vector3[count];var norms=new Vector3[count];var uv=new Vector2[count];
                for(int i=0;i<count;i++){verts[i]=Read(r);norms[i]=Read(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                var tri=new int[size];for(int i=0;i<size;i++)tri[i]=r.ReadInt32();
                var mesh=new Mesh{name=key,vertices=verts,normals=norms,uv=uv,triangles=tri};
                var mat=new Material(Resources.Load<Shader>("PC/Deck"));
                modelObjects.Add(mesh);modelObjects.Add(mat);
                if(surfaces.TryGetValue(key,out string map)){
                    if(!maps.TryGetValue(map,out var tex)){
                        tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(FileAt(map+"_color.jpg")),true);
                        tex.anisoLevel=4;maps.Add(map,tex);
                    }
                    mat.mainTexture=tex;
                }else mat.color=new Color(color.x,color.y,color.z);
                bool soft=key=="HumanSkin" || key.Contains("Rain") || key.Contains("Glove");
                mat.SetFloat("_Gloss",soft?.075f:.5f);
                var obj=new GameObject(key);obj.layer=Layer;
                obj.transform.SetParent(part=="MotionModel"?slide:part=="AmmoObjectModel"?insert:part=="SupportHandModel"?hand:pivot,false);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
    public void Pose(string style,bool aim,float pace,float reload,float dt){
        if(style!=family)Load(style);
        draw=Mathf.Max(0,draw-3.6f*dt);
        zoom=Mathf.MoveTowards(zoom,aim && reload<=0 && draw<=0?1:0,dt*(optic==2?3.7f:5.2f));
        phase+=dt*(3+pace*7);
        kick=Mathf.Max(0,kick-dt*6.4f);flash=Mathf.Max(0,flash-dt*22);
        float a=Ads,h=1-a,s=Mathf.Sin(reload*Mathf.PI),k=kick*kick;
        var sway=new Vector3(Mathf.Cos(phase)*.009f,Mathf.Sin(phase*2)*.006f,0)*pace*h;
        var hip=new Vector3(.174f,-.196f,.47f);
        pivot.localPosition=Vector3.Lerp(hip,new Vector3(0,-lift,optic==2?.205f:.35f),a)+sway+
            new Vector3(.04f*s,-.24f*draw-.105f*s+.019f*k,-.058f*k-.09f*s);
        pivot.localRotation=Quaternion.Euler(15*draw-6*k+12*s,-5*h-19*s,-4*h+24*s+1.7f*k);
        slide.localPosition=Vector3.back*(k*.035f);
        insert.localPosition=Vector3.down*(s*s*.17f);
        hand.localPosition=new Vector3(0,-.14f*s,-.06f*s);
    }
    public void Pulse(){
        if(!pivot)return;
        float delta=1-kick*kick;
        pivot.localPosition+=new Vector3(0,.019f,-.058f)*delta;
        pivot.localRotation*=Quaternion.Euler(-6*delta,0,1.7f*delta);
        slide.localPosition=Vector3.back*.035f;
        kick=flash=1;
    }
    void LateUpdate(){
        if(!pivot)return;
        pivot.gameObject.SetActive(visible);
        overlay.enabled=visible;
        if(flash>0 && visible){
            var screen=overlay.WorldToScreenPoint(End);
            flarePos=new Vector2(screen.x,Screen.height-screen.y);
        }
    }
    public bool visible;
    Vector2 flarePos;
    Texture2D glow;
    public void Draw(float scale,float width){
        if(!visible)return;
        float x=width/2,y=360;
        if(flash>0){
            if(!glow){
                glow=new Texture2D(64,64);
                for(int j=0;j<64;j++)for(int i=0;i<64;i++){
                    float d=Vector2.Distance(new Vector2(i,j),new Vector2(31.5f,31.5f))/32;
                    glow.SetPixel(i,j,new Color(1,.72f,.32f,Mathf.Pow(Mathf.Max(0,1-d),3)));
                }
                glow.Apply();modelObjects.Add(glow);
            }
            GUI.color=new Color(1,1,1,flash);
            GUI.DrawTexture(new Rect(flarePos.x/scale-84,y+(flarePos.y-Screen.height*.5f)/scale-84,168,168),glow);
        }
        GUI.color=new Color(1,1,1,1-Ads);
        GUI.DrawTexture(new Rect(x-2,y-2,4,4),Texture2D.whiteTexture);
        if(optic==1){
            GUI.color=new Color(1,.14f,.03f,Ads);
            GUI.DrawTexture(new Rect(x-2,y-2,4,4),Texture2D.whiteTexture);
        }else if(optic==2){
            GUI.color=new Color(.02f,.02f,.02f,Ads);
            GUI.DrawTexture(new Rect(x-96,y-.75f,192,1.5f),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-.75f,y-96,1.5f,192),Texture2D.whiteTexture);
        }
        GUI.color=Color.white;
    }
}
#endif
