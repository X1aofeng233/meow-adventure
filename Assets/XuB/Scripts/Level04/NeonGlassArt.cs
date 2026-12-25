using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Sprite & sequence loader for Level 4 v1.5 Neon Glass (霓彩玻璃) terrain, traps, B04 telegraphs, S04 token, and ending illustrations.
/// </summary>
public static class NeonGlassArt
{
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        Sprite sp;
        if (Cache.TryGetValue(key, out sp) && sp != null) return sp;
        sp = Resources.Load<Sprite>("Level04V15Art/" + key);
        if (sp != null) Cache[key] = sp;
        return sp;
    }

    public static Sprite[] Frames(string prefix, int count)
    {
        Sprite[] arr = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            arr[i] = Get(prefix + (i + 1).ToString("00"));
        }
        return arr;
    }
}
}
