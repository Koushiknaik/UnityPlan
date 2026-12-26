using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Era.TidevaleEdit {
public sealed class WorldStudio : EditorWindow {
    enum Action { None, Trees, House, SecondDoor, Furniture, Move, Erase }
    Action mode;
    static readonly string[] trees=PaintedArt.Plants;
    static readonly string[] fronts=PaintedArt.Buildings;
    readonly List<Transform> forest=new List<Transform>();
    readonly List<WorldHome> homes=new List<WorldHome>();
    int worldSeed=4257,biome,waterLevel=38;
    bool paths=true;
    [SerializeField] Scenery scenery=new Scenery();
    int tab,tree,front,layout,floor,width=14,depth=10,item,rx,ry,fill=1;
    float spacing=2.4f,size=2.5f,radius;
    bool mix=true,snap=true;
    Vector2 scroll;
    WorldHome home;
    Transform moving;
    Vector3 last;
    int group,control;
    readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
    [MenuItem("Tools/TidevaleEdit/World Studio")]
    internal static void Open(){
        var w=GetWindow<WorldStudio>("World Studio");
        w.minSize=new Vector2(340,420);w.Scan();w.Show();
    }
    internal static void OpenHomes(){Open();GetWindow<WorldStudio>().tab=1;}
    void OnEnable(){
        SceneView.duringSceneGui+=Draw;
        EditorSceneManager.activeSceneChangedInEditMode+=Changed;
        Undo.undoRedoPerformed+=Scan;
        Scan();
    }
    void OnDisable(){
        Stop();SceneView.duringSceneGui-=Draw;
        EditorSceneManager.activeSceneChangedInEditMode-=Changed;
        Undo.undoRedoPerformed-=Scan;
    }
    void Changed(Scene a,Scene b){Stop();home=null;Scan();}
    void Scan(){
        forest.Clear();homes.Clear();
        var scene=SceneManager.GetActiveScene();
        if(!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects()){
            foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
                if(!sr.sprite||sr.name!="Art"||!sr.transform.parent)continue;
                if(trees.Contains(sr.sprite.name))forest.Add(sr.transform.parent);
            }
            homes.AddRange(root.GetComponentsInChildren<WorldHome>(true).Where(h=>h.room&&h.exterior&&h.furniture));
        }
        if(!homes.Contains(home))home=homes.FirstOrDefault();
        Repaint();
    }
    void Finish(){
        if(control!=0){
            if(GUIUtility.hotControl==control)GUIUtility.hotControl=0;
            Undo.CollapseUndoOperations(group);control=0;
        }
        moving=null;
    }
    void Stop(){Finish();mode=Action.None;Repaint();SceneView.RepaintAll();}
    void Arm(Action tool){
        Stop();
        foreach(var brush in Resources.FindObjectsOfTypeAll<TidevaleBrush>())brush.StopBrush();
        foreach(var old in Resources.FindObjectsOfTypeAll<VillageInteriorEditor>())old.StopEditing();
        Scan();mode=tool;
    }
    Sprite Load(string key){
        if(!art.TryGetValue(key,out var sprite)||!sprite)
            art[key]=sprite=PaintedArt.Prop(key);
        return sprite;
    }
    void Frame(Transform target,float dy,float zoom){
        Stop();
        var v=SceneView.lastActiveSceneView;
        if(!v)v=GetWindow<SceneView>();
        v.in2DMode=true;v.pivot=target.position+Vector3.up*dy;v.size=zoom;v.Repaint();
        Selection.activeGameObject=target.gameObject;
    }
    void OnGUI(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){GUILayout.Label("Exit Play Mode to edit.");return;}
        int next=GUILayout.Toolbar(tab,new[]{"Trees","Homes","Regions"});
        if(next!=tab){Stop();tab=next;scroll=Vector2.zero;Scan();}
        using(var sc=new EditorGUILayout.ScrollViewScope(scroll)){
            scroll=sc.scrollPosition;
            if(tab==0)TreePanel();
            if(tab==1)HomePanel();
            if(tab==2)Regions();
        }
        if(mode!=Action.None){
            EditorGUILayout.HelpBox(mode+"   •   "+(mode==Action.Move?"Drag an object by its base.":mode==Action.Trees?"Drag to plant. Hold Shift to erase.":"Click in Scene view.")+"   Esc stops.",MessageType.Info);
            if(GUILayout.Button("Stop editing"))Stop();
        }
        if(GUILayout.Button("Enable painted ground and animated water / lava")){
            Stop();
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/World/TidevaleContours/Water.mat");
            if(!mat){
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/World/TidevaleContours/ContourWater.shader");
                if(!shader)throw new System.Exception("ContourWater.shader is missing");
                mat=new Material(shader);AssetDatabase.CreateAsset(mat,"Assets/Game/World/TidevaleContours/Water.mat");
            }
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var surface in root.GetComponentsInChildren<TidevaleFlow.TidevaleSurface>()){
                var renderer=surface.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>();
                Undo.RecordObject(renderer,"Apply ground material");
                renderer.sharedMaterial=mat;
                if(surface.enabled)surface.Rebuild();
            }
        }
        if(GUILayout.Button("Terrain brush")){Stop();EditorApplication.ExecuteMenuItem("Tools/TidevaleEdit/Paint Terrain");}
    }
    internal static void StopTools(){
        foreach(var w in Resources.FindObjectsOfTypeAll<WorldStudio>())if(w.mode!=Action.None)w.Stop();
    }
    void TreePanel(){
        GUILayout.Label("Forest brush",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Trees and bushes sway independently in Play Mode. The trunk colliders stay still.",MessageType.None);
        int next=GUILayout.SelectionGrid(tree,trees,3);
        if(next!=tree){tree=next;mix=false;}
        mix=EditorGUILayout.ToggleLeft("Mix all eight tree types",mix);
        size=EditorGUILayout.Slider("Crown width",size,.7f,5);
        spacing=EditorGUILayout.Slider("Minimum spacing",spacing,.7f,6);
        radius=EditorGUILayout.Slider("Scatter radius",radius,0,8);
        if(GUILayout.Button("Paint scenery",GUILayout.Height(32))){
            foreach(var k in trees)Load(k);
            Arm(Action.Trees);
        }
        EditorGUILayout.HelpBox("Radius zero plants one tree per click. Drag a larger brush for groves. Move and erase work on trees, flowers and rocks.",MessageType.None);
        if(GUILayout.Button("Update existing trees and rocks")){
            Stop();Scan();Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
            foreach(var tr in forest)if(tr){
                var child=tr.Find("Art");
                if(child&&child.TryGetComponent<SpriteRenderer>(out var sr)&&sr.sprite)
                    PaintedArt.Replace(child,Load(sr.sprite.name));
            }
            Undo.CollapseUndoOperations(group);
        }
        ObjectButtons();
    }
    void ObjectButtons(){
        snap=EditorGUILayout.ToggleLeft("Snap movement to half cells",snap);
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("Move"))Arm(Action.Move);
            if(GUILayout.Button("Erase"))Arm(Action.Erase);
        }
    }
    void HomePanel(){
        GUILayout.Label("New home",EditorStyles.boldLabel);
        int choice=GUILayout.SelectionGrid(layout,RoomKit.Styles,3);
        if(choice!=layout){
            layout=choice;
            front=new[]{0,1,2,0,3,4,5,6,7}[layout];
            floor=new[]{0,1,5,0,3,1,4,2,4}[layout];
        }
        front=EditorGUILayout.Popup("Exterior",front,fronts);
        floor=EditorGUILayout.Popup("Floor finish",floor,RoomKit.Floors);
        width=EditorGUILayout.IntSlider("Width",width,12,26);
        depth=EditorGUILayout.IntSlider("Depth",depth,10,20);
        if(front==12)EditorGUILayout.HelpBox("Click the foot of an existing building with no trigger. Leave working village doors in place.",MessageType.Info);
        if(GUILayout.Button("Place house and room",GUILayout.Height(30))){
            Arm(Action.House);
        }
        if(GUILayout.Button("Refresh house list")){Stop();Scan();}
        if(!home||!home.room||!home.exterior||!home.furniture)return;
        EditorGUILayout.Space();
        int index=homes.IndexOf(home);
        int chosen=EditorGUILayout.Popup("Edit house",index,homes.Select(h=>h?h.name:"Missing").ToArray());
        if(chosen!=index&&chosen>=0){Stop();home=homes[chosen];}
        if(!home)return;
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("Inside"))Frame(home.room,home.depth*.5f,home.width*.7f);
            if(GUILayout.Button("Outside"))Frame(home.exterior,1,9);
        }
        string label=EditorGUILayout.DelayedTextField("House name",home.name);
        if(!string.IsNullOrWhiteSpace(label)&&label!=home.name){
            Undo.RecordObject(home.gameObject,"Name home");
            home.name=GameObjectUtility.GetUniqueNameForSibling(home.transform.parent,label.Trim());
        }
        if(home.doors<3&&GUILayout.Button("Add another entrance")){
            Frame(home.exterior,1,10);Arm(Action.SecondDoor);
        }
        if(mode==Action.SecondDoor)EditorGUILayout.HelpBox("Click the foot of a second doorway. A matching exit mat will appear in this room.",MessageType.Info);
        if(GUILayout.Button("Update this house with selected exterior, floor and furniture art")){
            Stop();PaintedArt.Upgrade(home,front,floor);
        }
        if(GUILayout.Button("Apply floor finish")){
            var sr=home.room.Find("Floor").GetComponent<SpriteRenderer>();
            Undo.RecordObject(sr,"Replace floor");sr.sprite=RoomKit.Icon(RoomKit.Floors[floor]);sr.size=new Vector2(home.width,home.depth);
        }
        GUILayout.Label("Furniture",EditorStyles.boldLabel);
        int pick=-1;
        for(int row=0;row<(RoomKit.Items.Length+2)/3;row++){
            using(new EditorGUILayout.HorizontalScope()){
                for(int i=row*3;i<row*3+3&&i<RoomKit.Items.Length;i++){
                    string key=RoomKit.Items[i];
                    var icon=AssetDatabase.LoadAssetAtPath<PaintedSheet>("Assets/Game/World/TidevaleEdit/Painted/Interiors.asset");
                    var old=GUI.backgroundColor;
                    if(mode==Action.Furniture&&i==item)GUI.backgroundColor=Color.green;
                    if(GUILayout.Button(key,GUILayout.Height(56),GUILayout.MinWidth(80)))pick=i;
                    if(icon&&icon.sprites!=null&&i<icon.sprites.Length&&icon.sprites[i]){
                        var sp=icon.sprites[i];var r=GUILayoutUtility.GetLastRect();var uv=sp.rect;
                        GUI.DrawTextureWithTexCoords(new Rect(r.x+1,r.y+1,26,26),sp.texture,
                            new Rect(uv.x/sp.texture.width,uv.y/sp.texture.height,uv.width/sp.texture.width,uv.height/sp.texture.height));
                    }
                    GUI.backgroundColor=old;
                }
            }
        }
        if(pick>=0&& (mode!=Action.Furniture||pick!=item)){
            item=pick;RoomKit.Icon(RoomKit.Items[item]);Arm(Action.Furniture);
        }
        ObjectButtons();
        EditorGUILayout.HelpBox("New homes use BuildingEntrance. Play requires the game's PlayerController and ScreenTransition. Move the Outside group to relocate a building with its main door.",MessageType.Info);
    }
    void Regions(){
        GUILayout.Label("128 × 128 region scenes",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Each button opens or creates a separate scene in Assets/Game/World/Regions. Coordinates are an authoring index. Gameplay travel between scenes is separate.",MessageType.Info);
        rx=Mathf.Clamp(EditorGUILayout.IntField("Centre X",rx),-9999,9999);ry=Mathf.Clamp(EditorGUILayout.IntField("Centre Y",ry),-9999,9999);
        fill=EditorGUILayout.Popup("New region",fill,new[]{"Empty","Grass","Water","Deep sea","Forest","Stone","Sand","Autumn","Random map"});
        if(fill==8){
            LandGenerator.Settings(ref worldSeed,ref biome,ref waterLevel,ref paths);
            scenery.Panel();
        }
        if(GUILayout.Button("Random map in current scene")){Stop();LandGenerator.Open();}
        for(int y=ry+2;y>=ry-2;y--){
            using(new EditorGUILayout.HorizontalScope()){
                for(int x=rx-2;x<=rx+2;x++){
                    string path="Assets/Game/World/Regions/Region_"+x+"_"+y+".unity";
                    string legacy="Assets/WorldRegions/Region_"+x+"_"+y+".unity";
                    if(!System.IO.File.Exists(path)&&System.IO.File.Exists(legacy))path=legacy;
                    bool exists=System.IO.File.Exists(path);
                    var old=GUI.backgroundColor;
                    if(exists)GUI.backgroundColor=Color.green;
                    bool clicked=GUILayout.Button(x+","+y,GUILayout.Height(34));
                    GUI.backgroundColor=old;
                    if(!clicked)continue;
                    Stop();
                    if(exists){
                        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()){
                            EditorSceneManager.OpenScene(path);EditorApplication.ExecuteMenuItem("Tools/TidevaleEdit/Smooth Map Editor");
                        }
                    }else{
                        if(!AssetDatabase.IsValidFolder("Assets/Game/World/Regions"))AssetDatabase.CreateFolder("Assets/Game/World","Regions");
                        if(fill==8)LandGenerator.GenerateNew(path,worldSeed,biome,waterLevel,paths,scenery);
                        else TidevaleBrush.NewRegion(path,fill);
                    }
                    GUIUtility.ExitGUI();
                }
            }
        }
        GUILayout.Label("Green regions already exist. North is up.");
    }
    bool Inside(Vector3 p){
        if(!home||!home.room)return false;
        Vector3 d=p-home.room.position;
        return Mathf.Abs(d.x)<=home.width*.5f-1&&d.y>=1.5f&&d.y<=home.depth-.5f;
    }
    Transform Nearest(Vector3 p){
        IEnumerable<Transform> list=forest;
        if(tab==1){
            if(!home||!home.furniture)return null;
            list=home.furniture.Cast<Transform>();
        }
        Transform best=null;float dist=3.5f;
        foreach(var tr in list){
            if(!tr)continue;
            float d=(tr.position-p).sqrMagnitude;
            var sr=tr.GetComponentInChildren<SpriteRenderer>();
            if(sr&&sr.bounds.Contains(new Vector3(p.x,p.y,sr.bounds.center.z)))d*=.25f;
            if(d<dist){dist=d;best=tr;}
        }
        return best;
    }
    void Plant(Vector3 p){
        int count=radius==0?1:Mathf.CeilToInt(radius*radius*4/(spacing*spacing));
        var rng=new System.Random(p.GetHashCode()^forest.Count);
        for(int i=0;i<count;i++){
            float angle=(float)rng.NextDouble()*6.283185f;
            var at=p+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*radius*Mathf.Sqrt((float)rng.NextDouble());
            if(forest.Any(t=>t&&(t.position-at).sqrMagnitude<spacing*spacing))continue;
            string key=trees[mix?rng.Next(8):tree];
            var sprite=Load(key);
            var go=RoomKit.Node(key,null,at.x,at.y);
            float w=size*(mix ? .84f+.3f*(float)rng.NextDouble():1);
            RoomKit.Art(go,sprite,w);
            if(key!="iris"&&key!="poppy"&&key!="daisy")RoomKit.Box(go,Mathf.Min(.85f,w*.31f),.48f,.24f);
            Undo.RegisterCreatedObjectUndo(go,"Plant tree");
            forest.Add(go.transform);
        }
    }
    void Click(Vector3 p,Event e){
        if(mode==Action.House||mode==Action.SecondDoor){
            if(SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BuildingEntrance>(true))
                .Any(d=>(d.transform.position-p).sqrMagnitude<2.25f)){
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent("There is already a door here."));
                return;
            }
        }
        if(mode==Action.House){
            var building=front==12?null:PaintedArt.Front(front);
            home=RoomKit.Create(p,RoomKit.Styles[layout],width,depth,RoomKit.Floors[floor],building,front==12);
            Scan();Frame(home.room,depth*.5f,width*.7f);
        }else if(mode==Action.SecondDoor&&home&&home.doors<3){
            int before=home.room.childCount;
            Undo.RecordObject(home,"Add entrance");
            var entry=RoomKit.Node("Extra doorway",home.transform,p.x-home.transform.position.x,p.y-home.transform.position.y);
            RoomKit.Connect(home,entry.transform,home.doors==1?-3.5f:3.5f);
            Undo.RegisterCreatedObjectUndo(entry,"Add entrance");
            for(int i=before;i<home.room.childCount;i++)
                Undo.RegisterCreatedObjectUndo(home.room.GetChild(i).gameObject,"Add exit");
            Stop();
        }else if(mode==Action.Furniture&&Inside(p)){
            var d=p-home.room.position;
            var go=RoomKit.Place(home,RoomKit.Items[item],d.x,d.y);
            Undo.RegisterCreatedObjectUndo(go,"Place furniture");
        }else if(mode==Action.Move){
            moving=Nearest(p);
            if(moving)Undo.RegisterFullObjectHierarchyUndo(moving.gameObject,"Move object");
        }else if(mode==Action.Erase){
            var tr=Nearest(p);
            if(tr){forest.Remove(tr);Undo.DestroyObjectImmediate(tr.gameObject);}
        }
    }
    void Draw(SceneView view){
        if(mode==Action.None||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var e=Event.current;
        if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){Stop();e.Use();return;}
        if(control!=0&&e.rawType==EventType.MouseUp){Finish();e.Use();return;}
        if(e.alt)return;
        int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(id);
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if(!new Plane(Vector3.forward,Vector3.zero).Raycast(ray,out float distance))return;
        var p=ray.GetPoint(distance);p.z=0;
        if(snap){p.x=Mathf.Round(p.x*2)*.5f;p.y=Mathf.Round(p.y*2)*.5f;}
        if(e.type==EventType.MouseMove)view.Repaint();
        if(e.type==EventType.Repaint){
            Handles.color=e.shift||mode==Action.Erase?Color.red:Color.cyan;
            Handles.DrawWireDisc(p,Vector3.forward,mode==Action.Trees?Mathf.Max(.5f,radius):.4f);
            if(mode==Action.House&&front<12)Handles.DrawWireCube(p+Vector3.up,new Vector3(6,2,0));
        }
        if(e.button!=0)return;
        bool down=e.type==EventType.MouseDown&&HandleUtility.nearestControl==id;
        if(down){
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();
            control=GUIUtility.hotControl=id;last=p;
        }else if(e.type!=EventType.MouseDrag||control!=id||GUIUtility.hotControl!=id)return;
        try{
            if(mode==Action.Trees){
                if(down||Vector3.Distance(last,p)>=spacing*.5f){
                    if(e.shift){
                        float r=Mathf.Max(radius,.85f);
                        for(int i=forest.Count-1;i>=0;i--){
                            var tr=forest[i];
                            if(tr&&(tr.position-p).sqrMagnitude<=r*r){forest.RemoveAt(i);Undo.DestroyObjectImmediate(tr.gameObject);}
                        }
                    }else Plant(p);
                    last=p;
                }
            }else if(down)Click(p,e);
            else if(moving&&(tab==0||Inside(p))){
                moving.position=p;
                var sr=moving.GetComponentInChildren<SpriteRenderer>();
                if(sr&&sr.sortingLayerName=="Actor")sr.sortingOrder=Mathf.Clamp(-Mathf.RoundToInt(p.y*100),-32760,32760);
            }
        }catch(System.Exception ex){Stop();Debug.LogException(ex);}
        e.Use();view.Repaint();
    }
}
}
