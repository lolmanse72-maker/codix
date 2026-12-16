using UnityEngine;
using System.IO;

public sealed partial class Otliv
{
    static readonly Color Ink=new Color(.035f,.075f,.09f,.96f);
    static readonly Color Aqua=new Color(.58f,.89f,.80f);
    static readonly string[] Frequencies={"06.2","06.6","07.0","07.4","07.8","08.2"};
    static readonly string[] Records={"Соня  ·  синяя куртка  ·  Елена   /   Медпункт","Соня  ·  жёлтая куртка  ·  Елена   /   Убежище, Площадь Радио","Соня  ·  жёлтая куртка  ·  Ирина   /   Склад","Оля  ·  жёлтая куртка  ·  Елена   /   Причал"};
    Font regular,bold,title;
    GUIStyle label;
    float width;
    bool settingsOpen,apiTab;
    int apiChoice;
    void OpenSettings(){
        settingsOpen=true;
        apiTab=DesktopGraphics.Available;
        apiChoice=DesktopGraphics.Saved;
    }
    void Settings(){
        Fill(new Rect(0,0,width,720),new Color(0,.03f,.04f,.67f));
        GUI.BeginGroup(new Rect((width-920)/2,60,920,600));
        Fill(new Rect(0,0,920,600),Ink);
        Fill(new Rect(0,0,920,4),Aqua);
        Text(40,24,800,60,"НАСТРОЙКИ",42);
        if(Button(40,103,260,"КАЧЕСТВО",!apiTab))apiTab=false;
        if(DesktopGraphics.Available && Button(308,103,290,"ГРАФИЧЕСКИЙ API",apiTab))apiTab=true;
        if(apiTab){
            Text(40,170,840,36,"СЕЙЧАС    /    "+SystemInfo.graphicsDeviceType+"      ·      "+SystemInfo.graphicsDeviceName,16,true);
            for(int i=0;i<3;i++)
                if(Button(40+i*282,224,274,DesktopGraphics.Name(i),apiChoice==i,56))apiChoice=i;
            string hint=apiChoice==0?"Unity попробует Vulkan, затем "+DesktopGraphics.Alternative+".":
                apiChoice==1?"Vulkan требует совместимого драйвера видеокарты.":"Запасной режим для систем с проблемами Vulkan.";
            Text(40,300,840,50,hint);
            bool restart=apiChoice!=0 && apiChoice!=DesktopGraphics.Current;
            Text(40,360,840,68,Application.isEditor?"В редакторе доступен просмотр. Сменить API можно в сборке для ПК.":
                restart?(screen==ScreenId.Pause?"Игра сохранится и перезапустится в главном меню.":"Игра перезапустится с выбранным API."):"Выбор будет сохранён для следующих запусков.",17);
            Text(40,435,830,48,DesktopGraphics.Notice,16,true);
            if(!Application.isEditor && Button(434,508,444,restart?"ПРИМЕНИТЬ И ПЕРЕЗАПУСТИТЬ":"СОХРАНИТЬ ВЫБОР",true)){
                System.Action save=null;
                if(screen==ScreenId.Pause)save=Save;
                DesktopGraphics.Apply(apiChoice,save);
            }
        }else{
            Text(40,176,840,38,"ДЕТАЛИЗАЦИЯ ОКРУЖЕНИЯ И ТЕНЕЙ",16,true);
            for(int i=0;i<3;i++)
                if(Button(40+i*282,224,274,HarbourLight.Names[i],i==HarbourLight.tier,56))
                    HarbourLight.Apply(i);
            Text(40,306,840,60,"Изменения качества применяются сразу.");
        }
        if(Button(40,508,260,"НАЗАД    /    ESC"))settingsOpen=false;
        GUI.EndGroup();
    }
    void Fill(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,float h,string text,int size=19,bool accent=false){
        label.font=size>=34?title:accent?bold:regular;
        label.fontSize=size;
        label.normal.textColor=accent?Aqua:Color.white;
        GUI.Label(new Rect(x,y,w,h),text,label);
    }
    bool Button(float x,float y,float w,string text,bool active=false,float h=46){
        var r=new Rect(x,y,w,h);
        bool focus=active || r.Contains(Event.current.mousePosition);
        Fill(r,focus?Aqua:new Color(.11f,.19f,.21f));
        label.font=bold;label.fontSize=17;label.normal.textColor=focus?Ink:Color.white;
        GUI.Label(new Rect(x+15,y,w-26,h),text,label);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void OnGUI(){
        if(!world)return;
        if(label==null){
            regular=Resources.Load<Font>("Text");bold=Resources.Load<Font>("Bold");title=Resources.Load<Font>("Title");
            label=new GUIStyle(GUI.skin.label){wordWrap=true,alignment=TextAnchor.MiddleLeft};
        }
        Rect area=InterfaceArea;
        float scale=InterfaceScale(area);
        width=area.width/scale;
        var previous=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(area.xMin,Screen.height-area.yMax+(area.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        if(settingsOpen){Settings();GUI.matrix=previous;return;}
        if(screen==ScreenId.Title){
            if(Button(width-284,36,240,"НАСТРОЙКИ"))OpenSettings();
            Fill(new Rect(0,0,545,720),Ink);
            Text(54,44,450,30,"АРХИВ ЭВАКУАЦИИ     /     СЕВЕРНЫЙ ПОРТ",15,true);
            Text(50,95,470,125,"ОТЛИВ",100);
            Text(54,213,430,36,"ПОСЛЕДНИЙ РЕЙС",24,true);
            Text(54,264,430,72,"Никита пересёк пролив на служебном катере. В закрытом порту его ждёт семья.");
            if(Button(54,359,430,"НАЧАТЬ КАМПАНИЮ    ›",true))Begin(0,true);
            if(File.Exists(FileName)&&Button(54,414,430,"ПРОДОЛЖИТЬ"))Continue();
            Text(54,490,420,30,"ВЫБОР ГЛАВЫ   /   ЗАМЕНИТ СОХРАНЕНИЕ",14,true);
            for(int i=0;i<3;i++)if(Button(54,530+i*51,430,$"0{i+1}    {story.chapters[i].name}"))Begin(i,false);
        }else if(screen==ScreenId.Prologue){
            var s=story.shots[shot];
            Fill(new Rect(0,0,width,65),Ink);Fill(new Rect(0,595,width,125),Ink);
            Text(50,12,width-100,40,s.title,18,true);
            Text(50,600,width-100,74,shotTime>s.duration*.5f && !string.IsNullOrEmpty(s.subs_b)?s.subs_b:s.subs,21);
            if(Mobile){if(Button(width-222,668,198,"ПРОПУСТИТЬ"))SkipPrologue();}
            else Text(width-285,680,275,25,"ПРОБЕЛ   /   ПРОПУСТИТЬ",14,true);
        }else if(screen==ScreenId.Play){Hud(scale);if(Mobile)DrawMobileControls();}
        else Panels();
        GUI.matrix=previous;
    }
    void Hud(float scale){
        Fill(new Rect(22,22,470,90),Ink);
        Text(38,30,430,24,Chapter.docket,14,true);Text(38,55,436,49,Goal,17);
        var point=eye.WorldToViewportPoint(Target+Vector3.up*1.6f);
        float x=point.z>0?point.x:point.x>.5f?0:1;
        float y=point.z>0?1-point.y:.5f;
        Text(Mathf.Clamp(x*width,30,width-95),Mathf.Clamp(y*720,118,515),90,28,
            "◆ "+Mathf.RoundToInt(Vector3.Distance(Feet,Target))+" м",17,true);
        Fill(new Rect(width/2-2,358,4,4),Color.white);
        if(near>=0 && !string.IsNullOrEmpty(prompt)){
            Fill(new Rect(width/2-230,402,460,54),Ink);Text(width/2-220,404,440,50,prompt,17,true);
        }
        if(subtitleLeft>0){
            Fill(new Rect(width/2-400,523,800,82),Ink);
            Text(width/2-382,524,766,80,subtitle,18);
        }
        Fill(new Rect(22,632,260,64),Ink);Text(35,638,240,52,$"{run.hp}   ЗДОРОВЬЕ       + {run.meds}",18,true);
        Fill(new Rect(width-330,632,308,64),Ink);
        Text(width-315,638,290,52,Gear.name+"    "+(reload>0?"…":$"{run.ammo[run.slot]} / {run.reserve[run.slot]}"),19,true);
        if(!Mobile)Text(width/2-182,648,374,36,"J   ЖУРНАЛ      TAB   КАРТА      ESC   ПАУЗА",14);
    }
    void Conversation(){
        float w=Mathf.Min(684,width*.55f);
        GUI.BeginGroup(new Rect(width-w-26,30,w,660));
        Fill(new Rect(0,0,w,660),new Color(.018f,.052f,.067f,.96f));
        Fill(new Rect(0,0,4,660),Aqua);
        Text(32,20,w-70,29,Chapter.docket,15,true);
        Text(32,56,w-70,62,Chapter.person,43);
        Text(32,118,w-70,28,Chapter.role.ToUpperInvariant(),15,true);
        Text(32,153,w-62,175,string.Join("\n\n",run.Alternate?Chapter.alternate:Chapter.lines),18);
        for(int i=0;i<3;i++)
            if(Button(30,338+i*80,w-60,(i+1)+"    "+Chapter.options[i].text,false,71)) Reply(i);
        if(Button(30,590,w-60,"ЗАВЕРШИТЬ РАЗГОВОР    /    ESC"))SetScreen(ScreenId.Play);
        GUI.EndGroup();
    }
    void Panels(){
        if(screen==ScreenId.Talk){Conversation();return;}
        Fill(new Rect(0,0,width,720),new Color(0,0,0,.55f));
        GUI.BeginGroup(new Rect(width/2-465,50,930,620));
        Fill(new Rect(0,0,930,620),Ink);
        Text(42,22,846,30,Chapter.docket,15,true);
        bool close=true;
        switch(screen){
        case ScreenId.Task:
            Text(42,56,846,68,Chapter.task,36);
            if(run.chapter==0){
                Text(42,130,846,56,"Мара видела Соню в жёлтой куртке. Из приёмной её забрала Елена.");
                for(int i=0;i<4;i++)if(Button(42,200+i*57,846,(i+1)+"   "+Records[i],choice==i))choice=i;
                if(Button(42,540,400,"СВЕРИТЬ    /    ENTER",true))Confirm(choice);
            }else if(run.chapter==1){
                Text(42,135,846,60,"На служебной карточке отмечена рабочая частота 07.4.");
                if(Button(42,252,196,"←   НИЖЕ"))Tune(-1);
                if(Button(680,252,208,"ВЫШЕ   →"))Tune(1);
                Text(365,202,240,130,Frequencies[frequency],76);
                Fill(new Rect(45,344,834,8),Color.gray);
                Fill(new Rect(45,344,8.34f*new[]{9,23,48,100,53,20}[frequency],8),Aqua);
                if(Button(42,540,400,"ПОДТВЕРДИТЬ    /    ENTER",true))Confirm(frequency);
            }else{
                Text(42,155,840,90,"Батареи хватит только на один запуск. Решение нельзя отменить.",22);
                if(Button(42,270,846,"1    Передать список и координаты. Нижние ворота останутся закрыты."))Confirm(0);
                if(Button(42,335,846,"2    Открыть нижние ворота. Передать список уже не получится."))Confirm(1);
            }
            Text(42,445,840,62,feedback,17,true);break;
        case ScreenId.Read:
            Text(42,65,840,64,heading,42);Text(42,135,846,350,bodyText,21);break;
        case ScreenId.Map:
            Text(42,60,840,58,"КАРТА РАЙОНА",40);
            Fill(new Rect(42,127,550,410),new Color(.08f,.13f,.15f));
            foreach(var b in Level.boxes){
                if(b.y.magnitude<.6f)continue;
                float w=(Mathf.Abs(b.x.x)+Mathf.Abs(b.z.x))*3,h=(Mathf.Abs(b.x.z)+Mathf.Abs(b.z.z))*3;
                Fill(new Rect(317+b.p.x*3-w/2,332-b.p.z*3-h/2,w,h),new Color(.28f,.37f,.38f));
            }
            Fill(new Rect(312+Feet.x*3,327-Feet.z*3,10,10),Color.white);
            Fill(new Rect(310+Target.x*3,325-Target.z*3,14,14),Aqua);
            Text(625,170,250,42,"БЕЛЫЙ  /  ВЫ",16);Text(625,225,250,45,"БИРЮЗОВЫЙ  /  ЦЕЛЬ",16,true);
            Text(625,290,240,155,Goal);break;
        case ScreenId.Journal:
            Text(42,56,846,65,"ПОЛЕВОЙ ЖУРНАЛ",40);Text(42,124,846,55,Goal,20,true);
            label.font=regular;label.fontSize=19;
            float height=label.CalcHeight(new GUIContent(run.journal),800)+35;
            scroll=GUI.BeginScrollView(new Rect(42,185,845,330),scroll,new Rect(0,0,805,height));
            Text(0,0,800,height,run.journal);GUI.EndScrollView();break;
        case ScreenId.Pause:
            if(Button(42,470,440,"НАСТРОЙКИ"))OpenSettings();
            Text(42,68,840,65,"ПАУЗА",46);
            Text(42,145,840,170,Mobile?"Слева: движение. Справа: обзор свайпом. Действия, карта и журнал доступны на экране.":"WASD    Движение      Shift    Бег      Ctrl    Присесть      Пробел    Прыжок\nE    Взаимодействие      H    Аптечка      1 / 2    Смена слота\nЛКМ    Действие      ПКМ    Прицел      R    Перезарядка\nJ    Журнал      Tab    Карта      Esc    Назад",20);
            if(Button(42,340,440,"СОХРАНИТЬ И ВЫЙТИ В МЕНЮ")){Save();Title();}
            if(Button(42,405,440,"ЗАКРЫТЬ ИГРУ")) Application.Quit();
            break;
        case ScreenId.Dead:
            close=false;Text(42,90,835,80,"СВЯЗЬ ПОТЕРЯНА",49);
            if(Button(42,320,500,"ВЕРНУТЬСЯ К СОХРАНЕНИЮ",true))Continue();
            if(Button(42,390,500,"В МЕНЮ"))Title();break;
        case ScreenId.End:
            close=false;
            var ending=story.endings[run.branch];
            Text(42,80,840,85,ending.title,54);Text(42,182,830,205,ending.sub+"\n\n"+run.EndText(ending),22);
            if(Button(42,500,380,"В МЕНЮ",true))Title();break;
        }
        if(close && Button(632,540,256,"К ВЫЛАЗКЕ    /    ESC"))SetScreen(ScreenId.Play);
        GUI.EndGroup();
    }
}
