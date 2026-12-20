using System;
using System.Collections.Generic;

namespace Northfall
{
    public readonly struct Spawn
    {
        public readonly int id;
        public readonly Kind kind;
        public readonly float x,z,angle,size;
        public Spawn(int id,Kind kind,float x,float z,float angle=0,float size=1)
        {this.id=id;this.kind=kind;this.x=x;this.z=z;this.angle=angle;this.size=size;}
    }

    public sealed class Island
    {
        public const int Side=2000, Chunk=80, Width=25, Steps=20, Spacing=Chunk/Steps;
        public const int SpawnZ=-742;
        public static readonly int[,] Sites={{22,-662},{-385,-340},{460,-125},{-160,512},{238,365},{-532,116}};
        readonly int seed;
        readonly float[] cache=new float[503*503];
        readonly bool[] sampled=new bool[503*503];
        public float Grid(int x,int z)
        {
            int col=x/Spacing+251,row=z/Spacing+251;
            if((uint)col>=503 || (uint)row>=503)return Height(x,z);
            int k=row*503+col;
            if(!sampled[k]){cache[k]=Height(x,z);sampled[k]=true;}
            return cache[k];
        }
        public Island(int seed){this.seed=seed;}
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        float Rand(int a,int b)
        {
            unchecked
            {
                uint h=(uint)(a*374761393+b*668265263+seed*69069);
                h=(h^(h>>13))*1274126177u;
                return ((h^(h>>16))&65535)/65535f;
            }
        }
        float Noise(float x,float z,float scale)
        {
            x/=scale;z/=scale;
            int a=(int)Math.Floor(x),b=(int)Math.Floor(z);
            float u=Smooth(x-a),v=Smooth(z-b);
            return Lerp(Lerp(Rand(a,b),Rand(a+1,b),u),Lerp(Rand(a,b+1),Rand(a+1,b+1),u),v);
        }
        static float Dist(float x,float z)=>(float)Math.Sqrt(x*x+z*z);
        public float Height(float x,float z)
        {
            float radius=Dist(x,z);
            float inland=862-radius+150*(Noise(x,z,230)-.5f)+50*(Noise(x,z,67)-.5f);
            float n=Noise(x,z,125), b=Noise(x,z,42), c=Noise(x,z,16);
            float ridge=1-Math.Abs(Noise(x,z,256)*2-1);
            float hills=Smooth((inland-38)/210)*(7+25*n+9*b+28*Smooth((380-radius)/325)+
                Smooth((615-radius)/310)*ridge*ridge*(75+80*n+23*b));
            float h=Math.Max(-26,Math.Min(4,inland*.057f))+hills+(b-.5f)*2.1f+(c-.5f)*1.1f;
            float beach=Smooth((130-Dist(x,z+742))/84);
            h=Lerp(h,3.8f+(z+742)*.076f+(c-.5f)*.38f,beach);
            for(int i=0;i<Sites.GetLength(0);i++)
            {
                float dx=x-Sites[i,0], dz=z-Sites[i,1];
                if(Math.Abs(dx)>95 || Math.Abs(dz)>95)continue;
                h=Lerp(h,i==0?9.8f:31f,Smooth((94-Dist(dx,dz))/63));
            }
            return h;
        }
        // Match the exact diagonal and spacing used for the rendered triangles.
        public float Ground(float x,float z)
        {
            int a=(int)Math.Floor(x/Spacing)*Spacing,b=(int)Math.Floor(z/Spacing)*Spacing;
            float u=(x-a)/Spacing,v=(z-b)/Spacing;
            float left=Grid(a,b+Spacing),right=Grid(a+Spacing,b);
            return u+v<=1?Grid(a,b)*(1-u-v)+left*v+right*u:
                Grid(a+Spacing,b+Spacing)*(u+v-1)+left*(1-u)+right*(1-v);
        }
        public static int Cell(float n)=>Math.Max(0,Math.Min(Width-1,(int)((n+1000)/Chunk)));
        public static int Index(float x,float z)=>Cell(x)+Cell(z)*Width;
        static readonly Spawn[] Beach={
            new Spawn(-1,Kind.Fir,4,-735,32), new Spawn(-2,Kind.Boulder,-3,-736,55,1.3f),
            new Spawn(-3,Kind.Ore,8,-728,0,1.35f),new Spawn(-4,Kind.Log,-5,-742,12),
            new Spawn(-5,Kind.Case,1.1f,-738,193), new Spawn(-6,Kind.Fox,-16,-719),
            new Spawn(-7,Kind.Fir,-8,-731,92,1.5f),new Spawn(-8,Kind.Fir,12,-732,22,1.25f)
        };
        public IEnumerable<Spawn> Scatter(int index)
        {
            foreach(var p in Beach) if(Index(p.x,p.z)==index)yield return p;
            for(int i=0;i<Sites.GetLength(0);i++)
            {
                int x=Sites[i,0],z=Sites[i,1];
                var a=new Spawn(-100-i*3,Kind.Case,x+3,z+1,90);
                var b=new Spawn(-101-i*3,Kind.Case,x-9,z-7,23);
                var c=new Spawn(-102-i*3,Kind.Warden,x+11,z-8);
                foreach(var p in new []{a,b,c})if(Index(p.x,p.z)==index)yield return p;
            }
            int ox=index%Width*Chunk-1000,oz=index/Width*Chunk-1000;
            for(int i=0;i<36;i++)
            {
                int id=index*100+i+1;
                float x=ox+Rand(id,5)*Chunk,z=oz+Rand(id,7)*Chunk;
                if(Dist(x,z+742)<17 || InSite(x,z,21))continue;
                float h=Ground(x,z);if(h<1.6f || h>115)continue;
                float roll=Rand(id,11);
                Kind k=roll<.57f?Kind.Fir:roll<.72f?Kind.Boulder:roll<.84f?Kind.Ore:
                       roll<.93f?Kind.Log:roll<.965f?Kind.Case:Kind.Fox;
                if(k==Kind.Fir && (h<4 || Noise(x,z,85)<.31f))continue;
                if(k==Kind.Fox && i>18)continue;
                if(Math.Abs(Ground(x+1.5f,z)-h)>.94f && k!=Kind.Boulder && k!=Kind.Ore)continue;
                yield return new Spawn(id,k,x,z,360*Rand(id,13),k==Kind.Case || k==Kind.Fox ? 1 : .79f+.74f*Rand(id,17));
            }
        }
        public static bool InSite(float x,float z,float margin)
        {
            for(int i=0;i<Sites.GetLength(0);i++) if(Math.Abs(x-Sites[i,0])<margin && Math.Abs(z-Sites[i,1])<margin)return true;
            return false;
        }
    }
}
