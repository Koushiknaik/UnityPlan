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
    [MenuItem("Tools/TidevaleEdit/Create contour island in a copy")]
    static void Build(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="TidevaleEdit"||g.name=="TidevaleCoast");
        var tile=root?root.transform.Find("Grid/Terrain"):null;
        var flow=tile?tile.GetComponents<MonoBehaviour>().FirstOrDefault(m=>m&&m.GetType().FullName=="TidevaleFlow.TidevaleSurface"):null;
        if(!flow||!flow.enabled||root.transform.Find("Elevations")||UnityEngine.SceneManagement.SceneManager.sceneCount!=1){
            EditorUtility.DisplayDialog("Contour island","Open one editable Tidevale island with Smooth Terrain enabled. Use the scene before contours were added.","OK");return;
        }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var destination=EditorUtility.SaveFilePanelInProject("Create island copy","ContourIsland","unity","Use a new filename.");
        if(string.IsNullOrEmpty(destination)||File.Exists(destination))return;
        var data=JsonUtility.FromJson<Layout>(File.ReadAllText(TerraceBake.Dir+"Contours.json"));
        if(!EditorSceneManager.SaveScene(scene,destination))return;
        var old=root.transform.Find("Highlands");
        if(old)old.gameObject.SetActive(false);
        var group=new GameObject("Elevations").transform;group.SetParent(root.transform,false);group.gameObject.AddComponent<ElevationMap>();
        try{
            for(int i=0;i<data.zones.Length;i++){
                EditorUtility.DisplayProgressBar("Building terraces",data.zones[i].name,i/(float)data.zones.Length);
                var t=Add(group,data.zones[i]);Clear(root.transform,t,TerraceBake.Apply(t));
            }
            var renderer=tile.GetComponent<TilemapRenderer>();
            if(!renderer.sharedMaterial||!renderer.sharedMaterial.shader.name.StartsWith("Tidevale/")){
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(TerraceBake.Dir+"ContourWater.shader");
                string file=TerraceBake.Dir+"Water.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,file);}
                renderer.sharedMaterial=mat;EditorUtility.SetDirty(renderer);
                flow.GetType().GetMethod("Rebuild").Invoke(flow,null);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save the copied scene manually.");
            Selection.activeGameObject=group.GetChild(0).gameObject;
        }finally{EditorUtility.ClearProgressBar();}
    }
}
}
