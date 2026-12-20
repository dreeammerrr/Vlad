using UnityEngine;

namespace Northfall
{
    public sealed partial class Entry
    {
        Entity target;
        bool pressedFire,canBuild,lastValid;
        float fireDelay,reload,kick,swing;
        GameObject ghost;
        int plan=-1,ghostIndex=-1,turn;
        Construction preview;
        Ray Eyes=>new Ray(View.transform.position,View.transform.forward);
        void Scan()
        {
            target=Physics.Raycast(Eyes,out var hit,3.55f)?hit.collider.GetComponentInParent<Entity>():null;
        }
        void Interact()
        {
            if(plan>=0){Place();return;}
            if(!target){Tip("Подойдите ближе и наведите прицел на предмет");return;}
            if(target.kind==Kind.Drop || target.kind==Kind.Case)
            {
                var loot=target.cargo!=null?target.cargo.goods:
                    new[]{new Stack(Item.Water,2),new Stack(Item.Meal),new Stack(Item.Ore,4),new Stack(Item.Rounds,6),new Stack(Item.Wood,3)};
                if(!rules.Loot(loot)){Tip("Освободите место в рюкзаке");return;}
                world.Remove(target);target=null;Tip("Припасы в рюкзаке");Play("item_wood_01");
            }
            else if(target.piece!=null)Modify(Order.Upgrade);
            else Strike(false);
        }
        void Consume(int index)
        {
            if(!rules.Submit(new Command(Order.Use,index))){Tip("Сейчас это не требуется");return;}
            Play("item_wood_01");Tip("Использовано");
        }
        void Discard(int slot)
        {
            if((uint)slot>=state.bag.Length || state.bag[slot].count==0)return;
            var p=body.transform.position+Quaternion.Euler(0,state.yaw,0)*Vector3.forward*1.35f;
            if(Physics.Raycast(p+Vector3.up*1.1f,Vector3.down,out var hit,4))p.y=hit.point.y;
            var d=new Cargo{x=p.x,y=Mathf.Max(-.08f,p.y),z=p.z,goods=new[]{state.bag[slot]}};
            state.bag[slot]=default;state.drops.Add(d);world.AddDrop(d);CancelReload();
        }
        void BeginReload()
        {
            if(state.Held!=Item.Pistol || reload>0 || state.magazine>=Rules.MagSize)return;
            if(rules.Count(Item.Rounds)==0){Tip("Нет патронов");return;}
            reload=1.48f;Play("metal_02");
        }
        void CancelReload()=>reload=0;
        void Actions(float dt)
        {
            fireDelay-=dt;flashTime-=dt;swing=Mathf.MoveTowards(swing,0,dt*2.15f);
            if(reload>0 && (reload-=dt)<=0 && rules.Submit(new Command(Order.Load)))Play("metal_02",.5f);
            var held=state.Held;
            bool gun=held==Item.Pistol;
            if(plan>=0){if(pressedFire)Place();}
            else if((fire || pressedFire) && fireDelay<=0 && reload<=0)
            {
                if(gun || held==Item.Axe || held==Item.Hammer)Strike(gun);
                else if(pressedFire)Consume(state.selected);
            }
            flash.enabled=flashTime>0 && gun;
            axe.SetActive(held==Item.Axe);hammer.SetActive(held==Item.Hammer);pistol.SetActive(gun);
            hands.gameObject.SetActive(plan<0 && (gun || held==Item.Axe || held==Item.Hammer));
            float arc=Mathf.Sin(Mathf.PI*swing),load=Mathf.Sin(Mathf.PI*Mathf.Clamp01(reload/1.48f));
            var pos=gun?aim?new Vector3(0,-.082f,.37f):new Vector3(.159f,-.161f,.36f):new Vector3(.227f,-.246f,.414f);
            if(held==Item.Hammer)pos.z+=.091f;
            float sway=stick.magnitude*(aim?.002f:.012f);
            support.SetActive(gun || held==Item.Hammer);
            support.transform.localPosition=gun?
                new Vector3(-.052f-load*.105f,-.027f-load*.22f,.002f-load*.055f):
                new Vector3(-.012f,.167f,-.006f);
            support.transform.localRotation=gun?Quaternion.Euler(9+load*54,25,-18):
                Quaternion.Euler(-24-arc*39,19,-7);
            hands.localPosition=pos+new Vector3(sway*Mathf.Cos(bob)-arc*.15f,sway*Mathf.Sin(2*bob)-.13f*load,arc*.12f-kick*.017f);
            hands.localRotation=Quaternion.Euler(gun?-kick*3+load*31:(held==Item.Hammer?22:14)+arc*68,gun?load*-42:-8-arc*14,gun?load*34:-18+arc*12);
        }
        void Strike(bool gun)
        {
            if(fireDelay>0 || reload>0)return;
            if(gun)
            {
                if(state.magazine==0){BeginReload();fireDelay=.3f;return;}
                state.magazine--;kick=aim?1.7f:3;flashTime=.057f;
                state.yaw+=Random.Range(-.45f,.45f);fireDelay=.22f;
                Play("shoot_01");Play("explosion_02",.32f);
            }
            else
            {
                if(state.Held!=Item.Axe && state.Held!=Item.Hammer){Tip("Выберите инструмент");return;}
                swing=1;fireDelay=.57f;
            }
            if(!Physics.Raycast(Eyes,out var hit,gun?115:3.55f))return;
            var e=hit.collider.GetComponentInParent<Entity>();
            if(!e || e.kind==Kind.Case || e.kind==Kind.Drop)return;
            hitUntil=Time.unscaledTime+.17f;
            if(e.piece!=null)
            {
                e.piece.hp-=gun?24:state.Held==Item.Hammer?41:22;Play("wood_01");
                if(e.piece.hp<=0){rules.Collapse(e.piece);world.RefreshBuildings();target=null;Tip("Постройка разрушена");}
                return;
            }
            bool animal=e.kind==Kind.Fox,bot=e.kind==Kind.Warden;
            if(animal || bot)
            {
                e.hp-=gun?38:29;
                Play(bot?"metal_02":"creature_hurt_02",.76f);
                if(e.hp>0)return;
                var p=e.transform.position;
                var d=new Cargo{x=p.x,z=p.z,y=world.Map.Ground(p.x,p.z),
                    goods=bot?new[]{new Stack(Item.Ore,9),new Stack(Item.Rounds,14),new Stack(Item.Dressing)}:new[]{new Stack(Item.Meat,3)}};
                state.drops.Add(d);world.AddDrop(d);world.Remove(e);target=null;
                Tip("Подберите добычу");return;
            }
            if(gun)return;
            bool wood=e.kind==Kind.Fir || e.kind==Kind.Log, ore=e.kind==Kind.Ore;
            if(ore && state.Held!=Item.Hammer){Tip("Для добычи руды нужна кувалда");return;}
            int count=wood?state.Held==Item.Axe?5:2:state.Held==Item.Hammer?5:2;
            var reward=new Stack(wood?Item.Wood:ore?Item.Ore:Item.Stone,count);
            if(!rules.Loot(reward)){Tip("Рюкзак полон");return;}
            Play(wood?"wood_01":ore?"metal_02":"stones_02");
            Tip("+ "+count+"   "+reward.Title,1.1f);
            e.hp-=15;
            if(e.hp<=0){world.Remove(e);target=null;}
        }
        void Modify(Order order)
        {
            if(!target || target.piece==null)return;
            int index=state.pieces.IndexOf(target.piece);
            if(!rules.Submit(new Command(order,index)))
            {
                Tip(order==Order.Salvage?"Мало места":target.piece.tier==0?"Нужно 8 камней":target.piece.tier==1?"Нужно 8 руды":"Максимальный уровень");
                return;
            }
            target=null;world.RefreshBuildings();Play("wood_01");
        }
        void ClearGhost()
        {
            if(ghost)Destroy(ghost);
            ghost=null;ghostIndex=-1;preview=null;canBuild=false;
        }
        void Preview()
        {
            if(plan<0){if(ghost)ClearGhost();return;}
            Piece type=(Piece)plan;
            bool fresh=ghostIndex!=plan;
            if(fresh)
            {
                ClearGhost();ghost=library.Create(type.ToString(),transform,Vector3.zero);ghostIndex=plan;
                foreach(var c in ghost.GetComponentsInChildren<Collider>())c.enabled=false;
            }
            bool hit=Physics.Raycast(Eyes,out var ray,5.75f);
            var p=hit?ray.point:Eyes.GetPoint(4);
            var anchor=hit?ray.collider.GetComponentInParent<Entity>()?.piece:null;
            bool deck=anchor!=null && anchor.type==Piece.Deck;
            bool ok=hit;
            if(type==Piece.Deck)
            {
                if(deck)
                {
                    float dx=p.x-anchor.x,dz=p.z-anchor.z;
                    bool horizontal=Mathf.Abs(dx)>Mathf.Abs(dz);
                    p=new Vector3(anchor.x+(horizontal?Mathf.Sign(dx)*3:0),anchor.y,anchor.z+(horizontal?0:Mathf.Sign(dz)*3));
                }
                else
                {
                    p.x=Mathf.Round(p.x/3)*3;p.z=Mathf.Round(p.z/3)*3;
                    p.y=world.Map.Ground(p.x,p.z);
                }
                float hi=-1000,lo=1000;
                for(int i=0;i<4;i++)
                {
                    float y=world.Map.Ground(p.x+((i&1)==0?-1.42f:1.42f),p.z+((i&2)==0?-1.42f:1.42f));
                    hi=Mathf.Max(hi,y);lo=Mathf.Min(lo,y);
                }
                if(!deck)p.y=Mathf.Max(p.y,hi-.22f);
                ok&=p.y>.25f && hi<p.y+.31f && lo>p.y-1.42f &&
                    !Physics.CheckBox(p+Vector3.up*1.43f,new Vector3(1.43f,1.1f,1.43f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            }
            else if(deck)
            {
                p=new Vector3(anchor.x,anchor.y+.32f,anchor.z);
                if(type==Piece.Roof)p.y+=2.7f;
                else
                {
                    p+=Quaternion.Euler(0,90*turn,0)*Vector3.forward*1.5f;
                    Vector3 local=Quaternion.Euler(0,-90*turn,0)*(body.transform.position-p);
                    if(Mathf.Abs(local.z)<.51f && Mathf.Abs(local.x)<1.86f)ok=false;
                }
            }
            else ok=false;
            preview=new Construction{type=type,x=p.x,y=p.y,z=p.z,turn=turn};
            bool valid=ok && rules.CanPlace(preview) && rules.Count(Item.Wood)>=Rules.WoodCost[plan];
            if(valid!=lastValid || fresh)Library.Paint(ghost,valid?library.good:library.bad);
            lastValid=canBuild=valid;
            ghost.transform.SetPositionAndRotation(p,Quaternion.Euler(0,turn*90,0));
        }
        void Place()
        {
            if(plan<0 || !canBuild || !rules.Submit(new Command(Order.Build,0,0,preview))){Tip("Установка невозможна");return;}
            world.RefreshBuildings();Play("wood_01");plan=-1;ClearGhost();
        }
    }
}
