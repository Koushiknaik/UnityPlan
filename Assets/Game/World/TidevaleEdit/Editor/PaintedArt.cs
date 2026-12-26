using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace Era.TidevaleEdit {
internal static class PaintedArt {
    internal static readonly string[] Plants={"oak","pine","maple","pink","willow","birch","frost","palm","bush","poppy","iris","daisy","rock","granite","cinder","crystal"};
    internal static readonly string[] Buildings={"Cottage","Inn","Shop","Research","Library","Clinic","Smithy","Guild","Coastal","Lodge","Pavilion","Wizard","Existing doorway"};
    const string Dir="Assets/Game/World/TidevaleEdit/Painted/";
    static readonly Dictionary<string,PaintedSheet> sheets=new Dictionary<string,PaintedSheet>();
    public static Sprite Prop(string key)=>Get("Wildwood",System.Array.IndexOf(Plants,key),Plants,4,4);
    public static Sprite Front(int index)=>Get("Village",index,Buildings,4,3);
    public static Sprite Furniture(int index)=>Get("Interiors",index,RoomKit.Items,4,4);
    public static Sprite Floor(int index)=>Get("Floors",index,RoomKit.Floors,3,3);
    static Sprite Get(string id,int index,string[] keys,int cols,int rows){
        if(index<0||index>=keys.Length||index>=cols*rows)return null;
        if(!sheets.TryGetValue(id,out var sheet)||!sheet){
            string path=Dir+id+".asset";
            sheet=AssetDatabase.LoadAssetAtPath<PaintedSheet>(path);
            if(!sheet){
                string file=id=="Floors"?Dir+"Resources/TidevaleGround.png":Dir+id+".png";
                var imp=AssetImporter.GetAtPath(file) as TextureImporter;
                if(!imp)throw new System.Exception("Missing "+file);
                imp.textureType=TextureImporterType.Default;
                imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=2048;
                imp.alphaIsTransparency=true;imp.mipmapEnabled=false;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;
                imp.SaveAndReimport();
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
                sheet=ScriptableObject.CreateInstance<PaintedSheet>();
                sheet.sprites=new Sprite[Mathf.Min(keys.Length,rows*cols)];
                AssetDatabase.CreateAsset(sheet,path);
                for(int i=0;i<sheet.sprites.Length;i++){
                    int x=i%cols,y=i/cols;
                    int l=x*tex.width/cols,r=(x+1)*tex.width/cols;
                    int top=y*tex.height/rows,bottom=(y+1)*tex.height/rows;
                    if(id=="Village"){
                        int[] split={0,347,716,1086};
                        top=split[y]*tex.height/1086;bottom=split[y+1]*tex.height/1086;
                    }
                    if(id=="Wildwood"&&y==1&&x<=1){if(x==0)r+=11;else l+=11;}
                    var rect=new Rect(l+1,tex.height-bottom+1,r-l-2,bottom-top-2);
                    float width=id=="Floors"?3:id=="Interiors"&&(i==1||i==7)?3:2;
                    var pivot=id=="Village"?new Vector2(.5f,0f):Vector2.one*.5f;
                    var sp=Sprite.Create(tex,rect,pivot,rect.width/width,0,SpriteMeshType.FullRect);
                    sp.name=keys[i];sheet.sprites[i]=sp;AssetDatabase.AddObjectToAsset(sp,sheet);
                }
                EditorUtility.SetDirty(sheet);AssetDatabase.SaveAssets();
            }
            sheets[id]=sheet;
        }
        return sheet.sprites[index];
    }
    internal static void Replace(Transform tr,Sprite sp){
        if(!tr||!sp||!tr.TryGetComponent<SpriteRenderer>(out var sr)||!sr.sprite)return;
        float width=sr.sprite.bounds.size.x*tr.localScale.x;
        float foot=tr.localPosition.y+sr.sprite.bounds.min.y*tr.localScale.y;
        Undo.RecordObject(tr,"Update art");Undo.RecordObject(sr,"Update art");
        sr.sprite=sp;sr.color=Color.white;
        tr.localScale=Vector3.one*(width/sp.bounds.size.x);
        var at=tr.localPosition;
        if(sr.sortingLayerName!="Ground")at.y=foot-sp.bounds.min.y*tr.localScale.y;
        tr.localPosition=at;
    }
    internal static void Upgrade(WorldHome home,int front,int floor){
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        if(front<12&&home.exterior.Find("Art")){
            Replace(home.exterior.Find("Art"),Front(front));
            var sign=home.exterior.Find("Sign");
            if(sign){Undo.RecordObject(sign.gameObject,"Hide old sign");sign.gameObject.SetActive(false);}
        }
        foreach(Transform child in home.furniture){
            int i=System.Array.IndexOf(RoomKit.Items,child.name);
            if(i>=0&&i<16)Replace(child.Find("Art"),Furniture(i));
        }
        foreach(Transform child in home.room){
            if(child.name!="Floor"&&child.name!="Side"&&child.name!="Back"&&child.name!="Front")continue;
            var sr=child.GetComponent<SpriteRenderer>();if(!sr)continue;
            Undo.RecordObject(sr,"Change floor");var size=sr.size;
            sr.sprite=Floor(child.name=="Floor"?floor:floor==3?2:1);sr.size=size;
        }
        Undo.CollapseUndoOperations(group);
    }
}
}
