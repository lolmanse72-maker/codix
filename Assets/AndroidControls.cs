using UnityEngine;

public sealed partial class Otliv
{
    static bool Mobile=>Application.platform==RuntimePlatform.Android;
    [System.Flags] enum TouchAction {
        None=0, Use=1, Fire=2, Aim=4, Reload=8, Jump=16, Crouch=32,
        Med=64, Swap=128, Lamp=256, Journal=512, Map=1024, Pause=2048, Sprint=4096
    }
    struct TouchButton {
        public TouchAction action; public string caption; public Rect rect; public bool right;
        public TouchButton(TouchAction action,string caption,float x,float y,float w,bool right=true){
            this.action=action;this.caption=caption;this.right=right;rect=new Rect(x,y,w,56);
        }
        public Rect At(float width)=>new Rect(rect.x+(right?width:0),rect.y,rect.width,rect.height);
    }
    static readonly TouchButton[] TouchButtons={
        new TouchButton(TouchAction.Pause,"Пауза",-113,14,101),
        new TouchButton(TouchAction.Map,"Карта",-223,14,101),
        new TouchButton(TouchAction.Journal,"Журнал",-333,14,101),
        new TouchButton(TouchAction.Lamp,"Фонарь",-113,101,101),
        new TouchButton(TouchAction.Use,"Взять / E",-416,442,127),
        new TouchButton(TouchAction.Aim,"Прицел",-245,351,105),
        new TouchButton(TouchAction.Fire,"Огонь",-126,412,114),
        new TouchButton(TouchAction.Jump,"Прыжок",-126,482,114),
        new TouchButton(TouchAction.Reload,"Зарядить",-245,477,105),
        new TouchButton(TouchAction.Swap,"Сменить",-126,553,114),
        new TouchButton(TouchAction.Crouch,"Присесть",-245,547,105),
        new TouchButton(TouchAction.Med,"Аптечка",147,366,105,false),
        new TouchButton(TouchAction.Sprint,"Бег",24,366,105,false)
    };
    readonly System.Collections.Generic.Dictionary<int,TouchAction> pressOwners=new System.Collections.Generic.Dictionary<int,TouchAction>();
    int moveFinger=-1,lookFinger=-1;
    Vector2 stickOrigin,stick,lookDelta;
    TouchAction pressed,held;
    bool mobileCrouch,mobileSprint;
    Rect InterfaceArea=>Mobile?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
    float InterfaceScale(Rect area)=>Mathf.Max(.01f,Mathf.Min(area.height/720f,area.width/1100f));
    bool Pressed(TouchAction action)=>(pressed&action)!=0;
    bool Held(TouchAction action)=>(held&action)!=0;
    void ClearMobileTouch(){
        bool restoreMouse=Mobile && touchMouseSaved;
        moveFinger=lookFinger=-1;stick=lookDelta=Vector2.zero;
        pressed=held=TouchAction.None;pressOwners.Clear();
        if(restoreMouse){Input.simulateMouseWithTouches=oldTouchMouse;touchMouseSaved=false;}
    }
    bool touchMouseSaved,oldTouchMouse;
    void UpdateMobile(){
        pressed=held=TouchAction.None;lookDelta=Vector2.zero;
        if(!Mobile || screen!=ScreenId.Play)return;
        if(!touchMouseSaved){oldTouchMouse=Input.simulateMouseWithTouches;touchMouseSaved=true;}
        Input.simulateMouseWithTouches=false;
        Rect area=InterfaceArea;
        float scale=InterfaceScale(area), w=area.width/scale;
        float top=Screen.height-area.yMax+(area.height-720*scale)/2;
        bool moveSeen=false,lookSeen=false;
        foreach(var t in Input.touches){
            int id=t.fingerId;
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){pressOwners.Remove(id);continue;}
            var p=new Vector2((t.position.x-area.xMin)/scale,(Screen.height-t.position.y-top)/scale);
            if(t.phase==TouchPhase.Began){
                pressOwners.Remove(id);
                foreach(var b in TouchButtons){
                    if(!b.At(w).Contains(p))continue;
                    pressOwners[id]=b.action;pressed|=b.action;break;
                }
                if(!pressOwners.ContainsKey(id)){
                    if(moveFinger<0 && p.x<315 && p.y>427 && p.y<695){moveFinger=id;stickOrigin=p;}
                    else if(lookFinger<0 && p.x>=315){lookFinger=id;}
                }
            }
            if(pressOwners.TryGetValue(id,out var a)){held|=a;continue;}
            if(id==moveFinger){moveSeen=true;stick=Vector2.ClampMagnitude((p-stickOrigin)/56,1);}
            if(id==lookFinger){
                lookSeen=true;
                if(t.phase==TouchPhase.Moved)lookDelta+=t.deltaPosition/scale*.18f;
            }
        }
        if(!moveSeen){moveFinger=-1;stick=Vector2.zero;}
        if(!lookSeen)lookFinger=-1;
        if(Input.touchCount==0)pressOwners.Clear();
        if(Pressed(TouchAction.Crouch))mobileCrouch=!mobileCrouch;
        if(Pressed(TouchAction.Sprint))mobileSprint=!mobileSprint;
    }
    void DrawMobileControls(){
        foreach(var b in TouchButtons){
            if(b.action==TouchAction.Use && near<0)continue;
            if(b.action==TouchAction.Swap && run.kit[1]<0)continue;
            var r=b.At(width);
            bool active=Held(b.action) || b.action==TouchAction.Crouch && mobileCrouch ||
                b.action==TouchAction.Sprint && mobileSprint;
            Fill(r,active?new Color(.17f,.48f,.43f,.93f):new Color(.035f,.10f,.12f,.76f));
            Text(r.x+7,r.y,r.width-11,r.height,b.caption,15,true);
        }
        var o=moveFinger>=0?stickOrigin:new Vector2(105,533);
        Fill(new Rect(o.x-62,o.y-62,124,124),new Color(.035f,.10f,.12f,.55f));
        var p=o+stick*48;
        Fill(new Rect(p.x-23,p.y-23,46,46),new Color(.36f,.71f,.65f,.68f));
    }
}
