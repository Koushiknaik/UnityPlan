using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Tilemaps;
using System.Linq;
using System.IO;
namespace TidevaleContours {
internal static class BuildContours {
    [System.Serializable] class Layout {public Zone[] zones;}
    [System.Serializable] class Zone {public string name;public float[] points;public int[] stairs;public float rise;public int style;}
    static Terrace Add(Transform parent,Zone z){
        int count=z.points.Length/2;
        var go=new GameObject(z.name);
        go.transform.SetParent(parent,false);
        var t=go.AddComponent<Terrace>();
        int layer=LayerMask.NameToLayer("Obstacle");go.layer=layer<0?0:layer;
        var center=Vector2.zero;
        for(int i=0;i<count;i++)center+=new Vector2(z.points[i*2]-80,60-z.points[i*2+1]);
        center=new Vector2(Mathf.Round(center.x/count),Mathf.Round(center.y/count));
        go.transform.localPosition=center;
        if(z.name=="Quarry shelf")t.stairWidth=5.25f;
        t.palette=(Terrace.Palette)z.style;t.rise=z.rise;
        t.rim=new Terrace.Knot[count];
        for(int i=0;i<count;i++){
            t.rim[i].point=new Vector2(z.points[i*2]-80,60-z.points[i*2+1])-center;
            t.rim[i].stairs=z.stairs.Contains(i);
        }
        return t;
    }
    static void Clear(Transform root,Terrace t,TerraceBake.Node[] nodes){
        foreach(string key in new[]{"oak","pine","rock","crystal","shadow","bush","pink","maple"}){
            var group=root.Find(key);if(!group)continue;
            foreach(Transform obj in group){
                if(obj.name!=key||!obj.Find("Art")||!obj.gameObject.activeSelf)continue;
                Vector2 pt=t.transform.InverseTransformPoint(obj.position);
                foreach(var v in nodes){
                    float limit=v.half+.75f+(v.gap<1.125f?2.5f:.4f);
                    if((v.p-pt).sqrMagnitude<limit*limit){obj.gameObject.SetActive(false);break;}
                }
            }
        }
    }
    static void Reveal(Transform item){
        Selection.activeGameObject=item.gameObject;
        EditorGUIUtility.PingObject(item.gameObject);
        var view=SceneView.lastActiveSceneView;
        if(view)view.FrameSelected();
    }
    static Transform NewGroup(Transform root){
        var group=new GameObject("Elevations").transform;
        group.SetParent(root,false);
        group.gameObject.AddComponent<ElevationMap>();
        return group;
    }
    static void Report(string stage,System.Exception error){
        EditorUtility.ClearProgressBar();
        Debug.LogException(error);
        EditorUtility.DisplayDialog("Tidevale - "+stage,error.GetBaseException().Message+
            "\n\nSee the Unity Console for the full error.","OK");
    }
    static void Require(bool condition,string message){
        if(!condition)throw new System.InvalidOperationException(message);
    }
    static void CheckEditor(){
        Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Exit Play Mode first.");
        Require(UnityEngine.SceneManagement.SceneManager.sceneCount==1,
            "Open the editable island as the only scene, then try again.");
    }

    [MenuItem("CONTEXT/Tilemap/Add Editable Cliff")]
    static void Single(MenuCommand command){
        var tile=command.context as Tilemap;
        if(tile)AddCliff(tile);
    }
    [MenuItem("Tools/TidevaleEdit/Add Editable Cliff")]
    static void FromSelection(){
        var go=Selection.activeGameObject;
        AddCliff(go?go.GetComponent<Tilemap>():null);
    }
    static void AddCliff(Tilemap tile){
        int undo=-1;
        try{
            CheckEditor();
            Require(tile&&tile.gameObject.scene.IsValid()&&tile.transform.parent,
                "Select Grid > Terrain in the Hierarchy first.");
            var grid=tile.transform.parent;
            Require(grid.GetComponent<Grid>()&&grid.parent&&tile.name=="Terrain",
                "Select the island's Terrain tilemap under Grid.");
            var root=grid.parent;
            var group=root.Find("Elevations");
            Require(!group||group.GetComponent<ElevationMap>(),
                "An unrelated object named Elevations already exists. Rename it first.");
            Undo.IncrementCurrentGroup();
            undo=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add editable cliff");
            if(!group){
                group=NewGroup(root);
                Undo.RegisterCreatedObjectUndo(group.gameObject,"Create Elevations");
            }
            var zone=new Zone{name="New cliff",style=1,rise=2,
                points=new float[]{73,60,75,55,80,54,85,55,87,60,85,65,80,66,75,65},
                stairs=new int[]{6}};
            var cliff=Add(group,zone);
            Undo.RegisterCreatedObjectUndo(cliff.gameObject,"Add editable cliff");
            var view=SceneView.lastActiveSceneView;
            var center=view?group.InverseTransformPoint(view.pivot):Vector3.zero;
            cliff.transform.localPosition=new Vector3(Mathf.Round(center.x),Mathf.Round(center.y),0);
            TerraceBake.Apply(cliff);
            Undo.CollapseUndoOperations(undo);
            undo=-1;
            EditorSceneManager.MarkSceneDirty(tile.gameObject.scene);
            Reveal(cliff.transform);
        }catch(System.Exception ex){
            if(undo>=0)Undo.RevertAllDownToGroup(undo);
            Report("Add editable cliff",ex);
        }
    }

