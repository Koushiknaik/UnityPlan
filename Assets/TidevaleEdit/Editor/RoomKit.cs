using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Era.TidevaleEdit {
internal static class RoomKit {
    public static readonly string[] Items={"Bed","Table","Chair","Shelf","Rug","Chest","Plant","Counter","Lamp","Chamber","Console","Elixirs","Produce","Forge","Anvil","First Aid","Banner","Awning"};
    public static readonly string[] Styles={"Cottage","Inn","Shop","Empty","Research","Library","Clinic","Smithy","Guild"};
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
        if(key=="Bed"||key=="Shelf"||key=="Chamber"||key=="Forge")h=44;
        if(key=="Table"||key=="Counter"||key=="Rug"||key=="Awning")w=48;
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
        }else if(key=="Chamber"){
            Frame(1,0,30,8,0x404764,gold);Frame(4,7,24,32,0x16355a,0x5c93a5);
            Frame(7,10,18,27,0x2177a9,0x66efef);
            for(int y=-10;y<=10;y++){
                int r=7-Mathf.Abs(y)*2/3;
                RectFill(16-r,23+y,2*r+1,1,0x4cfbff);RectFill(16,23+y,r,1,0x3496e1);
            }
            RectFill(10,14,2,19,0xcdffff);RectFill(15,18,2,11,white);
            Frame(2,37,28,6,0x445781,gold);RectFill(11,3,10,2,0x54ffff);
        }else if(key=="Console"){
            Frame(2,1,28,12,0x514d69,0xacbbd2);Frame(4,12,24,19,0x113753,0x8796af);
            for(int x=7;x<25;x++)RectFill(x,18+(x*3)%7,2,2,0x58fdeb);
            for(int x=6;x<26;x+=4)RectFill(x,6,3,2,x==6?red:white);
        }else if(key=="Elixirs"||key=="Produce"){
            Frame(0,0,32,32,0x613348,light);
            for(int y=3;y<30;y+=13){
                Frame(1,y,30,4,oak,light);
                for(int x=3;x<30;x+=7){
                    int col=new[]{0xf66859,0x71d0af,0xffbd49,0xad7cdc}[(x/7+y)%4];
                    RectFill(x,y+4,5,5,col);
                    RectFill(x+1,y+6,2,2,white);
                    RectFill(x+1,y+9,3,2,key=="Elixirs"?gold:0x79ad3f);
                }
            }
        }else if(key=="Forge"){
            Frame(0,0,32,42,0x64566d,0xb8a19b);
            for(int y=4;y<41;y+=6)RectFill(1,y,30,1,ink);
            Frame(4,5,24,22,0x421e32,0x9e7980);
            for(int x=6;x<26;x++){
                int flame=5+(x*13)%10;
                RectFill(x,7,1,flame,0xec5024);RectFill(x,7,1,flame/2,gold);
            }
            Frame(1,0,30,6,0x463f56,0xda8150);
        }else if(key=="Anvil"){
            Frame(5,1,22,8,oak,light);Frame(9,8,14,11,0x58536a,0x898390);
            Frame(2,17,29,8,0x50465e,0xb7cfdd);RectFill(1,21,5,2,white);
        }else if(key=="First Aid"){
            Frame(1,2,30,27,0xeee3c8,white);
            RectFill(13,6,6,18,red);RectFill(7,12,18,6,red);Frame(1,0,30,5,oak,gold);
        }else if(key=="Banner"){
            Frame(4,5,24,26,0x324976,gold);
            for(int y=-7;y<=7;y++){int r=7-Mathf.Abs(y);RectFill(16-r,17+y,r*2+1,1,gold);}
            RectFill(15,13,3,9,white);Frame(0,28,32,4,oak,light);
        }else if(key=="Awning"){
            for(int x=0;x<48;x+=6){
                int baseColor=x%12==0?red:white;
                RectFill(x,9,6,16,ink);RectFill(x,12,6,12,baseColor);
                RectFill(x+1,9,4,4,baseColor);RectFill(x,21,6,2,x%12==0?0xff8772:gold);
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
            float span=style=="Guild"||style=="Research"?7.5f:style=="Cottage"?5.5f:6;
            var facade=Art(home.exterior.gameObject,front,span);
            var tint=new System.Collections.Generic.Dictionary<string,Color32>{
                {"Shop",new Color32(255,222,174,255)},{"Research",new Color32(187,245,255,255)},
                {"Guild",new Color32(193,207,255,255)},{"Smithy",new Color32(226,164,145,255)},
                {"Library",new Color32(222,193,245,255)},{"Clinic",new Color32(194,255,214,255)}
            };
            if(tint.TryGetValue(style,out var color))facade.color=color;
            string emblem=style=="Shop"?"Awning":style=="Research"?"Chamber":style=="Smithy"?"Anvil":
                style=="Library"?"Shelf":style=="Clinic"?"First Aid":style=="Guild"?"Banner":null;
            if(emblem!=null){
                var sign=Node("Sign",home.exterior,0,style=="Shop" ? .85f:1.75f);
                var badge=Art(sign,Icon(emblem),style=="Shop"?3.5f:.96f);
                badge.sortingOrder=facade.sortingOrder+1;
            }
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
        Panel(tr,"Back","Wall",0,depth+1,width+2,2,11);
        Box(tr.Find("Back").gameObject,width+2,2);
        foreach(int side in new[]{-1,1}){
            var wall=Panel(tr,"Side","Walnut",side*(width*.5f+.4f),depth*.5f,.8f,depth,11);
            Box(wall.gameObject,.8f,depth);
        }
        Box(Panel(tr,"Front","Walnut",0,-.45f,width+2,.9f,11).gameObject,width+2,.9f);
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
                Put("Banner",0,back);Put("Rug",0,5);Put("Counter",0,depth-3);
                Put("Shelf",left,back);Put("Chest",right,back);
                Put("Lamp",left,3);Put("Lamp",right,3);break;
        }
        Undo.RegisterCreatedObjectUndo(root,"Create home");
        return home;
    }
}
}
