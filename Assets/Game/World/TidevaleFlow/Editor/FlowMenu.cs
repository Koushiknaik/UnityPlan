using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace TidevaleFlow {
internal static class FlowMenu {
    [MenuItem("Tools/TidevaleEdit/Enable Smooth Terrain")]
    static void Enable(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Selection.activeGameObject;
        if(!go||!go.GetComponent<Tilemap>()){
            go=GameObject.Find("TidevaleEdit/Grid/Terrain");
            if(!go)go=GameObject.Find("TidevaleCoast/Grid/Terrain");
        }
        if(!go||!go.scene.IsValid()||!go.GetComponent<TilemapRenderer>()||
            !go.transform.parent||!go.transform.parent.GetComponent<Grid>()){
            EditorUtility.DisplayDialog("Smooth terrain","Select Grid > Terrain in an editable Tidevale scene first.","OK");return;
        }
        var probe=go.GetComponent<Tilemap>();
        var grid=go.transform.parent.GetComponent<Grid>();
        if(grid.cellLayout!=GridLayout.CellLayout.Rectangle||grid.cellSize.x!=1||grid.cellSize.y!=1||
           grid.cellGap!=Vector3.zero||probe.orientation!=Tilemap.Orientation.XY){
            EditorUtility.DisplayDialog("Smooth terrain","Use a 1 × 1 rectangular XY Grid with no gap.","OK");return;
        }
        var surface=go.GetComponent<TidevaleSurface>();
        if(!surface)surface=Undo.AddComponent<TidevaleSurface>(go);
        surface.enabled=true;
        try{
            EditorUtility.DisplayProgressBar("Tidevale","Blending the island. The first pass can take a few seconds.",.5f);
            surface.Rebuild();
        }finally{EditorUtility.ClearProgressBar();}
        Selection.activeGameObject=go;
        EditorApplication.ExecuteMenuItem("Tools/TidevaleEdit/Paint Terrain");
    }
}
}
