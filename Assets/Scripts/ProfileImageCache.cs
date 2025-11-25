using System.Collections.Generic;
using UnityEngine;

public static class ProfileImageCache
{
    private static readonly Dictionary<string, byte[]> cache = new();
    private const int MaxCacheSize = 200;

    public static bool TryGetSprite(string uniqueID, out Sprite sprite)
    {

        sprite = null;
        if (!cache.TryGetValue(uniqueID, out byte[] bytes))
        {
            return false;
        }

        if (bytes == null || bytes.Length < 50)
        {
            return false;
        }


        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(bytes);

        sprite = Sprite.Create(tex,
            new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f));

        return true;
    }

    public static void Store(string uniqueID, Sprite sprite)
    {

        if (string.IsNullOrEmpty(uniqueID))
        {
            return;
        }
        if (sprite == null || sprite.texture == null)
        {
            return;
        }
        byte[] data = sprite.texture.EncodeToPNG();

        if (data == null || data.Length < 50)
        {
            return;
        }
        cache[uniqueID] = data;
    }


    public static void Clear()
    {
        cache.Clear();
    }
}
