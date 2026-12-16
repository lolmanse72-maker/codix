using UnityEngine;

public sealed partial class Otliv {
    int stick=-1,look=-1;
    Vector2 start,move,drag;
    bool mobileFire,pressFire,mobileAim;
    readonly string[] buttons={"ПАУЗА","КАРТА","ЖУРНАЛ","ДЕЙСТВИЕ","ПРЫЖОК","ОГОНЬ","ЗАРЯД","СЛОТ","СВЕТ","+ HP","ПРИЦЕЛ"};
    readonly KeyCode[] keys={KeyCode.Escape,KeyCode.Tab,KeyCode.J,KeyCode.E,KeyCode.Space,KeyCode.None,KeyCode.R,KeyCode.None,KeyCode.F,KeyCode.H,KeyCode.None};
    int pressed;
    bool Down(KeyCode k)=>Input.GetKeyDown(k) || (pressed!=0 && pressed<=keys.Length && keys[pressed-1]==k);
    Rect TouchRect(int i,float w){
        if(i<3)return new Rect(w-158-i*148,26,140,62);
        if(i==3)return new Rect(w-345,438,178,78);
        if(i==4)return new Rect(w-156,438,134,78);
        if(i==5)return new Rect(w-156,323,134,102);
        if(i==6)return new Rect(w-156,527,134,80);
        if(i==7)return new Rect(w-305,527,138,80);
        if(i==8)return new Rect(26,145,125,66);
        if(i==9)return new Rect(162,145,125,66);
        return new Rect(w-305,345,138,80);
    }
    void TouchInput(){
        pressed=0;pressFire=false;mobileFire=false;drag=Vector2.zero;
        if(!Application.isMobilePlatform)return;
        if(screen!=ScreenId.Play){stick=look=-1;move=Vector2.zero;mobileAim=false;return;}
        float s=Mathf.Min(Screen.height/720f,Screen.width/1100f);
        float w=Screen.width/s;
        for(int j=0;j<Input.touchCount;j++){
            var t=Input.GetTouch(j);
            var p=new Vector2(t.position.x/s,360+(Screen.height*.5f-t.position.y)/s);
            int id=t.fingerId;
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){
                if(id==stick){stick=-1;move=Vector2.zero;}
                if(id==look)look=-1;
                continue;
            }
            if(t.phase==TouchPhase.Began){
                for(int i=0;i<buttons.Length;i++)if(TouchRect(i,w).Contains(p)){
                    pressed=i+1;
                    if(i==10)mobileAim=!mobileAim;
                    if(i==5)pressFire=true;
                    break;
                }
                if(pressed!=0){mobileFire|=pressFire;continue;}
                if(p.x<w*.4f && stick==-1){stick=id;start=p;}
                else if(look==-1)look=id;
            }
            if(id==stick)move=Vector2.ClampMagnitude((p-start)/96,1);
            else if(id==look)drag=t.deltaPosition/s*.16f;
            else mobileFire|=TouchRect(5,w).Contains(p);
        }
    }
    void TouchHud(){
        for(int i=0;i<buttons.Length;i++){
            var r=TouchRect(i,width);
            Fill(r,i==10&&mobileAim?new Color(.1f,.48f,.43f,.94f):new Color(.02f,.08f,.1f,.76f));
            Text(r.x+10,r.y,r.width-12,r.height,buttons[i],16,true);
        }
        var p=stick<0?new Vector2(152,470):start;
        Fill(new Rect(p.x-82,p.y-3,164,6),Ink);
        Fill(new Rect(p.x-3,p.y-82,6,164),Ink);
        p+=move*78;
        Fill(new Rect(p.x-22,p.y-22,44,44),Aqua);
    }
}
