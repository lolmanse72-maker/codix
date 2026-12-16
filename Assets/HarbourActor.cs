using System.IO;
using System.Collections.Generic;
using UnityEngine;

// The pose samples contain the inverse bind transform. Each bone is in actor space.
public sealed class HarbourActor
{
    public sealed class Motion {
        public readonly Vector3[] positions=new Vector3[4*32*21];
        public readonly Quaternion[] rotations=new Quaternion[4*32*21];
        public Motion(int kind){
            using(var f=new BinaryReader(File.OpenRead(Path.Combine(PortFiles.Root,$"rig{kind}.bin")))){
                for(int i=0;i<positions.Length;i++){
                    positions[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                    rotations[i]=new Quaternion(f.ReadSingle(),f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                }
            }
        }
    }
    public static void Bind(int id,Mesh low,Mesh high){
        if(low.bindposeCount>0)return;
        var bind=new Matrix4x4[21];
        for(int i=0;i<21;i++)bind[i]=Matrix4x4.identity;
        var weights=new BoneWeight[high.vertexCount];
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(PortFiles.Root,$"bones{id}.bin")))){
            for(int i=0;i<weights.Length;i++)
                weights[i]=new BoneWeight{boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),
                    weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()};
        }
        high.bindposes=bind; high.boneWeights=weights;
        System.Array.Resize(ref weights,low.vertexCount);
        low.bindposes=bind; low.boneWeights=weights;
    }
    readonly Transform root;
    readonly Transform[] bones=new Transform[21];
    readonly List<(SkinnedMeshRenderer renderer,Mesh low,Mesh high)> parts=new List<(SkinnedMeshRenderer,Mesh,Mesh)>();
    readonly Motion motion;
    readonly bool witness;
    float clock,travel,blend,attack;
    public HarbourActor(Transform parent,Motion source,Vector3 at,int index){
        motion=source; witness=index<0;
        root=new GameObject(witness?"Witness":"Infected "+index).transform;
        root.SetParent(parent,false);root.position=at;
        clock=Mathf.Repeat(index*.618f,1);
        for(int i=0;i<21;i++){
            bones[i]=new GameObject("Joint "+i).transform;
            bones[i].SetParent(root,false);
        }
    }
    public void Add(Mesh low,Mesh high,Material mat){
        var r=new GameObject(low.name).AddComponent<SkinnedMeshRenderer>();
        r.transform.SetParent(root,false);r.sharedMesh=high;r.sharedMaterial=mat;
        r.rootBone=root;r.bones=bones;r.quality=SkinQuality.Bone4;
        r.localBounds=new Bounds(Vector3.up,new Vector3(3,3,3));
        parts.Add((r,low,high));
    }
    public HarbourActor Copy(Transform parent,Vector3 p,int index){
        var a=new HarbourActor(parent,motion,p,index);
        foreach(var piece in parts)a.Add(piece.low,piece.high,piece.renderer.sharedMaterial);
        return a;
    }
    public void Strike(){attack=.68f;}
