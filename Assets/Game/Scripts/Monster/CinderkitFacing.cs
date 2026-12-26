using UnityEngine;

// The current Animator clip provides the frame and event timing.
// Each angle has the same 16 sprite slots, so turns keep the stride phase.
[RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
public sealed class CinderkitFacing : MonoBehaviour
{
    public GameObject biteFlash;
    [HideInInspector] public Sprite[] angles;
    SpriteRenderer body;
    Animator animator;
    SpriteRenderer fallen;
    int lastState;
    Vector2 facing=Vector2.down;
    int frame;
    Sprite shown;
    const int Count=16;

    void Awake(){
        body=GetComponent<SpriteRenderer>();
        animator=GetComponent<Animator>();
    }

    public void SetFacing(Vector2 direction){
        if(direction.sqrMagnitude>.001f)facing=direction.normalized;
    }

    void LateUpdate(){
        var state=animator.GetCurrentAnimatorStateInfo(0);
        bool death=state.IsName("Base Layer.Death");
        if(!death && fallen) Restore();
        if(state.shortNameHash!=lastState){
            lastState=state.shortNameHash;
            if(death) FoxFireFX.Ashes(transform);
            else FoxFireFX.Cast(transform,facing,lastState,state.length);
        }
        if(angles==null||angles.Length!=5*Count){
            if(Mathf.Abs(facing.x)>.02f)body.flipX=facing.x<0;
            return;
        }
        var source=body.sprite;
        if(!source)return;
        if(source!=shown){
            // The Animator always keys the original east-facing sprite.
            int index=System.Array.IndexOf(angles,source,0,Count);
            if(index<0)return;
            frame=index;
        }
        // Bank order is E, NE, N, SE, S. Reflect only the western angles.
        int octant=Mathf.RoundToInt(Mathf.Atan2(facing.y,Mathf.Abs(facing.x))*Mathf.Rad2Deg/45f);
        int bank=octant<0?2-octant:octant;
        body.flipX=facing.x<0 && Mathf.Abs(octant)<2;
        shown=angles[bank*Count+frame];
        if(body.sprite!=shown)body.sprite=shown;
        if(death) Collapse(Mathf.Clamp01(state.normalizedTime));
    }

    // Animate a visual copy so the ragdoll pose never rotates health bars or physics.
    void Collapse(float t){
        if(!fallen){
            fallen=new GameObject("Fading fox").AddComponent<SpriteRenderer>();
            fallen.transform.SetParent(transform,false);
            fallen.sharedMaterial=body.sharedMaterial;
            fallen.sortingLayerID=body.sortingLayerID;
            body.forceRenderingOff=true;
        }
        fallen.sprite=body.sprite;
        fallen.flipX=body.flipX;
        fallen.sortingOrder=body.sortingOrder;
        float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.53f,t));
        float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.98f,t));
        float side=facing.x<0?-1:1;
        fallen.transform.localRotation=Quaternion.Euler(0,0,-side*fall*31);
        fallen.transform.localPosition=new Vector3(-side*fall*.26f,
            .18f*Mathf.Sin(Mathf.PI*fall)+fall*.13f+.18f*fade,0);
        fallen.transform.localScale=new Vector3(1,1-.35f*fall,1)*(1-.28f*fade);
        Color tint=Color.Lerp(Color.white,new Color(1,.46f,.12f),fade);
        tint.a=1-fade;
        fallen.color=tint;
    }

    void Restore(){
        if(body) body.forceRenderingOff=false;
        if(fallen) Destroy(fallen.gameObject);
        fallen=null;
    }
    void OnDisable(){
        lastState=0;
        if(fallen) Restore();
    }

    public void CinderBite(){
        if(!biteFlash)return;
        var fx=Instantiate(biteFlash,transform.position+(Vector3)(facing*.62f)+Vector3.up*.22f,
            Quaternion.Euler(0,0,Mathf.Atan2(facing.y,facing.x)*Mathf.Rad2Deg));
        Destroy(fx,.45f);
    }
}
