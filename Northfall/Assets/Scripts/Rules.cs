using System;
using System.Collections.Generic;

namespace Northfall
{
    public enum Item { Empty, Axe, Hammer, Pistol, Rounds, Wood, Stone, Ore, Water, Meal, Dressing, Meat }
    public enum Piece { Deck, Wall, Gate, Roof }
    public enum Kind { Fir, Log, Boulder, Ore, Case, Fox, Warden, Drop, Structure }
    public enum Order { Move, Craft, Use, Load, Build, Upgrade, Salvage }

    [Serializable]
    public struct Stack
    {
        public Item item;
        public int count;
        public Stack(Item i, int n=1) { item=i; count=n; }
        public string Title => Rules.Titles[(int)item];
        public int Cap => item==Item.Pistol || item==Item.Axe || item==Item.Hammer ? 1 : 999;
    }

    [Serializable]
    public struct Injury { public int id,hp; }

    [Serializable]
    public class Cargo
    {
        public float x,y,z;
        public Stack[] goods;
    }

    [Serializable]
    public class Construction
    {
        public Piece type;
        public float x,y,z;
        public int turn, tier, hp;
        public int Max => (type==Piece.Deck ? 210 : 120)*(tier+1);
        public bool At(float a,float b) => Math.Abs(a-x)<.05f && Math.Abs(b-z)<.05f;
        public Construction Copy() => (Construction)MemberwiseClone();
    }

    [Serializable]
    public class State
    {
        public int version=1, seed, selected, magazine;
        public float x=0, y=12, z=-742, yaw=12, pitch, health=100, hunger=85, thirst=90, hour=8.5f, elapsed;
        public Stack[] bag=new Stack[24];
        public List<Injury> injuries=new List<Injury>();
        public List<int> removed=new List<int>();
        public List<Construction> pieces=new List<Construction>();
        public List<Cargo> drops=new List<Cargo>();
        public Item Held => bag[selected].item;
        public static State Fresh(int seed)
        {
            var s=new State {seed=seed};
            Rules.Starter(s);
            return s;
        }
        public void Tick(float seconds, bool running)
        {
            elapsed+=seconds;
            hour=(hour+seconds/65f)%24f;
            thirst=Math.Max(0,thirst-seconds*(running?.154f:.083f));
            hunger=Math.Max(0,hunger-seconds*(running?.108f:.058f));
            if (hunger<=0 || thirst<=0) health=Math.Max(0,health-2.6f*seconds);
            else if(hunger>70 && thirst>60) health=Math.Min(100,health+.36f*seconds);
        }
        public void Respawn()
        {
            var contents=new List<Stack>();
            foreach(var slot in bag) if(slot.count>0) contents.Add(slot);
            if(magazine>0) contents.Add(new Stack(Item.Rounds,magazine));
            drops.Add(new Cargo{x=x,y=y,z=z,goods=contents.ToArray()});
            bag=new Stack[24]; magazine=selected=0;
            health=100; hunger=72; thirst=78; pitch=0; yaw=12; x=0; z=-742;
            Rules.Starter(this);
        }
        public bool Valid()
        {
            if(version!=1 || bag==null || bag.Length!=24 || selected<0 || selected>=6 ||
               magazine<0 || magazine>Rules.MagSize || pieces==null || injuries==null || drops==null || removed==null ||
               !Finite(x+y+z+pitch+yaw+hour+health+hunger+thirst+elapsed) || Math.Abs(x)>1000 || Math.Abs(z)>1000) return false;
            foreach(var a in bag) if(a.count<0 || a.count>a.Cap || (uint)a.item>=Rules.Titles.Length || (a.item==Item.Empty)!=(a.count==0))return false;
            foreach(var d in drops)
            {
                if(d==null || !Finite(d.x+d.y+d.z) || d.goods==null)return false;
                foreach(var a in d.goods)if(a.count<=0 || a.item==Item.Empty || (uint)a.item>=Rules.Titles.Length)return false;
            }
            foreach(var p in pieces) if(p==null || (uint)p.type>3 || (uint)p.tier>2 || p.hp<=0 || !Finite(p.x+p.y+p.z))return false;
            return true;
        }
        static bool Finite(float n)=>!float.IsNaN(n) && !float.IsInfinity(n);
    }

