using UnityEngine;
namespace Era.TidevaleEdit {
[RequireComponent(typeof(Rigidbody2D))]
public sealed class TidevaleEditWalker:MonoBehaviour {
 public Camera view;
 public SpriteRenderer art;
 Rigidbody2D body;
 Vector2 move;
 void Awake(){body=GetComponent<Rigidbody2D>();}
 void OnGUI(){
  var e=Event.current;
  if(e.type==EventType.MouseUp||e.type==EventType.MouseLeaveWindow)move=Vector2.zero;
  if((e.type==EventType.MouseDown||e.type==EventType.MouseDrag)&&e.button==0){
   var point=e.mousePosition-new Vector2(Screen.width,Screen.height)*.5f;
   move=new Vector2(point.x,-point.y).normalized;
  }
  GUI.Box(new Rect(10,10,270,27),"TidevaleEdit   /   Hold and drag to walk");
 }
 void OnApplicationFocus(bool focus){if(!focus)move=Vector2.zero;}
 void FixedUpdate(){body.MovePosition(body.position+move*(6*Time.fixedDeltaTime));}
 void LateUpdate(){
  art.sortingOrder=-Mathf.RoundToInt(transform.position.y*100f);
  view.transform.position=transform.position+Vector3.back*10;
 }
}
}
