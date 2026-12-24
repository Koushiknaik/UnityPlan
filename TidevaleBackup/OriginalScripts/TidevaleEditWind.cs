using UnityEngine;

namespace Era.TidevaleEdit {
[DefaultExecutionOrder(200)]
public sealed class TidevaleEditWind : MonoBehaviour {
    public Camera view;
    public Sprite[] frames;
    public Transform[] crowns;
    [Range(0,1)] public float strength = .72f;
    [Range(0,2)] public float swayDegrees = .85f;
    const int Count = 6;
    SpriteRenderer[] gusts;
    Vector3[] rest;
    int[] cycles;
    void Start(){
        rest = new Vector3[crowns.Length];
        for(int i=0;i<rest.Length;i++) if(crowns[i]) rest[i]=crowns[i].localPosition;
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
        for(int i=0;i<rest.Length;i++){
            var tr=crowns[i]; if(!tr)continue;
            var p=tr.parent.position;
            if(Mathf.Abs(p.x-center.x)>w+6 || Mathf.Abs(p.y-center.y)>h+8)continue;
            float phase=t*2.6f-p.x*.55f+p.y*.32f;
            var rot=Quaternion.Euler(0,0,strength*swayDegrees*(Mathf.Sin(phase)+.25f*Mathf.Sin(phase*2)));
            tr.localRotation=rot;
            tr.localPosition=rot*rest[i];
        }
    }
    void OnDisable(){
        if(gusts!=null)foreach(var sr in gusts)if(sr)sr.enabled=false;
        if(rest==null)return;
        for(int i=0;i<rest.Length;i++)if(crowns[i]){
            crowns[i].localPosition=rest[i];
            crowns[i].localRotation=Quaternion.identity;
        }
    }
}
}
