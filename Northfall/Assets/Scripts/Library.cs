using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Northfall
{
    public sealed class Library : ScriptableObject
    {
        public GameObject[] prefabs;
        public Texture2D[] icons;
        public AudioClip[] sounds;
        public Font font;
        public Material ground, ocean, sky, upgraded, armored, good, bad;
        public RenderPipelineAsset[] profiles;
        readonly Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,AudioClip> audioByName=new Dictionary<string,AudioClip>();
        public void Prepare()
        {
            foreach(var o in prefabs) models[o.name]=o;
            foreach(var t in icons) art[t.name]=t;
            foreach(var a in sounds) audioByName[a.name]=a;
        }
        public Texture2D Icon(string id)=>art[id];
        public GameObject Model(string id)=>models[id];
        public AudioClip Audio(string id)=>audioByName[id];
        public GameObject Create(string id,Transform parent,Vector3 position)
        {
            var o=Instantiate(Model(id),parent,false);
            o.transform.localPosition=position; return o;
        }
        public static void Paint(GameObject o,Material m)
        {
            foreach(var r in o.GetComponentsInChildren<Renderer>(true))
            {
                var a=r.sharedMaterials;
                for(int i=0;i<a.Length;i++)a[i]=m;
                r.sharedMaterials=a;
            }
        }
    }
}
