using UnityEngine;
using UnityEngine.Tilemaps;

namespace Era.TidevaleEdit {
public sealed class TidevaleTerrain : TileBase {
    public int kind;
    public Sprite[] variants;
    static readonly Vector3Int[] Directions = {
        Vector3Int.up,Vector3Int.right,Vector3Int.down,Vector3Int.left,
        new Vector3Int(1,1,0),new Vector3Int(1,-1,0),
        new Vector3Int(-1,-1,0),new Vector3Int(-1,1,0)
    };
    public override void RefreshTile(Vector3Int p, ITilemap map) {
        map.RefreshTile(p);
        foreach(var d in Directions) map.RefreshTile(p+d);
    }
    bool Connects(TidevaleTerrain t){
        if(!t) return kind==0;
        int n=t.kind;
        if(n==kind) return true;
        bool bridge=n==9||n==11;
        if(kind<=1||kind==6) return n<=1||bridge;
        return kind==7&&(n==8||bridge);
    }
    static bool HasDeck(ITilemap map,Vector3Int cell){
        var tile=map.GetTile(cell) as TidevaleTerrain;
        return tile && CedarBridge.IsDeck(tile.kind);
    }
    public override void GetTileData(Vector3Int p, ITilemap map, ref TileData data){
        if(CedarBridge.IsDeck(kind)){
            var lower=kind==9?Vector3Int.down:Vector3Int.right;
            var deck=CedarBridge.Face(!HasDeck(map,p+lower),!HasDeck(map,p-lower),kind==11);
            if(deck){
                data.sprite=deck;
                data.transform=Matrix4x4.identity;
                data.color=Color.white;
                data.flags=TileFlags.LockAll;
                data.colliderType=Tile.ColliderType.None;
                return;
            }
        }
        if(kind>=22 && variants!=null && variants.Length==16){
            int x=p.x&7,y=p.y&7;
            data.sprite=variants[(x<4?x:7-x)+4*(y<4?y:7-y)];
            data.transform=Matrix4x4.Scale(new Vector3(x<4?1:-1,y<4?1:-1,1));
            data.flags=TileFlags.LockAll;data.color=Color.white;
            data.colliderType=kind>=26&&kind<=28?Tile.ColliderType.Grid:Tile.ColliderType.None;
            return;
        }
        if(variants==null||variants.Length<263)return;
        int m=0;
        for(int i=0;i<8;i++)
            if(Connects(map.GetTile(p+Directions[i]) as TidevaleTerrain))m|=1<<i;
        if(m==255)m+=((p.x*13)^(p.y*7))&7;
        data.sprite=variants[m];
        data.transform=Matrix4x4.identity;
        data.color=Color.white;
        data.flags=TileFlags.LockAll;
        data.colliderType=kind<=1||kind==13||(kind>=26&&kind<=28) ? Tile.ColliderType.Grid : Tile.ColliderType.None;
    }
}
}
