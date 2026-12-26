using UnityEngine;

[RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
public sealed class CinderkitFacing : MonoBehaviour
{
    public GameObject biteFlash;
    Animator anim;
    SpriteRenderer body;

    void Awake(){
        anim=GetComponent<Animator>();
        body=GetComponent<SpriteRenderer>();
    }

    void LateUpdate(){
        float x=anim.GetFloat("MoveX");
        if(Mathf.Abs(x)>.02f)body.flipX=x<0;
    }

    // Called by the attack clip at the combat system's midpoint.
    public void CinderBite(){
        if(!biteFlash)return;
        var dir=new Vector2(anim.GetFloat("MoveX"),anim.GetFloat("MoveY"));
        if(dir.sqrMagnitude<.01f)dir=body.flipX?Vector2.left:Vector2.right;
        dir.Normalize();
        var fx=Instantiate(biteFlash,transform.position+(Vector3)(dir*.62f)+Vector3.up*.22f,
            Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg));
        Destroy(fx,.45f);
    }
}
