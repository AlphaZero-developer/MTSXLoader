using System.IO;
using UnityEngine;

namespace Mgs.Host;

internal static class FlagBadge
{
    const int Size = 64;
    const float Inner = .855f;

    internal static Sprite Create(string code, byte[] png)
    {
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var pixels = new Color32[Size * Size];
        try
        {
            if (!source.LoadImage(png)) throw new InvalidDataException(code);
            source.wrapMode = TextureWrapMode.Clamp;
            // Keep hoist-side emblems inside the circle.
            float center = code switch
            {
                "by" or "tm" or "uz" or "rs" or "pt" or "sk" or "si" or "es" or "md"
                    or "ax" or "fi" or "is" or "fo" or "no" or "se" or "dk" => .39f,
                "as" or "zm" => .61f,
                "ai" or "bm" or "ck" or "fk" or "ky" or "ms" or "nu" or "pn" or "sh"
                    or "tc" or "vg" or "tv" or "fj" or "au" or "nz" or "us" => .43f,
                _ => .5f
            };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = Sample(source, center,
                        (2 * x + 1f) / Size - 1, (2 * y + 1f) / Size - 1);
        }
        finally { Object.Destroy(source); }

        var atlas = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        atlas.SetPixels32(pixels);
        atlas.Apply(true, true);
        var badge = Sprite.Create(atlas, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f),
            100, 0, SpriteMeshType.FullRect);
        badge.name = code;
        badge.hideFlags = HideFlags.HideAndDontSave;
        return badge;
    }

    static Color Sample(Texture2D source, float center, float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        if (r >= 1) return Color.clear;
        if (r > Inner)
        {
            float silver = Mathf.Lerp(.86f, .21f, Mathf.InverseLerp(.92f, .98f, r)) + y * .1f;
            return new Color(silver, silver, silver, Mathf.Clamp01((1 - r) * Size / 2));
        }
        var color = source.GetPixelBilinear(center + x * .44f, .5f + y * .58f);
        float edge = r / Inner;
        float shade = 1 - edge * edge * edge * edge * (.5f + y * .24f);
        return new Color(color.r * shade, color.g * shade, color.b * shade, 1);
    }
}
