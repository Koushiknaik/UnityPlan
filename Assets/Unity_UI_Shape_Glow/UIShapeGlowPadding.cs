using UnityEngine;
using UnityEngine.UI;

// Extends only the render mesh, not the RectTransform or the button hit area.
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
[AddComponentMenu("UI/Effects/UI Shape Glow Padding")]
public class UIShapeGlowPadding : BaseMeshEffect
{
    [SerializeField, Range(0,128)] private float paddingPixels = 64f;

    public float PaddingPixels
    {
        get => paddingPixels;
        set
        {
            paddingPixels = Mathf.Clamp(value, 0, 128);
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount != 4) return;
        Image image = graphic as Image;
        if (image == null || image.type != Image.Type.Simple || image.useSpriteMesh) return;
        Sprite sprite = image.overrideSprite;
        if (sprite == null || sprite.packed) return;
        Texture2D texture = sprite.texture;
        if (texture == null) return;
        Rect sr = sprite.rect;
        if (Mathf.Abs(sr.x) > .01f || Mathf.Abs(sr.y) > .01f ||
            Mathf.Abs(sr.width - texture.width) > .01f ||
            Mathf.Abs(sr.height - texture.height) > .01f) return;

        UIVertex v = default;
        Vector2 pMin = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
        Vector2 pMax = new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        Vector2 uvMin = pMin, uvMax = pMax;
        for (int i = 0; i < 4; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            Vector2 p = new Vector2(v.position.x,v.position.y);
            Vector2 uv = new Vector2(v.uv0.x,v.uv0.y);
            pMin = Vector2.Min(pMin,p); pMax = Vector2.Max(pMax,p);
            uvMin = Vector2.Min(uvMin,uv); uvMax = Vector2.Max(uvMax,uv);
        }
        Vector2 size = pMax-pMin, uvSize = uvMax-uvMin;
        if (size.x < .0001f || size.y < .0001f || uvSize.x < .0001f || uvSize.y < .0001f) return;
        Vector2 uvPad = new Vector2(paddingPixels/texture.width,paddingPixels/texture.height);
        Vector2 posPad = new Vector2(uvPad.x*size.x/uvSize.x,uvPad.y*size.y/uvSize.y);
        Vector2 center = (pMin+pMax)*.5f;
        for (int i = 0; i < 4; i++)
        {
            vh.PopulateUIVertex(ref v,i);
            float sx = v.position.x < center.x ? -1f : 1f;
            float sy = v.position.y < center.y ? -1f : 1f;
            v.position.x += sx*posPad.x;
            v.position.y += sy*posPad.y;
            v.uv0.x += sx*uvPad.x;
            v.uv0.y += sy*uvPad.y;
            vh.SetUIVertex(v,i);
        }
    }
}
