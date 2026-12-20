using System.Collections.Generic;
using UnityEngine;
using static Northfall.Surface;

namespace Northfall
{
    public enum ScreenMode { Loading, Title, NewRun, Playing, Inventory, Workshop, Pause, Options, Layout, Death, Credits }
    public sealed partial class Entry
    {
        const int Move=1,Fire=2,Aim=3,Jump=4,Duck=5,Run=6,Use=7,Reload=8,Pack=9,Build=10,Pause=11,
            StartNew=20,Continue=21,Tune=22,Back=23,Edit=24,Restore=25,ToMenu=26,Save=27,
            Revive=28,ApplyNew=29,Fast=30,Info=31,Upgrade=32,Dismantle=33,CancelBuild=34,Rotate=35,
            Eat=36,Drop=37,PlusSens=38,MinusSens=39,PlusScale=40,MinusScale=41,PlusVolume=42,MinusVolume=43,Monitor=44,
            Hot=100,Slot=200,Craft=300,Plan=400,Tier=500;
        static readonly string[] ControlIcons={"","ring","crosshair","focus","arrow-up-from-line","person-standing","chevrons-up","hand","refresh-cw","backpack","hammer","pause"};
        static readonly float[] Sizes={0,166,108,76,80,68,68,78,66,68,65,56};
        static readonly string[] ItemIcons={"","axe","hammer","pistol","ammo","trees","mountain","gem","droplet","apple","shield-plus","drumstick"};
        static readonly string[] PartIcons={"layers","brick-wall","door-open","house"};
        static readonly string[] QualityNames={"Минимум","Средние","Высокие","Максимум"};
        static readonly int[] Scales={60,70,80,90,100};
        class Finger
        {
            public Vector2 p,start;
            public int id;
        }
        readonly Dictionary<int,Finger> fingers=new Dictionary<int,Finger>();
        bool fire,aim,jump,run,crouch;
        Vector2 stick,look;
        int drag=-1,inspected=-1;
        Vector2 dragPoint;
        float W=>ui.W;
        float H=>ui.H;
        Vector2 Center(int id)
        {
            if(options.positions!=null && options.positions.Length==12 && options.positions[id]!=Vector2.zero)
                return Vector2.Scale(options.positions[id],new Vector2(W,H));
            switch(id)
            {
                case Move:return new Vector2(155,H-180);
                case Fire:return new Vector2(W-182,H-184);
                case Aim:return new Vector2(W-72,H-305);
                case Jump:return new Vector2(W-62,H-157);
                case Duck:return new Vector2(W-72,H-62);
                case Run:return new Vector2(154,H-326);
                case Use:return new Vector2(W-284,H-276);
                case Reload:return new Vector2(W-296,H-137);
                case Pack:return new Vector2(W-180,H-65);
                case Build:return new Vector2(60,H-321);
                default:return new Vector2(W-48,48);
            }
        }
        void SetMode(ScreenMode next)
        {
            mode=next;fingers.Clear();fire=aim=jump=false;stick=look=Vector2.zero;drag=-1;
            if(!Application.isMobilePlatform)
            {
                Cursor.lockState=next==ScreenMode.Playing?CursorLockMode.Locked:CursorLockMode.None;
                Cursor.visible=next!=ScreenMode.Playing;
            }
        }
        void Pointer(int pointer,Vector2 point,TouchPhase phase)
        {
            if(phase==TouchPhase.Began)
            {
                int action=ui.Hit(point);
                if(mode==ScreenMode.Playing && action==0)action=point.x<W*.37f?Move:-1;
                fingers[pointer]=new Finger{id=action,start=point,p=point};
                if(mode==ScreenMode.Inventory && action>=Slot && action<Slot+24){drag=action-Slot;dragPoint=point;}
                if(mode==ScreenMode.Playing)
                {
                    if(action==Jump)jump=true;
                    if(action==Run)run=!run;
                    if(action==Duck){crouch=!crouch;if(crouch)run=false;}
                    if(action==Use)Interact();
                    if(action==Reload)BeginReload();
                    if(action==Fire)pressedFire=true;
                }
                return;
            }
            if(!fingers.TryGetValue(pointer,out var f))return;
            int id=f.id;
            if(mode==ScreenMode.Playing && (id==-1 || id==Fire || id==Aim))look+=point-f.p;
            if(mode==ScreenMode.Layout && id>=Move && id<=Pause)
            {
                if(options.positions==null || options.positions.Length!=12)options.positions=new Vector2[12];
                float r=Sizes[id]*.5f;
                options.positions[id]=new Vector2(Mathf.Clamp(point.x,r,W-r)/W,Mathf.Clamp(point.y,r,H-r)/H);
            }
            f.p=point;
            if(id>=Slot && id<Slot+24)dragPoint=point;
            if(phase!=TouchPhase.Ended && phase!=TouchPhase.Canceled)return;
            fingers.Remove(pointer);
            int over=ui.Hit(point);
            if(phase==TouchPhase.Ended && mode==ScreenMode.Inventory && id>=Slot && id<Slot+24 && over>=Slot && over<Slot+24)
            {
                if(id!=over){rules.Submit(new Command(Order.Move,id-Slot,over-Slot));CancelReload();}
                inspected=over-Slot;
            }
            else if(phase==TouchPhase.Ended && id==over && id>0 && (point-f.start).sqrMagnitude<2400)Tap(id);
            if(id>=Slot && id<Slot+24)drag=-1;
        }
        void InputFrame()
        {
            look=stick=Vector2.zero;fire=aim=false;jump=pressedFire=false;
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch t=Input.GetTouch(i);Pointer(t.fingerId,ui.Point(t.position),t.phase);
            }
            if(!Application.isMobilePlatform && Input.touchCount==0)
            {
                if(mode==ScreenMode.Playing)
                {
                    stick=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                        (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0)).normalized;
                    look=new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"))*13;
                    fire=Input.GetMouseButton(0);pressedFire=Input.GetMouseButtonDown(0);aim=Input.GetMouseButton(1);
                    jump=Input.GetKeyDown(KeyCode.Space);run=Input.GetKey(KeyCode.LeftShift);crouch=Input.GetKey(KeyCode.LeftControl);
                    if(Input.GetKeyDown(KeyCode.E))Interact();
                    if(Input.GetKeyDown(KeyCode.R)){if(plan>=0)turn=(turn+1)%4;else BeginReload();}
                    if(Input.GetKeyDown(KeyCode.B))Tap(Build);
                    if(Input.GetKeyDown(KeyCode.U))Tap(Upgrade);
                    if(Input.GetKeyDown(KeyCode.Delete))Tap(Dismantle);
                    for(int i=0;i<6;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Tap(Hot+i);
                }
                else
                {
                    var p=ui.Point(Input.mousePosition);
                    if(Input.GetMouseButtonDown(0))Pointer(-10,p,TouchPhase.Began);
                    else if(Input.GetMouseButtonUp(0))Pointer(-10,p,TouchPhase.Ended);
                    else if(Input.GetMouseButton(0))Pointer(-10,p,TouchPhase.Moved);
                }
            }
            foreach(var f in fingers.Values)
            {
                if(f.id==Fire)fire=true;
                if(f.id==Aim)aim=true;
                if(f.id==Move)
                {
                    var v=f.p-((f.start-Center(Move)).magnitude<85?Center(Move):f.start);
                    stick=Vector2.ClampMagnitude(new Vector2(v.x,-v.y)/61,1);
                }
            }
            if(Input.GetKeyDown(KeyCode.Tab) && (mode==ScreenMode.Playing || mode==ScreenMode.Inventory))Tap(mode==ScreenMode.Playing?Pack:Back);
            if(Input.GetKeyDown(KeyCode.Escape))Tap(mode==ScreenMode.Playing?(plan>=0?CancelBuild:Pause):Back);
        }
        void Tap(int id)
        {
            if(id>=Tier){options.quality=id-Tier;ApplySettings();return;}
            if(id>=Plan){plan=id-Plan;turn=0;SetMode(ScreenMode.Playing);return;}
            if(id>=Craft)
            {
                if(rules.Submit(new Command(Order.Craft,id-Craft))){Play("item_wood_01");Tip("Создано  /  "+Rules.Book[id-Craft].output.Title);}
                else Tip("Мало ресурсов или места");
                return;
            }
            if(id>=Hot){state.selected=id-Hot;CancelReload();plan=-1;return;}
            switch(id)
            {
                case Pause:SetMode(ScreenMode.Pause);break;
                case StartNew:if(saved!=null)SetMode(ScreenMode.NewRun);else Launch(null);break;
                case ApplyNew:Launch(null);break;
                case Continue:Launch(saved);break;
                case Save:SaveGame(true);break;
                case ToMenu:
                    if(SaveGame(false)){saved=Store.Load();Title();}
                    else Tip("Не удалось сохранить игру");
                    break;
                case Edit:SetMode(ScreenMode.Layout);break;
                case Restore:options.positions=null;break;
                case Tune:returnMode=mode;SetMode(ScreenMode.Options);break;
                case Info:SetMode(ScreenMode.Credits);break;
                case Revive:Respawn();break;
                case Pack:inspected=state.selected;SetMode(ScreenMode.Inventory);break;
                case Build:SetMode(ScreenMode.Workshop);break;
                case Back:
                    if(mode==ScreenMode.Layout){options.Save();SetMode(ScreenMode.Options);}
                    else if(mode==ScreenMode.Options){options.Save();SetMode(returnMode);}
                    else if(mode==ScreenMode.Credits || mode==ScreenMode.NewRun)SetMode(ScreenMode.Title);
                    else if(mode==ScreenMode.Pause || mode==ScreenMode.Inventory || mode==ScreenMode.Workshop)SetMode(ScreenMode.Playing);
                    break;
                case Upgrade:Modify(Order.Upgrade);break;
                case Dismantle:Modify(Order.Salvage);break;
                case Rotate:turn=(turn+1)%4;break;
                case CancelBuild:plan=-1;break;
                case Eat:Consume(inspected);break;
                case Drop:Discard(inspected);break;
                case Monitor:options.monitor=!options.monitor;break;
                case Fast:options.fast=!options.fast;ApplySettings();break;
                case MinusScale: case PlusScale:options.scale=Mathf.Clamp(options.scale+(id==PlusScale?1:-1),0,4);ApplySettings();break;
                case MinusSens:case PlusSens:options.sensitivity=Mathf.Clamp(options.sensitivity+(id==PlusSens?.1f:-.1f),.2f,3);break;
                case MinusVolume:case PlusVolume:options.volume=Mathf.Clamp01(options.volume+(id==PlusVolume?.1f:-.1f));AudioListener.volume=options.volume;break;
            }
        }
    }
}
