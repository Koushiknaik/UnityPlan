using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace Era.TidevaleEdit {
[DefaultExecutionOrder(200)]
public sealed class TidevaleEditWind : MonoBehaviour {
    public Camera view;
    public bool foliageOnly;
    public Sprite[] frames;
    public Transform[] crowns;
    [Range(0,1)] public float strength = .72f;
    [Range(0,2)] public float swayDegrees = .85f;
    const int Count = 6;
    SpriteRenderer[] gusts;
    Vector3[] rest;
    int[] cycles;
    SpriteRenderer[] foliage;
    Quaternion[] rotation;
    Vector3[] scale;
    Vector3[] motion;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){
        SceneManager.sceneLoaded-=Attach;
        SceneManager.sceneLoaded+=Attach;
    }
    static void Attach(Scene scene,LoadSceneMode mode){
        TidevaleEditWind driver=null;
        var plants=new HashSet<Transform>();
        foreach(var root in scene.GetRootGameObjects()){
            if(!driver)driver=root.GetComponentInChildren<TidevaleEditWind>(true);
            foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
                if(sr.name!="Art"||!sr.transform.parent||!sr.sprite)continue;
                switch(sr.sprite.name){
                    case "pine":case "pink":case "oak":case "maple":case "bush":
                    case "willow":case "birch":case "frost":case "palm":
                    case "poppy":case "iris":case "daisy":
                        plants.Add(sr.transform);break;
                }
            }
        }
        if(plants.Count==0&&!driver){
            bool island=false;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponentInChildren<TidevaleFlow.TidevaleSurface>()){island=true;break;}
            if(!island)return;
        }
        if(!driver){
            var obj=new GameObject("Tidevale foliage wind");
            SceneManager.MoveGameObjectToScene(obj,scene);
            driver=obj.AddComponent<TidevaleEditWind>();
            driver.swayDegrees=1.8f;
        }
        if(driver.crowns!=null)foreach(var tr in driver.crowns)if(tr)plants.Add(tr);
        driver.crowns=new Transform[plants.Count];plants.CopyTo(driver.crowns);
    }
    void Start(){
        if(crowns==null)crowns=new Transform[0];
        rotation=new Quaternion[crowns.Length];
        scale=new Vector3[crowns.Length];
        motion=new Vector3[crowns.Length];
        foliage=new SpriteRenderer[crowns.Length];
        for(int i=0;i<crowns.Length;i++){
            var tr=crowns[i];if(!tr)continue;
            foliage[i]=tr.GetComponent<SpriteRenderer>();
            rotation[i]=tr.localRotation;scale[i]=tr.localScale;
            var p=tr.position;
            float f=Mathf.Repeat(Mathf.Sin(p.x*12.9898f+p.y*78.233f)*43758.55f,1f);
            string key=foliage[i]&&foliage[i].sprite?foliage[i].sprite.name:"";
            bool low=key=="bush"||key=="daisy"||key=="poppy"||key=="iris";
            motion[i]=new Vector3(f*6.28f,(low?3.1f:1.8f)+f,(low?1.75f:1f)+f*.55f);
        }
        rest = new Vector3[crowns.Length];
        for(int i=0;i<rest.Length;i++) if(crowns[i]) rest[i]=crowns[i].localPosition;
        if(foliageOnly)return;
        if(frames==null||frames.Length==0){
            frames=new Sprite[12];
            for(int i=0;i<frames.Length;i++){
                var tex=new Texture2D(128,32,TextureFormat.RGBA32,false);
                tex.hideFlags=HideFlags.HideAndDontSave;
                tex.SetPixels32(new Color32[128*32]);
                for(int x=0;x<128;x++){
                    float u=x/127f;
                    float fade=Mathf.Sin(u*Mathf.PI);
                    for(int j=0;j<3;j++){
                        float wave=6*Mathf.Sin(u*5+i*.5235988f)+j*5+10;
                        float opacity=.55f*fade*(1f-j*.25f);
                        int y=(int)wave;
                        tex.SetPixel(x,y,new Color(1,1,1,opacity*(1-wave+y)));
                        tex.SetPixel(x,y+1,new Color(1,1,1,opacity*(wave-y)));
                    }
                }
                tex.Apply(false,true);
                frames[i]=Sprite.Create(tex,new Rect(0,0,128,32),Vector2.one*.5f,40,0,SpriteMeshType.FullRect);
                frames[i].hideFlags=HideFlags.HideAndDontSave;
            }
            generated=true;
        }
        gusts=new SpriteRenderer[Count];
        cycles=new int[Count];
        for(int i=0;i<Count;i++){
            var obj=new GameObject("Wind leaves");
            obj.transform.SetParent(transform,false);
            var sr=gusts[i]=obj.AddComponent<SpriteRenderer>();
            sr.sortingLayerName="Actor";
            sr.sortingOrder=20000;
            cycles[i]=-1;
        }
    }
    void LateUpdate(){
        float time=Time.time;
        for(int i=0;i<rest.Length;i++){
            var tr=crowns[i];
            if(!tr||!tr.parent||!foliage[i]||!foliage[i].isVisible)continue;
            var p=tr.parent.position;
            var m=motion[i];
            float wave=Mathf.Sin(time*1.65f-p.x*.38f+p.y*.22f);
            float flutter=Mathf.Sin(time*m.y+m.x)+.3f*Mathf.Sin(time*m.y*2.2f+m.x);
            float angle=strength*swayDegrees*m.z*(wave+.48f*flutter);
            var tilt=Quaternion.Euler(0,0,angle);
            float stretch=1+.012f*strength*flutter;
            tr.localRotation=tilt*rotation[i];
            tr.localScale=Vector3.Scale(scale[i],new Vector3(1,stretch,1));
            tr.localPosition=tilt*new Vector3(rest[i].x,rest[i].y*stretch,rest[i].z);
        }
        if(gusts==null)return;
        if(!view) view=Camera.main;
        if(!view || !view.orthographic || frames==null || frames.Length==0) return;
        float t=Time.time, h=view.orthographicSize, w=h*view.aspect;
        Vector3 center=view.transform.position;
        center.z=0;
        for(int i=0;i<Count;i++){
            float age=t/5.4f+i/(float)Count;
            int cycle=Mathf.FloorToInt(age);
            float f=(age-cycle)*2.25f;
            var r=gusts[i];
            if(cycles[i]!=cycle){
                cycles[i]=cycle;
                float x=(Mathf.Repeat(i*.618f+cycle*.42f,1)-.5f)*1.5f*w;
                float y=(Mathf.Repeat(i*.379f+cycle*.71f+.3f,1)-.5f)*1.75f*h;
                r.transform.position=center+new Vector3(x-3,y,0);
                r.transform.localScale=Vector3.one*(.65f+i*.095f);
            }
            r.enabled=f<1 && strength>0;
            if(!r.enabled) continue;
            r.transform.position+=new Vector3(3.2f,.42f*Mathf.Sin(f*6+i),0)*Time.deltaTime;
            r.sprite=frames[Mathf.FloorToInt(f*24)%frames.Length];
            r.color=new Color(1,1,1,strength*Mathf.Sin(Mathf.PI*f));
        }
    }
    bool generated;
    void OnDestroy(){
        if(generated&&frames!=null)foreach(var sp in frames)if(sp){Destroy(sp.texture);Destroy(sp);}
    }
    void OnDisable(){
        if(gusts!=null)foreach(var sr in gusts)if(sr)sr.enabled=false;
        if(rest==null)return;
        for(int i=0;i<rest.Length;i++)if(crowns[i]){
            crowns[i].localPosition=rest[i];
            crowns[i].localRotation=rotation[i];
            crowns[i].localScale=scale[i];
        }
    }
}
}
