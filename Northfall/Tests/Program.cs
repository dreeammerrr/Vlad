using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Northfall;

public static class Program
{
    static int checks;
    static void Check(bool ok,string condition)
    {
        if(!ok)throw new Exception(condition);
        checks++;
    }
    static void Inventory()
    {
        State s=State.Fresh(735);
        Rules r=new Rules(s);
        Check(s.Valid() && s.Held==Item.Axe,"fresh");
        Check(!r.Submit(new Command(Order.Craft,0)),"cannot craft for free");
        Check(r.Loot(new Stack(Item.Wood,5),new Stack(Item.Stone,4)),"deposit");
        Check(r.Craft(0,false)&&r.Count(Item.Wood)==5,"dry run");
        Check(r.Submit(new Command(Order.Craft,0))&&r.Count(Item.Wood)==0&&r.Count(Item.Hammer)==1,"hammer");
        Check(r.Submit(new Command(Order.Move,0,4))&&s.Held==Item.Hammer,"swap");
        Check(!r.Submit(new Command(Order.Move,-1,42)),"bad index");
        Check(r.Loot(new Stack(Item.Ore,20),new Stack(Item.Wood,15),new Stack(Item.Stone,10)),"gather");
        Check(r.Craft(1,true)&&r.Craft(2,true),"weapon");
        Check(!r.Submit(new Command(Order.Load)),"wrong hands");
        int gun=Array.FindIndex(s.bag,v=>v.item==Item.Pistol);
        r.Submit(new Command(Order.Move,gun,0));
        s.magazine=4;
        Check(r.Submit(new Command(Order.Load))&&s.magazine==10&&r.Count(Item.Rounds)==4,"partial load");
        Check(!r.Submit(new Command(Order.Load)),"full mag");
        Check(r.Submit(new Command(Order.Use,1))&&s.thirst==100&&r.Count(Item.Water)==1,"water");
        Check(!r.Submit(new Command(Order.Use,1))&&r.Count(Item.Water)==1,"no waste");
        s.health=0;
        s.Respawn();Check(s.health==100&&s.drops.Count==1&&s.magazine==0&&s.Held==Item.Axe,"death");
        Check(s.drops[0].goods.Where(a=>a.item==Item.Rounds).Sum(a=>a.count)==14,"ammo recovered");
        s.bag=Enumerable.Repeat(new Stack(Item.Stone,999),24).ToArray();
        s.bag[0]=new Stack(Item.Stone,998);
        Check(!r.Loot(new Stack(Item.Stone),new Stack(Item.Ore))&&s.bag[0].count==998,"atomic loot");
        s.bag[0]=new Stack(Item.Wood,6);
        Check(!r.Craft(0,true)&&r.Count(Item.Wood)==6,"atomic craft");
        s.bag[0]=new Stack(Item.Stone,2);s.bag[1]=new Stack(Item.Stone,998);
        Check(r.Submit(new Command(Order.Move,0,1))&&s.bag[1].count==999&&s.bag[0].count==1,"stack overflow");
        s.hour=23;s.thirst=1;s.health=100;
        s.Tick(80,true);Check(s.hour<1&&s.thirst==0&&s.health==0,"day rollover and dehydration");
        Console.WriteLine("Inventory, crafts, vitals, drops and ammunition passed.");
    }
    static void Structures()
    {
        var s=State.Fresh(3);var r=new Rules(s);
        s.x=s.y=s.z=0;
        r.Loot(new Stack(Item.Wood,99),new Stack(Item.Ore,10),new Stack(Item.Stone,12));
        bool Build(Piece p,float x,float y,float z,int turn=0)=>r.Submit(new Command(Order.Build,p:new Construction{type=p,x=x,y=y,z=z,turn=turn}));
        Check(!Build(Piece.Wall,0,.32f,1.5f),"unsupported");
        Check(Build(Piece.Deck,0,0,0)&&!Build(Piece.Deck,.5f,0,0),"foundation overlap");
        Check(Build(Piece.Deck,3,0,0),"adjacent");
        Check(Build(Piece.Gate,1.5f,.32f,0,1)&&!Build(Piece.Wall,1.5f,.32f,0,1),"edge conflict");
        Check(Build(Piece.Wall,0,.32f,1.5f)&&Build(Piece.Roof,0,3.02f,0),"wall roof");
        Check(r.Submit(new Command(Order.Upgrade))&&r.Count(Item.Stone)==4,"stone upgrade");
        Check(r.Submit(new Command(Order.Upgrade))&&s.pieces[0].hp==630&&!r.Submit(new Command(Order.Upgrade)),"tier cap");
        Check(!Build(Piece.Deck,99,0,0),"distance");
        Check(r.Submit(new Command(Order.Salvage,0))&&s.pieces.Count==2,"shared wall remains");
        r.Collapse(s.pieces[0]);Check(s.pieces.Count==0,"collapse removes supported pieces");
        Check(s.Valid(),"valid after demolition");
        Console.WriteLine("Construction, adjacency, demolition and tier costs passed.");
    }
    static void World()
    {
        var map=new Island(735);
        var ids=new HashSet<int>();int[] counts=new int[10];
        for(int i=0;i<Island.Width*Island.Width;i++)
        {
            foreach(var a in map.Scatter(i))
            {
                Check(ids.Add(a.id),"duplicate spawn");
                Check(Island.Index(a.x,a.z)==i,"spawn in wrong tile");
                Check(map.Ground(a.x,a.z)>.25f,"submerged spawn");
                counts[(int)a.kind]++;
            }
            Check(map.Scatter(i).SequenceEqual(new Island(735).Scatter(i)),"nondeterministic");
        }
        Check(counts[(int)Kind.Warden]==6&&counts[(int)Kind.Fir]>600&&counts[(int)Kind.Ore]>60&&counts[(int)Kind.Fox]>8,"population");
        for(int seed=1;seed<=150;seed++)
        {
            var m=new Island(seed);
            Check(m.Ground(0,-742)>2 && m.Ground(0,-742)<6,"dry spawn");
            Check(m.Height(0,0)>30&&m.Height(0,999)<0,"island shape "+seed+" "+m.Height(0,0)+" "+m.Height(0,999));
            for(int i=0;i<Island.Sites.GetLength(0);i++)
            {
                var x=Island.Sites[i,0];var z=Island.Sites[i,1];
                Check(Math.Abs(m.Ground(x+9,z-8)-m.Ground(x-9,z+8))<.001,"site plateau");
            }
        }
        Console.WriteLine("625 cells, 150 seeds. Unique world entities "+ids.Count+". By kind "+string.Join(", ",counts));
    }
    static void Serialization()
    {
        var s=State.Fresh(735);s.removed.Add(-5);s.Respawn();
        var o=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        var copy=JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(s,o),o);
        Check(copy.Valid()&&copy.removed[0]==-5&&copy.drops.Count==1,"fields roundtrip");
        copy.bag[0]=new Stack(Item.Hammer,2);Check(!copy.Valid(),"invalid stack");
        copy.bag[0]=default;copy.x=float.NaN;Check(!copy.Valid(),"invalid coordinates");
        Console.WriteLine("State fields and validation passed via System.Text.Json.");
    }
    public static void Main()
    {
        Inventory();Structures();World();Serialization();Console.WriteLine("PASS  "+checks+" assertions");
    }
}
