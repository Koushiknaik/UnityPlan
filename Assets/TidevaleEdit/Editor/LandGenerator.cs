using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using TidevaleFlow;

namespace Era.TidevaleEdit {
public sealed class LandGenerator : EditorWindow {
    Tilemap map;
    int seed=4257,style,water=38;
    RectInt area=new RectInt(-64,-64,128,128);
    bool reroll,groves,roads=true,selecting,dragging;
    int control;
    Vector3Int start;
    Vector2 scroll;
    string status;
    static readonly string[] Styles={"Mixed wilds","Autumn forest","Volcanic","Snow country","Wetlands"};
    [MenuItem("Tools/TidevaleEdit/Random Map")]
    internal static void Open(){
        var window=GetWindow<LandGenerator>("Random Map");
        window.minSize=new Vector2(342,425);
        window.FindMap();window.Show();
    }
    void FindMap(){
        Stop();reroll=false;status=null;
        var go=Selection.activeGameObject;
        map=go?go.GetComponent<Tilemap>():null;
        if(!map||map.name!="Terrain"||map.gameObject.scene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene()){
            map=null;
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var m in root.GetComponentsInChildren<Tilemap>())if(m.name=="Terrain"){map=m;break;}
        }
        if(map&&map.TryGetComponent<TerrainHistory>(out var history)&&history.generated.Count>0)seed=history.seed;
    }
    void OnEnable(){SceneView.duringSceneGui+=Draw;Undo.undoRedoPerformed+=Refresh;}
    void OnDisable(){Stop();SceneView.duringSceneGui-=Draw;Undo.undoRedoPerformed-=Refresh;}
    void Refresh(){status=null;Repaint();SceneView.RepaintAll();}
    void Stop(){
        if(control!=0&&GUIUtility.hotControl==control)GUIUtility.hotControl=0;
        control=0;selecting=dragging=false;SceneView.RepaintAll();
    }
    static void StopBrushes(){
        WorldStudio.StopTools();
        foreach(var b in Resources.FindObjectsOfTypeAll<TidevaleBrush>())b.StopBrush();
        foreach(var b in Resources.FindObjectsOfTypeAll<VillageInteriorEditor>())b.StopEditing();
    }
    static bool Ready(Tilemap m){
        return m&&m.gameObject.scene.IsValid()&&m.gameObject.activeInHierarchy&&m.GetComponent<TilemapRenderer>()&&
            m.layoutGrid&&m.layoutGrid.cellLayout==GridLayout.CellLayout.Rectangle&&
            m.layoutGrid.cellSize.x==1&&m.layoutGrid.cellSize.y==1&&m.orientation==Tilemap.Orientation.XY&&
            (m.name=="Terrain"||m.GetComponent<TidevaleSurface>());
    }
    internal static void GenerateNew(string path,int worldSeed,int biome,int wet,bool paths,bool trees){
        TidevaleBrush.NewRegion(path,0);
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=path)return;
        Open();
        var w=GetWindow<LandGenerator>();
        w.area=new RectInt(-64,-64,128,128);w.seed=worldSeed;w.style=biome;w.water=wet;w.roads=paths;w.groves=trees;
        w.Generate();
        if(w.map&&w.map.gameObject.scene.path==path&&w.map.GetComponent<TerrainHistory>()){
            if(!EditorSceneManager.SaveScene(w.map.gameObject.scene))
                Debug.LogWarning("Please save the generated region using Ctrl/Cmd + S.");
        }
    }
    internal static void Settings(ref int number,ref int biome,ref int level,ref bool trails){
        using(new EditorGUILayout.HorizontalScope()){
            number=EditorGUILayout.IntField("Seed",number);
            if(GUILayout.Button("Shuffle",GUILayout.Width(78)))number=System.Guid.NewGuid().GetHashCode()&0x7fffffff;
        }
        biome=EditorGUILayout.Popup("Landscape",biome,Styles);
        level=EditorGUILayout.IntSlider("Water level",level,10,65);
        trails=EditorGUILayout.ToggleLeft("Winding paths and bridges",trails);
    }
    void OnGUI(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){GUILayout.Label("Exit Play Mode first.");return;}
        using(var sc=new EditorGUILayout.ScrollViewScope(scroll)){
            scroll=sc.scrollPosition;
            var next=(Tilemap)EditorGUILayout.ObjectField("Terrain",map,typeof(Tilemap),true);
            if(next!=map){Stop();map=next;reroll=false;status=null;}
            if(GUILayout.Button("Find active terrain"))FindMap();
            if(!Ready(map)){
                EditorGUILayout.HelpBox("Open a Tidevale region or start with a new blank map.",MessageType.Info);
                if(GUILayout.Button("New terrain"))TidevaleBrush.NewTerrain();
                return;
            }
            Settings(ref seed,ref style,ref water,ref roads);
            groves=EditorGUILayout.ToggleLeft("Plant groves on new land",groves);
            GUILayout.Label("Generation area",EditorStyles.boldLabel);
            var rect=area;
            rect.position=EditorGUILayout.Vector2IntField("Lower left",area.position);
            rect.size=EditorGUILayout.Vector2IntField("Size",area.size);
            rect.x=Mathf.Clamp(rect.x,-9999,9999);rect.y=Mathf.Clamp(rect.y,-9999,9999);
            rect.width=Mathf.Clamp(rect.width,1,256);rect.height=Mathf.Clamp(rect.height,1,256);
            if(!rect.Equals(area)){area=rect;Refresh();}
            using(new EditorGUILayout.HorizontalScope()){
                if(GUILayout.Button("West"))Shift(-1,0);
                if(GUILayout.Button("North"))Shift(0,1);
                if(GUILayout.Button("South"))Shift(0,-1);
                if(GUILayout.Button("East"))Shift(1,0);
            }
            if(GUILayout.Button("Centre 128 × 128")){area=new RectInt(-64,-64,128,128);Shift(0,0);}
            if(GUILayout.Button(selecting?"Cancel selection":"Draw rectangle in Scene view")){
                if(selecting)Stop();else{StopBrushes();selecting=true;}
            }
            var h=map.GetComponent<TerrainHistory>();
            if(GUILayout.Button("Protect this rectangle")){
                Stop();if(!h)h=Undo.AddComponent<TerrainHistory>(map.gameObject);
                Undo.RecordObject(h,"Protect terrain");if(!h.locked.Contains(area))h.locked.Add(area);Refresh();
            }
            if(h)for(int i=0;i<h.locked.Count;i++){
                using(new EditorGUILayout.HorizontalScope()){
                    GUILayout.Label("Protected "+h.locked[i],EditorStyles.miniLabel);
                    if(GUILayout.Button("Unlock",GUILayout.Width(63))){
                        Undo.RecordObject(h,"Unlock terrain");h.locked.RemoveAt(i);Refresh();break;
                    }
                }
            }
            reroll=EditorGUILayout.ToggleLeft("Also reroll untouched generated cells",reroll);
            EditorGUILayout.HelpBox(reroll?"Changes only empty cells and original generator tiles. Terrain brush edits and protected areas stay in place.":"Only empty cells will be filled. Painted land and protected areas stay in place.",MessageType.Info);
            using(new EditorGUI.DisabledScope(selecting)){
                if(GUILayout.Button(reroll?"Generate and reroll":"Fill empty land",GUILayout.Height(32)))Generate();
            }
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            if(GUILayout.Button("Edit terrain")){Stop();TidevaleBrush.OpenFor(map);}
        }
    }
    void Shift(int x,int y){
        area.position+=new Vector2Int(x*area.width,y*area.height);
        var v=SceneView.lastActiveSceneView;
        if(v){v.pivot=map.CellToWorld(new Vector3Int(area.x+area.width/2,area.y+area.height/2,0));v.size=Mathf.Max(area.width,area.height)*.76f;}
        Refresh();
    }
    void Outline(RectInt r,Color c){
        Vector3 P(int x,int y)=>map.CellToWorld(new Vector3Int(x,y,0));
        Handles.DrawSolidRectangleWithOutline(new[]{P(r.xMin,r.yMin),P(r.xMax,r.yMin),P(r.xMax,r.yMax),P(r.xMin,r.yMax)},new Color(c.r,c.g,c.b,.035f),c);
    }
    void Draw(SceneView view){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!Ready(map))return;
        var e=Event.current;
        if(e.type==EventType.Repaint&&(selecting||focusedWindow==this)){
            Outline(area,Color.cyan);
            var h=map.GetComponent<TerrainHistory>();if(h)foreach(var r in h.locked)Outline(r,Color.yellow);
        }
        if(!selecting)return;
        if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){Stop();Repaint();e.Use();return;}
        if(dragging&&e.rawType==EventType.MouseUp){Stop();Repaint();e.Use();return;}
        int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.alt||e.button!=0)return;
        if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(id);
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if(!new Plane(map.transform.forward,map.transform.position).Raycast(ray,out float d))return;
        var p=map.WorldToCell(ray.GetPoint(d));
        if(e.type==EventType.MouseDown&&HandleUtility.nearestControl==id){
            dragging=true;control=GUIUtility.hotControl=id;start=p;
        }else if(!dragging||e.type!=EventType.MouseDrag)return;
        int dx=Mathf.Clamp(p.x-start.x,-255,255),dy=Mathf.Clamp(p.y-start.y,-255,255);
        area=new RectInt(start.x+Mathf.Min(0,dx),start.y+Mathf.Min(0,dy),Mathf.Abs(dx)+1,Mathf.Abs(dy)+1);
        e.Use();Refresh();
    }
    static Vector2Int Offset(Tilemap m){
        var parts=m.gameObject.scene.name.Split('_');
        if(parts.Length==3&&parts[0]=="Region"&&int.TryParse(parts[1],out int x)&&int.TryParse(parts[2],out int y))
            return new Vector2Int(x*128,y*128);
        return Vector2Int.zero;
    }
    int Kind(int x,int y){
        float u=x+(seed&65535),v=y+((seed>>16)&65535);
        float Noise(float scale,float s)=>Mathf.PerlinNoise(u/scale+s,v/scale-s);
        float ground=.57f*Noise(53,3)+.29f*Noise(21,41)+.14f*Noise(7,11);
        float climate=Noise(63,17),detail=Noise(12,59);
        float level=water*.01f;
        float river=Mathf.Abs(Noise(37,24)-.5f);
        bool wet=ground<level||river<.025f;
        bool east=Mathf.Abs(Mathf.Repeat(y+Noise(33,76)*27+seed%59,83)-41)<1.25f;
        bool north=Mathf.Abs(Mathf.Repeat(x+Noise(38,83)*32+seed%79,107)-53)<1.25f;
        if(roads&&(east||north))return wet?(east?9:11):7;
        if(wet)return ground<level-.085f?0:1;
        if(ground<level+.035f||river<.043f)return 6;
        int zone=style;
        if(zone==0)zone=climate<.29f?3:climate>.72f?2:ground<.43f?4:climate>.56f?1:0;
        if(zone==2)return detail>.68f?12:detail>.46f?13:detail>.34f?14:17;
        if(zone==3)return detail>.72f?5:15;
        if(zone==4)return detail>.57f?3:16;
        if(ground>.67f)return 5;
        return detail>.48f?(zone==1?4:3):2;
    }
    internal static void Remember(Tilemap target,IEnumerable<Vector3Int> points){
        var h=target.GetComponent<TerrainHistory>();
        if(!h){
            bool erased=false;
            foreach(var point in points)if(!target.HasTile(point)){erased=true;break;}
            if(!erased)return;
            h=Undo.AddComponent<TerrainHistory>(target.gameObject);
        }
        Undo.RegisterCompleteObjectUndo(h,"Preserve hand edits");
        var changed=new HashSet<Vector3Int>(points);
        h.generated.RemoveAll(c=>changed.Contains(c.point));
        changed.ExceptWith(h.edits);h.edits.AddRange(changed);
        EditorUtility.SetDirty(h);
    }
    void PlantNew(List<Vector3Int> cells,List<TileBase> values,Vector2Int offset){
        var occupied=new HashSet<Vector2Int>();
        var sprites=new Dictionary<string,Sprite>();
        Transform parent=null;
        foreach(var root in map.gameObject.scene.GetRootGameObjects()){
            foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
                if(sr.name=="Art"&&sr.transform.parent){
                    var anchor=map.WorldToCell(sr.transform.parent.position);
                    occupied.Add(new Vector2Int(anchor.x,anchor.y));
                }
            }
        }
        for(int j=0;j<cells.Count;j++){
            var p=cells[j];
            int x=p.x+offset.x,y=p.y+offset.y;
            if(x%4!=0||y%4!=0)continue;
            var t=(TidevaleTerrain)values[j];
            if(t.kind!=2&&t.kind!=3&&t.kind!=4&&t.kind!=16&&t.kind!=17)continue;
            uint code=unchecked((uint)(x*73856093^y*19349663^seed));
            code=unchecked((code^(code>>16))*0x7feb352du);
            code^=code>>15;
            if(code%100>=(t.kind==2?9u:42u))continue;
            bool free=true;
            for(int i=-2;i<=2&&free;i++)for(int k=-2;k<=2;k++){
                var q=p+new Vector3Int(i,k,0);
                var ground=map.GetTile(q) as TidevaleTerrain;
                if(!ground||occupied.Contains(new Vector2Int(q.x,q.y))||
                    !(ground.kind==2||ground.kind==3||ground.kind==4||ground.kind==16||ground.kind==17)){free=false;break;}
            }
            if(!free)continue;
            string key=code%5==0?"bush":t.kind==4?"maple":t.kind==16?"pine":code%7==0?"pink":code%2==0?"oak":"pine";
            if(!sprites.TryGetValue(key,out var sprite)){
                sprite=TidevaleEditBuilder.Load("Assets/TidevaleEdit/Art/"+key+".png");
                sprites.Add(key,sprite);
            }
            if(!parent){
                parent=RoomKit.Node("Generated grove",map.transform.parent).transform;
                Undo.RegisterCreatedObjectUndo(parent.gameObject,"Plant grove");
            }
            var tree=RoomKit.Node(key,parent);
            tree.transform.position=map.GetCellCenterWorld(p);
            float width=(key=="bush"?1.25f:2.5f)*(1+(code%17)*.014f);
            RoomKit.Art(tree,sprite,width);
            RoomKit.Box(tree,Mathf.Min(.85f,width*.31f),.48f,.24f);
            Undo.RegisterCreatedObjectUndo(tree,"Plant foliage");
        }
    }
    void Generate(){
        StopBrushes();Stop();
        if(!Ready(map))return;
        var b=map.cellBounds;
        long spanX=(long)Mathf.Max(area.xMax,b.xMax)-Mathf.Min(area.xMin,b.xMin);
        long spanY=(long)Mathf.Max(area.yMax,b.yMax)-Mathf.Min(area.yMin,b.yMin);
        if(b.size.z>1||spanX*spanY>1500000||area.xMax>200&&area.yMax>-270&&area.yMin<155){
            status="Outside the safe map area. Use the Regions tab for a neighbouring scene. House interiors occupy the east.";return;
        }
        var used=new TileBase[map.GetUsedTilesCount()];
        if(used.Length>0){
            int count=map.GetUsedTilesNonAlloc(used);
            for(int i=0;i<count;i++)if(!(used[i] is TidevaleTerrain)){status="Choose a Tidevale terrain layer.";return;}
        }
        var h=map.GetComponent<TerrainHistory>();
        var owned=new Dictionary<Vector3Int,TidevaleTerrain>();
        var keep=new HashSet<Vector3Int>();
        if(h){
            foreach(var cell in h.generated)owned[cell.point]=cell.tile;
            keep.UnionWith(h.edits);
        }
        // Keep the ground below placed vegetation, buildings, entrances and stairs.
        void Guard(Bounds bounds,int margin){
            var lo=map.WorldToCell(bounds.min);var hi=map.WorldToCell(bounds.max);
            for(int y=Mathf.Max(area.yMin,lo.y-margin);y<=Mathf.Min(area.yMax-1,hi.y+margin);y++)
            for(int x=Mathf.Max(area.xMin,lo.x-margin);x<=Mathf.Min(area.xMax-1,hi.x+margin);x++){
                var cell=new Vector3Int(x,y,0);
                keep.Add(cell);
            }
        }
        foreach(var root in map.gameObject.scene.GetRootGameObjects()){
            foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
                if(sr.name=="Art"&&sr.transform.parent)Guard(new Bounds(sr.transform.parent.position,new Vector3(sr.bounds.size.x,1,0)),1);
                if(sr.GetComponent<TidevaleContours.Terrace>())Guard(sr.bounds,1);
            }
            foreach(var door in root.GetComponentsInChildren<BuildingEntrance>(true))Guard(new Bounds(door.transform.position,Vector3.one),2);
        }
        var tiles=new TidevaleTerrain[TidevaleTiles.Keys.Length];
        for(int i=0;i<tiles.Length;i++)tiles[i]=TidevaleTiles.Read(i);
        if(System.Array.Exists(tiles,t=>!t))tiles=TidevaleTiles.Prepare();
        var offset=Offset(map);
        var points=new List<Vector3Int>();var values=new List<TileBase>();
        var newLand=new List<Vector3Int>();var newTiles=new List<TileBase>();
        foreach(var xy in area.allPositionsWithin){
            var p=new Vector3Int(xy.x,xy.y,0);
            if(keep.Contains(p))continue;
            bool locked=false;
            if(h)foreach(var zone in h.locked)if(zone.Contains(xy)){locked=true;break;}
            if(locked)continue;
            var current=map.GetTile(p);
            if(owned.TryGetValue(p,out var previous)){
                if(!reroll||current!=previous)continue;
            }else if(current)continue;
            var next=tiles[Kind(xy.x+offset.x,xy.y+offset.y)];
            if(next==current)continue;
            if(groves&&!current){newLand.Add(p);newTiles.Add(next);}
            points.Add(p);values.Add(next);owned[p]=next;
        }
        if(points.Count==0){status="No eligible changes. Select empty land or reroll generated cells with a new seed.";return;}
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate terrain");
        try{
            if(!h)h=Undo.AddComponent<TerrainHistory>(map.gameObject);
            var flow=map.GetComponent<TidevaleSurface>();
            if(!flow)flow=Undo.AddComponent<TidevaleSurface>(map.gameObject);
            Undo.RegisterCompleteObjectUndo(new Object[]{map,h,flow},"Generate terrain");
            map.SetTiles(points.ToArray(),values.ToArray());
            h.generated.Clear();h.seed=seed;
            foreach(var pair in owned)h.generated.Add(new TerrainHistory.Cell{point=pair.Key,tile=pair.Value});
            if(newLand.Count>0)PlantNew(newLand,newTiles,offset);
            flow.enabled=true;flow.Bake(false);
            EditorUtility.SetDirty(h);EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
            TidevaleContours.CascadeBuilder.Queue();SceneView.RepaintAll();
            status=points.Count+" terrain cells changed. Ctrl/Cmd + Z undoes this generation.";
            Undo.CollapseUndoOperations(group);
        }catch{Undo.RevertAllDownToGroup(group);throw;}
    }
}
}
