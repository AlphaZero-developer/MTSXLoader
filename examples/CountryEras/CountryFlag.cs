using System.IO;
using UnityEngine;

namespace CountryEras;

internal sealed class CountryFlag : System.IDisposable
{
    internal readonly Sprite Badge, Banner;

    static byte[] Historical(string code)
    {
        string file = "CountryEras." + code + ".png";
        using var stream = typeof(CountryFlag).Assembly.GetManifestResourceStream(file);
        using var reader = new BinaryReader(stream);
        return reader.ReadBytes((int)stream.Length);
    }

    internal CountryFlag(string code, byte[] modern = null)
    {
        string name = modern == null && code.Length == 2 && code != "su" ? code + "-ssr" : code;
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!source.LoadImage(modern ?? Historical(code)))
        {
            Object.Destroy(source);
            throw new InvalidDataException("Country flag: " + name);
        }
        source.wrapMode = TextureWrapMode.Clamp;
        // The SDK dropdown uses a rectangular 4:3 image, the game's own controls a round badge.
        int width = source.height * 4 / 3;
        int left = Centered(code) ? (source.width - width) / 2 : 0;
        var rect = code == "su" ? new Rect(0, source.height - 81, 108, 81) :
            new Rect(left, 0, width, source.height);
        Banner = MakeSprite(name, source, rect);
        const int size = 96;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = Sample(source, code, (2 * x + 1f) / size - 1,
                    (2 * y + 1f) / size - 1);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        Badge = MakeSprite(name, texture, new Rect(0, 0, size, size));
    }

    static bool Centered(string code) =>
        code is "yu-si" or "yu-hr" or "yu-rs-me" or "hr-1990" or "rs-1992" or "me-1993"
            or "de-east";

    static Color Sample(Texture2D source, string code, float x, float y)
    {
        float radius = Mathf.Sqrt(x * x + y * y);
        if (radius > 1) return Color.clear;
        if (radius > .85f)
        {
            float silver = Mathf.Lerp(.83f, .42f, Mathf.InverseLerp(.93f, .98f, radius));
            silver += y * .1f;
            return new Color(silver, silver, silver, Mathf.Clamp01((1 - radius) * 45));
        }
        // Keep the varied positions of the emblems and the lower stripes inside the rim.
        float center = code switch
        {
            "ua" => 88, "kz" => 70, "by" => 55, "tm" => 32, "ge" => 49,
            "tj" or "md" or "am" => 40, _ => 52
        };
        Color color;
        if (source.width == 48)
        {
            float cx = code is "by" or "tm" or "uz" or "rs" ? .36f : .5f;
            color = source.GetPixelBilinear(cx + x * .45f, .5f + y * .58f);
        }
        else if (code == "su")
            color = source.GetPixelBilinear((44 + x * 37) / source.width,
                (92 + y * 37) / source.height);
        else if (code == "yu-ba")
            color = source.GetPixelBilinear(.17f + x * .2f, .74f + y * .4f);
        else if (code == "yu-mk")
            color = source.GetPixelBilinear(.26f + x * .156f, .743f + y * .312f);
        else if (Centered(code) || code == "cs-cz" || code == "cs-sk")
            color = source.GetPixelBilinear(.5f + x * .58f * source.height / source.width,
                .5f + y * .58f);
        else if (code == "cs-flag" || code == "rs-2004")
            color = source.GetPixelBilinear(.36f + x * .4f, .5f + y * .58f);
        else color = source.GetPixelBilinear((center + x * 72) / source.width, .52f + .56f * y);
        float shade = 1 - Mathf.Pow(radius / .85f, 4) * (.44f + y * .23f);
        return new Color(color.r * shade, color.g * shade, color.b * shade, 1);
    }

    static Sprite MakeSprite(string name, Texture2D texture, Rect rect)
    {
        texture.hideFlags = HideFlags.HideAndDontSave;
        var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100, 0,
            SpriteMeshType.FullRect);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    public void Dispose()
    {
        foreach (var sprite in new[] { Badge, Banner })
        {
            if (!sprite) continue;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
    }
}
