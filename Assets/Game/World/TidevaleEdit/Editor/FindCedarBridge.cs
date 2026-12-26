using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Era.TidevaleEdit
{
    internal static class FindCedarBridge
    {
        static Tilemap previousMap;
        static Vector3Int previousCell;

        [MenuItem("Tools/TidevaleEdit/Find Next Bridge")]
        static void Find()
        {
            var maps=Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            Tilemap first=null;
            Vector3Int firstCell=default;
            bool next=!previousMap;
            var block=new TileBase[64*64];
            foreach(var map in maps)
            {
                var palette=new TileBase[map.GetUsedTilesCount()];
                if(palette.Length==0)continue;
                map.GetUsedTilesNonAlloc(palette);
                bool any=false;
                foreach(var item in palette)
                    if(item is TidevaleTerrain t && CedarBridge.IsDeck(t.kind)){any=true;break;}
                if(!any)continue;
                var b=map.cellBounds;
                for(int z=b.zMin;z<b.zMax;z++)
                for(int y=b.yMin;y<b.yMax;y+=64)
                for(int x=b.xMin;x<b.xMax;x+=64)
                {
                    int w=Mathf.Min(64,b.xMax-x),h=Mathf.Min(64,b.yMax-y);
                    map.GetTilesBlockNonAlloc(new BoundsInt(x,y,z,w,h,1),block);
                    for(int i=0;i<w*h;i++)
                    {
                        var tile=block[i] as TidevaleTerrain;
                        if(!tile || !CedarBridge.IsDeck(tile.kind))continue;
                        var p=new Vector3Int(x+i%w,y+i/w,z);
                        // One stop per connected rectangular crossing.
                        if(Same(map,p+Vector3Int.left,tile.kind)||Same(map,p+Vector3Int.down,tile.kind))continue;
                        if(!first){first=map;firstCell=p;}
                        if(next){Frame(map,p);return;}
                        if(map==previousMap && p==previousCell)next=true;
                    }
                }
            }
            if(first){Frame(first,firstCell);return;}
            EditorUtility.DisplayDialog("Find Next Bridge",
                "No Bridge H or Bridge V terrain cells were found on active maps in the open scenes. Open the correct region or paint Bridge H across a river or Bridge V along the vertical direction. Separate bridge props are unchanged.","OK");
        }
        static bool Same(Tilemap map,Vector3Int cell,int kind)
        {
            var tile=map.GetTile<TidevaleTerrain>(cell);
            return tile && tile.kind==kind;
        }
        static void Frame(Tilemap map,Vector3Int p)
        {
            previousMap=map;
            previousCell=p;
            var sceneView=SceneView.lastActiveSceneView;
            if(!sceneView)sceneView=EditorWindow.GetWindow<SceneView>();
            var bounds=new Bounds(map.GetCellCenterWorld(p),new Vector3(10,7,1));
            sceneView.Frame(bounds,false);
            sceneView.Focus();
            Debug.Log("Bridge on "+map.name+" at cell "+p+" ("+map.GetTile(p).name+")",map);
        }
    }
}
