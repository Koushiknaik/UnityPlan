using UnityEngine;

// The current Animator clip provides the frame and event timing.
// Each angle has the same 16 sprite slots, so turns keep the stride phase.
[RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
public sealed class CinderkitFacing : MonoBehaviour
{
    public GameObject biteFlash;
    [HideInInspector] public Sprite[] angles;
    SpriteRenderer body;
    Vector2 facing=Vector2.down;
    int frame;
    Sprite shown;
    const int Count=16;

    void Awake(){
        body=GetComponent<SpriteRenderer>();
    }

    public void SetFacing(Vector2 direction){
        if(direction.sqrMagnitude>.001f)facing=direction.normalized;
    }

    void LateUpdate(){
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
    }

    public void CinderBite(){
        if(!biteFlash)return;
        var fx=Instantiate(biteFlash,transform.position+(Vector3)(facing*.62f)+Vector3.up*.22f,
            Quaternion.Euler(0,0,Mathf.Atan2(facing.y,facing.x)*Mathf.Rad2Deg));
        Destroy(fx,.45f);
    }
}
