using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreLogo;

internal sealed class LogoSet : IDisposable
{
    internal const int Count = 100;
    readonly Sprite[] sprites = new Sprite[Count];
    readonly Texture2D[] textures = new Texture2D[Count];

    internal LogoSet()
    {
        try
        {
            for (int i = 0; i < Count; ++i)
            {
                var name = $"Logos/{i + 1:D3}.png";
                using var input = typeof(LogoSet).Assembly.GetManifestResourceStream(name)
                    ?? throw new InvalidDataException("Missing " + name);
                using var reader = new BinaryReader(input);
                var png = reader.ReadBytes(checked((int)input.Length));
                var texture = textures[i] = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(png) || texture.width != 64 || texture.height != 64)
                    throw new InvalidDataException($"Expected 64 x 64 PNG in {name}.");
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.name = "MoreLogo/" + name;
                var sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.zero);
                sprites[i] = sprite;
                sprite.name = texture.name;
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal void CopyTo(Sprite[] target, int offset) => sprites.CopyTo(target, offset);

    public void Dispose()
    {
        foreach (var sprite in sprites) if (sprite) Object.Destroy(sprite);
        foreach (var texture in textures) if (texture) Object.Destroy(texture);
    }
}
