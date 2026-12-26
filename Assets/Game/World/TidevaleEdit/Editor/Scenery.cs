using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using TidevaleContours;
using System.Collections.Generic;

namespace Era.TidevaleEdit {
[System.Serializable]
internal sealed class Scenery {
    public int trees=62,rocks=45,flowers=58,cliffs=4;
    public void Panel(){
        GUILayout.Label("Scenery • zero switches a type off",EditorStyles.boldLabel);
        trees=EditorGUILayout.IntSlider("Trees and bushes",trees,0,100);
        rocks=EditorGUILayout.IntSlider("Stone and crystals",rocks,0,100);
        flowers=EditorGUILayout.IntSlider("Wildflowers",flowers,0,100);
        cliffs=EditorGUILayout.IntSlider("Cliffs per region",cliffs,0,8);
    }
    static uint Hash(int x,int y,int seed){
        unchecked{
            uint n=(uint)(x*73856093^y*19349663^seed);
            n=(n^(n>>16))*0x7feb352du;
            n=(n^(n>>15))*0x846ca68bu;
            return n^(n>>16);
        }
    }
    static bool Dry(int k)=>k>=2&&k<=6||k>=14&&k<=25||k==29;
    public string Build(Tilemap map,List<Vector3Int> cells,int seed,Vector2Int offset,int zone){
        int count=0,ledges=0;
        var free=new HashSet<Vector3Int>();
        var choices=new List<Vector3Int>();
        foreach(var p in cells){
            var tile=map.GetTile(p) as TidevaleTerrain;
            if(!tile||!Dry(tile.kind))continue;
            free.Add(p);choices.Add(p);
        }
        uint Key(Vector3Int p)=>Hash(p.x+offset.x,p.y+offset.y,seed);
        choices.Sort((a,b)=>Key(a).CompareTo(Key(b)));
        bool Clear(Vector3Int p,int rx,int ry){
            for(int y=-ry;y<=ry;y++)for(int x=-rx;x<=rx;x++)
                if(!free.Contains(p+new Vector3Int(x,y,0)))return false;
            return true;
        }
        void Reserve(Vector3Int p,int rx,int ry){
            for(int y=-ry;y<=ry;y++)for(int x=-rx;x<=rx;x++)
                free.Remove(p+new Vector3Int(x,y,0));
        }
        Transform grid=map.transform.parent;
        var root=grid.parent?grid.parent:grid;
        var elevation=root.Find("Elevations");
        int limit=Mathf.Min(16,Mathf.CeilToInt(cliffs*cells.Count/16384f));
        if(elevation&&!elevation.GetComponent<ElevationMap>())limit=0;
        for(int pass=0;pass<3&&ledges<limit;pass++){
            foreach(var p in choices){
                if(ledges>=limit)break;
                if(!free.Contains(p))continue;
                int rx=7-pass*2,ry=6-pass*2;
                if(pass==2)ry=3;
                if(!Clear(p,rx+2,ry+2))continue;
                var ground=(TidevaleTerrain)map.GetTile(p);
                if(ground.kind==6)continue;
                if(!elevation){
                    elevation=RoomKit.Node("Elevations",root).transform;
                    elevation.gameObject.AddComponent<ElevationMap>();
                    Undo.RegisterCreatedObjectUndo(elevation.gameObject,"Create elevations");
                }
                var obj=RoomKit.Node("Cliff "+(elevation.childCount+1),elevation);
                obj.transform.position=map.GetCellCenterWorld(p);
                int layer=LayerMask.NameToLayer("Obstacle");
                if(layer<0)layer=LayerMask.NameToLayer("Objects");
                if(layer>=0)obj.layer=layer;
                var t=obj.AddComponent<Terrace>();
                t.rise=2.25f-pass*.36f;t.stairWidth=3.5f;
                t.palette=ground.kind==29||zone==15?Terrace.Palette.IceWall:
                    zone==13||zone==14?Terrace.Palette.Volcanic:
                    ground.kind>=22&&ground.kind<=25?Terrace.Palette.MossRuins:
                    ground.kind==18?Terrace.Palette.Sandstone:
                    ground.kind==4?Terrace.Palette.Amber:
                    ground.kind==2||ground.kind==3?Terrace.Palette.Pine:Terrace.Palette.Granite;
                t.rim=new Terrace.Knot[12];
                for(int j=0;j<12;j++){
                    float a=j*Mathf.PI/6;
                    float scale=.79f+.19f*(Hash(p.x+j,p.y,seed)%101)/100f;
                    t.rim[j].point=new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry)*scale;
                    t.rim[j].stairs=j==9||j==3&&pass<2;
                }
                Undo.RegisterCreatedObjectUndo(obj,"Create cliff");
                TerraceBake.Apply(t);ledges++;
                Reserve(p,rx+3,ry+3);
            }
        }
        Transform parent=null;
        foreach(var p in choices){
            if(!free.Contains(p))continue;
            uint code=Hash(p.x+offset.x,p.y+offset.y,seed^835723);
            int kind=((TidevaleTerrain)map.GetTile(p)).kind;
            bool hot=kind==14||kind==15||kind==18;
            bool grass=kind==2||kind==3||kind==4||kind==17||kind==19||kind>=22&&kind<=25;
            int roll=(int)(code%10000);
            string key;
            bool flower=false;
            if(roll<rocks*(hot||kind==5||kind==21?18:3))key=hot?"cinder":code%13==0?"crystal":kind==18||code%3==0?"granite":"rock";
            else if(roll>=2000&&roll<2000+trees*(kind==3||kind==4?28:kind==6||kind==20?4:12)&&!hot&&kind!=5&&kind!=21&&kind!=29){
                key=kind==6||kind==20||zone==6?"palm":kind==16?"frost":kind==17?"willow":code%5==0?"bush":
                    zone==7?"pink":kind==4?"maple":PaintedArt.Plants[(int)((code>>8)%6)];
            }else if(grass&&roll>=5000&&roll<5000+flowers*(zone==5?24:9)){
                key=PaintedArt.Plants[9+(int)((code>>8)%3)];flower=true;
            }else continue;
            bool tree=System.Array.IndexOf(PaintedArt.Plants,key)<8;
            if(!Clear(p,tree?2:1,tree?2:1))continue;
            if(!parent){
                parent=RoomKit.Node("Generated scenery",grid).transform;
                Undo.RegisterCreatedObjectUndo(parent.gameObject,"Create scenery");
            }
            float w=(tree?2.9f:flower ? .78f:1.45f)*(.77f+.48f*((code>>16)%100)/100f);
            var sprite=PaintedArt.Prop(key);
            var go=RoomKit.Node(key,parent);
            go.transform.position=map.GetCellCenterWorld(p);
            var sr=RoomKit.Art(go,sprite,w);
            sr.flipX=(code&128)!=0;
            if(!flower)RoomKit.Box(go,tree ? .6f:w*.67f,tree ? .48f:.62f,.28f);
            Undo.RegisterCreatedObjectUndo(go,"Plant scenery");count++;
            Reserve(p,tree?1:0,tree?1:0);
        }
        return count+" props, "+ledges+" cliffs added.";
    }
}
}
