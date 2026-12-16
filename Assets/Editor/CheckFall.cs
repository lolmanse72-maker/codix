#if UNITY_STANDALONE_WIN
using UnityEngine;
public static class CheckFall {
 public static void Run(){
 PortFiles.Prepare();
 for(int kind=0;kind<3;kind++){
 var root=new GameObject("Test").transform;var motion=new HarbourActor.Motion(kind);
 foreach(float h in new[]{.3f,1.05f,1.6f}){
 var a=new HarbourActor(root,motion,Vector3.zero,1);a.Tick(Vector3.zero,Vector3.forward,false,.01f);
 var r=root.GetChild(root.childCount-1);a.Fall(h,Vector3.forward);
 for(int n=0;n<110;n++)a.Tick(Vector3.zero,Vector3.forward,true,.0167f);
 Debug.Log("Fall test "+kind+" "+h+" "+r.up+" "+r.gameObject.activeSelf);
 if(!r.gameObject.activeSelf || Mathf.Abs(r.up.y)>.1f)throw new System.Exception("fall failed");
 }}}
}
#endif
