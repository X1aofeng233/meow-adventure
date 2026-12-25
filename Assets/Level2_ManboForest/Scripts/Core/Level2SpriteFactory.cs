using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Generates crisp runtime pixel sprites so greybox/demo visuals never show missing textures.
    /// </summary>
    public static class Level2SpriteFactory
    {
        private static Sprite whiteSquare;
        private static Sprite circleSprite;

        public static Sprite GetSquare()
        {
            if (whiteSquare != null) return whiteSquare;
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] cols = new Color[16 * 16];
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool border = x == 0 || x == 15 || y == 0 || y == 15;
                    cols[y * 16 + x] = border ? new Color(0.82f, 0.82f, 0.82f, 1f) : Color.white;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            whiteSquare = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            return whiteSquare;
        }

        public static Sprite GetCircle()
        {
            if (circleSprite != null) return circleSprite;
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float r = size * 0.5f - 1f;
            Vector2 c = new Vector2(size * 0.5f - 0.5f, size * 0.5f - 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d <= r - 1.5f) tex.SetPixel(x, y, Color.white);
                    else if (d <= r) tex.SetPixel(x, y, new Color(0.75f, 0.75f, 0.75f, 1f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circleSprite;
        }
    }
}
