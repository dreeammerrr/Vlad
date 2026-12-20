using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Northfall
{
    // One retained stack of uGUI graphics, addressed in landscape safe-area points.
    public sealed class Surface
    {
        sealed class Node
        {
            public RectTransform rect;
            public Text text;
            public RawImage picture;
            public Rect last;
        }
        struct Zone { public Rect rect; public int action; }
        readonly List<Node> nodes=new List<Node>(170);
        readonly List<Zone> zones=new List<Zone>(64);
        readonly Transform holder;
        readonly Library lib;
        readonly Canvas canvas;
        int cursor;
        float factor;
        Vector2 origin;
        Vector2 previousOrigin;
        public float W,H;
        public static readonly Color Ink=new Color(.033f,.06f,.069f,.94f),
            Panel=new Color(.095f,.133f,.141f,.91f), White=new Color(.97f,.967f,.912f),
            Muted=new Color(.68f,.755f,.738f), Orange=new Color(1,.42f,.17f),
            Divider=new Color(.98f,1,1,.20f), Lime=new Color(.61f,.84f,.49f),Blue=new Color(.4f,.78f,.94f);
        public Surface(Library library,Transform parent)
        {
            lib=library;
            canvas=new GameObject("Интерфейс",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.transform.SetParent(parent,false);holder=canvas.transform;
            Begin();
        }
        public void Begin()
        {
            var r=Screen.safeArea;
            if(r.width<50 || r.height<50)r=new Rect(0,0,Screen.width,Screen.height);
            factor=Mathf.Max(.1f,Mathf.Min(r.width/1140,r.height/720));
            canvas.scaleFactor=factor;origin=new Vector2(r.xMin,Screen.height-r.yMax);
            W=r.width/factor;H=r.height/factor;
            if(previousOrigin!=origin/factor)
            {
                foreach(Node node in nodes)node.last=default;
                previousOrigin=origin/factor;
            }
            cursor=0;zones.Clear();
        }
        public void End(){for(int i=cursor;i<nodes.Count;i++)if(nodes[i].rect.gameObject.activeSelf)nodes[i].rect.gameObject.SetActive(false);}
        public Vector2 Point(Vector2 screen)=>(new Vector2(screen.x,Screen.height-screen.y)-origin)/factor;
        public void ZoneAt(Rect r,int id)=>zones.Add(new Zone{rect=r,action=id});
        public int Hit(Vector2 p)
        {
            for(int i=zones.Count-1;i>=0;i--)if(zones[i].rect.Contains(p))return zones[i].action;
            return 0;
        }
        Node Next(Rect r,bool label)
        {
            if(cursor==nodes.Count)
            {
                var rect=new GameObject("UI",typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(holder,false);rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
                nodes.Add(new Node{rect=rect});
            }
            Node n=nodes[cursor++];
            if(!n.rect.gameObject.activeSelf)n.rect.gameObject.SetActive(true);
            if(n.last!=r)
            {
                n.last=r;n.rect.anchoredPosition=new Vector2(r.x+origin.x/factor,-r.y-origin.y/factor);
                n.rect.sizeDelta=r.size;
            }
            if(label && !n.text)
            {
                n.text=Child<Text>(n.rect);n.text.font=lib.font;n.text.raycastTarget=false;
                n.text.horizontalOverflow=HorizontalWrapMode.Overflow;
                n.text.verticalOverflow=VerticalWrapMode.Overflow;n.text.supportRichText=false;
                var shade=n.text.gameObject.AddComponent<Shadow>();shade.effectDistance=new Vector2(0,-1);
            }
            if(!label && !n.picture){n.picture=Child<RawImage>(n.rect);n.picture.raycastTarget=false;}
            if(n.text)n.text.enabled=label;
            if(n.picture)n.picture.enabled=!label;
            return n;
        }
        static T Child<T>(Transform parent) where T:Graphic
        {
            var g=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(T)).GetComponent<T>();
            var t=g.rectTransform;t.SetParent(parent,false);t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;
            t.offsetMin=t.offsetMax=Vector2.zero;return g;
        }
        public void Fill(Rect r,Color color,string icon=null)
        {
            var img=Next(r,false).picture;
            img.texture=icon==null?Texture2D.whiteTexture:lib.Icon(icon);img.color=color;
        }
        public void Icon(string name,float x,float y,float size,Color color)=>Fill(new Rect(x-size/2,y-size/2,size,size),color,name);
        public void Text(string s,float x,float y,int size,Color color,bool center=false)
        {
            var t=Next(new Rect(x-(center?300:0),y-size,600,size*2),true).text;
            t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            t.fontSize=size;t.color=color;t.text=s;
        }
        public void Button(int id,Rect r,string s,string symbol=null,bool accent=false,bool off=false)
        {
            Fill(r,off?new Color(.14f,.17f,.17f,.85f):accent?Orange:Panel);
            Color c=off?Muted:White;
            if(symbol!=null)Icon(symbol,r.x+26,r.center.y,23,c);
            Text(s,r.center.x+(symbol!=null?12:0),r.center.y,17,c,true);
            if(!off)ZoneAt(r,id);
        }
        public void Shade()=>Fill(new Rect(-400,-300,W+800,H+600),new Color(.012f,.026f,.031f,.78f));
    }
}
