using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    // A clipped-corner enamel plate, drawn in the canvas without textures.
    public sealed class TamerHudPlate : MaskableGraphic
    {
        public bool journal;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 48 || r.height < 48) return;
            Plate(vh, r, 0, -4, 0x04152195, 0x020C15AC);
            Plate(vh, r, 0, 0, 0xFFDF94FF, 0x926033FF);
            Plate(vh, r, 2, 0, 0x173946FF, 0x071924FF);
            Plate(vh, r, 5, 0, 0x97764AFF, 0x544630FF);
            Plate(vh, r, 6, 0, 0x103746FF, 0x071A26FF);
            if (journal)
            {
                float x = r.center.x, y = r.yMax - 59;
                Quad(vh, new Vector2(r.xMin+14,y-1),new Vector2(r.xMin+14,y+1),
                    new Vector2(r.xMax-14,y+1),new Vector2(r.xMax-14,y-1),0xC79E5DFF);
                Gem(vh,x,y,9,0xFDD48AFF);
                Gem(vh,x,y,6,0x088493FF);
                Gem(vh,x,y+1,3,0x9CFFFFFF);
            }
        }

        static Color32 Ink(uint c) => new Color32((byte)(c>>24),(byte)(c>>16),(byte)(c>>8),(byte)c);
        static void Plate(VertexHelper v, Rect r, float inset, float dy, uint top, uint bottom)
        {
            float l=r.xMin+inset, h=r.xMax-inset, b=r.yMin+inset+dy, t=r.yMax-inset+dy;
            float c=16-inset*.6f;
            int i=v.currentVertCount;
            v.AddVert(new Vector2(l+c,t),Ink(top),Vector2.zero);
            v.AddVert(new Vector2(h-c,t),Ink(top),Vector2.zero);
            v.AddVert(new Vector2(h,t-c),Ink(top),Vector2.zero);
            v.AddVert(new Vector2(h,b+c),Ink(bottom),Vector2.zero);
            v.AddVert(new Vector2(h-c,b),Ink(bottom),Vector2.zero);
            v.AddVert(new Vector2(l+c,b),Ink(bottom),Vector2.zero);
            v.AddVert(new Vector2(l,b+c),Ink(bottom),Vector2.zero);
            v.AddVert(new Vector2(l,t-c),Ink(top),Vector2.zero);
            for (int j=1;j<7;j++) v.AddTriangle(i,i+j,i+j+1);
        }

        static void Gem(VertexHelper v,float x,float y,float d,uint c)
        {
            Quad(v,new Vector2(x-d,y),new Vector2(x,y+d),new Vector2(x+d,y),new Vector2(x,y-d),c);
        }
        static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,uint ink)
        {
            int i=v.currentVertCount;
            Color32 col=Ink(ink);
            v.AddVert(a,col,Vector2.zero);
            v.AddVert(b,col,Vector2.zero);
            v.AddVert(c,col,Vector2.zero);
            v.AddVert(d,col,Vector2.zero);
            v.AddTriangle(i,i+1,i+2);
            v.AddTriangle(i,i+2,i+3);
        }
    }
}
