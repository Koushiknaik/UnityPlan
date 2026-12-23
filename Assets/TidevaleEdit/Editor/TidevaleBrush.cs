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

    [MenuItem("Tools/TidevaleEdit/Paint Terrain")]
    static void Open(){
        var go=Selection.activeGameObject;
        var selected=go?go.GetComponent<Tilemap>():null;
        if(!selected){
            var terrain=GameObject.Find("TidevaleEdit/Grid/Terrain");
            if(!terrain)terrain=GameObject.Find("TidevaleCoast/Grid/Terrain");
            if(terrain)selected=terrain.GetComponent<Tilemap>();
        }
        OpenFor(selected);
    }
    internal static void OpenFor(Tilemap map){
        var w=GetWindow<TidevaleBrush>("Terrain Brush");
        w.target=map;
        w.minSize=new Vector2(290,360);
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
        EditorGUILayout.LabelField("TIDEVALE   /   TERRAIN",EditorStyles.boldLabel);
        target=(Tilemap)EditorGUILayout.ObjectField("Paint on",target,typeof(Tilemap),true);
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
            var sp=tiles[i].variants[255];
            var src=sp.rect;
            GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-14,rect.y+3,28,28),sp.texture,
                new Rect(src.x/1024f,src.y/1024f,src.width/1024f,src.height/1024f));
            GUI.Label(new Rect(rect.x,rect.y+31,rect.width,18),TidevaleTiles.Labels[i],EditorStyles.centeredGreyMiniLabel);
            if(i%3==2)EditorGUILayout.EndHorizontal();
        }
        radius=EditorGUILayout.IntSlider("Brush radius",radius,0,8);
        painting=GUILayout.Toggle(painting,painting?"Painting enabled   •   Esc to stop":"Enable painting","Button");
        EditorGUILayout.HelpBox("Drag in Scene view to paint. Shift erases. Ctrl/Cmd + Z undoes a stroke. Radius 0 paints a single cell.",MessageType.Info);
        if(!target)EditorGUILayout.HelpBox("Assign the Terrain tilemap above.",MessageType.Warning);
    }
    void End(){
        if(!dragging)return;
        dragging=false;Undo.CollapseUndoOperations(group);
        if(target)EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
    }
    void Draw(SceneView view){
        var e=Event.current;
        if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape && painting){
            End();painting=false;GUIUtility.hotControl=0;Repaint();e.Use();return;
        }
        if(!painting||!target||Application.isPlaying||!tiles[choice]||!target.gameObject.scene.IsValid())return;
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
            Handles.color=e.shift?Color.red:Color.white;
            Handles.DrawWireDisc(target.GetCellCenterWorld(p),target.transform.forward,radius+.5f);
        }
        if(e.button!=0)return;
        if(e.type==EventType.MouseDown&&HandleUtility.nearestControl==id){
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
                TileBase t=e.shift?null:tiles[choice];
                if(target.GetTile(cell)!=t)target.SetTile(cell,t);
            }
        }
        last=p;view.Repaint();e.Use();
    }
}
}