#if UNITY_STANDALONE_WIN
    float elapsed=-1;
    int zone;
    float side;
    Quaternion facing;
    readonly Vector3[] frozenP=new Vector3[21];
    readonly Quaternion[] frozenQ=new Quaternion[21];
    public void Fall(float height,Vector3 dir){
        if(witness || elapsed>=0)return;
        elapsed=0;
        zone=height>1.39f?2:height<.72f?0:1;
        side=Vector3.Dot(root.right,dir)<0?-1:1;
        facing=root.rotation;
        for(int i=0;i<21;i++){
            frozenP[i]=bones[i].localPosition;
            frozenQ[i]=bones[i].localRotation;
        }
    }
    void Collapse(Vector3 at,float dt){
        if(elapsed>=1.6f)return;
        elapsed+=dt;
        float t=Mathf.Clamp01(elapsed/(zone==0?1.23f:zone==1?1.07f:.86f));
        float hit=Mathf.Sin(Mathf.Clamp01(t*3)*Mathf.PI);
        float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(zone==0?.28f:.04f,.88f,t));
        float knees=zone==0?Mathf.SmoothStep(0,1,t*2.7f)*(1-settle*.78f):.15f*settle;
        float bounce=.036f*Mathf.Sin(Mathf.InverseLerp(.88f,1,t)*Mathf.PI);
        float angle=zone==2?-89:zone==1?17:88;
        root.rotation=facing*Quaternion.Euler(angle*settle,side*12*settle,zone==1?-side*87*settle:side*6*hit);
        root.position=at+Vector3.up*(.205f*settle+bounce-.28f*knees*(1-settle));
        for(int i=0;i<21;i++){
            var pivot=Vector3.up*.85f;
            var rot=Quaternion.identity;
            if(i>=15){
                pivot=new Vector3(i<18?-.11f:.11f,.82f,0);
                rot=Quaternion.Euler(i==15||i==18?-68*knees:32*knees,0,(i<18?-1:1)*8*settle);
            }else if(i>=7){
                int sign=i<11?-1:1;
                pivot=new Vector3(sign*.17f,1.38f,0);
                rot=Quaternion.Euler(23*hit+11*settle,0,sign*(19*hit+12*settle));
            }else if(i>=4){
                pivot=Vector3.up*1.41f;
                rot=Quaternion.Euler((zone==2?-36:15)*hit,side*26*settle,side*12*settle);
            }else if(i>0)rot=Quaternion.Euler(18*hit*(zone==2?-1:1)+16*knees,0,0);
            bones[i].SetLocalPositionAndRotation(pivot+rot*(frozenP[i]-pivot),rot*frozenQ[i]);
        }
    }
#endif
    public void Tick(Vector3 at,Vector3 observer,bool gone,float dt){
#if UNITY_STANDALONE_WIN
        if(gone && elapsed>=0){Collapse(at,dt);return;}
#endif
        if(gone){if(root.gameObject.activeSelf)root.gameObject.SetActive(false);return;}
        var delta=at-root.position; delta.y=0;
        float distance=(observer-at).magnitude;
        var look=delta.sqrMagnitude>.000001f?delta:observer-at;look.y=0;
        if((distance<9 || delta.sqrMagnitude>.000001f) && look.sqrMagnitude>.00001f)
            root.rotation=Quaternion.RotateTowards(root.rotation,Quaternion.LookRotation(look),dt*190);
        clock+=dt*(witness?.28f:.414f);
        travel+=delta.magnitude/1.46f;
        blend=Mathf.MoveTowards(blend,delta.sqrMagnitude>.000001f?1:0,dt*7);
        attack=Mathf.Max(0,attack-dt);
        root.position=at+Vector3.up*(.032f*blend*Mathf.Abs(Mathf.Sin(travel*6.283185f)));
        if(distance>80 && !witness)return;
        foreach(var part in parts){
            var mesh=distance<PortWorld.detailDistance?part.high:part.low;
            if(part.renderer.sharedMesh!=mesh)part.renderer.sharedMesh=mesh;
        }
        int idle=witness?0:1;
        float a=Mathf.Repeat(clock,1)*32,b=attack>0?(1-attack/.68f)*31:Mathf.Repeat(travel,1)*32;
        int active=attack>0?3:2;
        float w=attack>0?Mathf.Clamp01(Mathf.Min(attack,.68f-attack)*14):blend;
        int ai=idle*32+(int)a,aj=idle*32+((int)a+1)%32,bi=active*32+(int)b,bj=active*32+((int)b+1)%32;
        var p=motion.positions;var q=motion.rotations;
        for(int k=0;k<21;k++){
            int l=ai*21+k,r=aj*21+k,u=bi*21+k,v=bj*21+k;
            bones[k].SetLocalPositionAndRotation(
                Vector3.Lerp(Vector3.Lerp(p[l],p[r],a%1),Vector3.Lerp(p[u],p[v],b%1),w),
                Quaternion.Slerp(Quaternion.Slerp(q[l],q[r],a%1),Quaternion.Slerp(q[u],q[v],b%1),w));
        }
    }
}
