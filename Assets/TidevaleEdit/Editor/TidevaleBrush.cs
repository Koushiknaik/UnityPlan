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
        int count=target.GetUsedTilesNonAlloc(used);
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
        return t is TidevaleTerrain terrain && terrain.kind>=0 && terrain.kind<=8;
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
            selected=terrain?terrain.GetComponent<Tilemap>():null;
        }
        OpenFor(selected);
    }
    internal static void OpenFor(Tilemap map){
        var w=GetWindow<TidevaleBrush>("Terrain Brush");
        w.End();
        w.target=map;
        w.smoothEdges=false;
        w.painting=false;
        w.minSize=new Vector2(310,450);
        w.Reload();
        w.Show();
    }
    void Reload(){
        tiles=new TidevaleTerrain[12];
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
    void OnGUI(){
        scroll=EditorGUILayout.BeginScrollView(scroll);
        try{DrawPanel();}finally{EditorGUILayout.EndScrollView();}
    }
    void DrawPanel(){
        EditorGUILayout.LabelField("TIDEVALE   /   TERRAIN",EditorStyles.boldLabel);
        var next=(Tilemap)EditorGUILayout.ObjectField("Paint on",target,typeof(Tilemap),true);
        if(next!=target){End();target=next;painting=false;}
        if(!ValidMap()){
            EditorGUILayout.HelpBox("In Edit Mode assign the active Tidevale Grid > Terrain tilemap (1 x 1 XY).",MessageType.Warning);
            if(GUILayout.Button("Find Terrain"))Open();
            return;
        }
        var surface=target.GetComponent<TidevaleSurface>();
        if(surface&&surface.isActiveAndEnabled){
            EditorGUILayout.LabelField("Live blending enabled",EditorStyles.boldLabel);
            if(GUILayout.Button("Refresh smooth terrain"))surface.Rebuild();
        }else{
            if(GUILayout.Button("Enable live blending"))EnableBlend();
            autoBlend=EditorGUILayout.ToggleLeft("Enable blending on first stroke",autoBlend);
        }
        int tool=GUILayout.Toolbar(smoothEdges?1:0,new[]{"Paint","Smooth Edges"});
        if((tool==1)!=smoothEdges){smoothEdges=tool==1;painting=true;}
        if(smoothEdges){
            EditorGUILayout.HelpBox("Drag across an uneven edge to soften it. This changes terrain cells and water collision. Repeat a stroke for another pass. Bridges and crops are protected.",MessageType.Info);
        }else{
            if(System.Array.Exists(tiles,t=>!t)){
                if(GUILayout.Button("Prepare tiles"))tiles=TidevaleTiles.Prepare();
                return;
            }
            for(int i=0;i<12;i++){
                if(i%3==0)EditorGUILayout.BeginHorizontal();
                var old=GUI.backgroundColor;
                if(choice==i)GUI.backgroundColor=new Color(.46f,1f,.56f);
                var rect=GUILayoutUtility.GetRect(70,51,GUILayout.ExpandWidth(true));
                if(GUI.Button(rect,"")){choice=i;painting=true;}
                GUI.backgroundColor=old;
                var variants=tiles[i].variants;
                var sp=variants!=null&&variants.Length>255?variants[255]:null;
                if(sp){
                    var src=sp.rect;
                    GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-14,rect.y+3,28,28),sp.texture,
                        new Rect(src.x/1024f,src.y/1024f,src.width/1024f,src.height/1024f));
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
        dragging=false;Undo.CollapseUndoOperations(group);
        if(target&&originals.Count>0){
            EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            var surface=target.GetComponent<TidevaleSurface>();
            if(surface&&surface.isActiveAndEnabled)surface.Bake(false);
        }
        originals.Clear();touched.Clear();
    }
    void Draw(SceneView view){
        var e=Event.current;
        if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape && painting){
            End();painting=false;GUIUtility.hotControl=0;Repaint();e.Use();return;
        }
        if(!painting||!ValidMap()||(!smoothEdges&&!tiles[choice]))return;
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
            if(autoBlend&&(!live||!live.isActiveAndEnabled)&&!EnableBlend()){painting=false;e.Use();return;}
            GUIUtility.hotControl=id;
            Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(target,"Paint Tidevale terrain");
            dragging=true;last=p;
        }else if(e.type!=EventType.MouseDrag||!dragging||GUIUtility.hotControl!=id)return;
        int count=Mathf.Max(1,Mathf.Max(Mathf.Abs(last.x-p.x),Mathf.Abs(last.y-p.y)));
        for(int step=1;step<=count;step++){
            var at=Vector3Int.RoundToInt(Vector3.Lerp(last,p,step/(float)count));
            for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                if(x*x+y*y>(radius+.45f)*(radius+.45f))continue;
                var cell=at+new Vector3Int(x,y,0);
                if(smoothEdges&&!touched.Add(cell))continue;
                var old=target.GetTile(cell);
                TileBase t=smoothEdges?Rounded(cell,old):(e.shift?null:tiles[choice]);
                if(old==t)continue;
                if(!originals.ContainsKey(cell))originals.Add(cell,old);
                target.SetTile(cell,t);
            }
        }
        last=p;view.Repaint();e.Use();
    }
}
}
