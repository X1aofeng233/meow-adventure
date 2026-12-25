#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Level1CanMarket
{
    public static class Level1NightMarketArt
    {
        public const string ArtFolder = "Assets/Level1_CanMarket/Resources/Level1Art";

        [MenuItem("Tools/Hajimi/Generate Level 1 Night Market Art")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(ArtFolder)) Directory.CreateDirectory(ArtFolder);

            Save(CreateMarketGround(), "MarketGroundTile.png", 32f);
            Save(CreateFishCrate(), "FishCrate.png", 32f);
            Save(CreateMarketAwning(), "MarketAwning.png", 32f);
            Save(CreateNightBackdrop(), "NightMarketBackdrop.png", 16f);
            Save(CreateLanternString(), "LanternString.png", 32f);
            Save(CreateEmptyCan(), "EmptyCan.png", 32f);
            Save(CreateBossLongNeck(), "BossLongNeck.png", 36f);
            Save(CreateGoldenPaw(), "GoldenPaw.png", 32f);
            Save(CreateGuideCat(), "GuideCat.png", 32f);

            AssetDatabase.Refresh();
            Debug.Log("[Level1] Night Market pixel art generated in " + ArtFolder);
        }

        private static void Save(Texture2D tex, string fileName, float ppu)
        {
            string path = ArtFolder + "/" + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = ppu;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = false;
                var settings=new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }
        }

        private static Color Hex(string hex, float a = 1f)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            c.a = a;
            return c;
        }

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            FillRect(t, 0, 0, w, h, Color.clear);
            return t;
        }

        private static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (x >= 0 && x < t.width && y >= 0 && y < t.height)
                        t.SetPixel(x, y, c);
        }

        private static void FillCircle(Texture2D t, float cx, float cy, float r, Color c)
        {
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= r)
                        t.SetPixel(x, y, c);
        }

        // Cobblestone night-market street (32x32)
        private static Texture2D CreateMarketGround()
        {
            Texture2D t = NewTex(32, 32);
            Color baseCol = Hex("#2d2a3e");
            Color brick1 = Hex("#3f3a54");
            Color brick2 = Hex("#4d4666");
            Color curb = Hex("#736b8c");
            Color warmEdge = Hex("#d99b52");

            FillRect(t, 0, 0, 32, 32, baseCol);
            for (int row = 0; row < 4; row++)
            {
                int y = row * 7;
                int offset = (row % 2) * 8;
                for (int col = 0; col < 3; col++)
                {
                    int x = (col * 16 + offset) % 32;
                    FillRect(t, x, y + 1, 14, 5, (col + row) % 2 == 0 ? brick1 : brick2);
                }
            }
            FillRect(t, 0, 27, 32, 4, curb);
            FillRect(t, 0, 30, 32, 2, warmEdge);
            t.Apply();
            return t;
        }

        // Wooden fish crate (32x32)
        private static Texture2D CreateFishCrate()
        {
            Texture2D t = NewTex(32, 32);
            Color dark = Hex("#4a2d18");
            Color mid = Hex("#8c5830");
            Color light = Hex("#b87a46");
            Color fish = Hex("#93c5fd");

            FillRect(t, 0, 0, 32, 32, dark);
            FillRect(t, 2, 2, 28, 28, mid);
            FillRect(t, 4, 4, 24, 24, light);
            FillRect(t, 2, 14, 28, 3, dark);
            // Tiny fish stencil icon in center
            FillCircle(t, 15, 22, 3.5f, fish);
            FillRect(t, 19, 20, 4, 4, fish);
            t.Apply();
            return t;
        }

        // Red-and-cream striped market awning one-way platform (32x16)
        private static Texture2D CreateMarketAwning()
        {
            Texture2D t = NewTex(32, 16);
            Color red = Hex("#dc2626");
            Color cream = Hex("#fef3c7");
            Color wood = Hex("#5c3a21");

            FillRect(t, 0, 2, 32, 4, wood);
            for (int x = 0; x < 32; x += 8)
            {
                FillRect(t, x, 5, 4, 11, red);
                FillRect(t, x + 4, 5, 4, 11, cream);
            }
            // Scalloped trim
            for (int x = 0; x < 32; x += 4)
            {
                FillRect(t, x, 3, 3, 2, (x / 4) % 2 == 0 ? red : cream);
            }
            t.Apply();
            return t;
        }

        // Cozy twilight night-market backdrop (256x128)
        private static Texture2D CreateNightBackdrop()
        {
            Texture2D t = NewTex(256, 128);
            Color skyTop = Hex("#121329");
            Color skyBot = Hex("#2d2246");
            Color roof1 = Hex("#1b1730");
            Color roof2 = Hex("#241e3d");
            Color winGlow = Hex("#fbbf24");
            Color star = Hex("#fef9c3");

            for (int y = 0; y < 128; y++)
            {
                Color row = Color.Lerp(skyBot, skyTop, y / 127f);
                for (int x = 0; x < 256; x++) t.SetPixel(x, y, row);
            }
            // Stars
            for (int i = 0; i < 28; i++)
            {
                int sx = (i * 47 + 11) % 256;
                int sy = 88 + (i * 19) % 36;
                t.SetPixel(sx, sy, star);
            }
            // Distant market silhouettes & warm windows
            for (int x = 0; x < 256; x += 32)
            {
                int h = 42 + ((x * 7) % 28);
                FillRect(t, x, 0, 30, h, (x / 32) % 2 == 0 ? roof1 : roof2);
                FillRect(t, x + 6, h - 18, 6, 8, winGlow);
                FillRect(t, x + 18, h - 18, 6, 8, winGlow);
            }
            t.Apply();
            return t;
        }

        // Hanging red & gold paper lanterns (64x24)
        private static Texture2D CreateLanternString()
        {
            Texture2D t = NewTex(64, 24);
            Color wire = Hex("#1f2937");
            Color red = Hex("#ef4444");
            Color glow = Hex("#fde047");

            for (int x = 0; x < 64; x++)
            {
                int wy = 20 - Mathf.RoundToInt(Mathf.Sin(x / 64f * Mathf.PI) * 3f);
                t.SetPixel(x, wy, wire);
            }
            int[] lx = { 16, 48 };
            for (int i = 0; i < lx.Length; i++)
            {
                FillCircle(t, lx[i], 10, 6f, red);
                FillCircle(t, lx[i], 10, 3f, glow);
                FillRect(t, lx[i] - 2, 16, 5, 2, wire);
                FillRect(t, lx[i] - 1, 2, 3, 2, glow);
            }
            t.Apply();
            return t;
        }

        // Rolling empty tin can (20x20)
        private static Texture2D CreateEmptyCan()
        {
            Texture2D t = NewTex(20, 20);
            Color rim = Hex("#cbd5e1");
            Color body = Hex("#94a3b8");
            Color label = Hex("#f97316");

            FillCircle(t, 10, 10, 8f, rim);
            FillCircle(t, 10, 10, 6f, body);
            FillRect(t, 6, 7, 8, 6, label);
            t.Apply();
            return t;
        }

        // Level 1 Boss: Long-Neck Cat (64x72)
        private static Texture2D CreateBossLongNeck()
        {
            Texture2D t = NewTex(64, 72);
            Color outline = Hex("#27272a");
            Color fur = Hex("#f59e0b");
            Color cream = Hex("#fef3c7");
            Color scarf = Hex("#dc2626");
            Color eye = Hex("#18181b");

            // Body
            FillCircle(t, 32, 18, 15f, outline);
            FillCircle(t, 32, 18, 13f, fur);
            FillCircle(t, 32, 16, 8f, cream);
            // Red night-market bandana
            FillRect(t, 20, 28, 24, 6, scarf);
            // Signature LONG neck!
            FillRect(t, 25, 32, 14, 22, outline);
            FillRect(t, 27, 32, 10, 22, fur);
            FillRect(t, 29, 34, 6, 18, cream);
            // Head & cat ears
            FillCircle(t, 32, 56, 11f, outline);
            FillCircle(t, 32, 56, 9.5f, fur);
            for (int i = 0; i < 8; i++)
            {
                FillRect(t, 21 + i / 2, 62 + i, 7 - i, 1, outline);
                FillRect(t, 36 + i / 2, 62 + i, 7 - i, 1, outline);
            }
            FillRect(t, 26, 56, 3, 3, eye);
            FillRect(t, 35, 56, 3, 3, eye);
            t.Apply();
            return t;
        }

        // Golden paw-print weak spot indicator (24x24)
        private static Texture2D CreateGoldenPaw()
        {
            Texture2D t = NewTex(24, 24);
            Color gold = Hex("#fde047");
            Color rim = Hex("#ca8a04");

            FillCircle(t, 12, 9, 6f, rim); FillCircle(t, 12, 9, 4.5f, gold);
            FillCircle(t, 6, 16, 2.8f, gold);
            FillCircle(t, 10, 19, 2.8f, gold);
            FillCircle(t, 14, 19, 2.8f, gold);
            FillCircle(t, 18, 16, 2.8f, gold);
            t.Apply();
            return t;
        }

        // Friendly Guide Cat NPC (32x32)
        private static Texture2D CreateGuideCat()
        {
            Texture2D t = NewTex(32, 32);
            Color outline = Hex("#1e293b");
            Color white = Hex("#f8fafc");
            Color scarf = Hex("#38bdf8");
            Color eye = Hex("#0f172a");

            FillCircle(t, 16, 11, 8f, outline); FillCircle(t, 16, 11, 6.5f, white);
            FillRect(t, 10, 16, 12, 3, scarf);
            FillCircle(t, 16, 22, 6.5f, outline); FillCircle(t, 16, 22, 5.2f, white);
            FillRect(t, 11, 26, 3, 4, outline);
            FillRect(t, 18, 26, 3, 4, outline);
            FillRect(t, 13, 22, 2, 2, eye);
            FillRect(t, 17, 22, 2, 2, eye);
            t.Apply();
            return t;
        }
    }
}
#endif
