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
    [SerializeField] Scenery scenery=new Scenery();
    bool reroll,roads=true,selecting,dragging;
    int control;
    Vector3Int start;
    Vector2 scroll;
    string status;
    static readonly string[] Styles={"Mixed wilds","Autumn forest","Volcanic","Snow country","Wetlands","Flower meadow","Palm islands","Cherry valley","Rocky highlands","Volcano caldera","Clover hills","Lavender fields","Moon forest","Ember rift","Violet caldera","Glacier shelf","Coral lagoon","Abyssal kelp forest"};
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
    internal static void GenerateNew(string path,int worldSeed,int biome,int wet,bool paths,Scenery options){
        TidevaleBrush.NewRegion(path,0);
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=path)return;
        Open();
        var w=GetWindow<LandGenerator>();
        w.area=new RectInt(-64,-64,128,128);w.seed=worldSeed;w.style=biome;w.water=wet;w.roads=paths;w.scenery=options;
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
            scenery.Panel();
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
            using(new EditorGUI.DisabledScope(selecting||!h)){
                if(GUILayout.Button("Add scenery to generated land"))Generate(true);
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
        if(style==6)level+=.11f;
        if(style==8||style==5)level-=.11f;
        bool wet=ground<level||river<.025f;
        bool east=Mathf.Abs(Mathf.Repeat(y+Noise(33,76)*27+seed%59,83)-41)<1.25f;
        bool north=Mathf.Abs(Mathf.Repeat(x+Noise(38,83)*32+seed%79,107)-53)<1.25f;
        if(style==9){
            float dx=Mathf.Repeat(x+64,128)-64,dy=Mathf.Repeat(y+64,128)-64;
            float distance=Mathf.Sqrt(dx*dx+dy*dy*1.36f);
            float angle=Mathf.Atan2(dy,dx);
            float rim=distance+(detail-.5f)*6f+1.6f*Mathf.Sin(angle*5f);
            float vein=Mathf.Abs(Mathf.Sin(angle*3f+distance*.036f+.26f*Noise(11,35)));
            if(rim<10||rim<30&&vein*distance<3.6f)return 12;
            if(rim<17)return 13;
            if(rim<24)return detail>.6f?13:14;
            if(rim<33)return detail>.6f?17:13;

        }
        // Generator uses palette indices, not serialized terrain kinds.
        // Underwater trails use sandy seabed, with no dry roads or trees.
        if(style==16||style==17){
            if(roads&&(east||north))return 29;
            float depth=.52f*climate+.48f*ground+(level-.38f)*.35f;
            if(style==17)return detail>.56f?31:depth>.42f?32:30;
            return depth<.44f?29:detail>.61f?31:depth>.66f?32:30;
        }
        if(style==13||style==14){
            bool molten=river<.04f||ground<level-.06f;
            if(roads&&(east||north))return molten?(east?9:11):7;
            if(molten)return style==14?27:detail>.52f?26:25;
            return detail>.6f?14:13;
        }
        if(roads&&(east||north))return wet?(east?9:11):7;
        if(wet)return ground<level-.085f?0:1;
        if(ground<level+.035f||river<.043f)return 6;
        if(style==10)return detail>.54f?22:21;
        if(style==11)return detail>.44f?23:22;
        if(style==12)return detail>.36f?24:3;
        if(style==15)return detail>.46f?28:15;
        int zone=style;
        if(zone==0)zone=climate<.29f?3:climate>.72f?2:ground<.43f?4:climate>.56f?1:0;
        if(zone==5)return detail>.77f?3:18;
        if(zone==6)return ground<level+.10f?19:2;
        if(zone==7)return detail>.46f?4:2;
        if(zone==8)return detail>.4f?20:5;
        if(zone==9)return detail>.6f?17:14;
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
    void Generate(bool propsOnly=false){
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
        var newLand=new List<Vector3Int>();
        foreach(var xy in area.allPositionsWithin){
            var p=new Vector3Int(xy.x,xy.y,0);
            if(keep.Contains(p))continue;
            bool locked=false;
            if(h)foreach(var zone in h.locked)if(zone.Contains(xy)){locked=true;break;}
            if(locked)continue;
            var current=map.GetTile(p);
            if(owned.TryGetValue(p,out var previous)){
                if(current!=previous||!current)continue;
                if(propsOnly){newLand.Add(p);continue;}
                if(!reroll)continue;
            }else if(current||propsOnly)continue;
            var next=tiles[Kind(xy.x+offset.x,xy.y+offset.y)];
            if(next==current)continue;
            if(!current)newLand.Add(p);
            points.Add(p);values.Add(next);owned[p]=next;
        }
        if(propsOnly){
            Undo.IncrementCurrentGroup();int batch=Undo.GetCurrentGroup();
            try{
                status=newLand.Count==0?"No untouched generated terrain here.":scenery.Build(map,newLand,seed,offset,style);
                Undo.CollapseUndoOperations(batch);SceneView.RepaintAll();
            }catch{Undo.RevertAllDownToGroup(batch);throw;}
            return;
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
            string added=scenery.Build(map,newLand,seed,offset,style);
            flow.enabled=true;flow.Bake(false);
            EditorUtility.SetDirty(h);EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
            TidevaleContours.CascadeBuilder.Queue();SceneView.RepaintAll();
            status=points.Count+" terrain cells changed. "+added+" Ctrl/Cmd + Z to undo.";
            Undo.CollapseUndoOperations(group);
        }catch{Undo.RevertAllDownToGroup(group);throw;}
    }
}
}
