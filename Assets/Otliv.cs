using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class Otliv : MonoBehaviour
{
    enum ScreenId { Title, Prologue, Play, Pause, Journal, Map, Talk, Task, Read, Dead, End }
    ScreenId screen;
    Story story;
    Journey run;
    PortWorld world;
    PortWorld.Level Level => world.level;
    Story.Chapter Chapter => story.chapters[run.chapter];
    Story.Gear Gear => story.gear[run.kit[run.slot]];
    CharacterController body;
    Camera eye;
    Material sky;
    bool flashlight;
    AudioSource ambient,effects,voice,offshore;
    float hornTimer;
    float pitch,vertical,reload,cooldown,invulnerable,subtitleLeft,shotTime,steps;
    int shot,choice,frequency,near,burst;
    string prompt,subtitle,heading,bodyText,feedback;
    Vector2 scroll;
    readonly Queue<Story.Line> radio=new Queue<Story.Line>();
    readonly int[] health=new int[32];
    readonly float[] alert=new float[32];
    readonly int[] plan=new int[10];
    string FileName => Path.Combine(Application.persistentDataPath,"OtlivUnity-v1.json");
    Vector3 Feet => body.transform.position;
    Vector3 Target => Level.targets[run.step==0 || run.cover>0?0:run.step==1?2:3];
    string Goal => run.cover>0?$"Прикрой Дениса у заслонки · {Mathf.CeilToInt(run.cover)} с":
        run.step==0?Level.goal:run.step==1?Chapter.task:Chapter.after;

    void Start(){
        if(DesktopGraphics.Restore()){enabled=false;return;}
        if(Mobile){Application.targetFrameRate=30;Screen.sleepTimeout=SleepTimeout.NeverSleep;}
        story=JsonUtility.FromJson<Story>(OtlivStreaming.Text("story.json"));
        body=new GameObject("Никита").AddComponent<CharacterController>();
        body.height=1.78f; body.radius=.32f; body.center=Vector3.up*.89f; body.stepOffset=.36f;
        eye=new GameObject("Main Camera").AddComponent<Camera>();
        eye.tag="MainCamera";
        eye.nearClipPlane=.035f; eye.farClipPlane=340;
        eye.clearFlags=CameraClearFlags.Skybox;
        sky=new Material(Resources.Load<Shader>("PortSky"));
        RenderSettings.skybox=sky;
        HarbourLight.Setup(eye);
        eye.backgroundColor=new Color(.52f,.64f,.71f);
        eye.gameObject.AddComponent<AudioListener>();
        ambient=gameObject.AddComponent<AudioSource>();
        effects=gameObject.AddComponent<AudioSource>();
        voice=gameObject.AddComponent<AudioSource>();
        ambient.clip=Resources.Load<AudioClip>("ambience");
        offshore=new GameObject("Внешний рейд").AddComponent<AudioSource>();
        offshore.transform.position=new Vector3(-24,3,-83);
        offshore.clip=Resources.Load<AudioClip>("Breakwater");
        offshore.spatialBlend=.86f; offshore.minDistance=18; offshore.maxDistance=130;
        offshore.dopplerLevel=0; offshore.volume=.32f;
        ambient.loop=true; ambient.volume=.3f; ambient.Play();
        run=new Journey();
        LoadLevel();
        Title();
    }
    void Title(){
        SetScreen(ScreenId.Title);
        eye.transform.position=new Vector3(23,12.7f,-57.5f);
        eye.transform.LookAt(new Vector3(0,3,-20));
        eye.fieldOfView=54;
    }
    void SetScreen(ScreenId next){
        if(Mobile && next!=screen)ClearMobileTouch();
        if(screen==ScreenId.Talk && next!=ScreenId.Talk){View(); eye.fieldOfView=70;}
        screen=next;
        if(next!=ScreenId.Play) Shader.SetGlobalFloat("_PortLamp",0);
        bool play=next==ScreenId.Play;
        world.running=play || next==ScreenId.Talk;
        if(!Mobile){Cursor.lockState=play?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!play;}
        world.firstPerson=next!=ScreenId.Talk && next!=ScreenId.Prologue && next!=ScreenId.Title && next!=ScreenId.End;
        feedback=""; scroll=Vector2.zero;
    }
    void Save(){
        string tmp=FileName+".tmp";
        File.WriteAllText(tmp,JsonUtility.ToJson(run));
        if(File.Exists(FileName)) File.Replace(tmp,FileName,null);
        else File.Move(tmp,FileName);
    }
    void LoadLevel(){
        var previous=world;
        if(world){ world.gameObject.SetActive(false); Destroy(world.gameObject); }
        world=new GameObject("Отлив · "+Chapter.name).AddComponent<PortWorld>();
        sky.mainTexture=Resources.Load<Texture2D>(run.chapter==1?"overcast_2k":"sunrise_2k");
        HarbourLight.Weather(run.chapter);
        world.state=run; world.view=eye.transform; world.Load(run.chapter,previous);
        var rng=new System.Random(run.seed);
        var bag=new List<int>();
        for(int i=1;i<story.gear.Length;i++) bag.Add(i);
        for(int i=0;i<10;i++){int j=rng.Next(bag.Count); plan[i]=bag[j]; bag.RemoveAt(j);}
        for(int i=0;i<32;i++){health[i]=68; alert[i]=0;}
        if(run.cover>0) Reinforce();
        body.enabled=false;
        body.transform.SetPositionAndRotation(Level.spawn+Vector3.up*.06f,Quaternion.Euler(0,Level.yaw,0));
        body.enabled=true;
        pitch=vertical=cooldown=reload=subtitleLeft=0; burst=0; invulnerable=1;
        eye.fieldOfView=70;
        offshore.Stop(); hornTimer=3.8f;
        radio.Clear(); voice.Stop();
        foreach(var line in Chapter.intro) radio.Enqueue(line);
        if(!run.journal.Contains(Chapter.intro_log)) run.journal+="\n"+Chapter.intro_log;
        Physics.SyncTransforms();
        View();
    }
    void Begin(int chapter,bool prologue){
        run=new Journey{seed=UnityEngine.Random.Range(1,1000000),chapter=chapter};
        LoadLevel();
        shot=0; shotTime=0;
        SetScreen(prologue?ScreenId.Prologue:ScreenId.Play);
        Save();
    }
    void SkipPrologue(){View();eye.fieldOfView=70;SetScreen(ScreenId.Play);}
    void Continue(){
        run=JsonUtility.FromJson<Journey>(File.ReadAllText(FileName));
        LoadLevel(); SetScreen(ScreenId.Play);
    }
    void View(){
        eye.transform.SetPositionAndRotation(Feet+Vector3.up*(body.height-.21f),body.transform.rotation*Quaternion.Euler(pitch,0,0));
    }
    void PlayClip(string id){
        var sound=Resources.Load<AudioClip>(id);
        if(sound) effects.PlayOneShot(sound,.65f);
    }
    void Message(string text,float time=3){subtitle=text;subtitleLeft=time;}
    void OnApplicationPause(bool paused){
        if(Mobile && paused && world && screen==ScreenId.Play){Save();SetScreen(ScreenId.Pause);}
    }
    void Update(){
        if(!world)return;
        UpdateMobile();
        float dt=Mathf.Min(Time.deltaTime,.1f);
        bool escape=Input.GetKeyDown(KeyCode.Escape)||Pressed(TouchAction.Pause);
        if(settingsOpen){if(escape)settingsOpen=false;return;}
        if(screen==ScreenId.Prologue){
            var s=story.shots[shot];
            shotTime+=dt;
            float t=Mathf.Clamp01(shotTime/s.duration);
            eye.transform.position=Vector3.Lerp(s.eye_a,s.eye_b,t);
            eye.transform.LookAt(Vector3.Lerp(s.at_a,s.at_b,t));
            eye.fieldOfView=s.fov;
            if(t>=1){shot++;shotTime=0;}
            if(escape || Input.GetKeyDown(KeyCode.Space) || shot>=story.shots.Length){
                SkipPrologue();
            }
            return;
        }
        if(screen==ScreenId.Talk)FrameSpeaker(dt);
        if(screen!=ScreenId.Play){
            if(escape && screen!=ScreenId.Title && screen!=ScreenId.Dead && screen!=ScreenId.End ||
               screen==ScreenId.Map && Input.GetKeyDown(KeyCode.Tab) ||
               screen==ScreenId.Journal && Input.GetKeyDown(KeyCode.J)) SetScreen(ScreenId.Play);
            else PanelKeys();
            return;
        }
        if(escape){SetScreen(ScreenId.Pause);return;}
        if(Input.GetKeyDown(KeyCode.J)||Pressed(TouchAction.Journal)){SetScreen(ScreenId.Journal);return;}
        if(Input.GetKeyDown(KeyCode.Tab)||Pressed(TouchAction.Map)){SetScreen(ScreenId.Map);return;}
        if(run.chapter==0 && (hornTimer-=dt)<=0){
            offshore.Play(); hornTimer=UnityEngine.Random.Range(48f,86f);
        }
        subtitleLeft-=dt;
        if(subtitleLeft<=0 && radio.Count>0){
            var line=radio.Dequeue();
            var clip=Resources.Load<AudioClip>(line.clip);
            if(clip) voice.PlayOneShot(clip);
            Message(line.who+"   /   "+line.text,Mathf.Max(4,line.text.Length*.065f));
        }
        if(Input.GetKeyDown(KeyCode.F)||Pressed(TouchAction.Lamp)){flashlight=!flashlight;PlayClip("switch");}
        Shader.SetGlobalFloat("_PortLamp",flashlight?1:0);
        Walk(dt); Fight(dt);
        if(Feet.y< -12){Continue();return;}
        Enemies(dt);
        if(run.hp<=0){SetScreen(ScreenId.Dead);return;}
        if(run.cover>0){
            run.TickCover(dt,Vector3.Distance(Feet,Level.targets[0]));
            if(run.safe){world.Refresh(); run.meds++; PlayClip("pump"); Save();}
        }
        FindInteraction();
        if((Input.GetKeyDown(KeyCode.E)||Pressed(TouchAction.Use)) && near>=0) Use();
    }
    void FrameSpeaker(float dt){
        var at=Level.targets[0];
        var from=Feet-at;from.y=0;
        if(from.sqrMagnitude<.001f)from=-body.transform.forward;
        var aim=at+Vector3.up*(run.chapter==0?1.36f:1.44f);
        var position=aim+from.normalized*Mathf.Clamp(from.magnitude,1.35f,2.25f)+Vector3.up*.18f;
        if(Physics.Linecast(aim,position,out var hit) && hit.collider!=body)position=hit.point+hit.normal*.12f;
        float fov=41;
        var look=Quaternion.LookRotation(aim-position);
        float angle=Mathf.Atan(.55f*Mathf.Tan(.5f*fov*Mathf.Deg2Rad)*eye.aspect)*Mathf.Rad2Deg;
        var rotation=look*Quaternion.Euler(0,angle,0);
        float k=1-Mathf.Exp(-dt*13);
        eye.transform.SetPositionAndRotation(Vector3.Lerp(eye.transform.position,position,k),
            Quaternion.Slerp(eye.transform.rotation,rotation,k));
        eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,fov,k);
    }
    void Walk(float dt){
        body.transform.Rotate(0,Mobile?lookDelta.x:Input.GetAxisRaw("Mouse X")*2.1f,0);
        pitch=Mathf.Clamp(pitch-(Mobile?lookDelta.y:Input.GetAxisRaw("Mouse Y")*2.1f),-85,85);
        bool crouch=Input.GetKey(KeyCode.LeftControl)||mobileCrouch;
        bool aim=Mobile?Held(TouchAction.Aim):Input.GetMouseButton(1);
        float h=crouch?1.22f:1.78f;
        if(h<body.height || h>body.height && !Physics.Raycast(Feet+Vector3.up*1.2f,Vector3.up,.62f)){
            body.height=h; body.center=Vector3.up*(h/2);
        }
        float speed=(crouch?2.2f:aim?3:(Input.GetKey(KeyCode.LeftShift)||mobileSprint)?7:4.55f)*Gear.speed;
        float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        var axis=Mobile?new Vector3(stick.x,0,-stick.y):new Vector3(x,0,z).normalized;
        var move=body.transform.TransformDirection(axis)*speed;
        vertical=body.isGrounded?((Input.GetKeyDown(KeyCode.Space)||Pressed(TouchAction.Jump))?6:-2):vertical-18*dt;
        body.Move((move+Vector3.up*vertical)*dt);
        if(body.isGrounded && move.sqrMagnitude>0 && (steps-=dt)<=0){PlayClip("step");steps=1.95f/speed;}
        eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,aim?70-Gear.fov_drop:70,dt*14);
        View();
    }
    void Fight(float dt){
        cooldown-=dt; invulnerable-=dt; world.recoil=Mathf.Max(0,world.recoil-dt*7);
        if((Input.GetKeyDown(KeyCode.H)||Pressed(TouchAction.Med)) && run.hp<100 && run.meds>0){
            run.hp=Math.Min(100,run.hp+50);run.meds--;PlayClip("pickup");
        }
        if(run.kit[1]>=0 && (Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Alpha2)||Input.mouseScrollDelta.y!=0||Pressed(TouchAction.Swap))){
            run.slot=Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:1-run.slot;
            reload=0;burst=0;PlayClip("switch");
        }
        int s=run.slot;
        if(reload>0){
            reload-=dt;
            if(reload<=0){int n=Math.Min(Gear.mag-run.ammo[s],run.reserve[s]);run.ammo[s]+=n;run.reserve[s]-=n;}
            return;
        }
        if((Input.GetKeyDown(KeyCode.R)||Pressed(TouchAction.Reload)) && run.reserve[s]>0 && run.ammo[s]<Gear.mag){
            reload=Gear.reload; burst=0;PlayClip("reload");return;
        }
        if(cooldown>0 || run.ammo[s]<=0)return;
        if(Mobile?Pressed(TouchAction.Fire):Input.GetMouseButtonDown(0)) burst=Gear.mode=="burst"?3:1;
        if(burst<=0 && !(Gear.mode=="auto" && (Mobile?Held(TouchAction.Fire):Input.GetMouseButton(0))))return;
        burst=Math.Max(0,burst-1);
        run.ammo[s]--; cooldown=Gear.delay; world.recoil=1; PlayClip("fire");
        for(int i=0;i<world.actors.Length;i++)
            if(Vector3.Distance(Feet,world.actors[i])<Gear.noise) alert[i]=7;
        for(int j=0;j<Gear.pellets;j++){
            Vector3 origin=eye.transform.position;
            Vector3 dir=(eye.transform.forward+UnityEngine.Random.insideUnitSphere*Gear.spread).normalized;
            float range=Physics.Raycast(origin,dir,out var hit,Gear.range)?hit.distance:Gear.range;
            int victim=-1;
            for(int i=0;i<world.actors.Length;i++){
                if(run.cleared[i]) continue;
                var offset=world.actors[i]+Vector3.up*.95f-origin;
                float along=Vector3.Dot(offset,dir);
                var diff=offset-dir*along;
                if(along>0 && along<range && Mathf.Abs(diff.y)<.92f && diff.x*diff.x+diff.z*diff.z<.18f){
                    range=along;victim=i;
                }
            }
            if(victim>=0){
                PlayClip("body");
                if((health[victim]-=Gear.hit)<=0) run.cleared[victim]=true;
            }
        }
    }
    void Reinforce(){
        var points=new[]{new Vector3(-18,.05f,-38),new Vector3(-15,.05f,-34.2f),new Vector3(1.7f,.05f,-37.3f)};
        world.AddActors(points);
        for(int i=Level.enemies.Length;i<world.actors.Length;i++) alert[i]=20;
    }
    void Enemies(float dt){
        for(int i=0;i<world.actors.Length;i++){
            if(run.cleared[i])continue;
            var p=world.actors[i];
            var diff=Feet-p;diff.y=0;
            float d=diff.magnitude;
            alert[i]-=dt;
            if(d>11 && alert[i]<=0 || Mathf.Abs(Feet.y-p.y)>2.5f)continue;
            if(Physics.Linecast(p+Vector3.up,Feet+Vector3.up,out var obstruction) && obstruction.collider!=body)continue;
            if(d<1.38f){
                if(invulnerable<=0){world.Strike(i);run.hp-=12;invulnerable=1;PlayClip("hurt");}
            } else {
                var next=p+diff.normalized*(dt*2.6f);
                if(Physics.Raycast(next+Vector3.up*.55f,Vector3.down,out var floor,1.65f) && floor.collider!=body)
                    world.actors[i]=floor.point;
            }
        }
    }
}
