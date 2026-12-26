using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using Scene = UnityEngine.SceneManagement.Scene;

namespace TidevaleContours {
[InitializeOnLoad]
internal static class CascadeBuilder {
    static CascadeBuilder(){
        Undo.undoRedoPerformed+=AfterTerrainChange;
        PrefabStage.prefabSaving+=root=>{if(root&&root.GetComponentInChildren<Terrace>())Rebuild(root.scene);};
        EditorSceneManager.sceneSaving+=(s,path)=>Rebuild(s);
        Tilemap.tilemapTileChanged+=(map,changes)=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode||!map||changes==null||changes.Length==0)return;
            if(map.name!="Terrain"&&!map.GetComponent<TidevaleFlow.TidevaleSurface>())return;
            var area=new Bounds(map.GetCellCenterWorld(changes[0].position),Vector3.zero);
            foreach(var change in changes)area.Encapsulate(map.GetCellCenterWorld(change.position));
            area.Expand(6f);
            Schedule(map.gameObject.scene,area);
        };
    }
    static readonly Dictionary<Scene,Bounds?> pending=new Dictionary<Scene,Bounds?>();
    static double due;
    static void Schedule(Scene scene,Bounds? area=null){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!scene.IsValid())return;
        if(pending.Count==0)EditorApplication.update+=Flush;
        if(pending.TryGetValue(scene,out var prior)){
            if(prior.HasValue&&area.HasValue){
                var combined=prior.Value;
                combined.Encapsulate(area.Value);
                area=combined;
            }else area=null;
        }
        pending[scene]=area;
        due=EditorApplication.timeSinceStartup+.6;
    }
    static void Flush(){
        if(EditorApplication.timeSinceStartup<due)return;
        EditorApplication.update-=Flush;
        var scenes=new Dictionary<Scene,Bounds?>(pending);
        pending.Clear();
        foreach(var item in scenes)Rebuild(item.Key,item.Value);
    }
    static UnityEngine.SceneManagement.Scene Current(){
        var stage=PrefabStageUtility.GetCurrentPrefabStage();
        return stage!=null?stage.scene:UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    }
    static void AfterTerrainChange(){Queue();}
    internal static void RefreshScene(UnityEngine.SceneManagement.Scene scene){Rebuild(scene);}
    internal static void Queue(){Schedule(Current());}
    [MenuItem("Tools/TidevaleEdit/Refresh waterfalls")]
    internal static void RebuildActive(){Rebuild(Current());}
    static void Rebuild(Scene scene,Bounds? area=null){
        if(!scene.IsValid()||!scene.isLoaded||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var cliffs=new List<Terrace>();
        foreach(var root in scene.GetRootGameObjects())cliffs.AddRange(root.GetComponentsInChildren<Terrace>());
        foreach(var t in cliffs){
            if(area.HasValue&&t.TryGetComponent<SpriteRenderer>(out var art)&&art.sprite&&
                !art.bounds.Intersects(area.Value))continue;
            var map=CliffCascade.TerrainFor(t);
            if(!t.autoWaterfalls||!map||t.rim==null||t.rim.Length<4){
                Apply(t,new List<CliffCascade.Drop>(),scene);
                continue;
            }
            var line=TerraceBake.Trace(t);
            var list=new List<CliffCascade.Drop>();
            for(int i=1;i<line.Length;i++){
                var a=line[i-1];var b=line[i];
                if(Mathf.Min(a.gap,b.gap)<.12f)continue;
                int steps=Mathf.Max(1,Mathf.CeilToInt((b.arc-a.arc)/.55f));
                for(int j=0;j<steps;j++){
                    float u=(j+.5f)/steps;
                    var centre=Vector2.Lerp(a.p,b.p,u);
                    var n=Vector2.Lerp(a.n,b.n,u).normalized;
                    float h=Mathf.Lerp(a.half,b.half,u);
                    var drop=new CliffCascade.Drop{centre=centre,outward=n,height=h*2+.88f,width=(b.arc-a.arc)/steps*1.16f+.025f};
                    if(CliffCascade.Crosses(t,map,drop))list.Add(drop);
                }
            }
            Apply(t,list,scene);
        }
    }
    static void Apply(Terrace t,List<CliffCascade.Drop> list,UnityEngine.SceneManagement.Scene scene){
            var fx=t.GetComponent<CliffCascade>();
            if(!fx&&list.Count==0)return;
            if(!fx)fx=t.gameObject.AddComponent<CliffCascade>();
            bool same=fx.drops!=null&&list.Count==fx.drops.Length;
            for(int q=0;same&&q<list.Count;q++)same=fx.drops[q].Equals(list[q]);
            if(same){if(list.Count==0||!fx.HasStrips)fx.Refresh();return;}
            fx.drops=list.ToArray();fx.Refresh();
            if(PrefabUtility.IsPartOfPrefabInstance(fx))PrefabUtility.RecordPrefabInstancePropertyModifications(fx);
            EditorUtility.SetDirty(fx);EditorSceneManager.MarkSceneDirty(scene);
    }
}
}
