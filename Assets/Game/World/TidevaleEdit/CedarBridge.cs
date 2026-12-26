using UnityEngine;
using Era.Hud;

namespace Era.TidevaleEdit
{
    // Both the tile brush and the smooth surface use exactly the same four edges.
    public static class CedarBridge
    {
        public static bool IsDeck(int kind) => kind == 9 || kind == 11;
        static readonly Sprite[] faces = new Sprite[4];
        static Texture2D source;
        static bool warned;

        public static Sprite Face(bool lowerRail, bool upperRail)
        {
            int key = (lowerRail ? 1 : 0) | (upperRail ? 2 : 0);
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
            const int side = 192;
            var pixels = new Color32[side * side];
            var wood = source.GetPixels32();
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int sx = (2*x+1)*source.width/(2*side);
                int sy = (2*y+1)*source.height/(2*side);
                Color32 color = wood[sy*source.width+sx];
                int edge = y < side/2 ? y : side-1-y;
                if ((y < side/2 ? lowerRail : upperRail) && edge < 34)
                {
                    // Timber beam with deep contact shadow and iron-bound posts.
                    if (edge < 4) color = new Color32(51,26,25,255);
                    else if (edge < 7) color = new Color32(255,202,115,255);
                    else if (edge < 16) color = new Color32(161,80,37,255);
                    else if (edge < 20) color = new Color32(69,35,30,255);
                    else color = Color.Lerp(color,Color.black,(34-edge)*.032f);
                    int dx = Mathf.Abs(x-95), dy = Mathf.Abs(edge-14);
                    int r = Mathf.Max(dx,dy);
                    if (r <= 14) color = new Color32(39,30,36,255);
                    if (r <= 11) color = new Color32(96,82,77,255);
                    if (r <= 9) color = new Color32(56,49,52,255);
                    if (dx+dy <= 7) color = new Color32(244,178,76,255);
                    if (dx+dy <= 3) color = new Color32(255,238,161,255);
                }
                pixels[y*side+x] = color;
            }
            var tex = new Texture2D(side,side,TextureFormat.RGBA32,true)
            {
                name = "Cedar deck " + key, hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,side,side),Vector2.one*.5f,side,0,SpriteMeshType.FullRect);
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