    [MenuItem("Tools/TidevaleEdit/Create contour island in a copy")]
    static void Build(){
        string stage="Check island";
        try{
            CheckEditor();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="TidevaleEdit"||g.name=="TidevaleCoast");
            Require(root,"Open Assets/Game/World/TidevaleEdit/TidevaleEdit.unity. The active scene '"+scene.name+
                "' has no TidevaleEdit or TidevaleCoast root.");
            var existing=root.transform.Find("Elevations");
            if(existing){
                var first=existing.GetComponentInChildren<Terrace>(true);
                Reveal(first?first.transform:existing);
                EditorUtility.DisplayDialog("Elevations already exists",
                    "Selected "+root.name+"/Elevations in "+scene.name+". Found "+
                    existing.GetComponentsInChildren<Terrace>(true).Length+
                    " terraces. Clear the Hierarchy search if the selection is hidden. Use Add Editable Cliff to create another.","OK");
                return;
            }
            var tile=root.transform.Find("Grid/Terrain");
            Require(tile&&tile.GetComponent<Tilemap>()&&tile.GetComponent<TilemapRenderer>(),
                "The island needs a Tilemap and Tilemap Renderer at "+root.name+"/Grid/Terrain.");
            Require(tile.gameObject.activeInHierarchy,"Enable the Terrain object and its parents.");
            stage="Load Contours.json";
            var data=JsonUtility.FromJson<Layout>(File.ReadAllText(TerraceBake.Dir+"Contours.json"));
            Require(data!=null&&data.zones!=null&&data.zones.Length>0,"Contours.json contains no terraces.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            stage="Save island copy";
            string destination=AssetDatabase.GenerateUniqueAssetPath("Assets/Game/World/TidevaleEdit/ContourIsland.unity");
            Require(!string.IsNullOrEmpty(destination)&&!File.Exists(destination),"Could not choose a new scene filename.");
            Require(EditorSceneManager.SaveScene(scene,destination)&&scene.path==destination,
                "Could not switch to the new scene at "+destination+". Check the Console.");
            stage="Enable smooth terrain";
            EditorUtility.DisplayProgressBar("Tidevale",stage,.05f);
            var flow=tile.GetComponent<TidevaleFlow.TidevaleSurface>();
            if(!flow)flow=tile.gameObject.AddComponent<TidevaleFlow.TidevaleSurface>();
            flow.enabled=true;
            var renderer=tile.GetComponent<TilemapRenderer>();
            if(!renderer.sharedMaterial||!renderer.sharedMaterial.shader.name.StartsWith("Tidevale/")){
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(TerraceBake.Dir+"ContourWater.shader");
                Require(shader,"Missing ContourWater.shader in "+TerraceBake.Dir);
                string file=TerraceBake.Dir+"Water.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,file);}
                renderer.sharedMaterial=mat;EditorUtility.SetDirty(renderer);
            }
            flow.Rebuild();
            var group=NewGroup(root.transform);
            var lines=new TerraceBake.Node[data.zones.Length][];
            try{
                for(int i=0;i<data.zones.Length;i++){
                    stage="Build "+data.zones[i].name;
                    EditorUtility.DisplayProgressBar("Tidevale",stage,.2f+.75f*i/data.zones.Length);
                    lines[i]=TerraceBake.Apply(Add(group,data.zones[i]));
                }
            }catch{
                UnityEngine.Object.DestroyImmediate(group.gameObject);
                throw;
            }
            var old=root.transform.Find("Highlands");
            if(old)old.gameObject.SetActive(false);
            for(int i=0;i<lines.Length;i++)Clear(root.transform,group.GetChild(i).GetComponent<Terrace>(),lines[i]);
            stage="Save elevations";
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene),"Could not save the elevations. Save the copied scene manually.");
            EditorUtility.ClearProgressBar();
            Reveal(group.GetChild(0));
            EditorUtility.DisplayDialog("Elevations created",group.childCount+" terraces saved in "+destination+
                "\n\nSelected "+root.name+" > Elevations > "+group.GetChild(0).name+".","OK");
        }catch(System.Exception ex){Report(stage,ex);}
        finally{EditorUtility.ClearProgressBar();}
    }
}
}
