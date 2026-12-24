using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Era.TidevaleEdit {
internal static class ConvertCoast {
    [MenuItem("Tools/TidevaleEdit/Convert Coast in a copy")]
    static void Convert(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        GameObject root=null;
        foreach(var go in scene.GetRootGameObjects())if(go.name=="TidevaleCoast")root=go;
        var grid=root?root.transform.Find("Grid"):null;
        var ground=grid?grid.Find("Ground"):null;
        var paths=grid?grid.Find("Paths and bridges"):null;
        var painted=grid?grid.Find("Painted coast"):null;
        var water=root?root.transform.Find("Water collision"):null;
        if(!grid||!ground||!paths||!painted||!water||grid.Find("Terrain")||
           !ground.GetComponent<Tilemap>()||!paths.GetComponent<Tilemap>()||
           UnityEngine.SceneManagement.SceneManager.sceneCount!=1){
            EditorUtility.DisplayDialog("Tidevale","Open one original TidevaleCoast scene with the original hierarchy. For a new island choose Build Island.","OK");
            return;
        }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string dst=EditorUtility.SaveFilePanelInProject("Create editable scene","EditableCoast","unity","Choose a new scene name.");
        if(string.IsNullOrEmpty(dst)||System.IO.File.Exists(dst))return;
        var a=ground.GetComponent<Tilemap>();
        var b=paths.GetComponent<Tilemap>();
        var bounds=a.cellBounds;
        var extra=b.cellBounds;
        bounds.SetMinMax(Vector3Int.Min(bounds.min,extra.min),Vector3Int.Max(bounds.max,extra.max));
        if((long)bounds.size.x*bounds.size.y*bounds.size.z>1000000){
            EditorUtility.DisplayDialog("Tidevale","Tilemap bounds too large. Compress the source bounds first.","OK");return;
        }
        var tiles=TidevaleTiles.Prepare();
        var buf=a.GetTilesBlock(bounds);
        var upper=b.GetTilesBlock(bounds);
        for(int i=0;i<buf.Length;i++){
            var t=upper[i]?upper[i]:buf[i];
            if(!t)continue;
            int k=System.Array.IndexOf(TidevaleTiles.Keys,t.name.Split('_')[0]);
            if(k<0){EditorUtility.DisplayDialog("Unknown tile",t.name+" is outside the original tile set. Conversion stopped.","OK");return;}
            buf[i]=tiles[k];
        }
        if(!EditorSceneManager.SaveScene(scene,dst))return;
        var terrain=TidevaleEditBuilder.NewMap(grid);
        terrain.SetTilesBlock(bounds,buf);terrain.RefreshAllTiles();
        foreach(var old in new[]{ground,paths,painted,water,root.transform.Find("post")})
            if(old)old.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save the converted scene manually.");
        Selection.activeGameObject=terrain.gameObject;
        TidevaleBrush.OpenFor(terrain);
    }
}
}
