using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Era.TidevaleEdit {
internal static class TidevaleTiles {
    public const string Root="Assets/Game/World/TidevaleEdit/";
    public static readonly string[] Keys={"sea","water","grass","pine","gold","stone","sand","path","plaza","bridge","crop","vertical","lava","basalt","ash","snow","marsh","badlands","meadow","dunes","highland","clover","sungrass","lavender","moongrass","lavacrust","magma","voidlava","glacier","lagoon","coralreef","kelp","abyss"};
    public static readonly string[] Labels={"Deep sea","Water","Grass","Forest","Autumn","Stone","Sand","Path","Plaza","Bridge H","Crops","Bridge V","Lava","Basalt","Ash","Snow","Marsh","Badlands","Meadow","Dunes","Highland","Clover","Sun Grass","Lavender","Moon Grass","Lava Crust","Magma","Void Lava","Glacier","Lagoon","Coral Reef","Kelp","Abyss"};
    public static TidevaleTerrain Read(int i) => AssetDatabase.LoadAssetAtPath<TidevaleTerrain>(Root+"Tiles/"+Labels[i]+".asset");
    static int Canon(int bits){
        for(int i=0;i<4;i++)
            if((bits&(1<<i))==0 || (bits&(1<<((i+1)%4)))==0)bits &= ~(16<<i);
        return bits;
    }
    static void FillGround(Texture2D sheet,TidevaleFlow.BiomeSheet art,int face){
        var data=new Color32[96*96];
        for(int y=0;y<96;y++)for(int x=0;x<96;x++){
            int rgb=art.TilePixel(face,x,95-y);
            data[y*96+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }
        sheet.SetPixels32(data);sheet.Apply();
        EditorUtility.SetDirty(sheet);
    }
    public static TidevaleTerrain[] Prepare(bool refreshGround=false){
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
        if(!AssetDatabase.IsValidFolder(Root+"Tiles"))AssetDatabase.CreateFolder("Assets/Game/World/TidevaleEdit","Tiles");
        var arr=new TidevaleTerrain[Keys.Length];
        var art=TidevaleFlow.BiomeSheet.Read();
        var masks=new List<int>();
        for(int m=0;m<256;m++)if(Canon(m)==m)masks.Add(m);
        for(int k=0;k<arr.Length;k++){
            arr[k]=Read(k);
            if(arr[k]){
                // Update the generated subasset in place to retain tile and sprite GUIDs.
                if(refreshGround&&k>=21&&arr[k].kind==k+1){
                    var parts=arr[k].variants;
                    if(parts!=null&&parts.Length==16&&parts[0]){
                        var existing=parts[0].texture;
                        if(existing&&existing.name==Keys[k]&&existing.isReadable&&existing.width==96&&existing.height==96&&
                            AssetDatabase.GetAssetPath(existing)==AssetDatabase.GetAssetPath(arr[k]))
                            FillGround(existing,art,k-21);
                        else Debug.LogWarning("Skipped custom texture on "+Labels[k],arr[k]);
                    }
                }
                continue;
            }
            var tile=ScriptableObject.CreateInstance<TidevaleTerrain>();
            // 12 is reserved for empty cells in existing Flow patch saves.
            tile.kind=k<12?k:k+1;
            tile.variants=new Sprite[263];
            string path=Root+"Tiles/"+Labels[k]+".asset";
            AssetDatabase.CreateAsset(tile,path);
            if(k>=21){
                // Retain the original sixteen sprite slots for existing palettes.
                const int size=24;
                var sheet=new Texture2D(96,96,TextureFormat.RGBA32,false);
                sheet.name=Keys[k];sheet.filterMode=FilterMode.Point;
                FillGround(sheet,art,k-21);
                AssetDatabase.AddObjectToAsset(sheet,tile);
                tile.variants=new Sprite[16];
                for(int j=0;j<16;j++){
                    var rect=new Rect((j%4)*size,(j/4)*size,size,size);
                    var part=Sprite.Create(sheet,rect,Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
                    part.name=Keys[k]+"_"+j;
                    AssetDatabase.AddObjectToAsset(part,tile);tile.variants[j]=part;
                }
                EditorUtility.SetDirty(tile);arr[k]=tile;continue;
            }
            if(k>=12){
                var colors=new[]{0xff5922,0x453f52,0x978892,0xe1f3ff,0x59826b,0xba6247,0x8cc84f,0xe7b367,0x787d71};
                var texture=new Texture2D(16,16,TextureFormat.RGBA32,false);
                texture.name=Keys[k];texture.filterMode=FilterMode.Point;
                int c=colors[k-12];
                for(int y=0;y<16;y++)for(int x=0;x<16;x++){
                    var tone=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                    texture.SetPixel(x,y,Color.Lerp(tone,Color.black,((x*31+y*17+x*y)%9)*.017f));
                }
                texture.Apply();
                AssetDatabase.AddObjectToAsset(texture,tile);
                var icon=Sprite.Create(texture,new Rect(0,0,16,16),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
                icon.name=Keys[k];AssetDatabase.AddObjectToAsset(icon,tile);
                for(int i=0;i<263;i++)tile.variants[i]=icon;
                EditorUtility.SetDirty(tile);arr[k]=tile;continue;
            }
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
