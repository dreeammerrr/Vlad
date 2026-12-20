using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random=System.Random;

namespace Northfall
{
    // Geometry and interactables have separate lifetimes. Stream one cell per frame
    // and reuse colliders, objects and buffers when crossing a cell boundary.
    public sealed class Landscape
    {
        sealed class Cell
        {
            public int index;
            public GameObject root;
            public Mesh mesh;
            public bool populated,hidden;
            public Vector3 center;
            public float top;
            public readonly List<Entity> nodes=new List<Entity>();
            public Matrix4x4[] grass,ferns;
        }
        readonly Library lib;
        readonly State state;
        public readonly Island Map;
        readonly Transform root;
        readonly Dictionary<int,Cell> cells=new Dictionary<int,Cell>();
        readonly Stack<Cell> free=new Stack<Cell>();
        readonly Dictionary<Kind,Stack<Entity>> pools=new Dictionary<Kind,Stack<Entity>>();
        readonly Dictionary<int,int> wounds=new Dictionary<int,int>();
        readonly HashSet<int> removed;
        readonly List<int> evict=new List<int>();
        readonly List<Entity> buildings=new List<Entity>();
        readonly HashSet<Construction> standing=new HashSet<Construction>();
        readonly List<Entity> drops=new List<Entity>();
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Mesh grass,fern;
        readonly Material grassMat,fernMat;
        readonly int[] triangles;
        int range=4,detail=2,cullIndex;
        int lastCell=-1;
        bool allLoaded;
        public float FogEnd=>range*Island.Chunk*.96f;
        const int W=Island.Width,N=Island.Steps,D=Island.Spacing,L=Island.Chunk;
        public Landscape(Library library,State s,Transform parent)
        {
            lib=library;state=s;Map=new Island(s.seed);
            root=new GameObject("Остров").transform;root.SetParent(parent,false);
            removed=new HashSet<int>(s.removed);
            foreach(var injury in s.injuries)wounds[injury.id]=injury.hp;
            grass=lib.Model("Grass").GetComponentInChildren<MeshFilter>().sharedMesh;
            grassMat=lib.Model("Grass").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            fern=lib.Model("Fern").GetComponentInChildren<MeshFilter>().sharedMesh;
            fernMat=lib.Model("Fern").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            triangles=new int[N*N*6];
            int t=0;
            for(int z=0;z<N;z++)for(int x=0;x<N;x++)
            {
                int i=z*(N+1)+x;
                triangles[t++]=i;triangles[t++]=i+N+1;triangles[t++]=i+1;
                triangles[t++]=i+1;triangles[t++]=i+N+1;triangles[t++]=i+N+2;
            }
            Ocean();
            for(int i=0;i<Island.Sites.GetLength(0);i++)
            {
                int x=Island.Sites[i,0],z=Island.Sites[i,1];float y=Map.Ground(x,z);
                lib.Create("Depot",root,new Vector3(x,y,z));
                lib.Create("Stack",root,new Vector3(x-9,y,z+6));
                lib.Create("Silo",root,new Vector3(x+10,y,z+4));
                for(int j=0;j<7;j++)lib.Create("Drum",root,new Vector3(x-7.3f+j%2,y,z-j*.87f));
            }
            foreach(var d in s.drops)AddDrop(d);
            RefreshBuildings();
        }
        public void SetDetail(int tier)
        {
            detail=tier;range=3+tier; lastCell=-1;
        }
        public void Dispose()
        {
            root.gameObject.SetActive(false); Object.Destroy(root.gameObject);
            foreach(var mesh in owned)Object.Destroy(mesh);
        }
        GameObject Surface(string name,Mesh mesh,Material mat)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);o.GetComponent<MeshFilter>().sharedMesh=mesh;
            o.GetComponent<MeshRenderer>().sharedMaterial=mat;owned.Add(mesh);return o;
        }
        void Ocean()
        {
            var m=new Mesh{name="Sea"};
            m.vertices=new []{new Vector3(-1800,0,-1800),new Vector3(-1800,0,1800),new Vector3(1800,0,1800),new Vector3(1800,0,-1800)};
            m.triangles=new[]{0,1,2,0,2,3};
            Surface("Море",m,lib.ocean).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        Cell Terrain(int index)
        {
            Cell c;
            if(free.Count>0)c=free.Pop();
            else
            {
                c=new Cell{mesh=new Mesh{name="Relief"}};
                c.root=Surface("Берег",c.mesh,lib.ground);
                c.root.AddComponent<MeshCollider>();
            }
            int x0=index%W*L-1000,z0=index/W*L-1000;
            c.index=index;c.top=-100;
            c.root.transform.position=new Vector3(x0,0,z0);c.center=new Vector3(x0+40,0,z0+40);
            var vertices=new Vector3[(N+1)*(N+1)];var normals=new Vector3[vertices.Length];
            float[,] heights=new float[N+3,N+3];
            for(int z=-1;z<=N+1;z++)for(int x=-1;x<=N+1;x++)
                heights[x+1,z+1]=Map.Grid(x0+x*D,z0+z*D);
            for(int z=0;z<=N;z++)for(int x=0;x<=N;x++)
            {
                int i=(N+1)*z+x;float h=heights[x+1,z+1];
                vertices[i]=new Vector3(x*D,h,z*D); c.top=Mathf.Max(h,c.top);
                normals[i]=new Vector3(heights[x,z+1]-heights[x+2,z+1],2*D,heights[x+1,z]-heights[x+1,z+2]).normalized;
            }
            var collider=c.root.GetComponent<MeshCollider>();collider.sharedMesh=null;
            c.mesh.Clear();c.mesh.vertices=vertices;c.mesh.normals=normals;c.mesh.triangles=triangles;
            c.mesh.RecalculateBounds();collider.sharedMesh=c.mesh;
            c.root.SetActive(true);cells.Add(index,c);return c;
        }
        static string ModelName(Kind k)=>k==Kind.Ore?"Ore":k.ToString();
        void Populate(Cell c)
        {
            c.populated=true;c.hidden=false;
            foreach(var s in Map.Scatter(c.index))
            {
                if(removed.Contains(s.id))continue;
                if(!pools.TryGetValue(s.kind,out var pool))pools.Add(s.kind,pool=new Stack<Entity>());
                var p=new Vector3(s.x,Map.Ground(s.x,s.z),s.z);
                if(s.kind==Kind.Warden)p.y+=3.2f;
                if(s.kind==Kind.Ore || s.kind==Kind.Boulder)p.y-=.11f;
                var e=pool.Count>0?pool.Pop():lib.Create(ModelName(s.kind),root,p).GetComponent<Entity>();
                e.Setup(s,p);
                if(wounds.TryGetValue(s.id,out int hp))e.hp=hp;
                e.gameObject.SetActive(true);c.nodes.Add(e);
            }
            var rng=new Random(c.index+state.seed);
            var gr=new List<Matrix4x4>();var fe=new List<Matrix4x4>();
            for(int i=0;i<480;i++)
            {
                float x=c.center.x+(float)rng.NextDouble()*80-40,z=c.center.z+(float)rng.NextDouble()*80-40;
                if(Island.InSite(x,z,13))continue;
                float y=Map.Ground(x,z);
                if(y<3.8f || y>104)continue;
                float size=.73f+(float)rng.NextDouble()*1.05f;
                (i%9==0?fe:gr).Add(Matrix4x4.TRS(new Vector3(x,y-.025f,z),Quaternion.Euler(0,rng.Next(360),0),Vector3.one*size));
            }
            c.grass=gr.ToArray();c.ferns=fe.ToArray();
        }
        void Release(Cell c)
        {
            foreach(var e in c.nodes)
            {
                Record(e);
                e.gameObject.SetActive(false);pools[e.kind].Push(e);
            }
            c.nodes.Clear();c.populated=false;c.grass=c.ferns=null;
        }
        void Record(Entity e)
        {
            if(e.hp>0 && e.hp<e.FullHealth)wounds[e.id]=e.hp;
        }
        public void Snapshot()
        {
            foreach(var c in cells.Values)foreach(var e in c.nodes)Record(e);
            state.injuries.Clear();
            foreach(var w in wounds)state.injuries.Add(new Injury{id=w.Key,hp=w.Value});
        }
        public void Remove(Entity e)
        {
            if(e.cargo!=null)
            {
                state.drops.Remove(e.cargo);drops.Remove(e);Object.Destroy(e.gameObject);return;
            }
            if(removed.Add(e.id))state.removed.Add(e.id);
            wounds.Remove(e.id);
            foreach(var c in cells.Values)if(c.nodes.Remove(e))break;
            e.gameObject.SetActive(false);pools[e.kind].Push(e);
        }
        public void AddDrop(Cargo cargo)
        {
            var p=new Vector3(cargo.x,cargo.y,cargo.z);
            var e=lib.Create("Case",root,p).GetComponent<Entity>();
            e.kind=Kind.Drop;e.cargo=cargo;drops.Add(e);
        }
        public void RefreshBuildings()
        {
            standing.Clear();foreach(var p in state.pieces)standing.Add(p);
            for(int i=buildings.Count-1;i>=0;i--)
            {
                var old=buildings[i];
                if(standing.Contains(old.piece) && old.hp==old.piece.tier){standing.Remove(old.piece);continue;}
                old.gameObject.SetActive(false);Object.Destroy(old.gameObject);buildings.RemoveAt(i);
            }
            foreach(var p in standing)
            {
                var o=lib.Create(p.type.ToString(),root,new Vector3(p.x,p.y,p.z));
                o.transform.localRotation=Quaternion.Euler(0,90*p.turn,0);
                if(p.tier>0)Library.Paint(o,p.tier==1?lib.upgraded:lib.armored);
                var e=o.GetComponent<Entity>();e.kind=Kind.Structure;e.piece=p;e.hp=p.tier;buildings.Add(e);
            }
        }
        // Ring traversal prioritises the player's floor and its neighbours.
        public bool Stream(Vector3 focus,int budget=1)
        {
            int x=Island.Cell(focus.x),z=Island.Cell(focus.z);
            int near=detail>=2?2:1;
            if(lastCell==x+z*W && allLoaded)return true;
            if(lastCell!=x+z*W)
            {
                allLoaded=false;
                lastCell=x+z*W;
                evict.Clear();
                foreach(var c in cells.Values)
                {
                    int d=Mathf.Max(Mathf.Abs(c.index%W-x),Mathf.Abs(c.index/W-z));
                    if(d>near && c.populated)Release(c);
                    if(d>range){c.root.SetActive(false);free.Push(c);evict.Add(c.index);}
                }
                foreach(int i in evict)cells.Remove(i);
            }
            for(int r=0;r<=range;r++)for(int j=z-r;j<=z+r;j++)for(int i=x-r;i<=x+r;i++)
            {
                if(i<0 || j<0 || i>=W || j>=W || Mathf.Max(Mathf.Abs(i-x),Mathf.Abs(j-z))!=r)continue;
                bool made=!cells.TryGetValue(i+j*W,out var c);
                if(made)c=Terrain(i+j*W);
                if(!c.populated && r<=near){Populate(c);made=true;}
                if(made && --budget==0)return false;
            }
            allLoaded=true;return true;
        }
        // Runtime occlusion for procedural chunks. Only hide distant props if a ridge
        // intersects all five sight lines above the canopy. Colliders stay active.
        bool BehindRidge(Vector3 eye,Cell c)
        {
            if((c.center-eye).sqrMagnitude<135*135)return false;
            for(int i=0;i<5;i++)
            {
                var end=c.center+Vector3.up*(c.top+18);
                if(i<4)end+=new Vector3((i&1)==0?-38:38,0,(i&2)==0?-38:38);
                bool hit=false;
                for(int j=2;j<=8;j++)
                {
                    var q=Vector3.Lerp(eye,end,j*.1f);
                    if(Map.Height(q.x,q.z)>q.y+4){hit=true;break;}
                }
                if(!hit)return false;
            }
            return true;
        }
        static void Instanced(Material mat,Mesh mesh,Matrix4x4[] transforms,int count)
        {
            if(count==0 || !SystemInfo.supportsInstancing)return;
            var rp=new RenderParams(mat){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            Graphics.RenderMeshInstanced(rp,mesh,0,transforms,count);
        }
        public void Draw(Vector3 eye,Vector3 player,float dt,System.Action<float> damage)
        {
            ++cullIndex;
            foreach(var c in cells.Values)
            {
                if(!c.populated)continue;
                if((c.index+cullIndex)%29==0)
                {
                    bool hide=BehindRidge(eye,c);
                    if(c.hidden!=hide)
                    {
                        c.hidden=hide;
                        foreach(var e in c.nodes)e.gameObject.SetActive(!hide);
                    }
                }
                if(c.hidden)continue;
                if((c.center-new Vector3(eye.x,0,eye.z)).sqrMagnitude<Mathf.Pow(75+detail*18,2))
                {
                    Instanced(grassMat,grass,c.grass,c.grass.Length*(detail+1)/4);
                    Instanced(fernMat,fern,c.ferns,c.ferns.Length*(detail+1)/4);
                }
                if(dt<=0)continue;
                foreach(var e in c.nodes)if(e.kind==Kind.Warden || e.kind==Kind.Fox)Brain(e,player,dt,damage);
            }
        }
        void Brain(Entity e,Vector3 player,float dt,System.Action<float> damage)
        {
            var t=e.transform;var p=t.position;
            float dist=Vector3.Distance(player,p);
            if(dist>82)return;
            e.cooldown-=dt;e.change-=dt;e.phase+=dt;
            bool bot=e.kind==Kind.Warden;
            bool chase=dist<(bot?32:10);
            if(bot)
            {
                foreach(var blade in e.rotors)blade.Rotate(0,dt*1440,0,Space.Self);
                if(chase)
                {
                    e.goal=player+(p-player).normalized*6;
                    if(dist<17 && e.cooldown<=0 && !Physics.Linecast(p,player,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {damage(11);e.cooldown=1.6f;}
                }
            }
            if(!bot && chase)e.goal=p+(p-player).normalized*9;
            if(!chase && e.change<=0)
            {
                e.change=UnityEngine.Random.Range(3,8);
                var point=UnityEngine.Random.insideUnitCircle*14;
                e.goal=e.home+new Vector3(point.x,0,point.y);
            }
            if((p-e.home).sqrMagnitude>45*45)e.goal=e.home;
            Vector3 delta=e.goal-p;delta.y=0;
            bool moving=delta.sqrMagnitude>.8f;
            float speed=chase?5.4f:1.55f;
            var dir=delta.normalized;
            if(moving && Physics.Raycast(p+Vector3.up*.35f,dir,.85f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {dir=Vector3.Cross(Vector3.up,dir);e.change=0;}
            var to=moving?p+dir*(speed*dt):p;
            float h=Map.Ground(to.x,to.z);
            if(h<.2f && !bot){to=p;e.goal=e.home;}
            else to.y=bot?Mathf.MoveTowards(p.y,h+2.35f+.34f*Mathf.Sin(e.phase*2),4*dt):h;
            t.position=to;
            if(bot && chase)dir=(player-p).normalized;
            if(dir.sqrMagnitude>.01f)t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(dir),dt*6);
            if(!bot)e.AnimateFox(!moving?28:chase?0:16,!moving?28:chase?16:12,e.phase*(!moving?.29f:chase?1.46f:1.25f));
        }
    }
}
