using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    // All particles and wing geometry share one noninteractive canvas graphic.
    public sealed class MoonlitEncounter : MaskableGraphic
    {
        public Vector2 bond, rune;
        float time;
        Vector2 Pixel(float x,float y) => new Vector2((x-.5f)*rectTransform.rect.width,
            (.5f-y)*rectTransform.rect.height);

        void Update()
        {
            if (Time.unscaledTime-time<.025f) return;
            time=Time.unscaledTime;
            SetVerticesDirty();
        }

        static void Tri(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color ca,Color cb,Color cc)
        {
            int n=v.currentVertCount;
            v.AddVert(a,ca,Vector2.zero);v.AddVert(b,cb,Vector2.zero);v.AddVert(c,cc,Vector2.zero);
            v.AddTriangle(n,n+1,n+2);
        }
        static void Glow(VertexHelper v,Vector2 p,float radius,Color col)
        {
            Color clear=col;clear.a=0;
            Vector2 prev=p+Vector2.right*radius;
            for(int i=1;i<=16;i++)
            {
                float a=i*Mathf.PI/8;
                var next=p+radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Tri(v,p,prev,next,col,clear,clear);
                prev=next;
            }
        }
        static void Moth(VertexHelper v,Vector2 p,float size,float phase,float tilt)
        {
            Vector2 up=new Vector2(Mathf.Sin(tilt),Mathf.Cos(tilt))*size;
            Vector2 axis=new Vector2(up.y,-up.x);
            var root=new Color(.27f,.94f,1,.68f);
            var tip=new Color(.92f,1,1,.96f);
            Glow(v,p,size*2.7f,new Color(.15f,.92f,1,.24f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                float angle=.72f+.66f*Mathf.Sin(phase);
                Vector2 spread=axis*(sign*Mathf.Cos(angle));
                Vector2 top=p+.96f*spread+up*(.79f+.3f*Mathf.Sin(angle));
                Vector2 mid=p+spread*1.04f+up*.32f;
                Vector2 back=p+spread*.61f-up*.48f;
                Tri(v,p,top,mid,root,tip,tip);
                Tri(v,p,p+spread*.7f+up*.12f,back,root,tip,root);
                Tri(v,p,p+up*.51f+spread*.29f,top,root,root,tip);
            }
            Glow(v,p,size*.27f,Color.white);
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            float t=time,k=rectTransform.rect.width/1920f;
            Vector2 p=Pixel(bond.x,bond.y);
            Color amber=new Color(1,.76f,.3f,.27f);
            Glow(v,p,k*(72+16*Mathf.Sin(2.2f*t)),amber);
            Glow(v,p,k*(15+6*Mathf.Sin(t*2.2f)),new Color(1,1,.85f,.9f));
            Glow(v,Pixel(rune.x,rune.y),k*15,new Color(1,.8f,.33f,.24f+.19f*Mathf.Sin(t*1.6f)));
            for(int i=0;i<14;i++)
            {
                float age=Mathf.Repeat(.32f*t+i*.618f,1);
                float theta=i*2.4f+.56f*t;
                var point=p+k*age*(new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*70+Vector2.up*50);
                Glow(v,point,k*3.6f,new Color(1,.85f,.47f,Mathf.Sin(age*Mathf.PI)));
            }
            for(int i=0;i<3;i++)
            {
                float u=t*(.53f+i*.06f)+i*3;
                var center=Pixel(.45f+i*.196f,.77f+.04f*i);
                var at=center+k*new Vector2(90*Mathf.Sin(u),62*Mathf.Sin(1.71f*u)+6*Mathf.Cos(u*8));
                Moth(v,at,k*(i==1?8:12),t*(19+i*2)+i,.43f*Mathf.Cos(u));
            }
            for(int i=0;i<2;i++)
            {
                float f=Mathf.Repeat(t+i*3.7f,8.4f)/1.22f;
                if(f>=1)continue;
                Vector2 start=Pixel(.63f-.09f*i,.03f+.04f*i);
                Vector2 travel=new Vector2(-418,-198)*k;
                Vector2 head=start+travel*f;
                Color bright=new Color(1,.89f,.63f,Mathf.Sin(f*Mathf.PI));
                Vector2 thick=new Vector2(-.7f,1.4f)*k;
                Tri(v,head+thick,head-thick,head-travel*.36f,bright,bright,Color.clear);
                Glow(v,head,10*k,bright);
            }
        }
    }
}