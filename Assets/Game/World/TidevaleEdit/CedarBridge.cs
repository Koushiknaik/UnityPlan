using UnityEngine;
using Era.Hud;

namespace Era.TidevaleEdit
{
    // Both the tile brush and the smooth surface use exactly the same four edges.
    public static class CedarBridge
    {
        public static bool IsDeck(int kind) => kind == 9 || kind == 11;
        static readonly Sprite[] faces = new Sprite[8];
        static Texture2D source;
        static bool warned;

        public static Sprite Face(bool lowerRail, bool upperRail, bool vertical=false)
        {
            int key = (vertical ? 4 : 0) | (lowerRail ? 1 : 0) | (upperRail ? 2 : 0);
            if (faces[key]) return faces[key];
            if (!source)
            {
                var art = Resources.Load<TamerMenuArt>("TamerMenuArt");
                if (art && art.cedar) source = art.cedar.texture;
            }
            if (!source || !source.isReadable)
            {
                if (!warned) Debug.LogWarning("Check TamerMenuArt > Cedar and enable Read/Write on Cedar.jpg.");
                warned = true;
                return null;
            }

            // One cell is one world unit. Reuse the variants across all maps.
            const int side=192, apron=58, margin=28, width=side+margin*2, height=side+apron+margin;
            var pixels=new Color32[width*height];
            var wood=source.GetPixels32();
            Color32 Timber(int x,int y,float exposure){
                int ix=Mathf.Clamp(x,0,side-1)*source.width/side;
                int iy=Mathf.Clamp(y,0,side-1)*source.height/side;
                var c=wood[iy*source.width+ix];
                return new Color32((byte)Mathf.Min(255,c.r*exposure),(byte)Mathf.Min(255,c.g*exposure),
                                   (byte)Mathf.Min(255,c.b*exposure),255);
            }
            for(int y=-apron;y<side+margin;y++)for(int x=-margin;x<side+margin;x++){
                int a=vertical?y:x, b=vertical?side-1-x:y;
                if(a<0||a>=side)continue;
                bool near=b<side/2;
                bool edge=near?lowerRail:upperRail;
                int d=near?b:side-1-b;
                int post=Mathf.Abs(a-96);
                Color32 c=default;
                if(d>=0){
                    float light=1.07f;
                    if(edge)light*=Mathf.Lerp(.46f,1,Mathf.SmoothStep(0,1,d/42f));
                    if(edge&&post<17&&d<53)light*=.72f;
                    c=Timber(a,b,light);
                }
                if(edge){
                    // Under-deck shadow, fascia beams and a support below each upright.
                    int depth=vertical?14:near?42:6;
                    if(d<0&&d>=-depth-13)c=new Color32(18,18,34,(byte)(145*(depth+13+d)/13));
                    if(d<0&&d>=-depth){
                        c=Timber(a+7,-d*3,d< -depth+5? .28f:d< -depth/2? .43f:.61f);
                        if(d==-depth/2||d==-2)c=new Color32(55,30,26,255);
                        if(post<13)c=Timber(a,-d*3,post<9? .72f:.32f);
                        if(post<14&&d< -depth+9)c=new Color32(43,41,48,255);
                    }
                    // An elevated beam has a lit top, a shaded side and visible gaps below.
                    int rail=vertical?10:near?22:-8;
                    int v=d-rail;
                    if(v>=-9&&v<=7){
                        c=Timber(a,88+v,v>=2?1.22f:.53f);
                        if(v==-9||v==7)c=new Color32(65,34,27,255);
                        if(v==2||v==6)c=new Color32(255,206,126,255);
                        if(post<21&&post>15)c=new Color32(60,50,50,255);
                    }
                    int dx=a-96;
                    int dy=vertical?a-96:near?d-34:-(d+13);
                    if(vertical)dx=(d-9)*(near?-1:1);
                    int ax=Mathf.Abs(dx),rad=Mathf.Max(ax,Mathf.Abs(dy));
                    if(ax<=14&&dy>=-39&&dy<=0){
                        c=Timber(dx+79,dy+86,dx< -6?1.06f:dx<8? .75f:.35f);
                        if(dy< -30||dy> -17)c=new Color32(48,43,51,255);
                        if(dy==-31||dy==-17)c=new Color32(178,134,82,255);
                    }
                    if(rad<=14)c=new Color32(52,30,29,255);
                    if(rad<=12)c=new Color32(238,177,99,255);
                    if(rad<=9)c=Timber(dx+107,dy+56,.94f);
                    if(dx*dx+dy*dy<27)c=new Color32(49,42,48,255);
                    if(dx*dx+dy*dy<11)c=new Color32(255,219,126,255);
                }
                pixels[(y+apron)*width+x+margin]=c;
            }
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,true){
                name="Raised cedar "+key,hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            tex.SetPixels32(pixels);tex.Apply(true,true);
            var pivot=new Vector2(.5f,(apron+side*.5f)/height);
            var sprite=Sprite.Create(tex,new Rect(0,0,width,height),pivot,side,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = tex.name;
            faces[key] = sprite;
            return sprite;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void RegisterCleanup()
        {
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Clear;
        }
        static void Clear()
        {
            foreach (var face in faces)
            {
                if (!face) continue;
                var texture = face.texture;
                Object.DestroyImmediate(face);
                if (texture) Object.DestroyImmediate(texture);
            }
        }
#endif
    }
}
