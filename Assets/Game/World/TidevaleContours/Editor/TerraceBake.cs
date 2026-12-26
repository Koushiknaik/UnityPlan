using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System;
namespace TidevaleContours {
internal static class TerraceBake {
    const int Samples=40;
    internal const string Dir="Assets/Game/World/TidevaleContours/";
    [Serializable] internal class Node {
        public Vector2 p,n;
        public int segment;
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
        int count=0;
        var steps=new int[t.rim.Length];
        float area=0;
        for(int i=0;i<t.rim.Length;i++){
            Vector2 a=t.rim[i].point,b=t.rim[(i+1)%t.rim.Length].point;
            area+=a.x*b.y-b.x*a.y;
            // Keep stairs and collisions sampled even on very long spline spans.
            float span=Vector2.Distance(a,b);
            float before=Vector2.Distance(a,t.rim[(i+t.rim.Length-1)%t.rim.Length].point);
            float after=Vector2.Distance(b,t.rim[(i+2)%t.rim.Length].point);
            steps[i]=Mathf.Max(Samples,Mathf.CeilToInt((span+.25f*(before+after))*6));
            count+=steps[i];
        }
        var nodes=new Node[count+1];
        var doors=new List<float>();
        float length=0;
        int segment=0,start=0;
        for(int i=0;i<=count;i++){
            if(i==start+steps[segment]&&segment+1<steps.Length){start=i;segment++;}
            float u=segment+(i-start)/(float)steps[segment];
            Vector2 p=Curve(t,u),dir=(Curve(t,u+.002f)-Curve(t,u-.002f)).normalized;
            var normal=new Vector2(-dir.y,dir.x)*(area<0?1:-1);
            if(t.lowerInside)normal=-normal;
            if(i>0)length+=Vector2.Distance(p,nodes[i-1].p);
            if(i==start&&t.rim[segment].stairs)doors.Add(length);
            nodes[i]=new Node{p=p,n=normal,segment=segment,arc=length,half=t.rise*(6.4f-normal.y*2.55f)/16f};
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
    const int Side=1024;
    class Piece {
        public List<Node> nodes=new List<Node>();
        public int left=int.MaxValue,top=int.MaxValue,right=int.MinValue,bottom=int.MinValue;
        public Sprite sprite;
        public Vector3 centre;
    }
    static List<Piece> Split(Terrace t,Node[] nodes){
        var cells=new Dictionary<Vector2Int,Piece>();
        foreach(var n in nodes){
            int x=Mathf.FloorToInt(n.p.x*16),y=Mathf.FloorToInt(-n.p.y*16);
            int r=Mathf.CeilToInt(n.half*16)+26;
            for(int j=Mathf.FloorToInt((y-r)/(float)Side);j<=Mathf.FloorToInt((y+r)/(float)Side);j++)
            for(int i=Mathf.FloorToInt((x-r)/(float)Side);i<=Mathf.FloorToInt((x+r)/(float)Side);i++){
                var key=new Vector2Int(i,j);
                if(!cells.TryGetValue(key,out var chunk))cells[key]=chunk=new Piece();
                chunk.nodes.Add(n);
                chunk.left=Math.Min(chunk.left,Math.Max(i*Side,x-r));
                chunk.top=Math.Min(chunk.top,Math.Max(j*Side,y-r));
                chunk.right=Math.Max(chunk.right,Math.Min((i+1)*Side,x+r+1));
                chunk.bottom=Math.Max(chunk.bottom,Math.Min((j+1)*Side,y+r+1));
            }
        }
        var result=new List<Piece>();
        foreach(var chunk in cells.Values){
            chunk.centre=new Vector3((chunk.left+chunk.right)/32f,-(chunk.top+chunk.bottom)/32f,0);
            chunk.sprite=Raster(t,chunk.nodes.ToArray(),chunk);
            if(chunk.sprite)result.Add(chunk);
        }
        if(result.Count==0)throw new Exception("No visible cliff sections were generated.");
        return result;
    }
    static Sprite Raster(Terrace t,Node[] nodes,Piece chunk=null){
        float ex=0,ey=0;
        foreach(var v in nodes){
            ex=Mathf.Max(ex,Mathf.Abs(v.p.x)+v.half+1.8f);
            ey=Mathf.Max(ey,Mathf.Abs(v.p.y)+v.half+1.8f);
        }
        int w=2*Mathf.CeilToInt(ex*16),h=2*Mathf.CeilToInt(ey*16);
        if(chunk==null&&(w>2048||h>2048))return null;
        int left=-w/2,top=-h/2;
        if(chunk!=null){
            left=chunk.left;top=chunk.top;
            w=chunk.right-left;h=chunk.bottom-top;
        }
        string folder=Dir+"Generated";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(Dir.TrimEnd('/'),"Generated");
        float rearScale=Mathf.Clamp(t.rearScale,.2f,1f);
        var key=new System.Text.StringBuilder("rim6|");
        key.Append(rearScale.ToString("R",System.Globalization.CultureInfo.InvariantCulture)).Append('|');
        var orientation=t.transform.localToWorldMatrix;
        var facing=new Vector2[nodes.Length];
        for(int i=0;i<nodes.Length;i++){
            facing[i]=((Vector2)orientation.MultiplyVector(nodes[i].n)).normalized;
            key.Append('|').Append(facing[i].x.ToString("R",System.Globalization.CultureInfo.InvariantCulture))
               .Append('|').Append(facing[i].y.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
        }
        key.Append(t.palette).Append('|').Append(left).Append('|').Append(top).Append('|').Append(w).Append('|').Append(h);
        foreach(var node in nodes)key.Append('|').Append(JsonUtility.ToJson(node));
        string file=folder+"/Rim_"+Hash128.Compute(key.ToString())+".png";
        var cached=AssetDatabase.LoadAssetAtPath<Sprite>(file);
        if(cached)return cached;
        var ids=new int[w*h];var dist=new float[w*h];
        for(int i=0;i<ids.Length;i++){ids[i]=-1;dist[i]=float.MaxValue;}
        for(int i=0;i<nodes.Length;i++){
            var v=nodes[i];
            float x=v.p.x*16-left,y=-v.p.y*16-top;
            int r=Mathf.CeilToInt(v.half*16)+25;
            for(int j=Math.Max(0,(int)y-r);j<=Math.Min(h-1,(int)y+r);j++)
            for(int k=Math.Max(0,(int)x-r);k<=Math.Min(w-1,(int)x+r);k++){
                int n=j*w+k;
                float d=(j-y)*(j-y)+(k-x)*(k-x);
                if(d<dist[n]){dist[n]=d;ids[n]=i;}
            }
        }
        var sheet=(int)t.palette>=3?TidevaleFlow.BiomeSheet.Read():null;
        var pixels=new Color32[w*h];
        for(int k=0;k<ids.Length;k++){
            if(ids[k]<0)continue;
            var v=nodes[ids[k]];
            float half=v.half*16;
            if(dist[k]>(half+24)*(half+24))continue;
            int x=k%w,y=k/w;
            float dx=x+left-v.p.x*16,dy=y+top+v.p.y*16;
            double d=dx*v.n.x-dy*v.n.y;
            double s=v.arc*16+dx*v.n.y+dy*v.n.x;
            int rgb=CliffColor.Shade(x+left,y+top,s,d,half,facing[ids[k]].x,-facing[ids[k]].y,v.gap*16,(int)t.palette,rearScale,out int a,sheet);
            pixels[(h-1-y)*w+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)a);
        }
        if(chunk!=null&&!Array.Exists(pixels,c=>c.a>0))return null;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        tex.SetPixels32(pixels);tex.Apply();
        File.WriteAllBytes(file,tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(file);
        imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
        imp.wrapMode=TextureWrapMode.Clamp;imp.npotScale=TextureImporterNPOTScale.None;
        imp.spritePixelsPerUnit=16;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;
        imp.textureCompression=TextureImporterCompression.Uncompressed;imp.alphaIsTransparency=true;
        var st=new TextureImporterSettings();imp.ReadTextureSettings(st);
        st.spriteAlignment=(int)SpriteAlignment.Center;st.spriteMeshType=SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);imp.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(file);
        if(!sprite)throw new Exception("Could not import "+file);
        return sprite;
    }
    internal static Node[] Apply(Terrace t){
        if(t.rim==null||t.rim.Length<4)throw new Exception("A terrace needs at least four points.");
        var nodes=Trace(t);
        var sr=t.GetComponent<SpriteRenderer>();var col=t.GetComponent<PolygonCollider2D>();
        var sp=Raster(t,nodes);
        var pieces=sp?new List<Piece>():Split(t,nodes);
        Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[]{sr,col,t},"Rebuild elevation");
        PhysicsShape(col,nodes);
        var data=new Vector3[nodes.Length];
        for(int i=0;i<data.Length;i++){
            var n=nodes[i];
            data[i]=new Vector3(n.p.x,n.p.y,n.gap<0?n.half+.375f:0);
        }
        t.SetShape(data);EditorUtility.SetDirty(t);
        sr.sprite=sp;sr.sortingLayerName="Ground";sr.sortingOrder=5;
        var old=t.rimPieces??Array.Empty<SpriteRenderer>();
        var renderers=new SpriteRenderer[Math.Max(old.Length,pieces.Count)];
        for(int i=0;i<renderers.Length;i++){
            var part=i<old.Length?old[i]:null;
            if(!part&&i>=pieces.Count)continue;
            if(!part){
                var go=new GameObject("Cliff section "+i);
                go.layer=t.gameObject.layer;
                go.transform.SetParent(t.transform,false);
                part=go.AddComponent<SpriteRenderer>();
                Undo.RegisterCreatedObjectUndo(go,"Create cliff section");
            }
            Undo.RecordObject(part,"Update cliff section");
            Undo.RecordObject(part.transform,"Position cliff section");
            part.sprite=i<pieces.Count?pieces[i].sprite:null;
            if(i<pieces.Count)part.transform.localPosition=pieces[i].centre;
            part.sortingLayerID=sr.sortingLayerID;part.sortingOrder=sr.sortingOrder;
            part.sharedMaterial=sr.sharedMaterial;part.color=sr.color;
            renderers[i]=part;
            if(PrefabUtility.IsPartOfPrefabInstance(part)){
                PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.transform);
            }
        }
        t.rimPieces=renderers;
        if(PrefabUtility.IsPartOfPrefabInstance(sr)){
            PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
            PrefabUtility.RecordPrefabInstancePropertyModifications(col);
        }
        EditorUtility.SetDirty(sr);EditorUtility.SetDirty(col);
        CascadeBuilder.Queue();
        return nodes;
    }
}
}
