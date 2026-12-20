using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace Northfall
{
    [DefaultExecutionOrder(-50)]
    public sealed partial class Entry : MonoBehaviour
    {
        public Library library;
        public Camera View {get;private set;}
        public ScreenMode Mode=>mode;
        State state,saved;
        Rules rules;
        Settings options;
        Surface ui;
        ScreenMode mode=ScreenMode.Loading,returnMode;
        Landscape world;
        CharacterController body;
        Transform hands;
        GameObject axe,hammer,pistol,support;
        Light sun,flash;
        AudioSource audioOut,air;
        float lastSave,tipUntil,hurtUntil,hitUntil,fall,stepTime,bob,lightTime,flashTime;
        string tip,clock;
        int lastMinute=-1;
        Material sky;
        bool playing,ready;
        void Awake()
        {
            View=new GameObject("Взгляд",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            View.tag="MainCamera";View.nearClipPlane=.034f;View.useOcclusionCulling=true;
            View.transform.SetParent(transform,false);
            View.clearFlags=CameraClearFlags.Skybox;
            View.backgroundColor=new Color(.13f,.23f,.27f);
            audioOut=View.gameObject.AddComponent<AudioSource>();
            air=View.gameObject.AddComponent<AudioSource>();
            sun=new GameObject("Солнце",typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(transform,false);sun.type=LightType.Directional;
            sun.shadowBias=.035f;sun.shadowNormalBias=.35f;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            Input.simulateMouseWithTouches=false;
            options=Settings.Read(); saved=Store.Load();
        }
        IEnumerator Start()
        {
            if(!library)
            {
                ResourceRequest req=Resources.LoadAsync<Library>("Northfall");yield return req;
                library=(Library)req.asset;
            }
            if(!library)throw new InvalidOperationException("Run Northfall / Prepare project first.");
            library.Prepare();
            sky=new Material(library.sky);RenderSettings.skybox=sky;
            ui=new Surface(library,transform);
            var controller=new GameObject("Игрок");controller.layer=2;
            controller.transform.SetParent(transform,false);
            body=controller.AddComponent<CharacterController>();body.enabled=false;
            body.radius=.32f;body.height=1.8f;body.center=.9f*Vector3.up;
            body.skinWidth=.035f;body.stepOffset=.43f;body.slopeLimit=50;body.minMoveDistance=0;
            hands=new GameObject("Снаряжение").transform;hands.SetParent(View.transform,false);
            library.Create("Grip",hands,Vector3.zero);
            support=library.Create("Grip",hands,Vector3.zero);
            support.transform.localScale=new Vector3(-1,1,1);
            axe=library.Create("Axe",hands,Vector3.zero);
            hammer=library.Create("Hammer",hands,Vector3.zero);
            pistol=library.Create("Pistol",hands,Vector3.zero);
            flash=new GameObject("Вспышка",typeof(Light)).GetComponent<Light>();flash.type=LightType.Point;
            flash.transform.SetParent(hands,false);flash.transform.localPosition=new Vector3(0,.068f,.215f);
            flash.color=new Color(1,.54f,.18f);flash.intensity=4;flash.range=4;flash.enabled=false;
            hands.gameObject.SetActive(false);
            air.clip=library.Audio("wind");air.volume=.29f;air.loop=true;air.Play();
            ready=true;Title();
#if UNITY_EDITOR
            if(BatchTest)StartCoroutine(CheckPlayMode());
#endif
        }
        void Title()
        {
            playing=false;body.enabled=false;hands.gameObject.SetActive(false);ClearGhost();
            if(world!=null)world.Dispose();
            state=State.Fresh(735);world=new Landscape(library,state,transform);
            ApplySettings();SetMode(ScreenMode.Title);lightTime=0;
            View.fieldOfView=58;View.transform.position=new Vector3(-12,13,-717);
            View.transform.LookAt(new Vector3(10,11,-663));
            Lighting(17.2f);
        }
        void Launch(State load)
        {
            SetMode(ScreenMode.Loading);StartCoroutine(EnterIsland(load));
        }
        IEnumerator EnterIsland(State load)
        {
            yield return null;
            world.Dispose();
            state=load??State.Fresh(Random.Range(1,10000000));rules=new Rules(state);
            world=new Landscape(library,state,transform);
            if(load==null)state.y=world.Map.Ground(state.x,state.z)+.22f;
            ApplySettings();
            var pos=new Vector3(state.x,Mathf.Max(state.y,world.Map.Ground(state.x,state.z)+.05f),state.z);
            body.transform.position=pos;
            View.transform.position=pos+Vector3.up*1.6f;
            while(!world.Stream(pos,5))yield return null;
            Physics.SyncTransforms();
            body.enabled=true;
            tipUntil=0;
            plan=-1;target=null;reload=fall=kick=swing=fireDelay=0;run=crouch=false;
            lastSave=Time.unscaledTime;playing=true;lastMinute=-1;lightTime=0;
            SetMode(state.health<=0?ScreenMode.Death:ScreenMode.Playing);
            if(load==null){SaveGame(false);Tip("Обыщите ящик на берегу. Используйте кнопку с ладонью.",5);}
        }
        void ApplySettings()
        {
            int tier=options.quality=Mathf.Clamp(options.quality,0,3);
            options.scale=Mathf.Clamp(options.scale,0,4);
            var current=library.profiles[tier*5+options.scale];
            if(QualitySettings.renderPipeline!=current)QualitySettings.renderPipeline=current;
            QualitySettings.vSyncCount=0;QualitySettings.lodBias=.65f+tier*.26f;
            QualitySettings.globalTextureMipmapLimit=tier==0?1:0;
            Application.targetFrameRate=options.fast?120:60;
            sun.shadows=tier==0?LightShadows.None:tier==3?LightShadows.Soft:LightShadows.Hard;
            AudioListener.volume=options.volume;
            world.SetDetail(tier);
            View.farClipPlane=world.FogEnd+50;
            RenderSettings.fogStartDistance=world.FogEnd*.29f; RenderSettings.fogEndDistance=world.FogEnd;
        }
        void Lighting(float hour)
        {
            int m=(int)(hour*60);
            if(m!=lastMinute){lastMinute=m;clock=(m/60).ToString("00")+"  :  "+(m%60).ToString("00");}
            float angle=(hour-6)*15, height=Mathf.Sin(angle*Mathf.Deg2Rad);
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.18f,height));
            float warmth=Mathf.Clamp01(1-Mathf.Abs(height)*2.1f)*day;
            var rot=Quaternion.Euler(angle,-35,0);
            Vector3 solar=-(rot*Vector3.forward);
            sun.transform.rotation=height<-.08f?Quaternion.Euler(angle+180,-35,0):rot;
            sun.color=Color.Lerp(new Color(.45f,.61f,.93f),Color.Lerp(new Color(1,.964f,.89f),new Color(1,.56f,.31f),warmth),day);
            sun.intensity=Mathf.Lerp(.29f,1.48f,day);
            RenderSettings.ambientLight=Color.Lerp(new Color(.195f,.235f,.315f),new Color(.65f,.7f,.75f),day);
            RenderSettings.fogColor=Color.Lerp(new Color(.047f,.077f,.144f),Color.Lerp(new Color(.67f,.8f,.86f),new Color(.99f,.69f,.5f),warmth),day);
            sky.SetVector("_SunDir",solar);sky.SetFloat("_Day",day);
            sky.SetColor("_Horizon",RenderSettings.fogColor);
        }
        void Update()
        {
            if(!ready)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.075f);
            InputFrame();
            if(mode==ScreenMode.Playing)
            {
                state.Tick(dt,run && stick.sqrMagnitude>.1f);
                MovePlayer(dt);world.Stream(body.transform.position);
                Scan();Preview();Actions(dt);
                if((lightTime-=dt)<=0){Lighting(state.hour);lightTime=.15f;}
                if(state.health<=0)Die();
                if(Time.unscaledTime-lastSave>40)SaveGame(false);
            }
            else if(!playing && mode!=ScreenMode.Loading)
            {
                View.transform.rotation=Quaternion.Euler(3,14+Mathf.Sin(Time.unscaledTime*.09f)*6,0);
                world.Stream(View.transform.position,2);
            }
            if(mode!=ScreenMode.Loading)
            {
                world.Draw(View.transform.position,View.transform.position,mode==ScreenMode.Playing?dt:0,Hurt);
                if(mode==ScreenMode.Playing && state.health<=0)Die();
            }
            PaintUI();
        }
        void MovePlayer(float dt)
        {
            float sensitivity=options.sensitivity*(aim?.087f:.156f);
            state.yaw=Mathf.Repeat(state.yaw+look.x*sensitivity,360);
            state.pitch=Mathf.Clamp(state.pitch+look.y*sensitivity,-86,86);
            var pos=body.transform.position;
            bool swimming=pos.y<-.85f;
            bool low=crouch || (body.height<1.6f && Physics.CheckSphere(pos+Vector3.up*1.5f,.3f,Physics.DefaultRaycastLayers));
            float h=low?1.18f:1.8f;
            if(body.height!=h){body.height=h;body.center=Vector3.up*(h*.5f);}
            float speed=swimming?2.8f:low?2.3f:aim?2.8f:run?7.2f:4.6f;
            var velocity=Quaternion.Euler(0,state.yaw,0)*new Vector3(stick.x,0,stick.y)*speed;
            if(swimming)fall=Mathf.Clamp((-.88f-pos.y)*6,-2,4)+(jump?2:0);
            else if(body.isGrounded)fall=jump && !low?6.6f:-2.2f;
            else fall=Mathf.Max(fall-19.62f*dt,-42);
            var collision=body.Move((velocity+Vector3.up*fall)*dt);
            if((collision&CollisionFlags.Above)!=0)fall=Mathf.Min(0,fall);
            if(body.isGrounded && fall< -12){Hurt((-fall-12)*4);fall=-2;}
            pos=body.transform.position;
            if(Mathf.Abs(pos.x)>987 || Mathf.Abs(pos.z)>987 || pos.y< -6)
            {
                pos.x=Mathf.Clamp(pos.x,-986,986);pos.z=Mathf.Clamp(pos.z,-986,986);
                pos.y=Mathf.Max(pos.y,Mathf.Max(-.9f,world.Map.Ground(pos.x,pos.z)+.24f));
                Warp(pos);
            }
            state.x=pos.x;state.y=pos.y;state.z=pos.z;
            float moving=body.isGrounded?velocity.magnitude:0;
            bob+=moving*dt*2.35f;
            if(moving>1 && (stepTime-=dt)<0)
            {
                Play(Number(Random.Range(0,3)),.27f);stepTime=2.05f/speed;
            }
            kick=Mathf.MoveTowards(kick,0,dt*12);
            View.transform.SetPositionAndRotation(pos+Vector3.up*(h-.17f+.0035f*moving*Mathf.Sin(bob*2)),
                Quaternion.Euler(state.pitch-kick,state.yaw,0));
            View.fieldOfView=Mathf.Lerp(View.fieldOfView,aim?state.Held==Item.Pistol?46:58:74,dt*12);
        }
        void Warp(Vector3 p)
        {
            body.enabled=false;body.transform.position=p;body.enabled=true;fall=0;
        }
        void Hurt(float amount)
        {
            state.health=Mathf.Max(0,state.health-amount);
            hurtUntil=Time.unscaledTime+.31f;Play("creature_hurt_02",.4f);
        }
        void Die(){SetMode(ScreenMode.Death);SaveGame(false);}
        void Respawn()
        {
            state.Respawn();
            var d=state.drops[state.drops.Count-1];d.y=Mathf.Max(-.08f,d.y);world.AddDrop(d);
            state.y=world.Map.Ground(state.x,state.z)+.15f;
            var place=new Vector3(state.x,state.y,state.z);
            world.Stream(place,10);Physics.SyncTransforms();Warp(place);
            run=crouch=false;CancelReload();plan=-1;target=null;SetMode(ScreenMode.Playing);SaveGame(false);
        }
        void Tip(string message,float duration=2.45f){tip=message;tipUntil=Time.unscaledTime+duration;}
        void Play(string clip,float volume=.72f)=>audioOut.PlayOneShot(library.Audio(clip),volume);
        bool SaveGame(bool tell)
        {
#if UNITY_EDITOR
            if(BatchTest)return true;
#endif
            lastSave=Time.unscaledTime;
            if(playing)world.Snapshot();
            bool ok=playing && Store.Save(state);
            if(tell || !ok)Tip(ok?"Прогресс сохранён":"Ошибка сохранения");return ok;
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && mode==ScreenMode.Playing)SetMode(ScreenMode.Pause);
        }
        void OnApplicationPause(bool paused)
        {
            if(!paused || !playing)return;
            if(mode==ScreenMode.Playing)SetMode(ScreenMode.Pause);
            SaveGame(false);
        }
        void OnApplicationQuit(){if(playing)SaveGame(false);}
        void OnDestroy(){if(world!=null)world.Dispose();if(sky)Destroy(sky);}
    }
}