    public sealed class Recipe
    {
        public readonly Stack output;
        public readonly Stack[] cost;
        public Recipe(Stack o, params Stack[] inputs) { output=o;cost=inputs; }
    }

    // One authority for inventory and construction. The local client submits the same
    // value messages a future host can validate against its own world and player.
    [Serializable]
    public struct Command
    {
        public Order order;
        public int a,b;
        public Construction place;
        public Command(Order op,int first=0,int second=0,Construction p=null){order=op;a=first;b=second;place=p;}
    }
    public interface IAuthority { bool Submit(Command command); }
    public sealed class Rules : IAuthority
    {
        public const int MagSize=10;
        public static readonly string[] Titles={"","Топор","Кувалда","Пистолет","Патроны","Дерево","Камень","Руда","Вода","Паёк","Бинт","Мясо"};
        public static readonly string[] PartTitles={"Фундамент","Стена","Проём","Крыша"};
        public static readonly int[] WoodCost={12,8,7,9};
        public static readonly Recipe[] Book={
            new Recipe(new Stack(Item.Hammer),new Stack(Item.Wood,5),new Stack(Item.Stone,4)),
            new Recipe(new Stack(Item.Pistol),new Stack(Item.Wood,8),new Stack(Item.Ore,14),new Stack(Item.Stone,5)),
            new Recipe(new Stack(Item.Rounds,10),new Stack(Item.Ore,3),new Stack(Item.Stone,2)),
            new Recipe(new Stack(Item.Dressing,2),new Stack(Item.Wood,4),new Stack(Item.Water)),
            new Recipe(new Stack(Item.Meal,2),new Stack(Item.Meat),new Stack(Item.Wood,2)),
            new Recipe(new Stack(Item.Axe),new Stack(Item.Wood,3),new Stack(Item.Stone,2))
        };
        public readonly State S;
        public Rules(State state){S=state;}
        public static void Starter(State s)
        {
            s.bag[0]=new Stack(Item.Axe); s.bag[1]=new Stack(Item.Water,2);
            s.bag[2]=new Stack(Item.Meal,2); s.bag[3]=new Stack(Item.Dressing);
        }
        public int Count(Item item)
        {
            int n=0; foreach(var slot in S.bag) if(slot.item==item)n+=slot.count; return n;
        }
        static bool Put(Stack[] bag,Stack stack)
        {
            if(stack.count<1 || stack.item==Item.Empty)return false;
            for(int pass=0;pass<2;pass++) for(int i=0;i<bag.Length;i++)
            {
                if(pass==0 ? bag[i].item!=stack.item : bag[i].count>0)continue;
                int n=Math.Min(stack.count,stack.Cap-bag[i].count);
                bag[i]=new Stack(stack.item,bag[i].count+n);
                if((stack.count-=n)==0)return true;
            }
            return false;
        }
        static bool Take(Stack[] bag,Stack stack)
        {
            for(int i=bag.Length-1;i>=0;i--)
            {
                if(bag[i].item!=stack.item) continue;
                int n=Math.Min(bag[i].count,stack.count);
                if((bag[i].count-=n)==0)bag[i]=default;
                if((stack.count-=n)==0)return true;
            }
            return false;
        }
        public bool Loot(params Stack[] goods)
        {
            var copy=(Stack[])S.bag.Clone();
            foreach(var a in goods)if(!Put(copy,a))return false;
            S.bag=copy;return true;
        }
        public bool Craft(int i,bool commit)
        {
            if((uint)i>=Book.Length)return false;
            var copy=(Stack[])S.bag.Clone();
            foreach(var a in Book[i].cost)if(!Take(copy,a))return false;
            if(!Put(copy,Book[i].output))return false;
            if(commit)S.bag=copy;
            return true;
        }
        public bool CanPlace(Construction p)
        {
            if(p==null || (uint)p.type>3 || (uint)p.turn>3 || p.tier!=0 ||
               !(Math.Abs(p.x-S.x)<6 && Math.Abs(p.z-S.z)<6 && Math.Abs(p.y-S.y)<6)) return false;
            bool supported=p.type==Piece.Deck;
            foreach(var q in S.pieces)
            {
                float dx=Math.Abs(q.x-p.x), dz=Math.Abs(q.z-p.z);
                if(q.type==Piece.Deck && p.type==Piece.Deck && dx<2.99f && dz<2.99f)return false;
                if(p.type==Piece.Deck)continue;
                if(q.At(p.x,p.z) && Math.Abs(q.y-p.y)<.2f)return false;
                if(q.type!=Piece.Deck)continue;
                if(p.type==Piece.Roof) supported|=q.At(p.x,p.z) && Math.Abs(q.y+3.02f-p.y)<.05f;
                else supported|=Math.Abs(q.y+.32f-p.y)<.05f &&
                    (p.turn%2==0? dx<.05f && Math.Abs(dz-1.5f)<.05f : dz<.05f && Math.Abs(dx-1.5f)<.05f);
            }
            return supported;
        }
        public void Collapse(Construction p)
        {
            S.pieces.Remove(p);
            if(p.type!=Piece.Deck)return;
            for(int i=S.pieces.Count-1;i>=0;i--)
            {
                var a=S.pieces[i];
                if(a.type==Piece.Deck || Math.Abs(a.x-p.x)>1.51f || Math.Abs(a.z-p.z)>1.51f)continue;
                bool adjacent=false;
                foreach(var q in S.pieces)if(q.type==Piece.Deck && Math.Abs(a.x-q.x)<=1.51f &&
                    Math.Abs(a.z-q.z)<=1.51f && Math.Abs(q.y-p.y)<.05f)adjacent=true;
                if(!adjacent)S.pieces.RemoveAt(i);
            }
        }
        public bool Submit(Command cmd)
        {
            int a=cmd.a,b=cmd.b;
            switch(cmd.order)
            {
                case Order.Move:
                    if((uint)a>=24 || (uint)b>=24 || a==b || S.bag[a].count==0)return false;
                    var from=S.bag[a];var to=S.bag[b];
                    if(from.item==to.item && to.count<to.Cap)
                    {
                        int n=Math.Min(from.count,to.Cap-to.count);
                        from.count-=n;to.count+=n;
                        S.bag[a]=from.count==0?default:from; S.bag[b]=to;
                    }
                    else {S.bag[a]=to; S.bag[b]=from;}
                    return true;
                case Order.Craft:return Craft(a,true);
                case Order.Use:
                    if((uint)a>=24)return false;
                    switch(S.bag[a].item)
                    {
                        case Item.Meal:if(S.hunger>=100)return false;S.hunger=Math.Min(100,S.hunger+39);break;
                        case Item.Water:if(S.thirst>=100)return false;S.thirst=Math.Min(100,S.thirst+42);break;
                        case Item.Dressing:if(S.health>=100)return false;S.health=Math.Min(100,S.health+32);break;
                        default:return false;
                    }
                    if(--S.bag[a].count==0)S.bag[a]=default;
                    return true;
                case Order.Load:
                    int rounds=Math.Min(MagSize-S.magazine,Count(Item.Rounds));
                    if(S.Held!=Item.Pistol || rounds<=0)return false;
                    Take(S.bag,new Stack(Item.Rounds,rounds)); S.magazine+=rounds; return true;
                case Order.Build:
                    var p=cmd.place;
                    if(!CanPlace(p) || Count(Item.Wood)<WoodCost[(int)p.type])return false;
                    Take(S.bag,new Stack(Item.Wood,WoodCost[(int)p.type]));
                    p.hp=p.Max;S.pieces.Add(p);return true;
                case Order.Upgrade:
                case Order.Salvage:
                    if((uint)a>=S.pieces.Count)return false;
                    var q=S.pieces[a];
                    if(Math.Abs(q.x-S.x)>5 || Math.Abs(q.z-S.z)>5 || Math.Abs(q.y-S.y)>5)return false;
                    if(cmd.order==Order.Salvage)
                    {
                        if(!Loot(new Stack(Item.Wood,WoodCost[(int)q.type]/2)))return false;
                        Collapse(q);return true;
                    }
                    var cost=q.tier==0 ? Item.Stone : Item.Ore;
                    if(q.tier>=2 || Count(cost)<8)return false;
                    Take(S.bag,new Stack(cost,8));q.tier++;q.hp=q.Max;return true;
            }
            return false;
        }
    }
}
