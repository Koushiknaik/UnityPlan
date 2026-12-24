using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using Era.TidevaleEdit;

namespace TidevaleContours {
[InitializeOnLoad]
internal static class CascadeBuilder {
    static CascadeBuilder(){
        Undo.undoRedoPerformed+=AfterTerrainChange;
        PrefabStage.prefabSaving+=root=>{if(root&&root.GetComponentInChildren<Terrace>())Rebuild(root.scene);};
        EditorSceneManager.sceneSaving+=(s,path)=>Rebuild(s);
        Tilemap.tilemapTileChanged+=(m,c)=>{if(!TidevaleFlow.TidevaleSurface.FastPainting&&m&&m.GetComponent<TidevaleFlow.TidevaleSurface>())Queue();};
    }
    static void AfterTerrainChange(){
        if(!TidevaleFlow.TidevaleSurface.FastPainting)Queue();
    }
    internal static void RefreshScene(UnityEngine.SceneManagement.Scene scene){Rebuild(scene);}
    static bool queued;
    internal static void Queue(){
        if(queued||EditorApplication.isPlayingOrWillChangePlaymode)return;
        queued=true;
        EditorApplication.delayCall+=RebuildActive;
    }
    [MenuItem("Tools/TidevaleEdit/Refresh waterfalls")]
    internal static void RebuildActive(){
        queued=false;
        Rebuild(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
    static void Rebuild(UnityEngine.SceneManagement.Scene scene){
        if(!scene.isLoaded||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var maps=new List<Tilemap>();
        var cliffs=new List<Terrace>();
        foreach(var root in scene.GetRootGameObjects()){
            cliffs.AddRange(root.GetComponentsInChildren<Terrace>());
            foreach(var m in root.GetComponentsInChildren<Tilemap>())
                if(m.GetComponent<TidevaleFlow.TidevaleSurface>()||m.name=="Terrain")maps.Add(m);
        }
        foreach(var t in cliffs){
            if(t.rim==null||t.rim.Length<4)continue;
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
                    bool crossed=false;
                    foreach(var m in maps){
                        bool continuous=true;
                        int count=Mathf.CeilToInt((h+.15f)*5);
                        for(int k=-count;k<=count;k++){
                            Vector3 pos=t.transform.TransformPoint(centre+n*((h+.15f)*k/count));
                            var tile=m.GetTile(m.WorldToCell(pos)) as TidevaleTerrain;
                            if(!tile||tile.kind<0||tile.kind>1){continuous=false;break;}
                        }
                        if(continuous){crossed=true;break;}
                    }
                    if(crossed)list.Add(new CliffCascade.Drop{centre=centre,outward=n,height=h*2+.88f,width=(b.arc-a.arc)/steps*1.16f+.025f});
                }
            }
            var fx=t.GetComponent<CliffCascade>();
            if(!fx&&list.Count==0)continue;
            if(!fx)fx=t.gameObject.AddComponent<CliffCascade>();
            bool same=fx.drops!=null&&list.Count==fx.drops.Length;
            for(int q=0;same&&q<list.Count;q++)same=fx.drops[q].Equals(list[q]);
            if(same)continue;
            fx.drops=list.ToArray();fx.Refresh();
            EditorUtility.SetDirty(fx);EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
}
