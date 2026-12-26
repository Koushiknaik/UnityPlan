using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Era.TidevaleEdit {
internal static class RoomKit {
    public static readonly string[] Items={"Bed","Table","Chair","Shelf","Rug","Chest","Plant","Counter","Lamp","Chamber","Console","Elixirs","Produce","Forge","Anvil","First Aid"};
    public static readonly string[] Styles={"Cottage","Inn","Shop","Empty","Research","Library","Clinic","Smithy","Guild"};
    public static readonly string[] Floors={"Oak boards","Walnut","Flagstone","Research steel","Ivory marble","Terracotta","Meadow","Sand","Basalt"};
    const string Root="Assets/Game/World/TidevaleEdit/";
    public static GameObject Node(string name,Transform parent,float x=0,float y=0){
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new Vector3(x,y,0);
        return go;
    }
    public static void Box(GameObject go,float w,float h,float y=0){
        var c=go.AddComponent<BoxCollider2D>();
        c.size=new Vector2(w,h);c.offset=Vector2.up*y;
        int layer=LayerMask.NameToLayer("Obstacle");
        if(layer<0)layer=LayerMask.NameToLayer("Objects");
        if(layer>=0)go.layer=layer;
    }
    public static SpriteRenderer Art(GameObject go,Sprite sp,float width,bool flat=false){
        var art=Node("Art",go.transform);
        float scale=width/sp.bounds.size.x;
        art.transform.localScale=Vector3.one*scale;
        art.transform.localPosition=Vector3.up*scale*(flat?-sp.bounds.center.y:-sp.bounds.min.y);
        var sr=art.AddComponent<SpriteRenderer>();
        sr.sprite=sp;sr.sortingLayerName=flat?"Ground":"Actor";
        sr.sortingOrder=flat?12:Mathf.Clamp(-Mathf.RoundToInt(go.transform.position.y*100),-32760,32760);
        return sr;
    }
    public static Sprite Icon(string key){
        int floor=System.Array.IndexOf(Floors,key);
        if(floor>=0)return PaintedArt.Floor(floor);
        if(key=="Wall")return PaintedArt.Floor(1);
        if(key=="Banner"||key=="Awning")return PaintedArt.Furniture(4);
        return PaintedArt.Furniture(System.Array.IndexOf(Items,key));
    }
    static SpriteRenderer Panel(Transform tr,string name,string key,float x,float y,float w,float h,int order){
        var go=Node(name,tr,x,y);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=Icon(key);
        sr.drawMode=SpriteDrawMode.Tiled;sr.size=new Vector2(w,h);
        sr.sortingLayerName="Ground";sr.sortingOrder=order;
        return sr;
    }
    public static GameObject Place(WorldHome home,string key,float x,float y){
        var go=Node(key,home.furniture,x,y);
        var sp=Icon(key);
        bool flat=key=="Rug";
        float width=key=="Chair"||key=="Lamp"||key=="Plant"?1.1f:key=="Rug"?4:sp.bounds.size.x;
        Art(go,sp,width,flat);
        if(!flat){
            float depth=key=="Bed"?2.2f:key=="Table"?1.2f:.65f;
            Box(go,width*.82f,depth,depth*.5f);
        }
        return go;
    }
    static Transform Door(Transform parent,string name,float x,float y,Transform destination){
        var go=Node(name,parent,x,y);
        var trigger=go.AddComponent<BoxCollider2D>();
        trigger.isTrigger=true;trigger.size=new Vector2(1.45f,.58f);
        var so=new SerializedObject(go.AddComponent<BuildingEntrance>());
        so.FindProperty("destination").objectReferenceValue=destination;
        so.FindProperty("buildingName").stringValue=parent.parent.name;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go.transform;
    }
    public static void Connect(WorldHome home,Transform outside,float x){
        var arrive=Node("Arrive inside",home.room,x,2).transform;
        var back=Node("Return outside",outside,0,-1.85f).transform;
        Door(outside,"Enter",0,-.32f,arrive);
        Door(home.room,"Exit "+(home.doors+1),x,.42f,back);
        Panel(home.room,"Threshold","Rug",x,.48f,1.6f,.8f,13).drawMode=SpriteDrawMode.Simple;
        var mat=home.room.GetChild(home.room.childCount-1);
        mat.localScale=new Vector3(.53f,.4f,1);
        home.doors++;
    }
    public static WorldHome Create(Vector3 pos,string style,int width,int depth,string floor,Sprite front,bool doorOnly){
        var scene=SceneManager.GetActiveScene();
        foreach(var key in Items)Icon(key);
        Icon(floor);Icon("Wall");Icon("Walnut");
        var root=Node(GameObjectUtility.GetUniqueNameForSibling(null,style+" Home"),null);
        var home=root.AddComponent<WorldHome>();
        home.width=width;home.depth=depth;
        home.exterior=Node("Outside",root.transform,pos.x,pos.y).transform;
        if(!doorOnly){
            float span=style=="Guild"||style=="Research"?7.5f:style=="Cottage"?5.5f:6;
            var facade=Art(home.exterior.gameObject,front,span);
            facade.gameObject.AddComponent<YSort>().UseBuildingBase(home.exterior);
            Box(home.exterior.gameObject,span-.5f,2,1.1f);
        }
        var rooms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WorldHome>(true)).Where(h=>h.room).ToArray();
        var occupied=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Select(r=>r.bounds).ToArray();
        int slot=0;
        Vector3 at;
        do{
            at=new Vector3(224+(slot%32)*40,128-(slot/32)*36,0);
            if(++slot>384){Object.DestroyImmediate(root);throw new System.Exception("Start another region for more homes.");}
        }while(rooms.Any(h=>(h.room.position-at).sqrMagnitude<35*35)||
            occupied.Any(r=>r.Intersects(new Bounds(at+Vector3.up*depth*.5f,new Vector3(width+6,depth+6,100)))));
        home.room=Node("Room",root.transform,at.x,at.y).transform;
        var tr=home.room;
        Panel(tr,"Floor",floor,0,depth*.5f,width,depth,10);
        Panel(tr,"Back",floor=="Research steel"?"Flagstone":"Wall",0,depth+1,width+2,2,11);
        Box(tr.Find("Back").gameObject,width+2,2);
        foreach(int side in new[]{-1,1}){
            var wall=Panel(tr,"Side",floor=="Research steel"?"Flagstone":"Walnut",side*(width*.5f+.4f),depth*.5f,.8f,depth,11);
            Box(wall.gameObject,.8f,depth);
        }
        Box(Panel(tr,"Front",floor=="Research steel"?"Flagstone":"Walnut",0,-.45f,width+2,.9f,11).gameObject,width+2,.9f);
        home.furniture=Node("Furniture",tr).transform;
        Connect(home,home.exterior,0);
        float left=-width*.5f+1.6f,right=-left,back=depth-1.4f;
        void Put(string name,float x,float y)=>Place(home,name,x,y);
        switch(style){
            case "Cottage":
                Put("Bed",left,depth-3);Put("Rug",0,depth*.5f);Put("Shelf",right,back);
                Put("Table",0,depth*.5f);Put("Chair",0,depth*.5f-1.25f);Put("Plant",left,1);break;
            case "Inn":
                Put("Counter",0,depth-3);Put("Shelf",0,back);Put("Lamp",right,back);
                foreach(float x in new[]{left,right}){
                    Put("Table",x,4.5f);Put("Chair",x,3);Put("Chair",x,6.25f);
                }
                break;
            case "Shop":
                Put("Counter",0,depth-3);Put("Produce",-2,back);Put("Elixirs",1,back);
                Put("Chest",right,back);Put("Produce",left,4);Put("Elixirs",right,4);break;
            case "Research":
                Put("Chamber",0,depth-3);Put("Chamber",left,depth-3);Put("Console",right,depth-3);
                Put("Console",-2,4);Put("Elixirs",right,3);Put("Shelf",left,3);break;
            case "Library":
                for(int i=-1;i<=1;i++)Put("Shelf",i*3,back);
                Put("Shelf",left,4);Put("Shelf",right,4);Put("Table",0,5);Put("Chair",0,3.7f);break;
            case "Clinic":
                Put("First Aid",0,back);Put("Elixirs",right,back);Put("Counter",0,depth-3);
                Put("Bed",left,depth-3);Put("Bed",left,depth-6);Put("Plant",right,3);break;
            case "Smithy":
                Put("Forge",0,depth-3);Put("Anvil",-2,4);Put("Anvil",2,4);
                Put("Chest",left,back);Put("Counter",right,depth-3);break;
            case "Guild":
                Put("Chest",0,back);Put("Rug",0,5);Put("Counter",0,depth-3);
                Put("Shelf",left,back);Put("Chest",right,back);
                Put("Lamp",left,3);Put("Lamp",right,3);break;
        }
        Undo.RegisterCreatedObjectUndo(root,"Create home");
        return home;
    }
}
}
