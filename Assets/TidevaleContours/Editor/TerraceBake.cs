using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System;
namespace TidevaleContours {
internal static class TerraceBake {
    const int Samples=40;
    internal const string Dir="Assets/TidevaleContours/";
    internal class Node {
        public Vector2 p,n;
        public float arc,half,gap=100000;
    }
    internal static Vector2 Curve(Terrace t,float u){
        var v=t.rim;
        int k=Mathf.FloorToInt(u),i=(k+v.Length)%v.Length;
        float x=u-k;
        Vector2 a=v[(i+v.Length-1)%v.Length].point,b=v[i].point,c=v[(i+1)%v.Length].point,d=v[(i+2)%v.Length].point;
        return .5f*(2*b+(-a+c)*x+(2*a-5*b+4*c-d)*x*x+(-a+3*b-3*c+d)*x*x*x);
    }
    internal static Node[] Trace(Terrace t){
        int count=t.rim.Length*Samples;
        float area=0;
        for(int i=0;i<t.rim.Length;i++){
            Vector2 a=t.rim[i].point,b=t.rim[(i+1)%t.rim.Length].point;
            area+=a.x*b.y-b.x*a.y;
        }
        var nodes=new Node[count+1];
        var doors=new List<float>();
        float length=0;
        for(int i=0;i<=count;i++){
            float u=i/(float)Samples;
            Vector2 p=Curve(t,u),dir=(Curve(t,u+.002f)-Curve(t,u-.002f)).normalized;
            var normal=new Vector2(-dir.y,dir.x)*(area<0?1:-1);
            if(i>0)length+=Vector2.Distance(p,nodes[i-1].p);
            if(i<count&&i%Samples==0&&t.rim[i/Samples].stairs)doors.Add(length);
            nodes[i]=new Node{p=p,n=normal,arc=length,half=t.rise*(6.4f-normal.y*2.55f)/16f};
        }
        foreach(var pt in nodes)foreach(float at in doors){
            float delta=Mathf.Abs(pt.arc-at);
            pt.gap=Mathf.Min(pt.gap,Mathf.Min(delta,length-delta)-t.stairWidth*.5f);
        }
        return nodes;
    }
    static void PhysicsShape(PolygonCollider2D col,Node[] line){
        // Closed strips, cut wherever a stair crosses the contour.
        int count=line.Length-1,start=0;
        for(int i=0;i<count;i++)if(line[i].gap<-.375f){start=i;break;}
        var paths=new List<Vector2[]>();var strip=new List<Node>();
        for(int i=0;i<=count;i++){
            var pt=line[(start+i)%count];
            bool open=pt.gap<-.375f;
            if(!open)strip.Add(pt);
            if(open||i==count||strip.Count>=12){
                if(strip.Count>=2){
                    var path=new Vector2[strip.Count*2];
                    for(int k=0;k<strip.Count;k++){
                        var v=strip[k];
                        var off=v.n*Mathf.Max(.16f,v.half-.07f);
                        path[k]=v.p+off;
                        path[path.Length-1-k]=v.p-off;
                    }
                    paths.Add(path);
                }
                strip.Clear();if(!open)strip.Add(pt);
            }
        }
        if(paths.Count==0)throw new Exception("Leave more space between stairs.");
        col.pathCount=paths.Count;
        for(int i=0;i<paths.Count;i++)col.SetPath(i,paths[i]);
    }
    static Sprite Raster(Terrace t,Node[] nodes){
        float ex=0,ey=0;
        foreach(var v in nodes){
            ex=Mathf.Max(ex,Mathf.Abs(v.p.x)+v.half+1.8f);
            ey=Mathf.Max(ey,Mathf.Abs(v.p.y)+v.half+1.8f);
        }
        int w=2*Mathf.CeilToInt(ex*16),h=2*Mathf.CeilToInt(ey*16);
        if(w>2048||h>2048)throw new Exception("Use a smaller terrace or split this area into two contours.");
        string folder=Dir+"Generated";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(Dir.TrimEnd('/'),"Generated");
        string file=folder+"/Rim_"+Hash128.Compute("v1"+JsonUtility.ToJson(t))+".png";
        var cached=AssetDatabase.LoadAssetAtPath<Sprite>(file);
        if(cached)return cached;
        var ids=new int[w*h];var dist=new float[w*h];
        for(int i=0;i<ids.Length;i++){ids[i]=-1;dist[i]=float.MaxValue;}
        for(int i=0;i<nodes.Length;i++){
            var v=nodes[i];
            float x=v.p.x*16+w/2,y=h/2-v.p.y*16;
            int r=Mathf.CeilToInt(v.half*16)+25;
            for(int j=Math.Max(0,(int)y-r);j<=Math.Min(h-1,(int)y+r);j++)
            for(int k=Math.Max(0,(int)x-r);k<=Math.Min(w-1,(int)x+r);k++){
                int n=j*w+k;
                float d=(j-y)*(j-y)+(k-x)*(k-x);
                if(d<dist[n]){dist[n]=d;ids[n]=i;}
            }
        }
        var pixels=new Color32[w*h];
        for(int k=0;k<ids.Length;k++){
            if(ids[k]<0)continue;
            var v=nodes[ids[k]];
            float half=v.half*16;
            if(dist[k]>(half+24)*(half+24))continue;
            int x=k%w,y=k/w;
            float dx=x-w/2-v.p.x*16,dy=y-h/2+v.p.y*16;
            double d=dx*v.n.x-dy*v.n.y;
            double s=v.arc*16+dx*v.n.y+dy*v.n.x;
            int rgb=CliffColor.Shade(x,y,s,d,half,v.n.x,-v.n.y,v.gap*16,(int)t.palette,out int a);
            pixels[(h-1-y)*w+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)a);
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        tex.SetPixels32(pixels);tex.Apply();
        File.WriteAllBytes(file,tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(file);
        imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
        imp.spritePixelsPerUnit=16;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;
        imp.textureCompression=TextureImporterCompression.Uncompressed;imp.alphaIsTransparency=true;
        var st=new TextureImporterSettings();imp.ReadTextureSettings(st);
        st.spriteAlignment=(int)SpriteAlignment.Center;st.spriteMeshType=SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(file);
    }
    internal static Node[] Apply(Terrace t){
        if(t.rim==null||t.rim.Length<4)throw new Exception("A terrace needs at least four points.");
        var nodes=Trace(t);
        var sr=t.GetComponent<SpriteRenderer>();var col=t.GetComponent<PolygonCollider2D>();
        var sp=Raster(t,nodes);
        if(!sp)throw new Exception("The contour sprite could not be imported.");
        Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[]{sr,col,t},"Rebuild elevation");
        PhysicsShape(col,nodes);
        var data=new Vector3[nodes.Length];
        for(int i=0;i<data.Length;i++){
            var n=nodes[i];
            data[i]=new Vector3(n.p.x,n.p.y,n.gap<0?n.half+.375f:0);
        }
        t.SetShape(data);EditorUtility.SetDirty(t);
        sr.sprite=sp;sr.sortingLayerName="Ground";sr.sortingOrder=5;
        EditorUtility.SetDirty(sr);EditorUtility.SetDirty(col);
        CascadeBuilder.Queue();
        return nodes;
    }
}
}
