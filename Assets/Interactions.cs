using UnityEngine;

public sealed partial class Otliv
{
    int CrateIndex(int i)=>i+(run.chapter==0?0:run.chapter==1?4:7);
    void FindInteraction(){
        near=-1;prompt="";
        float best=2.65f;
        void Check(int id, Vector3 point, string caption){
            var d=Vector3.Distance(Feet,point);
            if(d>=best)return;
            near=id;best=d;prompt=Mobile?caption:"E   /   "+caption;
        }
        if(run.step==0) Check(0,Level.targets[0],Chapter.person);
        if(!run.opened && run.step<2) Check(1,Level.targets[1],"Открыть проход");
        if(run.step==1 && run.cover<=0) Check(2,Level.targets[2],Chapter.task);
        if(run.step==2) Check(3,Level.targets[3],Chapter.after);
        for(int i=0;i<Level.notes.Length;i++) Check(10+i,Level.notes[i].p,Level.notes[i].title);
        for(int i=0;i<Level.items.Length;i++) if(!run.taken[i])
            Check(20+i,Level.items[i].p,Level.items[i].kind=="med"?"Аптечка":"Боеприпасы");
        for(int i=0;i<Level.crates.Length;i++) if(!run.crates[CrateIndex(i)])
            Check(60+i,Level.crates[i],"Взять  "+story.gear[plan[CrateIndex(i)]].name);
    }
    void Read(string title,string text){
        heading=title;bodyText=text;SetScreen(ScreenId.Read);
    }
    void Use(){
        if(near==0){SetScreen(ScreenId.Talk);return;}
        if(near==1){
            run.opened=true;world.Refresh();PlayClip("pump");Message("Проход открыт");
            for(int i=0;i<alert.Length;i++)alert[i]=6;
        } else if(near==2){
            choice=-1;frequency=0;SetScreen(ScreenId.Task);return;
        } else if(near==3){
            if(run.chapter==2){SetScreen(ScreenId.End);PlayClip("win");return;}
            run.Advance();LoadLevel();SetScreen(ScreenId.Play);
        } else if(near>=60){
            int idx=CrateIndex(near-60);
            run.crates[idx]=true;
            int id=plan[idx];run.slot=story.gear[id].slot;run.kit[run.slot]=id;
            run.ammo[run.slot]=Gear.mag;run.reserve[run.slot]=Gear.stock;
            reload=0;burst=0;PlayClip("switch");
        } else if(near>=20){
            int i=near-20;run.taken[i]=true;
            if(Level.items[i].kind=="med")run.meds++;else run.reserve[run.slot]+=Gear.stock;
            PlayClip("pickup");
        } else if(near>=10){
            var note=Level.notes[near-10];
            if(!run.journal.Contains(note.note)) run.journal+="\n"+note.note;
            if(note.title=="Посадочный талон № 017")PlayClip("Knock");
            Read(note.title,note.note);
        }
        Save();
    }
    void Reply(int index){
        var answer=Chapter.options[index];
        run.Choose(answer);
        if(run.cover>0) Reinforce();
        Read(Chapter.person,string.Join("\n\n",answer.lines));
        Save();
    }
    void Confirm(int answer){
        if(!run.Solve(answer)){
            feedback=run.chapter==0?"Сверь имя, цвет куртки и сопровождающую.":"Сигнал неустойчив. Ищи отметку 07.4.";
            return;
        }
        run.journal+="\n"+Chapter.evidence;
        foreach(var l in Chapter.message)radio.Enqueue(l);
        if(run.chapter==2){
            var e=story.endings[run.branch];
            foreach(var l in e.message)radio.Enqueue(l);
            Read(e.title,e.sub+"\nТеперь к катеру.");
        }else SetScreen(ScreenId.Play);
        world.Refresh(); Save();
    }
    void PanelKeys(){
        int number=-1;
        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))number=i;
        if(screen==ScreenId.Talk && number>=0 && number<3)Reply(number);
        else if(screen==ScreenId.Task){
            if(run.chapter==0 && number>=0)choice=number;
            if(run.chapter==1){
                if(Input.GetKeyDown(KeyCode.LeftArrow))Tune(-1);
                if(Input.GetKeyDown(KeyCode.RightArrow))Tune(1);
            }
            if(run.chapter==2 && (number==0||number==1))Confirm(number);
            else if(run.chapter!=2 && Input.GetKeyDown(KeyCode.Return))Confirm(run.chapter==0?choice:frequency);
        } else if(screen==ScreenId.Read && Input.GetKeyDown(KeyCode.Return))SetScreen(ScreenId.Play);
    }
    void Tune(int direction){frequency=(frequency+direction+6)%6;feedback="";PlayClip("switch");}
}
