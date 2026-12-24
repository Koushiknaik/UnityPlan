using UnityEditor;
using UnityEngine;
using System.IO;

namespace Era.TidevaleEdit {
public sealed class StarfallAtlas : EditorWindow {
    Vector2 scroll;
    StarfallBuilder.Layout data;
    Texture2D[] strips;
    static readonly int[] palette={
        0x183e64,0x3c9bbc,0x91bb56,0x337454,0xe3a647,0x978a79,0xf9d791,
        0xffe6ae,0xd6bea7,0xad7940,0x8a463a,0xad7940,0x15253a,0xfd6939,
        0x373343,0x66576b,0xd5edfc,0x419287,0xb26548,0x9dc768,0xdeae63,0x667373
    };
    [MenuItem("Tools/TidevaleEdit/Starfall Atlas")]
    static void Open(){
        var w=GetWindow<StarfallAtlas>("Starfall Atlas");
        w.minSize=new Vector2(620,420);w.Show();
    }
    void OnDisable(){
        if(strips!=null)foreach(var t in strips)if(t)DestroyImmediate(t);
        strips=null;
    }
    void Prepare(){
        data=StarfallBuilder.Read();strips=new Texture2D[10];
        for(int k=0;k<10;k++){
            var pixels=new Color32[96000];
            for(int j=0;j<10;j++){
                var section=data.sections[k*10+j];
                void Dot(int x,int y,int rgb){
                    if(x<0||x>=100||y<0||y>=96)return;
                    pixels[y*1000+j*100+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                }
                for(int y=0;y<96;y++)for(int x=0;x<100;x++)
                    Dot(x,y,palette[section.rows[y][x]-'A']);
                foreach(var p in section.props)if(p.art<8||p.art>=12)
                    for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                        Dot(p.x+a,p.y+b,p.art<8?0x184940:0x5a4854);
                foreach(var hill in section.hills)for(int n=0;n<hill.steps;n++)
                    for(int i=0;i<100;i++){
                        float a=i*Mathf.PI/50;
                        Dot(hill.x+Mathf.RoundToInt((hill.rx-5*n)*Mathf.Cos(a)),
                            hill.y+Mathf.RoundToInt((hill.ry-5*n)*Mathf.Sin(a)),0x4e3446);
                    }
                foreach(var camp in section.camps)
                    for(int a=-5;a<=5;a++)for(int b=-5;b<=5;b++){
                        int d=a*a+b*b;
                        if(d<=25)Dot(camp.x+a,camp.y+b,d>=16?0x142739:camp.kind==0?0x45faff:0xff824e);
                    }
            }
            var tex=strips[k]=new Texture2D(1000,96,TextureFormat.RGBA32,false);
            tex.hideFlags=HideFlags.HideAndDontSave;tex.SetPixels32(pixels);tex.Apply(false,true);
        }
    }
    void OnGUI(){
        if(strips==null)Prepare();
        GUILayout.Label("STARFALL ROAD     /     10,000 × 96",EditorStyles.boldLabel);
        GUILayout.Label("Original layout     •     Cyan = Slime     •     Orange = Golem     •     Rings = cliff tiers");
        EditorGUILayout.HelpBox("Each row continues east from the previous one. Open a built section below to edit its prefab. The atlas shows the original plan.",MessageType.None);
        using(var scope=new EditorGUILayout.ScrollViewScope(scroll)){
            scroll=scope.scrollPosition;
            for(int k=0;k<10;k++){
                GUILayout.Label(k+"–"+(k+1)+" km   /   "+data.sections[k*10].name,EditorStyles.boldLabel);
                var box=GUILayoutUtility.GetRect(100,Mathf.Max(55,(position.width-22)*.096f),GUILayout.ExpandWidth(true));
                GUI.DrawTexture(box,strips[k],ScaleMode.StretchToFill);
                using(new EditorGUILayout.HorizontalScope()){
                    for(int j=0;j<10;j++){
                        int index=k*10+j;
                        var path=StarfallBuilder.PathFor(index);
                        string tooltip="";
                        foreach(var c in data.sections[index].camps)
                            tooltip+=(c.kind==0?"Slime":"Golem")+" Lv "+c.low+"–"+c.high+"   ";
                        using(new EditorGUI.DisabledScope(!File.Exists(path)||EditorApplication.isPlayingOrWillChangePlaymode)){
                            if(GUILayout.Button(new GUIContent(index.ToString("D2"),tooltip))){
                                AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(path));GUIUtility.ExitGUI();
                            }
                        }
                    }
                }
            }
        }
    }
}
}
