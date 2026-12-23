using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Era.TidevaleEdit {
internal static class TidevaleTiles {
    public const string Root="Assets/TidevaleEdit/";
    public static readonly string[] Keys={"sea","water","grass","pine","gold","stone","sand","path","plaza","bridge","crop","vertical"};
    public static readonly string[] Labels={"Deep sea","Water","Grass","Forest","Autumn","Stone","Sand","Path","Plaza","Bridge H","Crops","Bridge V"};
    public static TidevaleTerrain Read(int i) => AssetDatabase.LoadAssetAtPath<TidevaleTerrain>(Root+"Tiles/"+Labels[i]+".asset");
    static int Canon(int bits){
        for(int i=0;i<4;i++)
            if((bits&(1<<i))==0 || (bits&(1<<((i+1)%4)))==0)bits &= ~(16<<i);
        return bits;
    }
    public static TidevaleTerrain[] Prepare(){
        string file=Root+"CoastTiles.png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(file);
        if(imp==null)throw new System.Exception("Keep TidevaleEdit inside Assets.");
        imp.textureType=TextureImporterType.Default;
        imp.mipmapEnabled=false;
        imp.maxTextureSize=1024;
        imp.filterMode=FilterMode.Point;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        if(tex.width!=1024||tex.height!=1024)throw new System.Exception("Set CoastTiles texture resolution to 1024.");
        if(!AssetDatabase.IsValidFolder(Root+"Tiles"))AssetDatabase.CreateFolder("Assets/TidevaleEdit","Tiles");
        var arr=new TidevaleTerrain[Keys.Length];
        var masks=new List<int>();
        for(int m=0;m<256;m++)if(Canon(m)==m)masks.Add(m);
        for(int k=0;k<arr.Length;k++){
            arr[k]=Read(k);
            if(arr[k])continue;
            var tile=ScriptableObject.CreateInstance<TidevaleTerrain>();
            tile.kind=k;
            tile.variants=new Sprite[263];
            string path=Root+"Tiles/"+Labels[k]+".asset";
            AssetDatabase.CreateAsset(tile,path);
            var sprites=new Sprite[54];
            for(int j=0;j<54;j++){
                int id=k*54+j;
                var rect=new Rect(id%32*32,992-id/32*32,32,32);
                var sp=Sprite.Create(tex,rect,new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
                sp.name=Keys[k]+"_"+j;
                AssetDatabase.AddObjectToAsset(sp,tile);
                sprites[j]=sp;
            }
            for(int m=0;m<263;m++)
                tile.variants[m]=sprites[m>=255?46+m-255:masks.IndexOf(Canon(m))];
            EditorUtility.SetDirty(tile);
            arr[k]=tile;
        }
        AssetDatabase.SaveAssets();
        return arr;
    }
}
}
