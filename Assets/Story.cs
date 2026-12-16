using System;
using UnityEngine;

[Serializable] public class Story {
    [Serializable] public class Line { public string who,text,clip; }
    [Serializable] public class Answer { public string id,text,record; public string[] lines; }
    [Serializable] public class Chapter {
        public string name,docket,after,intro_log,evidence,person,role,task;
        public string[] lines,alternate;
        public Answer[] options;
        public Line[] intro,message;
    }
    [Serializable] public class Ending { public string title,sub,normal,safe,special; public Line[] message; }
    [Serializable] public class Shot {
        public Vector3 eye_a,eye_b,at_a,at_b;
        public float duration,fov;
        public string title,subs,subs_b;
    }
    [Serializable] public class Gear {
        public string name,id,mode,style;
        public int mag,hit,stock,slot,pellets;
        public float delay,reload,range,fov_drop,speed,noise,spread;
    }
    public Shot[] shots;
    public Chapter[] chapters;
    public Ending[] endings;
    public Gear[] gear;
}
[Serializable] public class Journey {
    public int chapter,step,branch=-1,hp=100,meds=1,slot,seed;
    public string journal="",mara="",ilya="";
    public bool safe,opened;
    public float cover;
    public int[] kit={0,-1},ammo={7,0},reserve={35,0};
    public bool[] taken=new bool[40];
    public bool[] crates=new bool[10];
    public bool[] cleared=new bool[32];
    public bool Alternate => chapter==1?mara=="mara_press":chapter==2 && safe;
    public void Choose(Story.Answer a){
        journal+="\n"+a.record;
        if(chapter==0) mara=a.id;
        if(chapter==2) ilya=a.id;
        if(a.id=="mara_help"){ if(meds>0) meds--; reserve[slot]+=14; }
        if(a.id=="denis_help") cover=15;
        step=1;
    }
    public void TickCover(float seconds,float distance){
        if(cover<=0 || distance>8.5f) return;
        cover=Math.Max(0,cover-seconds);
        if(cover==0){ safe=true; opened=true; journal+="\nДенис закрыл заслонку и разблокировал проезд."; }
    }
    public bool Solve(int index){
        if(step!=1 || cover>0) return false;
        if(chapter==0 && index!=1 || chapter==1 && index!=3) return false;
        if(chapter==2){ if(index<0 || index>1) return false; branch=1-index; if(branch==0) opened=true; }
        step=2;
        return true;
    }
    public void Advance(){
        chapter++; step=0; opened=false; cover=0;
        Array.Clear(taken,0,taken.Length);
        Array.Clear(cleared,0,cleared.Length);
    }
    public string EndText(Story.Ending e){
        if(branch==0 && safe) return e.safe;
        return ilya==(branch==0?"ilya_people":"ilya_witness")?e.special:e.normal;
    }
}
