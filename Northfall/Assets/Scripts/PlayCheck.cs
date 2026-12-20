#if UNITY_EDITOR
using System;
using UnityEngine;
using System.Collections;
using UnityEditor;

namespace Northfall
{
    public sealed partial class Entry
    {
        static bool BatchTest=>Application.isBatchMode &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-northfallSmoke")>=0;
        static void Expect(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
        }
        IEnumerator CheckPlayMode()
        {
            bool failed=false;
            void Observe(string message,string trace,LogType kind)
            {
                if(kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert)failed=true;
            }
            Application.logMessageReceived+=Observe;
            yield return null;
            var fresh=State.Fresh(735);
            fresh.y=world.Map.Ground(fresh.x,fresh.z)+.1f;
            Launch(fresh);
            float start=Time.realtimeSinceStartup;
            while(mode==ScreenMode.Loading && Time.realtimeSinceStartup-start<100)yield return null;
            yield return null;
            try
            {
                Expect(mode==ScreenMode.Playing && body.enabled,"Play mode startup");
                Physics.SyncTransforms();
                Expect(Physics.Raycast(body.transform.position+Vector3.up,Vector3.down,2),"Spawn collision");
                foreach(var panel in new[]{ScreenMode.Inventory,ScreenMode.Workshop,ScreenMode.Options,ScreenMode.Layout,
                    ScreenMode.Pause,ScreenMode.Death,ScreenMode.Credits,ScreenMode.Playing})
                {SetMode(panel);PaintUI();}
                float x=1.1f,z=-738;
                var box=new Vector3(x,world.Map.Ground(x,z),z);
                View.transform.position=box+Vector3.up+Vector3.back*1.6f;
                View.transform.LookAt(box+Vector3.up*.21f);
                Scan();
                Expect(target && target.kind==Kind.Case,"Crate raycast");
                Interact();Expect(state.removed.Contains(-5) && rules.Count(Item.Ore)==4,"Loot transaction");
                Expect(rules.Loot(new Stack(Item.Stone,16),new Stack(Item.Wood,32),new Stack(Item.Ore,18)),"Deposit");
                Expect(rules.Craft(1,true) && rules.Craft(2,true),"Craft weapon");
                int slot=Array.FindIndex(state.bag,a=>a.item==Item.Pistol);
                Expect(rules.Submit(new Command(Order.Move,slot,0)),"Move to belt");
                BeginReload();Actions(1.55f);Expect(state.magazine==10,"Load");
                Strike(true);Expect(state.magazine==9 && kick>0,"Fire");
                var slab=new Construction{type=Piece.Deck,x=3,y=state.y,z=state.z};
                Expect(rules.Submit(new Command(Order.Build,p:slab)),"Place foundation");
                world.RefreshBuildings();
                Expect(rules.Submit(new Command(Order.Upgrade)) && slab.tier==1,"Upgrade");
                world.RefreshBuildings();
                rules.Collapse(slab);world.RefreshBuildings();
                state.health=0;Die();Respawn();
                Expect(state.drops.Count==1 && state.Held==Item.Axe,"Respawn");
                world.Snapshot();
                Expect(JsonUtility.FromJson<State>(JsonUtility.ToJson(state)).Valid(),"Unity JSON");
            }
            catch(Exception e){Debug.LogException(e);failed=true;}
            yield return null;
            Application.logMessageReceived-=Observe;
            if(!failed)Debug.Log("NORTHFALL_SMOKE_OK");
            EditorApplication.Exit(failed?1:0);
        }
    }
}
#endif
