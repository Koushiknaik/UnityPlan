#if UNITY_EDITOR
using UnityEngine;
using System.IO;
namespace TidevaleFlow
{
    // Snapshot the painted material sheet on Unity's main thread. The renderer
    // only reads immutable packed RGB, even while brushing multiple regions.
    public sealed class BiomeSheet
    {
        const int N=96;
        readonly int[] pixels=new int[16*N*N];
        static BiomeSheet current;
        public static BiomeSheet Read()
        {
            if(current!=null)return current;
            var path=Path.Combine(Application.dataPath,"Game/World/TidevaleEdit/Editor/BiomeArt.jpg");
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!source.LoadImage(File.ReadAllBytes(path)))throw new InvalidDataException(path);
                current=new BiomeSheet(source);
                return current;
            }
            finally { Object.DestroyImmediate(source); }
        }
        BiomeSheet(Texture2D tex)
        {
            var raw=tex.GetPixels32();
            for(int i=0;i<16;i++)
            for(int y=0;y<N;y++)for(int x=0;x<N;x++)
            {
                int px=(int)((i%4+.018+(x+.5)*.964/N)*tex.width/4);
                int py=tex.height-1-(int)((i/4+.018+(y+.5)*.964/N)*tex.height/4);
                int r=0,g=0,b=0;
                for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++){
                    var c=raw[(py+v)*tex.width+px+u];r+=c.r;g+=c.g;b+=c.b;
                }
                pixels[(i*N+y)*N+x]=((r/9)<<16)|((g/9)<<8)|(b/9);
            }
            for(int i=0;i<12;i++)
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
                ground[i*1024+y*32+x]=Filter(i,(x*84+16)/32,(y*84+16)/32);
        }
        // One upright repeat per two world cells, in both rendering paths.
        // Wrap the final 12 source pixels into the beginning along each axis.
        readonly int[] ground=new int[12*32*32];
        static int Blend(int a,int b,int t){
            int value=0;
            for(int s=0;s<=16;s+=8)
                value|=((((a>>s)&255)*(12-t)+((b>>s)&255)*t+6)/12)<<s;
            return value;
        }
        int Row(int face,int x,int y){
            int p=(face*N+y)*N+x;
            return x<12?Blend(pixels[p+84],pixels[p],x):pixels[p];
        }
        int Wrap(int face,int x,int y){
            int c=Row(face,x,y);
            return y<12?Blend(Row(face,x,y+84),c,y):c;
        }
        int Filter(int face,int x,int y){
            int a=Blend(Wrap(face,x,y),Wrap(face,x+1,y),6);
            int b=Blend(Wrap(face,x,y+1),Wrap(face,x+1,y+1),6);
            return Blend(a,b,6);
        }
        public int TilePixel(int face,int x,int y)=>Filter(face,(x%48)*84/48,(y%48)*84/48);
        public int Ground(int face,int x,int y)=>ground[face*1024+(y&31)*32+(x&31)];
        static int Mirror(int x){
            x%=2*N;if(x<0)x+=2*N;
            return x<N?x:2*N-1-x;
        }
        public int Sample(int face,int x,int y)=>pixels[(face*N+Mirror(y))*N+Mirror(x)];
    }
}
#endif
