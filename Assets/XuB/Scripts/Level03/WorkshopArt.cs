using UnityEngine;

namespace CatAdventure.XuB
{
public static class WorkshopArt
{
    public static Sprite Get(string name)
    {
        var sprite = Resources.Load<Sprite>("Level03Art/" + name);
        return sprite != null ? sprite : Resources.Load<Sprite>("XuEnemyArt/" + name);
    }

    public static Sprite[] Frames(string prefix)
    {
        return Frames(prefix, 5);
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
