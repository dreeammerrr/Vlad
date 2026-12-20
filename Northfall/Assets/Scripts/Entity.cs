using UnityEngine;

namespace Northfall
{
    public sealed class Entity : MonoBehaviour
    {
        public Kind kind;
        public int id,hp;
        public int FullHealth=>kind==Kind.Warden?95:kind==Kind.Fox?35:kind==Kind.Log?30:60;
        public Construction piece;
        public Cargo cargo;
        public Vector3 home,goal;
        public float cooldown,change,phase;
        public Transform[] rotors;
        public SkinnedMeshRenderer skin;
        int previous=-1, next=-1;
        public string Title => piece!=null?Rules.PartTitles[(int)piece.type]+"  "+piece.hp+" / "+piece.Max:Names[(int)kind];
        static readonly string[] Names={"Пихта","Бревно","Камень","Железная руда","Ящик снабжения","Лиса","Патруль","Рюкзак","Постройка"};
        public void Setup(Spawn s,Vector3 p)
        {
            id=s.id; kind=s.kind; home=goal=p; change=cooldown=0;phase=Random.value*3;
            transform.SetPositionAndRotation(p,Quaternion.Euler(0,s.angle,0));
            transform.localScale=Vector3.one*s.size;
            hp=FullHealth;
            if(kind==Kind.Fox && !skin)skin=GetComponentInChildren<SkinnedMeshRenderer>();
            if(kind==Kind.Warden && rotors==null)
            {
                rotors=new Transform[4];int i=0;
                foreach(Transform t in transform)if(t.name.StartsWith("Rotor"))rotors[i++]=t;
            }
        }
        public void AnimateFox(int start,int count,float time)
        {
            if(previous>=0){skin.SetBlendShapeWeight(previous,0); skin.SetBlendShapeWeight(next,0);}
            float f=Mathf.Repeat(time,1)*count;
            previous=start+(int)f; next=start+((int)f+1)%count;
            float mix=(f-(int)f)*100;
            skin.SetBlendShapeWeight(previous,100-mix);skin.SetBlendShapeWeight(next,mix);
        }
    }
}
