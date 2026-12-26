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
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (c.a == 0) continue;
            // Preserve luminance detail in the eyes and white reflections.
            int excess = Mathf.Max(0, c.b - c.r);
            if (storm)
                c.r = (byte)(c.r + excess * 53 / 100);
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
}
