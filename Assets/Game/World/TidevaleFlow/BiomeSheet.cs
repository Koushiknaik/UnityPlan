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
        }
        static int Mirror(int x){
            x%=2*N;if(x<0)x+=2*N;
            return x<N?x:2*N-1-x;
        }
        public int Sample(int face,int x,int y)=>pixels[(face*N+Mirror(y))*N+Mirror(x)];
    }
}
#endif
