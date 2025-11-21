using System.Collections.Generic;
using UnityEngine;

public static class ProfileImageCache
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    private const int MaxCacheSize = 30;

    public static bool TryGet(string nickName, out Sprite sprite)
    {
        return cache.TryGetValue(nickName, out sprite);
    }

    public static void Store(string nickName, Sprite sprite)
    {
        if (string.IsNullOrEmpty(nickName) || sprite == null)
            return;

        if (cache.ContainsKey(nickName))
            return;

        // limit size
        if (cache.Count >= MaxCacheSize)
        {
            string firstKey = null;

            foreach (var key in cache.Keys)
            {
                firstKey = key;
                break;
            }

            if (firstKey != null)
            {
                // manually destroy texture to free memory
                Sprite oldSprite = cache[firstKey];
                if (oldSprite != null && oldSprite.texture != null)
                    Object.Destroy(oldSprite.texture);

                Object.Destroy(oldSprite);
                cache.Remove(firstKey);
            }
        }

        cache[nickName] = sprite;
    }

    public static void Clear()
    {
        foreach (var s in cache.Values)
        {
            if (s != null && s.texture != null)
                Object.Destroy(s.texture);
            Object.Destroy(s);
        }
        cache.Clear();
    }
}
