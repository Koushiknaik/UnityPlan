using System.Collections.Generic;
using TidevaleFlow;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Era.TidevaleEdit {
public sealed class TidevaleBrush : EditorWindow {
    [SerializeField] Tilemap target;
    [SerializeField] int choice=2, radius=1;
    bool painting, dragging;
    int group;
    Vector3Int last;
    TidevaleTerrain[] tiles;

    [SerializeField] bool smoothEdges;
    [SerializeField] bool autoBlend=true;
    Vector2 scroll;
    readonly Dictionary<Vector3Int,TileBase> originals=new Dictionary<Vector3Int,TileBase>();
    readonly HashSet<Vector3Int> touched=new HashSet<Vector3Int>();

    [MenuItem("Tools/TidevaleEdit/New Terrain")]
    internal static void NewTerrain(){
        WorldStudio.StopTools();
        var window=GetWindow<TidevaleBrush>("Terrain Brush");
        window.End();window.painting=false;window.creating=true;window.destination=0;window.initialFill=0;
        window.minSize=new Vector2(310,450);
        window.scroll=Vector2.zero;
        window.Show();
    }
    bool creating;
    int initialFill, width=64, height=48, destination;
    static readonly string[] Fills={"Empty","Grass","Water","Deep sea","Forest","Stone","Sand","Autumn","Clover","Sun Grass","Lavender","Moon Grass","Glacier","Lagoon","Coral Reef","Kelp","Abyss"};
    static readonly int[] Kinds={-1,2,1,0,3,5,6,4,21,22,23,24,28,29,30,31,32};

    void CreatePanel(){
        destination=GUILayout.Toolbar(destination,new[]{"New scene","Current scene"});
        if(destination==0){
            EditorGUILayout.HelpBox("Creates a separate map with a 2D camera. Choose a new scene filename. Your current map stays intact.",MessageType.Info);
        }else{
            EditorGUILayout.HelpBox("Adds an empty, independent grid at the Scene view centre. Frame an unused area first. Existing layers and buildings stay intact.",MessageType.Info);
        }
        if(destination==0){
            initialFill=EditorGUILayout.Popup("Start with",initialFill,Fills);
            if(initialFill!=0){
                width=EditorGUILayout.IntSlider("Width",width,4,256);
                height=EditorGUILayout.IntSlider("Height",height,4,256);
            }
        }
        EditorGUILayout.HelpBox("Paint past any edge to expand. For an island, start with water and paint grass and sand over it.",MessageType.None);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
            if(GUILayout.Button("Create and paint")){
                try{CreateMap();}
                catch(System.Exception ex){Debug.LogException(ex);EditorUtility.DisplayDialog("New terrain",ex.Message,"OK");}
                finally{EditorUtility.ClearProgressBar();}
                GUIUtility.ExitGUI();
            }
        }
        if(GUILayout.Button("Cancel"))creating=false;
    }

    internal static void NewRegion(string path,int fill){
        var w=GetWindow<TidevaleBrush>("Terrain Brush");
        w.End();w.painting=false;w.destination=0;w.width=w.height=128;w.initialFill=fill;
        w.CreateMap(path);
    }
    internal void StopBrush(){End();painting=false;Repaint();}
    void CreateMap(string region=null){
        bool fresh=destination==0;
        string file=null;
        if(fresh){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            file=region??EditorUtility.SaveFilePanelInProject("Save new terrain","MyTerrain","unity","Use a new scene name.");
            if(string.IsNullOrEmpty(file))return;
            if(System.IO.File.Exists(file))file=AssetDatabase.GenerateUniqueAssetPath(file);
            if(string.IsNullOrEmpty(file))throw new System.Exception("Choose a new scene filename.");
        }
        Reload();
        if(System.Array.Exists(tiles,t=>!t))tiles=TidevaleTiles.Prepare();
        if(System.Array.Exists(tiles,t=>!t))throw new System.Exception("Missing Tidevale tile assets.");
        var view=SceneView.lastActiveSceneView;
        var at=fresh||!view?Vector3.zero:view.pivot;
        at=new Vector3(Mathf.Round(at.x),Mathf.Round(at.y),0);
        if(fresh)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject(fresh?"TidevaleEdit":"Custom Terrain");
        root.transform.position=at;
        var grid=new GameObject("Grid");
        grid.transform.SetParent(root.transform,false);
        grid.AddComponent<Grid>().cellSize=new Vector3(1,1,0);
        var map=TidevaleEditBuilder.NewMap(grid.transform);
        int objects=LayerMask.NameToLayer("Objects");
        if(objects>=0&&LayerMask.NameToLayer("Obstacle")<0)map.gameObject.layer=objects;
        if(!fresh)map.GetComponent<TilemapRenderer>().sortingOrder=1;
        var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/World/TidevaleContours/Water.mat");
        if(!water){
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/World/TidevaleContours/ContourWater.shader");
            if(shader&&!System.IO.File.Exists("Assets/Game/World/TidevaleContours/Water.mat")){
                water=new Material(shader);
                AssetDatabase.CreateAsset(water,"Assets/Game/World/TidevaleContours/Water.mat");
            }
        }
        if(water)map.GetComponent<TilemapRenderer>().sharedMaterial=water;
        if(fresh&&initialFill>0){
            var cells=new TileBase[width*height];
            for(int i=0;i<cells.Length;i++)cells[i]=tiles[Kinds[initialFill]];
            map.SetTilesBlock(new BoundsInt(-width/2,-height/2,0,width,height,1),cells);
            map.RefreshAllTiles();
        }
        if(fresh){
            var cam=new GameObject("Main Camera");
            cam.tag="MainCamera";
            cam.transform.position=Vector3.back*10;
            var camera=cam.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=8;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color32(35,117,162,255);
        }else Undo.RegisterCreatedObjectUndo(root,"Create terrain grid");
        target=map;creating=false;custom=false;painting=false;choice=2;radius=2;
        autoBlend=true;smoothEdges=false;scroll=Vector2.zero;
        Selection.activeGameObject=map.gameObject;
        if(!view)view=GetWindow<SceneView>();
        view.in2DMode=true;view.rotation=Quaternion.identity;view.orthographic=true;
        view.pivot=at;view.size=16;view.Repaint();
        if(!EnableBlend())throw new System.Exception("Select an active XY terrain grid to enable blending.");
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        if(fresh&&!EditorSceneManager.SaveScene(map.gameObject.scene,file))
            throw new System.Exception("Terrain created. Please save the scene manually.");
        painting=true;Repaint();
    }

    [SerializeField] bool custom;
    [SerializeField] TileBase customTile;
    Sprite source;
    Tilemap stroke;
    Tilemap Overlay(){
        var sibling=target.transform.parent.Find("Custom tiles");
        if(sibling){
            var layer=sibling.GetComponent<Tilemap>();
            if(!layer||layer==target||layer.GetComponent<TidevaleSurface>())return null;
            return layer;
        }
        var go=new GameObject("Custom tiles");
        var tr=go.transform;
        tr.SetParent(target.transform.parent,false);
        tr.localPosition=target.transform.localPosition;
        tr.localRotation=target.transform.localRotation;
        tr.localScale=target.transform.localScale;
        var map=go.AddComponent<Tilemap>();
        var renderer=go.AddComponent<TilemapRenderer>();
        var original=target.GetComponent<TilemapRenderer>();
        renderer.sortingLayerID=original.sortingLayerID;
        renderer.sortingOrder=original.sortingOrder+1;
        go.layer=target.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(go,"Create custom tile layer");
        return map;
    }
    void CustomPanel(){
        EditorGUILayout.HelpBox("Paint your own artwork on a separate visual layer. It has no automatic blending or collision. Shift erases this layer only.",MessageType.Info);
        EditorGUI.BeginChangeCheck();
        customTile=(TileBase)EditorGUILayout.ObjectField("Tile asset",customTile,typeof(TileBase),false);
        if(EditorGUI.EndChangeCheck())painting=customTile!=null;
        EditorGUILayout.LabelField("Or make a tile from a sprite",EditorStyles.boldLabel);
        source=(Sprite)EditorGUILayout.ObjectField("Sprite",source,typeof(Sprite),false);
        using(new EditorGUI.DisabledScope(!source)){
            if(GUILayout.Button("Save as tile and paint")){
                var file=EditorUtility.SaveFilePanelInProject("New tile","CustomTile","asset","Choose a new tile name.");
                if(!string.IsNullOrEmpty(file)){
                    var t=ScriptableObject.CreateInstance<Tile>();
                    t.sprite=source;
                    t.colliderType=Tile.ColliderType.None;
                    var size=source.bounds.size;
                    t.transform=Matrix4x4.Scale(new Vector3(1f/Mathf.Max(.001f,size.x),1f/Mathf.Max(.001f,size.y),1));
                    AssetDatabase.CreateAsset(t,AssetDatabase.GenerateUniqueAssetPath(file));
                    AssetDatabase.SaveAssets();
                    customTile=t;painting=true;
                }
            }
        }
    }

    [MenuItem("Tools/TidevaleEdit/Smooth Map Editor")]
    static void OpenSmooth(){
        Open();
        var w=GetWindow<TidevaleBrush>();
        w.autoBlend=true;
        w.painting=false;
        if(w.ValidMap())w.EnableBlend();
    }

    bool ValidMap(){
        if(!target||!target.gameObject.scene.IsValid()||!target.gameObject.activeInHierarchy||
           EditorApplication.isPlayingOrWillChangePlaymode||!target.GetComponent<TilemapRenderer>())return false;
        var grid=target.transform.parent?target.transform.parent.GetComponent<Grid>():null;
        return grid&&grid.cellLayout==GridLayout.CellLayout.Rectangle&&grid.cellSize.x==1&&grid.cellSize.y==1&&
            grid.cellGap==Vector3.zero&&target.orientation==Tilemap.Orientation.XY;
    }

    bool EnableBlend(){
        if(!ValidMap())return false;
        var used=new TileBase[target.GetUsedTilesCount()];
        int count=used.Length==0 ? 0 : target.GetUsedTilesNonAlloc(used);
        for(int i=0;i<count;i++){
            if(used[i]&&!(used[i] is TidevaleTerrain)){
                EditorUtility.DisplayDialog("Smooth Map Editor","Select the Tidevale Grid > Terrain tilemap. Other tile types need a separate layer.","OK");
                return false;
            }
        }
        var surface=target.GetComponent<TidevaleSurface>();
        if(!surface)surface=Undo.AddComponent<TidevaleSurface>(target.gameObject);
        if(!surface.enabled){
            Undo.RecordObject(surface,"Enable terrain blending");
            surface.enabled=true;
        }
        try{
            EditorUtility.DisplayProgressBar("Tidevale","Preparing smooth terrain...",.5f);
            surface.Bake(false);
        }finally{EditorUtility.ClearProgressBar();}
        autoBlend=true;
        SceneView.RepaintAll();
        return true;
    }

    // Snapshot changed cells so a drag never feeds its own edits into the next vote.
    TileBase Before(Vector3Int p){
        return originals.TryGetValue(p,out var old)?old:target.GetTile(p);
    }

    static bool Natural(TileBase t){
        return t is TidevaleTerrain terrain && terrain.kind>=0 && (terrain.kind<=8||terrain.kind>=13);
    }

    TileBase Rounded(Vector3Int cell,TileBase current){
        if(!Natural(current))return current;
        var left=Before(cell+Vector3Int.left);
        var right=Before(cell+Vector3Int.right);
        var up=Before(cell+Vector3Int.up);
        var down=Before(cell+Vector3Int.down);
        // Preserve connected strips and avoid disturbing bridge approaches.
        if((left==current&&right==current)||(up==current&&down==current))return current;
        TileBase candidate=null;
        int balance=0;
        for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
            if(x==0&&y==0)continue;
            var other=Before(cell+new Vector3Int(x,y,0));
            if(!Natural(other))return current;
            if(balance==0)candidate=other;
            balance+=other==candidate?1:-1;
        }
        if(candidate==current||balance==0)return current;
        int votes=0;
        for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
            if(Before(cell+new Vector3Int(x,y,0))==candidate)votes++;
        if(votes<5)return current;
        // Do not cut a corner connecting two narrow arms.
        if((left==current||right==current)&&(up==current||down==current)){
            var corner=cell+new Vector3Int(left==current?-1:1,up==current?1:-1,0);
            if(Before(corner)!=current)return current;
        }
        return candidate;
    }

    [MenuItem("Tools/TidevaleEdit/Paint Terrain")]
    static void Open(){
        var go=Selection.activeGameObject;
        var selected=go?go.GetComponent<Tilemap>():null;
        if(!selected||(!selected.GetComponent<TidevaleSurface>()&&selected.name!="Terrain")){
            var terrain=GameObject.Find("TidevaleEdit/Grid/Terrain");
            if(!terrain)terrain=GameObject.Find("TidevaleCoast/Grid/Terrain");
            if(!terrain)terrain=GameObject.Find("Custom Terrain/Grid/Terrain");
            selected=terrain?terrain.GetComponent<Tilemap>():null;
        }
        OpenFor(selected);
    }
    internal static void OpenFor(Tilemap map){
        WorldStudio.StopTools();
        var w=GetWindow<TidevaleBrush>("Terrain Brush");
        w.End();
        w.target=map;w.creating=false;w.custom=false;
        w.painting=false;
        w.minSize=new Vector2(310,450);
        w.Reload();
        w.Show();
    }
    [MenuItem("Tools/TidevaleEdit/Prepare Biomes")]
    static void PrepareBiomes(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        TidevaleTiles.Prepare(true);
        foreach(var map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None)){
            if(map.TryGetComponent<TidevaleSurface>(out var surface)){
                map.RefreshAllTiles();
                surface.RequestPreview();
            }
        }
        Open();
        Debug.Log("Terrain palette ready: 33 brushes. Choose Paint in the Terrain Brush.");
    }
    void Reload(){
        tiles=new TidevaleTerrain[TidevaleTiles.Keys.Length];
        for(int i=0;i<tiles.Length;i++)tiles[i]=TidevaleTiles.Read(i);
    }
    void OnEnable(){
        SceneView.duringSceneGui+=Draw;
        Undo.undoRedoPerformed+=Refresh;
        Reload();
    }
    void OnDisable(){
        End();
        SceneView.duringSceneGui-=Draw;
        Undo.undoRedoPerformed-=Refresh;
    }
    void Refresh(){if(target)target.RefreshAllTiles();SceneView.RepaintAll();}
    string lastStatus;
    void OnInspectorUpdate(){
        if(!target||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var surface=target.GetComponent<TidevaleSurface>();
        string status=surface?surface.SurfaceStatus():"";
        if(status!=lastStatus){lastStatus=status;Repaint();}
    }
    void OnGUI(){
        if(Event.current.type==EventType.MouseDown)WorldStudio.StopTools();
        scroll=EditorGUILayout.BeginScrollView(scroll);
        try{DrawPanel();}finally{EditorGUILayout.EndScrollView();}
    }
    void DrawPanel(){
        EditorGUILayout.LabelField("TIDEVALE   /   TERRAIN",EditorStyles.boldLabel);
        if(EditorApplication.isPlayingOrWillChangePlaymode){
            EditorGUILayout.HelpBox("Terrain editing is paused during Play Mode. Your brush selection is kept.",MessageType.Info);
            using(new EditorGUI.DisabledScope(true)){
                GUILayout.Toolbar(custom?2:smoothEdges?1:0,new[]{"Paint","Smooth Edges","Custom tile"});
            }
            return;
        }
        if(creating){CreatePanel();return;}
        if(GUILayout.Button("World Studio   /   Trees, homes and regions"))WorldStudio.Open();
        if(GUILayout.Button("Random Map")){StopBrush();LandGenerator.Open();return;}
        if(GUILayout.Button("New Terrain")){End();painting=false;creating=true;destination=0;initialFill=0;scroll=Vector2.zero;return;}
        var next=(Tilemap)EditorGUILayout.ObjectField("Paint on",target,typeof(Tilemap),true);
        if(next!=target){End();target=next;painting=false;}
        if(!ValidMap()){
            EditorGUILayout.HelpBox("In Edit Mode assign the active Tidevale Grid > Terrain tilemap (1 x 1 XY).",MessageType.Warning);
            if(GUILayout.Button("Find Terrain"))Open();
            return;
        }
        var surface=target.GetComponent<TidevaleSurface>();
        if(surface&&surface.isActiveAndEnabled){
            EditorGUILayout.LabelField(surface.SurfaceStatus(),EditorStyles.boldLabel);
            bool fast=TidevaleSurface.FastPainting;
            bool wanted=EditorGUILayout.ToggleLeft("Fast painting",fast);
            if(wanted!=fast)TidevaleSurface.FastPainting=wanted;
            if(wanted)EditorGUILayout.HelpBox("Terrain smooths automatically after you pause. Preview or save to refresh waterfalls. Turn off Prefab Auto Save while painting.",MessageType.Info);
            if(GUILayout.Button("Diagnose smooth terrain"))surface.Diagnose();
            if(GUILayout.Button("Preview smooth terrain")){
                End();
                surface.Bake(false);
                TidevaleContours.CascadeBuilder.RefreshScene(target.gameObject.scene);
                SceneView.RepaintAll();
            }
        }else{
            if(GUILayout.Button("Enable live blending"))EnableBlend();
            if(!surface)autoBlend=EditorGUILayout.ToggleLeft("Enable blending on first stroke",autoBlend);
        }
        int previous=custom?2:smoothEdges?1:0;
        int tool=GUILayout.Toolbar(previous,new[]{"Paint","Smooth Edges","Custom tile"});
        if(tool!=previous){End();smoothEdges=tool==1;custom=tool==2;painting=!custom||customTile!=null;}
        if(custom)CustomPanel();
        else if(smoothEdges){
            EditorGUILayout.HelpBox("Drag across an uneven edge to soften it. This changes terrain cells and water collision. Repeat a stroke for another pass. Bridges and crops are protected.",MessageType.Info);
        }else{
            if(System.Array.Exists(tiles,t=>!t)){
                EditorGUILayout.HelpBox("Install missing terrain brushes once. Existing painted cells are kept.",MessageType.Info);
                if(GUILayout.Button("Prepare tiles + new biomes"))tiles=TidevaleTiles.Prepare(true);
                return;
            }
            for(int i=0;i<tiles.Length;i++){
                if(i==21)EditorGUILayout.LabelField("Grass, lava and glacier",EditorStyles.boldLabel);
                if(i==27)EditorGUILayout.HelpBox("Lava blocks movement. The four seabed tiles are walkable.",MessageType.Info);
                if(i%3==0)EditorGUILayout.BeginHorizontal();
                var old=GUI.backgroundColor;
                if(choice==i)GUI.backgroundColor=new Color(.46f,1f,.56f);
                var rect=GUILayoutUtility.GetRect(70,51,GUILayout.ExpandWidth(true));
                if(GUI.Button(rect,"")){choice=i;painting=true;}
                GUI.backgroundColor=old;
                var variants=tiles[i].variants;
                var sp=variants!=null&&variants.Length>0?variants[variants.Length>255?255:0]:null;
                if(sp){
                    var src=variants.Length==16?new Rect(0,0,sp.texture.width,sp.texture.height):sp.rect;
                    GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-14,rect.y+3,28,28),sp.texture,
                        new Rect(src.x/sp.texture.width,src.y/sp.texture.height,src.width/sp.texture.width,src.height/sp.texture.height));
                }
                GUI.Label(new Rect(rect.x,rect.y+31,rect.width,18),TidevaleTiles.Labels[i],EditorStyles.centeredGreyMiniLabel);
                if(i%3==2)EditorGUILayout.EndHorizontal();
            }
        }
        radius=EditorGUILayout.IntSlider("Brush radius",radius,0,8);
        painting=GUILayout.Toggle(painting,painting?"Painting enabled   •   Esc to stop":"Enable painting","Button");
        if(!smoothEdges)EditorGUILayout.HelpBox("Drag in Scene view to paint. Shift erases. Ctrl/Cmd + Z undoes a stroke. Radius 0 paints a single cell.",MessageType.Info);
        if(smoothEdges)EditorGUILayout.LabelField("Ctrl/Cmd + Z to undo a stroke");
    }
    void End(){
        if(!dragging)return;
        dragging=false;
        if(stroke==target&&target&&originals.Count>0)LandGenerator.Remember(target,originals.Keys);
        Undo.CollapseUndoOperations(group);
        if(stroke&&originals.Count>0){
            EditorSceneManager.MarkSceneDirty(stroke.gameObject.scene);
            var surface=stroke.GetComponent<TidevaleSurface>();
            if(surface&&surface.isActiveAndEnabled)surface.RequestPreview();
            if(!TidevaleSurface.FastPainting)TidevaleContours.CascadeBuilder.Queue();
        }
        stroke=null;originals.Clear();touched.Clear();
    }
    readonly List<Vector3Int> batchCells=new List<Vector3Int>();
    readonly List<TileBase> batchTiles=new List<TileBase>();
    readonly HashSet<Vector3Int> batchSeen=new HashSet<Vector3Int>();
    void Draw(SceneView view){
        var e=Event.current;
        if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape && painting){
            End();painting=false;GUIUtility.hotControl=0;Repaint();e.Use();return;
        }
        if(!painting||!ValidMap()||(custom ? !customTile : !smoothEdges&&!tiles[choice]))return;
        int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.rawType==EventType.MouseUp&&dragging){
            End();GUIUtility.hotControl=0;e.Use();return;
        }
        if(e.alt)return;
        if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(id);
        Ray ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        Plane plane=new Plane(target.transform.forward,target.transform.position);
        if(!plane.Raycast(ray,out float distance))return;
        var p=target.WorldToCell(ray.GetPoint(distance));p.z=0;
        if(e.type==EventType.MouseMove)view.Repaint();
        if(e.type==EventType.Repaint){
            Handles.color=smoothEdges?Color.cyan:e.shift?Color.red:Color.white;
            Handles.DrawWireDisc(target.GetCellCenterWorld(p),target.transform.forward,radius+.5f);
        }
        if(e.button!=0)return;
        if(e.type==EventType.MouseDown&&HandleUtility.nearestControl==id){
            var live=target.GetComponent<TidevaleSurface>();
            if(!custom&&autoBlend&&!live&&!EnableBlend()){painting=false;e.Use();return;}
            stroke=custom?Overlay():target;
            if(!stroke){Debug.LogError("Select the base Terrain tilemap. Custom tiles needs a separate layer.");return;}
            GUIUtility.hotControl=id;
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();

            dragging=true;last=p;
        }else if(e.type!=EventType.MouseDrag||!dragging||GUIUtility.hotControl!=id)return;
        batchCells.Clear();batchTiles.Clear();batchSeen.Clear();
        int count=Mathf.Max(1,Mathf.Max(Mathf.Abs(last.x-p.x),Mathf.Abs(last.y-p.y)));
        for(int step=1;step<=count;step++){
            var at=Vector3Int.RoundToInt(Vector3.Lerp(last,p,step/(float)count));
            for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                if(x*x+y*y>(radius+.45f)*(radius+.45f))continue;
                var cell=at+new Vector3Int(x,y,0);
                if(!batchSeen.Add(cell)||(smoothEdges&&!touched.Add(cell)))continue;
                var old=stroke.GetTile(cell);
                TileBase t=smoothEdges?Rounded(cell,old):(e.shift?null:custom?customTile:tiles[choice]);
                if(old==t)continue;
                if(originals.Count==0)Undo.RegisterCompleteObjectUndo(stroke,"Paint Tidevale terrain");
                if(!originals.ContainsKey(cell))originals.Add(cell,old);
                batchCells.Add(cell);batchTiles.Add(t);
            }
        }
        if(batchCells.Count>0)stroke.SetTiles(batchCells.ToArray(),batchTiles.ToArray());
        last=p;view.Repaint();e.Use();
    }
}
}
