using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Era.TidevaleEdit {
public sealed class VillageInteriorEditor : EditorWindow {
    const string Village = "Assets/Game/Scenes/village_sample.unity";
    static readonly string[] Names = { "InsideHouseGround", "InsideHouseGround 2", "InsideHouseWall", "Tilemap" };
    static readonly string[] Labels = { "Floor", "Details", "Walls", "Furniture" };
    static readonly string[] Modes = { "Paint", "Erase", "Pick", "Copy area" };
    // Includes the 16 x 11 room plus space to extend its perimeter.
    static readonly RectInt Region = new RectInt(111,-10,32,27);
    readonly Tilemap[] maps = new Tilemap[4];
    readonly List<TileBase> palette = new List<TileBase>();
    readonly List<Sprite> icons = new List<Sprite>();
    readonly List<Stamp> stamp = new List<Stamp>();
    struct Stamp {
        public Vector3Int offset;
        public TileBase tile;
        public Color color;
        public Matrix4x4 matrix;
    }
    int layer, mode, control, undo;
    Scene activeScene;
    bool editing, dragging, dirty, erase, protect = true;
    Vector3Int start, last;
    Vector2 scroll;
    string status;
    Transform outside, inside;
    Tilemap Map => maps[layer];

    [MenuItem("Tools/TidevaleEdit/House Interior")]
    static void Open(){
        var w=GetWindow<VillageInteriorEditor>("House Interior");
        w.minSize=new Vector2(325,405);
        w.Bind();
        w.Show();
        if(w.Map)w.FocusRoom();
    }
    void OnEnable(){
        SceneView.duringSceneGui+=DrawScene;
        Undo.undoRedoPerformed+=OnUndo;
        EditorSceneManager.activeSceneChangedInEditMode+=Changed;
        Bind();
    }
    void OnDisable(){
        Finish();
        SceneView.duringSceneGui-=DrawScene;
        Undo.undoRedoPerformed-=OnUndo;
        EditorSceneManager.activeSceneChangedInEditMode-=Changed;
        SceneView.RepaintAll();
    }
    void Changed(Scene oldScene,Scene newScene){Bind();Repaint();}
    void OnUndo(){Finish();SceneView.RepaintAll();Repaint();}
    void Bind(){
        Finish();editing=false;status=null;
        outside=null;inside=null;palette.Clear();icons.Clear();stamp.Clear();
        System.Array.Clear(maps,0,maps.Length);
        var scene=SceneManager.GetActiveScene();
        activeScene=scene;
        if(!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects()){
            foreach(var grid in root.GetComponentsInChildren<Grid>(true)){
                var floor=grid.transform.Find(Names[0]);
                if(!floor)continue;
                for(int i=0;i<4;i++){
                    var tr=grid.transform.Find(Names[i]);
                    maps[i]=tr?tr.GetComponent<Tilemap>():null;
                }
                if(System.Array.Exists(maps,m=>!m)){
                    System.Array.Clear(maps,0,4);continue;
                }
                break;
            }
            if(Map)break;
        }
        if(!Map)return;
        foreach(var root in scene.GetRootGameObjects()){
            foreach(var door in root.GetComponentsInChildren<BuildingEntrance>(true)){
                if(door.name=="HouseEntrance")inside=door.transform;
                if(door.name=="Entrance")outside=door.transform;
            }
        }
        LoadPalette();
    }
    void LoadPalette(){
        palette.Clear();icons.Clear();stamp.Clear();
        var bounds=Map.cellBounds;
        if((long)bounds.size.x*bounds.size.y>200000){status="Tilemap bounds are too large to scan. Use Pick.";return;}
        foreach(var cell in bounds.allPositionsWithin){
            var tile=Map.GetTile(cell);
            if(!tile||palette.Contains(tile))continue;
            palette.Add(tile);icons.Add(Map.GetSprite(cell));
        }
        if(palette.Count>0)SelectTile(palette[0]);
    }
    void SelectTile(TileBase tile){
        stamp.Clear();
        if(tile)stamp.Add(new Stamp{tile=tile,color=Color.white,matrix=Matrix4x4.identity});
        mode=0;
    }
    void Frame(Vector3 center,float size){
        var view=SceneView.lastActiveSceneView;
        if(!view)view=GetWindow<SceneView>();
        view.in2DMode=true;
        view.rotation=Quaternion.identity;view.orthographic=true;view.pivot=center;view.size=size;
        view.Repaint();
    }
    void FocusRoom(){
        Frame(maps[0].CellToWorld(new Vector3Int(127,3,0)),13);
    }
    internal void StopEditing(){Finish();editing=false;Repaint();}
    void OnGUI(){
        if(Event.current.type==EventType.MouseDown)WorldStudio.StopTools();
        if(GUILayout.Button("World Studio   /   Create and furnish houses")){Finish();editing=false;WorldStudio.OpenHomes();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){
            EditorGUILayout.HelpBox("Exit Play Mode to edit the interior.",MessageType.Info);return;
        }
        if(!Map || activeScene!=SceneManager.GetActiveScene()){
            EditorGUILayout.HelpBox("The four village interior layers were not found. Open village_sample or a copy containing its Grid.",MessageType.Info);
            if(GUILayout.Button("Open village_sample and focus house")){
                if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()){
                    EditorSceneManager.OpenScene(Village,OpenSceneMode.Single);
                    Bind();if(Map)FocusRoom();
                }
            }
            if(GUILayout.Button("Rescan active scene"))Bind();
            return;
        }
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField(SceneManager.GetActiveScene().name+"   /   Player Home",EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("Inside house"))FocusRoom();
        using(new EditorGUI.DisabledScope(!outside)){
            if(GUILayout.Button("Outside door")){editing=false;Frame(outside.position,7);}
        }
        EditorGUILayout.EndHorizontal();
        int next=GUILayout.Toolbar(layer,Labels);
        if(next!=layer){Finish();layer=next;editing=false;status=null;LoadPalette();}
        EditorGUILayout.LabelField(Map.name,Map.GetComponent<TilemapCollider2D>()?"Collision layer":"Visual layer");
        int tool=GUILayout.Toolbar(mode,Modes);
        if(tool!=mode){Finish();mode=tool;editing=true;status=null;}
        protect=EditorGUILayout.ToggleLeft("Protect doorway and arrival cells",protect);
        editing=GUILayout.Toggle(editing,editing?"Editing enabled   /   Esc to stop":"Start editing","Button");
        string info=mode==3?"Drag a rectangle over furniture or tiles. Click to stamp a copy on this layer. Empty cells are skipped.":
            mode==2?"Click a tile on the selected layer to pick it.":
            mode==1?"Drag to erase on this layer only.": "Drag to paint. Shift erases one cell. Ctrl/Cmd + Z undoes a stroke.";
        EditorGUILayout.HelpBox(info,MessageType.Info);
        if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Warning);
        EditorGUILayout.LabelField(stamp.Count==1?stamp[0].tile.name:stamp.Count+" tiles in brush",EditorStyles.boldLabel);
        var current=stamp.Count==1?stamp[0].tile:null;
        var custom=(TileBase)EditorGUILayout.ObjectField("Tile asset",current,typeof(TileBase),false);
        if(custom!=current){SelectTile(custom);editing=custom!=null;status=null;}
        int columns=Mathf.Max(3,Mathf.FloorToInt((position.width-32)/61));
        for(int i=0;i<palette.Count;i++){
            if(i%columns==0)EditorGUILayout.BeginHorizontal();
            var icon=icons[i]?AssetPreview.GetAssetPreview(icons[i]):null;
            var old=GUI.backgroundColor;
            if(current==palette[i])GUI.backgroundColor=Color.green;
            var item=icon?new GUIContent(icon,palette[i].name):new GUIContent(palette[i].name,palette[i].name);
            if(GUILayout.Button(item,GUILayout.Width(58),GUILayout.Height(52))){
                SelectTile(palette[i]);editing=true;status=null;
            }
            GUI.backgroundColor=old;
            if(!icon&&icons[i]&&AssetPreview.IsLoadingAssetPreviews())Repaint();
            if(i%columns==columns-1||i==palette.Count-1)EditorGUILayout.EndHorizontal();
        }
        if(GUILayout.Button("Refresh tiles from layer")){LoadPalette();editing=false;}
        EditorGUILayout.HelpBox("Copy area copies tiles, not interactive GameObjects. Save the scene after editing.",MessageType.None);
        EditorGUILayout.EndScrollView();
    }
    static bool InRoom(Vector3Int p)=>Region.Contains(new Vector2Int(p.x,p.y));
    bool Protected(Vector3Int p){
        if(!protect)return false;
        var door=inside?Map.WorldToCell(inside.position):new Vector3Int(126,-2,0);
        return p.x>=door.x-1&&p.x<=door.x+2&&p.y>=door.y-2&&p.y<=door.y+1;
    }
    void Sample(Vector3Int a,Vector3Int b){
        var lo=Vector3Int.Min(a,b);var hi=Vector3Int.Max(a,b);
        var copy=new List<Stamp>();
        for(int y=lo.y;y<=hi.y;y++)for(int x=lo.x;x<=hi.x;x++){
            var p=new Vector3Int(x,y,0);var tile=Map.GetTile(p);
            if(tile)copy.Add(new Stamp{tile=tile,offset=p-lo,color=Map.GetColor(p),matrix=Map.GetTransformMatrix(p)});
        }
        if(copy.Count==0){status="No tiles here on this layer.";return;}
        stamp.Clear();stamp.AddRange(copy);mode=0;status=null;
    }
    void Write(Vector3Int p){
        if(!erase&&stamp.Count==0)return;
        if(erase){
            if(!InRoom(p)||Protected(p)||!Map.HasTile(p))return;
        }else foreach(var s in stamp){
            if(!InRoom(p+s.offset)||Protected(p+s.offset)){status="Brush overlaps the doorway or room boundary.";return;}
        }
        if(!dirty){
            Undo.IncrementCurrentGroup();undo=Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(Map,"Edit house "+Labels[layer]);
            dirty=true;
        }
        if(erase)Map.SetTile(p,null);
        else foreach(var s in stamp)
            Map.SetTile(new TileChangeData(p+s.offset,s.tile,s.color,s.matrix),true);
    }
    void Finish(){
        if(control!=0&&GUIUtility.hotControl==control)GUIUtility.hotControl=0;
        if(dirty){
            Undo.CollapseUndoOperations(undo);
            if(Map&&Map.gameObject.scene.isLoaded)EditorSceneManager.MarkSceneDirty(Map.gameObject.scene);
        }
        dirty=false;dragging=false;control=0;
    }
    void Outline(Vector3Int lo,Vector3Int hi,Color color){
        Vector3 a=Map.CellToWorld(lo),b=Map.CellToWorld(hi+new Vector3Int(1,1,0));
        Handles.DrawSolidRectangleWithOutline(new[]{a,new Vector3(a.x,b.y,a.z),b,new Vector3(b.x,a.y,a.z)},
            new Color(color.r,color.g,color.b,.11f),color);
    }
    void DrawScene(SceneView view){
        if(!Map||!editing||EditorApplication.isPlayingOrWillChangePlaymode||
           Map.gameObject.scene!=SceneManager.GetActiveScene())return;
        var e=Event.current;
        int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){
            Finish();editing=false;e.Use();Repaint();view.Repaint();return;
        }
        if(dragging&&e.rawType==EventType.MouseUp&&e.button==0){
            if(mode==3)Sample(start,last);
            Finish();e.Use();Repaint();view.Repaint();return;
        }
        if(e.type==EventType.Ignore){Finish();return;}
        if(e.alt)return;
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if(!new Plane(Map.transform.forward,Map.transform.position).Raycast(ray,out float distance))return;
        var cell=Map.WorldToCell(ray.GetPoint(distance));cell.z=0;
        if(e.type==EventType.MouseMove)view.Repaint();
        if(e.type==EventType.Repaint){
            if(protect){
                var door=inside?Map.WorldToCell(inside.position):new Vector3Int(126,-2,0);
                door.z=0;Outline(door-new Vector3Int(1,2,0),door+new Vector3Int(2,1,0),Color.yellow);
            }
            if(InRoom(cell)){
                if(dragging&&mode==3)Outline(Vector3Int.Min(start,cell),Vector3Int.Max(start,cell),Color.green);
                else if(mode==0&&!e.shift&&stamp.Count>0){
                    foreach(var s in stamp){
                        var p=cell+s.offset;
                        Outline(p,p,!InRoom(p)||Protected(p)?Color.red:Color.cyan);
                    }
                }else Outline(cell,cell,mode==1||e.shift?Color.red:Color.green);
            }
        }
        if(!InRoom(cell))return;
        if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(id);
        if(e.button!=0)return;
        if(e.type==EventType.MouseDown&&HandleUtility.nearestControl==id){
            e.Use();status=null;
            if(mode==2){Sample(cell,cell);Repaint();return;}
            control=id;GUIUtility.hotControl=id;dragging=true;start=last=cell;
            erase=mode==1||e.shift;
            if(mode!=3)Write(cell);
        }else if(e.type==EventType.MouseDrag&&dragging&&GUIUtility.hotControl==id){
            if(mode!=3&&(erase||stamp.Count==1)){
                int steps=Mathf.Max(Mathf.Abs(cell.x-last.x),Mathf.Abs(cell.y-last.y));
                for(int i=1;i<=steps;i++)Write(Vector3Int.RoundToInt(Vector3.Lerp(last,cell,i/(float)steps)));
            }
            last=cell;e.Use();
        }else return;
        view.Repaint();Repaint();
    }
}
}
