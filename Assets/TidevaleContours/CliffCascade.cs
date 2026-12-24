using System.Collections.Generic;
using UnityEngine;

namespace TidevaleContours {
[ExecuteAlways, DisallowMultipleComponent]
public sealed class CliffCascade : MonoBehaviour {
    [System.Serializable] public struct Drop {
        public Vector2 centre, outward;
        public float height, width;
    }
    [HideInInspector] public Drop[] drops;
    [Range(.1f,3)] public float speed=1;
    static Sprite[] film;
    static int users;
    readonly List<SpriteRenderer> strips=new List<SpriteRenderer>();
    int last=-1;
    static void BuildFilm(){
        film=new Sprite[12];
        for(int frame=0;frame<12;frame++){
            var texture=new Texture2D(12,48,TextureFormat.RGBA32,false);
            texture.hideFlags=HideFlags.HideAndDontSave;
            texture.filterMode=FilterMode.Point;
            texture.wrapMode=TextureWrapMode.Clamp;
            for(int x=0;x<12;x++)for(int y=0;y<48;y++){
                int flow=(47-y+48-frame*2+x*7+(x/3)*5)%24;
                float wave=Mathf.Sin(frame*Mathf.PI/6+x*1.7f);
                Color c=Color.Lerp(new Color(.10f,.52f,.75f),new Color(.34f,.94f,1),.5f+.37f*Mathf.Cos(x*1.6f)+.12f*wave);
                if(flow<5)c=Color.Lerp(c,Color.white,.72f-flow*.11f);
                if(y>41+wave||y<7+wave*2)c=Color.Lerp(c,Color.white,.8f);
                c.a=Mathf.Clamp01(Mathf.Min(y+wave*2,47-y)*.29f);
                texture.SetPixel(x,y,c);
            }
            texture.Apply(false,true);
            var sp=Sprite.Create(texture,new Rect(0,0,12,48),Vector2.one*.5f,12,0,SpriteMeshType.FullRect);
            sp.hideFlags=HideFlags.HideAndDontSave;film[frame]=sp;
        }
    }
    static void Free(Object obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    void OnEnable(){
        users++;
        if(film==null||!film[0])BuildFilm();
        Refresh();
    }
    void Clear(){
        foreach(var s in strips)if(s){s.enabled=false;Free(s.gameObject);}
        strips.Clear();last=-1;
    }
    void OnDisable(){
        Clear();
        if(--users==0&&film!=null){
            foreach(var sp in film)if(sp){Free(sp.texture);Free(sp);}
            film=null;
        }
    }
    public void Refresh(){
        Clear();
        if(!isActiveAndEnabled||drops==null||film==null)return;
        foreach(var d in drops){
            var go=new GameObject("Cascade"){hideFlags=HideFlags.HideAndDontSave};
            go.layer=gameObject.layer;
            go.transform.SetParent(transform,false);
            go.transform.localPosition=d.centre;
            go.transform.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.down,d.outward));
            go.transform.localScale=new Vector3(d.width,d.height/4,1);
            var sr=go.AddComponent<SpriteRenderer>();sr.sortingLayerName="Ground";sr.sortingOrder=6;
            sr.sprite=film[0];strips.Add(sr);
        }
    }
    void Update(){
        if(film==null||strips.Count==0)return;
        int frame=(int)(Time.timeAsDouble*16*speed%12);
        if(last==frame)return;
        last=frame;
        for(int i=0;i<strips.Count;i++)if(strips[i])strips[i].sprite=film[(frame+i*3)%12];
    }
}
}
