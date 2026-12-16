using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class PortWorld : MonoBehaviour
{
    [Serializable] public struct PoseData {
        public Vector3 p,x,y,z;
        public Matrix4x4 Matrix => new Matrix4x4(x,y,z,new Vector4(p.x,p.y,p.z,1));
    }
    [Serializable] public class Detail {
        public string a,n,r;
        public float metal,rough;
        public bool high,world,water,flora,decal,packed;
    }
    [Serializable] public class Surface {
        public Detail detail;
        public int mesh,tex,enemy,motion;
        public float[] color,uv;
        public PoseData[] instances;
    }
    [Serializable] public class Sign {public string text; public PoseData t; public float size;}
    [Serializable] public class Note {public string title,note; public Vector3 p;}
    [Serializable] public class Item { public Vector3 p; public string kind; }
    [Serializable] public class Level {
        public Vector3[] crates;
        public Item[] items;
        public int[] gates,ferry;
        public Vector3 spawn;
        public float yaw;
        public string goal;
        public Vector3[] targets,enemies;
        public Surface[] objects;
        public PoseData[] boxes;
        public Sign[] labels;
        public Note[] notes;
    }
    sealed class Batch {
        public int enemy,motion; public Mesh mesh,nearMesh;
        public Material mat;
        public Matrix4x4[] matrices;
    }
    readonly List<Batch> batches=new List<Batch>();
    readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
    readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
    readonly List<Material> materials=new List<Material>();
    public Level level;
    public Journey state;
    public Transform view;
    public bool firstPerson;
    public Vector3[] actors;
    readonly Dictionary<int,HarbourActor> cast=new Dictionary<int,HarbourActor>();
    readonly HarbourActor.Motion[] motions=new HarbourActor.Motion[3];
    public bool running;
    public void Strike(int index){cast[index].Strike();}
#if UNITY_STANDALONE_WIN
    public void Fall(int index,float height,Vector3 dir){if(cast.TryGetValue(index,out var actor))actor.Fall(height,dir);}
#endif
    public float recoil;
    float routeOpen,lowerOpen;
    readonly List<BoxCollider> boxes=new List<BoxCollider>();
    public void Refresh(){
        foreach(int i in level.gates) boxes[i].enabled=!state.opened;
        foreach(int i in level.ferry) boxes[i].enabled=state.branch!=0;
    }
    static string PathFor(string file) => Path.Combine(PortFiles.Root,file);

    static Vector3[] Vectors(BinaryReader r) {
        var a=new Vector3[r.ReadInt32()/12];
        for(int i=0;i<a.Length;i++) a[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
        return a;
    }
    Mesh ReadMesh(int id,bool high=false) {
        int key=high?~id:id;
        if(meshes.TryGetValue(key,out var existing)) return existing;
        using(var r=new BinaryReader(File.OpenRead(PathFor((high?"h":"m")+id+".bin")))){
            var verts=Vectors(r);
            var normals=Vectors(r);
            var uv=new Vector2[r.ReadInt32()/8];
            for(int i=0;i<uv.Length;i++) uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
            int count=r.ReadInt32()/4;
            var indices=new int[count==0?verts.Length:count];
            for(int i=0;i<indices.Length;i++) indices[i]=count==0?i:r.ReadInt32();
            var m=new Mesh {name=$"Port {id}",indexFormat=IndexFormat.UInt32};
            m.vertices=verts;
            if(uv.Length==verts.Length) m.uv=uv;
            m.triangles=indices;
            if(normals.Length==verts.Length) m.normals=normals;
            else m.RecalculateNormals();
            m.RecalculateBounds();
            string path=PathFor($"v{id}.bin");
            if(!high && File.Exists(path)){
                var bytes=File.ReadAllBytes(path);
                var colors=new Color32[verts.Length];
                for(int i=0;i<verts.Length;i++)colors[i]=new Color32(bytes[i*4],bytes[i*4+1],bytes[i*4+2],bytes[i*4+3]);
                m.colors32=colors;
            }
            m.RecalculateTangents();
            meshes.Add(key,m);
            return m;
        }
    }
    Texture2D Texture(PortWorld previous,string path,bool linear=false) {
        if(string.IsNullOrEmpty(path))return Texture2D.whiteTexture;
        if(!textures.TryGetValue(path,out var tex)){
            // Move ownership only for maps shared by successive chapters.
            if(previous && previous.textures.TryGetValue(path,out tex)){
                previous.textures.Remove(path);
                textures.Add(path,tex);
                return tex;
            }
            tex=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
            if(!tex.LoadImage(File.ReadAllBytes(PathFor(path)),true))throw new InvalidDataException(path);
            tex.filterMode=FilterMode.Trilinear;
            tex.anisoLevel=12;
            tex.mipMapBias=-.32f;
            textures.Add(path,tex);
        }
        return tex;
    }
    public void Load(int chapter,PortWorld previous=null) {
        level=JsonUtility.FromJson<Level>(File.ReadAllText(PathFor($"level{chapter}.json")));
        actors=(Vector3[])level.enemies.Clone();
        var shader=Resources.Load<Shader>("Harbour");
        foreach(var s in level.objects){
#if UNITY_STANDALONE_WIN
            if(s.motion==1)continue;
#endif
            var c=s.color;
            var d=s.detail;
            var mat=new Material(d.water?Resources.Load<Shader>("Tide"):shader);
            mat.enableInstancing=SystemInfo.supportsInstancing;
            if(d.water)mat.SetTexture("_Horizon",RenderSettings.skybox.mainTexture);
            else{
                if(chapter==0 && (s.tex==7 || s.tex==9))mat.EnableKeyword("QUAY_WET");
                mat.color=new Color(c[0],c[1],c[2],c[3]);
                mat.mainTexture=Texture(previous,string.IsNullOrEmpty(d.a) && s.tex>=0?$"t{s.tex}.png":d.a);
                mat.mainTextureScale=d.world?Vector2.one:new Vector2(s.uv[0],s.uv[1]);
                mat.SetTexture("_Fine",Texture(previous,d.n,true));
                mat.SetTexture("_Mask",Texture(previous,d.r,true));
                mat.SetVector("_Detail",new Vector4(d.world?s.uv[0]:0,string.IsNullOrEmpty(d.n)?0:1,string.IsNullOrEmpty(d.r)?0:1,d.packed?1:0));
                mat.SetVector("_Finish",new Vector4(d.rough,d.metal,d.flora?1:0,d.decal?1:0));
            }
            materials.Add(mat);
            if((s.mesh>=505 && s.mesh<=523) || s.mesh>=2100 && s.mesh<2200){
                int type=s.mesh>=2100?0:s.mesh<512?0:s.mesh<518?1:2;
                if(motions[type]==null)motions[type]=new HarbourActor.Motion(type);
                if(!cast.TryGetValue(s.enemy,out var person)){
                    var position=s.enemy<0?level.targets[0]:actors[s.enemy];
                    person=new HarbourActor(transform,motions[type],position,s.enemy);
                    cast.Add(s.enemy,person);
                }
                Mesh low=ReadMesh(s.mesh),high=d.high?ReadMesh(s.mesh,true):low;
                HarbourActor.Bind(s.mesh,low,high);
                person.Add(low,high,mat);
                continue;
            }
            for(int k=0;k<s.instances.Length;k+=500){
                var a=new Matrix4x4[Math.Min(500,s.instances.Length-k)];
                for(int j=0;j<a.Length;j++) a[j]=s.instances[k+j].Matrix;
                batches.Add(new Batch{enemy=s.enemy,motion=s.motion,mesh=ReadMesh(s.mesh),nearMesh=d.high?ReadMesh(s.mesh,true):null,mat=mat,matrices=a});
            }
        }
        foreach(var b in level.boxes){
            var obj=new GameObject("Collision");
            obj.transform.SetParent(transform,false);
            obj.transform.SetPositionAndRotation(b.p,Quaternion.LookRotation(b.z,b.y));
            var box=obj.AddComponent<BoxCollider>();
            boxes.Add(box);
            box.size=new Vector3(b.x.magnitude,b.y.magnitude,b.z.magnitude);
        }
        routeOpen=state.opened?1:0;
        lowerOpen=state.branch==0?1:0;
        Refresh();
        foreach(var l in level.labels){
            var label=new GameObject("Sign").AddComponent<TextMesh>();
            label.transform.SetParent(transform,false);
            label.transform.SetPositionAndRotation(l.t.p,Quaternion.LookRotation(l.t.z,l.t.y));
            label.font=Resources.Load<Font>("Bold");
            label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.fontSize=96;
            label.characterSize=l.size*10f/96f;
            label.text=l.text;
        }
    }
    public void AddActors(Vector3[] positions){
        int start=actors.Length;
        Array.Resize(ref actors,start+positions.Length);
        var template=batches.FindAll(b=>b.enemy==0);
        for(int j=0;j<positions.Length;j++){
            actors[start+j]=positions[j];
            cast.Add(start+j,cast[0].Copy(transform,positions[j],start+j));
            foreach(var b in template) batches.Add(new Batch{mesh=b.mesh,nearMesh=b.nearMesh,mat=b.mat,matrices=b.matrices,enemy=start+j});
        }
    }
    public static float detailDistance=28;
    Mesh SelectMesh(Batch b,Matrix4x4 m){
        if(!b.nearMesh)return b.mesh;
        float distance=detailDistance+b.mesh.bounds.extents.magnitude;
        return (m.MultiplyPoint3x4(b.mesh.bounds.center)-view.position).sqrMagnitude<distance*distance?b.nearMesh:b.mesh;
    }
    void LateUpdate(){
        foreach(var entry in cast){
            int i=entry.Key;
            entry.Value.Tick(i<0?level.targets[0]:actors[i],view.position,i>=0 && state.cleared[i],running?Time.deltaTime:0);
        }
        routeOpen=Mathf.MoveTowards(routeOpen,state.opened?1:0,Time.deltaTime/1.65f);
        lowerOpen=Mathf.MoveTowards(lowerOpen,state.branch==0?1:0,Time.deltaTime/1.8f);
        float rise=Mathf.SmoothStep(0,1,routeOpen);
        foreach(var b in batches){
            var rp=new RenderParams(b.mat){shadowCastingMode=b.motion==1?ShadowCastingMode.Off:ShadowCastingMode.On,receiveShadows=true};
            if(b.enemy>=0 || b.motion>0){
                if(b.motion==1 && !firstPerson) continue;
                if(b.enemy>=0 && state.cleared[b.enemy]) continue;
                Matrix4x4 delta=Matrix4x4.identity;
                if(b.enemy>=0) delta=Matrix4x4.Translate(actors[b.enemy]-level.enemies[b.enemy<level.enemies.Length?b.enemy:0]);
                else if(b.motion==1) delta=view.localToWorldMatrix*Matrix4x4.Translate(new Vector3(0,recoil*.02f,-recoil*.05f));
                else if(b.motion==2) delta=Matrix4x4.Translate(Vector3.down*rise*(state.chapter==0?1:.51f));
                else if(b.motion==3) delta=Matrix4x4.Translate(Vector3.up*rise*(state.chapter==0?3.48f:3.98f));
                else if(b.motion==4) delta=Matrix4x4.Translate(Vector3.up*Mathf.SmoothStep(0,3.86f,lowerOpen));
                foreach(var m in b.matrices) Graphics.RenderMesh(rp,SelectMesh(b,delta*m),0,delta*m);
            }
            else if(!b.nearMesh && b.mat.enableInstancing && b.matrices.Length>1)
                Graphics.RenderMeshInstanced(rp,b.mesh,0,b.matrices);
            else foreach(var matrix in b.matrices) Graphics.RenderMesh(rp,SelectMesh(b,matrix),0,matrix);
        }
    }
    void OnDestroy(){
        foreach(var m in meshes.Values) Destroy(m);
        foreach(var m in materials) Destroy(m);
        foreach(var t in textures.Values) Destroy(t);
    }
}
