using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using TidevaleContours;
using TidevaleFlow;

namespace Era.TidevaleEdit {
internal static class StarfallBuilder {
    const string Source="Assets/Game/Scenes/village_sample.unity";
    const string Destination="Assets/Game/Scenes/StarfallVillage.unity";
    const string Data="Assets/Game/World/TidevaleEdit/Editor/StarfallRoad.bytes";
    const string Folder="Assets/Resources/StarfallRoad";
    [System.Serializable] internal class Layout {public Reach[] sections;}
    [System.Serializable] internal class Reach {public string name;public int road;public string[] rows;public Hill[] hills;public Camp[] camps;public Prop[] props;}
    [System.Serializable] internal class Hill {public int x,y,rx,ry,style,steps,variant;}
    [System.Serializable] internal class Camp {public int x,y,kind,low,high,count;}
    [System.Serializable] internal class Prop {public int x,y,art,size;}
    internal static string PathFor(int index)=>"Assets/Resources/"+StarfallRoad.Key(index)+".prefab";
    internal static Layout Read(){
        using(var file=File.OpenRead(Data))
        using(var zip=new GZipStream(file,CompressionMode.Decompress))
        using(var reader=new StreamReader(zip)){
            var data=JsonUtility.FromJson<Layout>(reader.ReadToEnd());
            if(data==null||data.sections==null||data.sections.Length!=StarfallRoad.Count)
                throw new InvalidDataException("Starfall Road requires all 100 sections.");
            return data;
        }
    }
    static T Need<T>(string file) where T:UnityEngine.Object{
        var value=AssetDatabase.LoadAssetAtPath<T>(file);
        if(!value)throw new FileNotFoundException(file);
        return value;
    }
    static Material Water(){
        const string path="Assets/Game/World/TidevaleContours/Water.mat";
        if(File.Exists(path))return Need<Material>(path);
        var mat=new Material(Need<Shader>("Assets/Game/World/TidevaleContours/ContourWater.shader"));
        AssetDatabase.CreateAsset(mat,path);return mat;
    }
    [MenuItem("Tools/TidevaleEdit/Build Starfall Road (10 km)")]
    static void Build(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var layout=Read();
        var monsters=new[]{Need<MonsterData>("Assets/Resources/Monster/Slime.asset"),Need<MonsterData>("Assets/Resources/Monster/Golem.asset")};
        foreach(var m in monsters)if(!m.monsterPrefab||!m.monsterPrefab.GetComponent<MonsterController>())
            throw new System.Exception("Check the wild prefab on "+m.name);
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","StarfallRoad");
        var tiles=TidevaleTiles.Prepare();
        var sprites=new Sprite[PaintedArt.Plants.Length];
        for(int j=0;j<sprites.Length;j++)sprites[j]=PaintedArt.Prop(PaintedArt.Plants[j]);
        var mat=Water();
        AssetDatabase.SaveAssets();
        var previous=SceneManager.GetActiveScene();
        var staging=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(staging);
        try{
            for(int i=0;i<layout.sections.Length;i++){
                if(File.Exists(PathFor(i))){
                    Need<GameObject>(PathFor(i));continue;
                }
                var s=layout.sections[i];
                if(EditorUtility.DisplayCancelableProgressBar("Starfall Road   •   "+s.name,
                    "Section "+(i+1)+" of 100. Cancel and run again to resume.",i/100f))return;
                Bake(i,layout,tiles,sprites,monsters,mat);
            }
        }finally{
            EditorUtility.ClearProgressBar();
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(staging,true);
        }
        Install(layout,sprites[15]);
    }
    static void Bake(int index,Layout layout,TidevaleTerrain[] tiles,Sprite[] sprites,MonsterData[] monsters,Material water){
        var s=layout.sections[index];
        var root=new GameObject(s.name+" "+index.ToString("D2"));
        try{
            var grid=RoomKit.Node("Grid",root.transform);
            grid.AddComponent<Grid>().cellSize=new Vector3(1,1,0);
            var map=TidevaleEditBuilder.NewMap(grid.transform);
            map.GetComponent<TilemapRenderer>().sharedMaterial=water;
            int layer=LayerMask.NameToLayer("Obstacle");
            if(layer<0)layer=LayerMask.NameToLayer("Objects");
            if(layer<0)layer=0;
            map.gameObject.layer=layer;
            var cells=new TileBase[100*96];
            for(int y=0;y<96;y++)for(int x=0;x<100;x++){
                int k=s.rows[y][x]-'A';
                if(k==12||k<0||k>33)throw new InvalidDataException("Invalid ground code.");
                cells[100*y+x]=tiles[k<12?k:k-1];
            }
            map.SetTilesBlock(new BoundsInt(0,0,0,100,96,1),cells);
            var levels=RoomKit.Node("Elevations",root.transform);
            levels.AddComponent<ElevationMap>();
            foreach(var h in s.hills)for(int j=0;j<h.steps;j++)Cliff(levels.transform,h,j,layer);
            var cluster=RoomKit.Node("Woodland",root.transform);
            var moving=new List<Transform>();
            foreach(var prop in s.props){
                int id=prop.art;
                bool flower=id>=9&&id<=11;
                float width=prop.size*.01f;
                var go=RoomKit.Node(PaintedArt.Plants[id],cluster.transform,prop.x+.5f,prop.y+.5f);
                var sr=RoomKit.Art(go,sprites[id],width);
                sr.flipX=(prop.x+prop.y)%2==0;
                sr.sortingOrder=-Mathf.RoundToInt((prop.y+.5f-48)*100);
                if(id<12)moving.Add(sr.transform);
                if(!flower)RoomKit.Box(go,id<8 ? .64f:width*.66f,.55f,.275f);
            }
            var wind=cluster.AddComponent<TidevaleEditWind>();
            wind.crowns=moving.ToArray();wind.swayDegrees=1.65f;wind.foliageOnly=true;
            var dens=RoomKit.Node("Wild encounters",root.transform);
            for(int j=0;j<s.camps.Length;j++)Spawn(dens.transform,index,j,s.camps[j],monsters,layer);
            var surface=map.gameObject.AddComponent<TidevaleSurface>();
            var edges=new byte[96*8];
            for(int y=0;y<96;y++)for(int u=0;u<4;u++){
                edges[y*8+u]=(byte)(index==0?12:layout.sections[index-1].rows[y][96+u]-'A');
                edges[y*8+u+4]=(byte)(index==99?12:layout.sections[index+1].rows[y][u]-'A');
            }
            surface.BakeRoad(index*100,edges);
            if(!PrefabUtility.SaveAsPrefabAsset(root,PathFor(index)))throw new IOException("Could not save "+PathFor(index));
        }finally{
            foreach(var terrace in root.GetComponentsInChildren<Terrace>()){
                Undo.ClearUndo(terrace);
                Undo.ClearUndo(terrace.GetComponent<SpriteRenderer>());
                Undo.ClearUndo(terrace.GetComponent<PolygonCollider2D>());
            }
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
    static void Cliff(Transform parent,Hill h,int tier,int layer){
        var go=RoomKit.Node(tier==0?"Forest shelf":"Upper lookout",parent,h.x+.5f,h.y+.5f);
        go.layer=layer;
        var t=go.AddComponent<Terrace>();
        t.palette=(Terrace.Palette)h.style;t.rise=tier==0?2.1f:1.65f;t.stairWidth=4;
        t.rim=new Terrace.Knot[16];
        for(int k=0;k<16;k++){
            float angle=k*Mathf.PI/8;
            float shape=.91f+.065f*Mathf.Sin(3*angle+h.variant)+.025f*Mathf.Cos(angle*5);
            t.rim[k].point=new Vector2((h.rx-5*tier)*Mathf.Cos(angle),(h.ry-5*tier)*Mathf.Sin(angle))*shape;
            t.rim[k].stairs=k==4||k==12;
        }
        TerraceBake.Apply(t);
    }
    static void Spawn(Transform parent,int index,int j,Camp c,MonsterData[] types,int layer){
        var go=RoomKit.Node(types[c.kind].monsterName+" Lv "+c.low+"-"+c.high,parent,c.x+.5f,c.y+.5f);
        var so=new SerializedObject(go.AddComponent<MonsterSpawner>());
        var array=so.FindProperty("monsterTypes");array.arraySize=1;
        array.GetArrayElementAtIndex(0).objectReferenceValue=types[c.kind];
        so.FindProperty("spawnerID").stringValue="starfall_"+index.ToString("D2")+"_"+j;
        so.FindProperty("areaSize").vector2Value=new Vector2(10,8);
        so.FindProperty("minMonsterLevel").intValue=c.low;so.FindProperty("maxMonsterLevel").intValue=c.high;
        so.FindProperty("maxMonsters").intValue=c.count;so.FindProperty("respawnTime").floatValue=c.kind==0?32:55;
        so.FindProperty("spawnCheckRadius").floatValue=.8f;
        so.FindProperty("blockedLayers").intValue=(1<<layer)|LayerMask.GetMask("Objects","Obstacle","Monster","Player");
        so.FindProperty("streamWithTerrain").boolValue=true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static Vector3 GatePosition(PlayerController player){
        var origin=player.transform.position;
        var maps=player.gameObject.scene.GetRootGameObjects();
        var floors=new List<Tilemap>();
        foreach(var root in maps)foreach(var map in root.GetComponentsInChildren<Tilemap>())
            if(map.name=="Ground"||map.name=="Terrain"||map.name=="Path")floors.Add(map);
        Physics2D.SyncTransforms();
        for(int radius=5;radius<=18;radius++)for(int a=0;a<24;a++){
            float angle=a*Mathf.PI/12;
            var point=new Vector3(Mathf.Round(origin.x+radius*Mathf.Cos(angle)),Mathf.Round(origin.y+radius*Mathf.Sin(angle)),0);
            bool valid=false;
            foreach(var m in floors){
                var terrain=m.GetTile(m.WorldToCell(point));
                if(!terrain)continue;
                if(terrain is TidevaleTerrain t&&(t.kind<=1||t.kind==13||(t.kind>=26&&t.kind<=28)))continue;
                if(!m.HasTile(m.WorldToCell(point+Vector3.down*2)))continue;
                valid=true;break;
            }
            if(valid&&!Physics2D.OverlapBox(point+Vector3.down*.7f,new Vector2(2.6f,4),0))return point;
        }
        Debug.LogWarning("No verified open ground near player. Move Village Gate to clear ground before testing.");
        return new Vector3(origin.x+6,origin.y,0);
    }
    static void Gate(Transform at,Transform destination,Sprite crystal){
        RoomKit.Art(at.gameObject,crystal,1.65f).gameObject.AddComponent<YSort>().UseBuildingBase(at);
        var trigger=at.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger=true;trigger.offset=Vector2.up*.35f;trigger.size=new Vector2(1.6f,1.1f);
        var so=new SerializedObject(at.gameObject.AddComponent<BuildingEntrance>());
        so.FindProperty("destination").objectReferenceValue=destination;
        so.FindProperty("buildingName").stringValue=at.name;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Install(Layout layout,Sprite crystal){
        if(File.Exists(Destination)){
            EditorSceneManager.OpenScene(Destination);
            Debug.Log("Existing StarfallVillage preserved. Missing sections have been built.");
            return;
        }
        var source=EditorSceneManager.OpenScene(Source);
        var roots=source.GetRootGameObjects();
        if(!System.Array.Exists(roots,r=>r.GetComponentInChildren<PlayerController>()!=null)||
           !System.Array.Exists(roots,r=>r.GetComponentInChildren<ScreenTransition>(true)!=null))
            throw new System.Exception("The source village needs an active PlayerController and a ScreenTransition.");
        if(!EditorSceneManager.SaveScene(source,Destination,true))throw new IOException("Could not create village copy");
        var scene=EditorSceneManager.OpenScene(Destination);
        PlayerController player=null;ScreenTransition fade=null;
        foreach(var root in scene.GetRootGameObjects()){
            if(!player)player=root.GetComponentInChildren<PlayerController>();
            if(!fade)fade=root.GetComponentInChildren<ScreenTransition>(true);
        }
        if(!player||!fade)throw new System.Exception("The village needs a PlayerController and ScreenTransition.");
        var world=new GameObject("Starfall Road").AddComponent<StarfallRoad>();
        world.transform.position=new Vector3(2048,-48,0);world.player=player.transform;
        var village=new GameObject("Village Gate").transform;
        village.position=GatePosition(player);
        var home=RoomKit.Node("Arrive in village",village,0,-2).transform;
        var start=RoomKit.Node("Arrive on Starfall Road",world.transform,12.5f,layout.sections[0].road+.5f).transform;
        Gate(village,start,crystal);
        for(int i=0;i<100;i+=10){
            var gate=RoomKit.Node("Return to village "+i/10,world.transform,i*100+8.5f,layout.sections[i].road+3.5f);
            Gate(gate.transform,home,crystal);
        }
        var finish=RoomKit.Node("Starfall summit",world.transform,9993.5f,EndY(layout.sections[99]));
        Gate(finish.transform,home,crystal);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save the Starfall scene manually.");
        Selection.activeGameObject=village.gameObject;
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("Starfall Road ready. Walk into the blue crystal near the player. Return crystals stand along the north verge at each kilometre.");
    }
    static float EndY(Reach last){
        for(int y=1;y<95;y++)if(last.rows[y][93]=='H')return y+2.5f;
        return 48;
    }
}
}
