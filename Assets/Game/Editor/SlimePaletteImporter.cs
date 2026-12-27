using UnityEditor;
using UnityEngine;

// Palette swap during import so Animator, UI and SpriteRenderer share identical frames.
sealed class SlimePaletteImporter : AssetPostprocessor
{
    const string Root = "Assets/Game/Art/Animation/Monster/";

    void OnPostprocessTexture(Texture2D texture)
    {
        bool storm = assetPath.StartsWith(Root + "Storm/Palette/", System.StringComparison.Ordinal);
        if (!storm && !assetPath.StartsWith(Root + "Jade/Palette/", System.StringComparison.Ordinal)) return;

        var pixels = texture.GetPixels32();
        bool jadeCrest = assetPath.StartsWith(Root + "Jade/Palette/Crest/", System.StringComparison.Ordinal);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (c.a == 0) continue;
            // Preserve luminance detail in the eyes and white reflections.
            int excess = Mathf.Max(0, c.b - c.r);
            if (storm)
                c.r = (byte)(c.r + excess * 53 / 100);
            else if (jadeCrest)
                c = JadeColor(c, 255 - (i / texture.width % 256));
            else
            {
                byte blue = c.b;
                c.b = (byte)((c.g + blue) / 2);
                c.g = blue;
            }
            pixels[i] = c;
        }
        texture.SetPixels32(pixels);
    }

    // Position within each 256px cell, independent of the sprite sheet row.
    // Keep the original coverage, eye detail and specular highlights.
    internal static Color32 JadeColor(Color32 c, int y)
    {
        int blue = c.b;
        int chroma = System.Math.Max(0, blue - c.r);
        float leaf = System.Math.Clamp((124 - y) / 64f, 0f, 1f);
        leaf = leaf * leaf * (3f - 2f * leaf);
        float light = c.g / 255f;
        c.r += (byte)(chroma * leaf * (.24f + .54f * light));
        c.b = (byte)(blue - chroma * (.55f + .33f * leaf - .33f * light));
        c.g = (byte)(blue - chroma * (.27f - .19f * leaf) * (1f - light));
        return c;
    }
}
