using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Era.TidevaleEdit {
internal static class RoomKit {
    public static readonly string[] Items={"Bed","Table","Chair","Shelf","Rug","Chest","Plant","Counter","Lamp"};
    public static readonly string[] Styles={"Cottage","Inn","Shop","Empty"};
    public static readonly string[] Floors={"Oak boards","Walnut","Flagstone"};
    const string Root="Assets/TidevaleEdit/";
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
    // A small reusable sprite library. Assets are created once, then shared by rooms.
    public static Sprite Icon(string key){
        string folder=Root+"RoomKit";
        string path=folder+"/"+key+".asset";
        var cached=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(cached)return cached;
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/TidevaleEdit","RoomKit");
        int w=32,h=32;
        if(key=="Bed"||key=="Shelf")h=44;
        if(key=="Table"||key=="Counter"||key=="Rug")w=48;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        tex.name=key;tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(new Color32[w*h]);
        const int ink=0x382438,oak=0x955032,light=0xe8a752,gold=0xffda80,red=0xb54144,white=0xfff1c9;
        void RectFill(int x,int y,int width,int height,int c){
            var color=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+height);j++)
            for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+width);i++)tex.SetPixel(i,j,color);
        }
        void Frame(int x,int y,int width,int height,int c,int trim){
            RectFill(x,y,width,height,ink);RectFill(x+1,y+1,width-2,height-2,c);
            RectFill(x+1,y+height-3,width-2,2,trim);
        }
        if(Floors.Contains(key)||key=="Wall"){
            bool stone=key==Floors[2],dark=key==Floors[1];
            int plank=stone?0x85788a:dark?0x754330:0xb67146;
            int edge=stone?0x655d73:dark?0x613427:0x995537;
            RectFill(0,0,w,h,edge);
            int step=stone?16:8;
            for(int y=0;y<h;y+=step){
                int seam=y% (2*step)==0?6:22;
                RectFill(0,y+1,w,step-1,plank);
                RectFill(0,y+step-1,w,1,stone?0xa1949d:dark?0x865337:0xc58550);
                RectFill(seam,y,1,step,edge);
                RectFill((seam+5)%25,y+3,5,1,edge);
            }
            if(key=="Wall"){
                Frame(0,0,32,32,0xe3bd8a,0xffdc97);
                Frame(0,0,32,7,oak,light);Frame(0,24,32,8,oak,light);
                Frame(0,0,5,32,oak,light);
                Frame(10,9,16,14,0x489aba,white);
                RectFill(17,10,2,12,oak);RectFill(11,15,14,2,oak);
            }
        }else if(key=="Bed"){
            Frame(1,0,30,44,oak,light);Frame(4,5,24,34,0xe5c6a0,white);
            Frame(6,28,20,9,0xf8e2be,white);
            Frame(3,5,26,22,0x355e91,0x89d7dd);
            RectFill(6,10,20,2,0x579bc1);RectFill(7,13,2,10,0x579bc1);
            Frame(1,0,30,7,oak,light);
        }else if(key=="Rug"){
            Frame(0,0,w,h,red,gold);Frame(3,3,w-6,h-6,0x84364b,light);
            for(int i=-10;i<=10;i++){
                int r=10-Mathf.Abs(i);RectFill(24-r,16+i,2*r+1,1,gold);
                if(r>2)RectFill(26-r,16+i,2*r-3,1,red);
            }
        }else if(key=="Shelf"){
            Frame(0,0,w,h,0x573243,light);
            for(int y=3;y<40;y+=13){
                Frame(1,y,30,4,oak,light);
                for(int x=4;x<28;x+=4){
                    RectFill(x,y+4,3,6+(x+y)%4,new[]{red,0x608d85,light,0x8482a8}[(x/4+y)%4]);
                    RectFill(x,y+5,3,1,gold);
                }
            }
        }else if(key=="Plant"){
            Frame(8,0,16,14,0xb95637,light);
            for(int i=0;i<5;i++)Frame(2+i*5,12+(i%3)*3,8,10,0x397350,0x91be50);
        }else if(key=="Lamp"){
            Frame(6,0,20,5,oak,gold);Frame(13,4,6,22,oak,light);
            Frame(8,14,16,14,gold,white);Frame(6,26,20,5,red,light);
        }else if(key=="Chest"){
            Frame(1,1,30,25,oak,light);Frame(1,13,30,12,0xc67537,gold);
            for(int i=5;i<27;i+=19)RectFill(i,3,3,21,light);
            Frame(12,9,8,8,gold,white);RectFill(15,11,2,3,ink);
        }else{
            Frame(3,0,6,16,oak,light);Frame(w-9,0,6,16,oak,light);
            if(key=="Counter")Frame(1,0,w-2,18,oak,light);
            Frame(0,8,w,20,0xc77840,light);
            for(int i=12;i<26;i+=5)RectFill(2,i,w-4,1,oak);
            if(key=="Chair")Frame(1,21,w-2,11,oak,light);
            else{Frame(7,14,10,9,white,gold);Frame(w-14,16,7,8,red,gold);}
        }
        tex.Apply();
        AssetDatabase.CreateAsset(tex,path);
        var sprite=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        sprite.name=key;AssetDatabase.AddObjectToAsset(sprite,tex);
        EditorUtility.SetDirty(tex);AssetDatabase.SaveAssets();
        return sprite;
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
            Art(home.exterior.gameObject,front,6);
            Box(home.exterior.gameObject,5.5f,2,1.1f);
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
        Panel(tr,"Back","Wall",0,depth+1,width+2,2,11);
        Box(tr.Find("Back").gameObject,width+2,2);
        foreach(int side in new[]{-1,1}){
            var wall=Panel(tr,"Side","Walnut",side*(width*.5f+.4f),depth*.5f,.8f,depth,11);
            Box(wall.gameObject,.8f,depth);
        }
        Box(Panel(tr,"Front","Walnut",0,-.45f,width+2,.9f,11).gameObject,width+2,.9f);
        home.furniture=Node("Furniture",tr).transform;
        Connect(home,home.exterior,0);
        if(style!="Empty"){
            Place(home,"Rug",0,depth*.5f);
            Place(home,"Shelf",width*.5f-1.5f,depth-1);
            Place(home,"Plant",-width*.5f+1,1);
            Place(home,"Lamp",width*.5f-1,1);
            if(style=="Shop"){
                Place(home,"Counter",0,depth-3);Place(home,"Chest",-width*.5f+1.6f,depth-2);
            }else{
                Place(home,"Bed",-width*.5f+1.5f,depth-3);
                if(style=="Inn")Place(home,"Bed",-width*.5f+1.5f,depth-6);
                Place(home,"Table",0,depth*.5f);Place(home,"Chair",0,depth*.5f-1.25f);
            }
        }
        Undo.RegisterCreatedObjectUndo(root,"Create home");
        return home;
    }
}
}
