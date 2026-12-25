using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Runtime & Editor helper for loading crisp sprites and Chinese UI fonts in Level 4.
/// </summary>
public static class Level04ArtLibrary
{
    private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
    private static Sprite whiteSquareSprite;
    private static Sprite circleSprite;
    private static Font cachedChineseFont;

    public static Sprite LoadSprite(string relativePathUnderLevel04Art)
    {
        if (string.IsNullOrEmpty(relativePathUnderLevel04Art)) return GetWhiteSquare();
        string clean = relativePathUnderLevel04Art.Replace('\\', '/');
        if (clean.EndsWith(".png")) clean = clean.Substring(0, clean.Length - 4);
        string fullKey = "Level04Art/" + clean;

        Sprite cached;
        if (SpriteCache.TryGetValue(fullKey, out cached) && cached != null) return cached;

        Sprite loaded = Resources.Load<Sprite>(fullKey);
        if (loaded == null) loaded = Resources.Load<Sprite>("XuEnemyArt/" + clean);
        if (loaded == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(fullKey);
            if (tex != null)
            {
                loaded = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }
        if (loaded != null) SpriteCache[fullKey] = loaded;
        return loaded != null ? loaded : GetWhiteSquare();
    }

    public static Sprite[] LoadSequentialFrames(string folderUnderLevel04Art, string[] frameNames)
    {
        List<Sprite> list = new List<Sprite>();
        foreach (string f in frameNames)
        {
            Sprite sp = LoadSprite(folderUnderLevel04Art + "/" + f);
            if (sp != null) list.Add(sp);
        }
        return list.ToArray();
    }

    public static Sprite GetWhiteSquare()
    {
        if (whiteSquareSprite != null) return whiteSquareSprite;
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = new Color[256];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        whiteSquareSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        return whiteSquareSprite;
    }

    public static Sprite GetRingOrDiscSprite(bool ringOnly)
    {
        if (!ringOnly && circleSprite != null) return circleSprite;
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float center = (size - 1) * 0.5f;
        float maxR = size * 0.48f;
        float minR = ringOnly ? size * 0.38f : 0f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (d <= maxR && d >= minR)
                {
                    float alpha = ringOnly ? 0.9f : Mathf.Clamp01(1f - (d / maxR) * 0.35f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        if (!ringOnly) circleSprite = s;
        return s;
    }

    public static Font GetUIFont()
    {
        if (cachedChineseFont != null) return cachedChineseFont;
        string[] fontCandidates = { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "DengXian", "Arial" };
        cachedChineseFont = Font.CreateDynamicFontFromOSFont(fontCandidates, 18);
        if (cachedChineseFont == null)
        {
            cachedChineseFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        return cachedChineseFont;
    }
}
}
