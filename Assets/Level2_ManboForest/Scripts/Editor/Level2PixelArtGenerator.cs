#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Level2ManboForest
{
    public static class Level2PixelArtGenerator
    {
        public const string ArtFolder = "Assets/Level2_ManboForest/Resources/Level2Art";

        [MenuItem("Tools/Hajimi/Generate Level 2 Pixel Art")]
        public static void GenerateAll()
        {
            if (!Directory.Exists(ArtFolder)) Directory.CreateDirectory(ArtFolder);

            var crate = NewTex(32,32);
            for (int x=0;x<32;x++) for(int y=0;y<32;y++)
            {
                int edge = Mathf.Min(x,y,31-x,31-y);
                int cross = Mathf.Min(Mathf.Abs(x-y),Mathf.Abs(x+y-31));
                crate.SetPixel(x,y,Hex(edge==0 || edge==4 ? "#382027" :
                    edge<4 ? (edge==3 ? "#a56135" : "#efb45b") :
                    cross<2 ? "#ffd079" : cross==2 || x%6==0 ? "#653621" : "#b4743a"));
            }
            foreach(int x in new[]{2,28}) foreach(int y in new[]{2,28}) FillRect(crate,x,y,2,2,Hex("#403136"));
            crate.Apply();
            SaveSprite(crate, "PushCrate.png", 32f);
            SaveSprite(CreateGroundTile(), "ForestGroundTile.png", 32f);
            SaveSprite(CreateOneWayBridge(), "ForestOneWayBridge.png", 32f);
            SaveSprite(CreateBarkWall(), "ForestBarkWall.png", 32f);
            SaveSprite(CreateTrunkBg(), "ForestTrunkBg.png", 32f);
            SaveSprite(CreateVineTile(), "ForestVineTile.png", 32f);
            SaveSprite(CreateCanopyTile(), "ForestCanopyTile.png", 32f);
            SaveSprite(CreateBush(), "ForestBush.png", 32f);
            SaveSprite(CreateCatEarDoor(), "CatEarExitDoor.png", 32f);
            SaveSprite(CreateCheckpointFlag(), "CheckpointFlag.png", 32f);
            SaveSprite(CreateThornsHazard(), "ThornsHazard.png", 32f);
            SaveSprite(CreateBossLaoWu(), "BossLaoWu.png", 40f);
            SaveSprite(CreateBombMinion(), "BombMinion.png", 32f);
            SaveSprite(CreateJungleBomb(), "JungleBomb.png", 32f);
            SaveSprite(CreateForestBackdrop(), "ForestBackdrop.png", 16f);

            AssetDatabase.Refresh();
            Debug.Log("[Level2] All pixel art sprites generated in " + ArtFolder);
        }

        private static void SaveSprite(Texture2D tex, string fileName, float ppu)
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
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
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

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            FillRect(t, 0, 0, w, h, Color.clear);
            return t;
        }

        // 1. Mossy forest ground (32x32)
        private static Texture2D CreateGroundTile()
        {
            Texture2D t = NewTex(32, 32);
            Color dirtDark = Hex("#3b281d");
            Color dirtMid = Hex("#523929");
            Color dirtLight = Hex("#6b4c37");
            Color grassDeep = Hex("#1f5c30");
            Color grassMid = Hex("#358f43");
            Color grassTop = Hex("#65c456");

            FillRect(t, 0, 0, 32, 24, dirtMid);
            FillRect(t, 0, 0, 32, 4, dirtDark);
            // Pebbles & soil grain
            for (int i = 0; i < 24; i++)
            {
                int px = (i * 13 + 3) % 30;
                int py = (i * 7 + 5) % 20;
                FillRect(t, px, py, 2, 2, (i % 2 == 0) ? dirtDark : dirtLight);
            }
            // Grass turf cap
            FillRect(t, 0, 23, 32, 5, grassDeep);
            FillRect(t, 0, 26, 32, 4, grassMid);
            FillRect(t, 0, 29, 32, 3, grassTop);
            // Hanging moss drips
            int[] drips = { 2, 7, 13, 19, 25, 29 };
            for (int i = 0; i < drips.Length; i++)
            {
                int len = 2 + (i % 3);
                FillRect(t, drips[i], 23 - len, 2, len, grassDeep);
                FillRect(t, drips[i], 24 - len / 2, 1, 2, grassMid);
            }
            t.Apply();
            return t;
        }

        // 2. Thin one-way branch bridge (32x16)
        private static Texture2D CreateOneWayBridge()
        {
            Texture2D t = NewTex(32, 16);
            Color woodDark = Hex("#472e1e");
            Color woodMid = Hex("#7a5133");
            Color woodHi = Hex("#a37048");
            Color moss = Hex("#57b84b");

            FillRect(t, 0, 4, 32, 10, woodMid);
            FillRect(t, 0, 4, 32, 2, woodDark);
            FillRect(t, 0, 12, 32, 2, woodHi);
            // Plank dividers
            FillRect(t, 10, 4, 2, 10, woodDark);
            FillRect(t, 22, 4, 2, 10, woodDark);
            // Moss tufts on top
            FillRect(t, 2, 13, 6, 3, moss);
            FillRect(t, 15, 13, 5, 3, moss);
            FillRect(t, 26, 13, 4, 3, moss);
            t.Apply();
            return t;
        }

        // 3. Ancient bark wall / stump (32x32)
        private static Texture2D CreateBarkWall()
        {
            Texture2D t = NewTex(32, 32);
            Color barkDark = Hex("#2d1f17");
            Color barkMid = Hex("#4a3426");
            Color barkHi = Hex("#694a36");
            Color moss = Hex("#3f8c3d");

            FillRect(t, 0, 0, 32, 32, barkMid);
            for (int x = 0; x < 32; x += 6)
            {
                FillRect(t, x, 0, 2, 32, barkDark);
                FillRect(t, x + 2, 2, 1, 28, barkHi);
            }
            FillRect(t, 0, 29, 32, 3, moss);
            FillRect(t, 0, 0, 32, 2, barkDark);
            t.Apply();
            return t;
        }

        // 4. Background trunk silhouette (32x32)
        private static Texture2D CreateTrunkBg()
        {
            Texture2D t = NewTex(32, 32);
            Color c1 = Hex("#1d2b22", 0.85f);
            Color c2 = Hex("#26382c", 0.85f);
            FillRect(t, 0, 0, 32, 32, c1);
            FillRect(t, 5, 0, 4, 32, c2);
            FillRect(t, 18, 0, 6, 32, c2);
            t.Apply();
            return t;
        }

        // 5. Climbable forest vine with leaves (16x32)
        private static Texture2D CreateVineTile()
        {
            Texture2D t = NewTex(16, 32);
            Color stemDark = Hex("#14532d");
            Color stemMid = Hex("#22a34a");
            Color leafLight = Hex("#6ee768");

            for (int y = 0; y < 32; y++)
            {
                int cx = 7 + Mathf.RoundToInt(Mathf.Sin(y * 0.35f) * 1.3f);
                FillRect(t, cx - 1, y, 3, 1, stemDark);
                FillRect(t, cx, y, 2, 1, stemMid);
            }
            // Leaves alternating left & right
            FillRect(t, 2, 6, 5, 3, stemMid); FillRect(t, 3, 7, 3, 2, leafLight);
            FillRect(t, 9, 14, 5, 3, stemMid); FillRect(t, 10, 15, 3, 2, leafLight);
            FillRect(t, 2, 23, 5, 3, stemMid); FillRect(t, 3, 24, 3, 2, leafLight);
            t.Apply();
            return t;
        }

        // 6. Overhead canopy foliage (64x32)
        private static Texture2D CreateCanopyTile()
        {
            Texture2D t = NewTex(64, 32);
            Color deep = Hex("#0f3d21");
            Color mid = Hex("#1e6b36");
            Color hi = Hex("#3da34d");

            FillRect(t, 0, 12, 64, 20, deep);
            for (int i = 0; i < 6; i++)
            {
                FillCircle(t, 6 + i * 11, 14 + (i % 2) * 3, 9f, deep);
                FillCircle(t, 8 + i * 11, 18 + (i % 2) * 2, 7f, mid);
                FillCircle(t, 10 + i * 11, 22, 4.5f, hi);
            }
            t.Apply();
            return t;
        }

        // 7. Boss arena bush (48x32)
        private static Texture2D CreateBush()
        {
            Texture2D t = NewTex(48, 32);
            Color deep = Hex("#14532d");
            Color mid = Hex("#238644");
            Color hi = Hex("#52c461");

            FillCircle(t, 14, 12, 11f, deep);
            FillCircle(t, 24, 15, 13f, deep);
            FillCircle(t, 34, 12, 11f, deep);
            FillCircle(t, 15, 14, 8.5f, mid);
            FillCircle(t, 24, 17, 10f, mid);
            FillCircle(t, 33, 14, 8.5f, mid);
            FillCircle(t, 21, 21, 5f, hi);
            FillCircle(t, 30, 18, 4f, hi);
            t.Apply();
            return t;
        }

        // 8. Cat-ear Exit Door (48x64)
        private static Texture2D CreateCatEarDoor()
        {
            Texture2D t = NewTex(48, 64);
            Color stone = Hex("#475569");
            Color stoneHi = Hex("#94a3b8");
            Color moss = Hex("#4ade80");
            Color portal = Hex("#a855f7");
            Color portalCore = Hex("#f3e8ff");

            // Arch pillars
            FillRect(t, 4, 0, 40, 48, stone);
            FillRect(t, 6, 2, 36, 44, stoneHi);
            // Cat ears on top!
            for (int i = 0; i < 14; i++)
            {
                FillRect(t, 5 + i / 2, 48 + i, 14 - i, 1, stone);
                FillRect(t, 29 + i / 2, 48 + i, 14 - i, 1, stone);
            }
            // Glowing portal opening
            FillRect(t, 12, 0, 24, 38, portal);
            FillRect(t, 16, 4, 16, 30, portalCore);
            // Moss accents
            FillRect(t, 6, 44, 12, 4, moss);
            FillRect(t, 30, 44, 12, 4, moss);
            t.Apply();
            return t;
        }

        // 9. Checkpoint totem flag (24x40)
        private static Texture2D CreateCheckpointFlag()
        {
            Texture2D t = NewTex(24, 40);
            Color pole = Hex("#78350f");
            Color banner = Hex("#facc15");
            Color gem = Hex("#4ade80");
            FillRect(t, 10, 0, 4, 36, pole);
            FillRect(t, 14, 22, 9, 12, banner);
            FillCircle(t, 12, 36, 3.5f, gem);
            t.Apply();
            return t;
        }

        // 10. Thorns hazard (32x16)
        private static Texture2D CreateThornsHazard()
        {
            Texture2D t = NewTex(32, 16);
            Color dark = Hex("#4c0519");
            Color red = Hex("#e11d48");
            Color tip = Hex("#fda4af");
            FillRect(t, 0, 0, 32, 4, dark);
            for (int x = 0; x < 32; x += 8)
            {
                for (int y = 0; y < 12; y++)
                {
                    int w = Mathf.Max(1, 8 - y * 2 / 3);
                    FillRect(t, x + (8 - w) / 2, 3 + y, w, 1, y > 8 ? tip : red);
                }
            }
            t.Apply();
            return t;
        }

        // 11. Boss LaoWu Cat (64x64)
        private static Texture2D CreateBossLaoWu()
        {
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#1e1b4b");
            Color fur = Hex("#6d28d9");
            Color mane = Hex("#f59e0b");
            Color belly = Hex("#e9d5ff");
            Color eye = Hex("#fde047");
            Color scar = Hex("#ef4444");

            // Body & mane
            FillCircle(t, 32, 26, 20f, outline);
            FillCircle(t, 32, 26, 18f, fur);
            FillCircle(t, 32, 23, 11f, belly);
            // Golden leafy mane spikes
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                FillCircle(t, 32 + Mathf.Cos(ang) * 16f, 38 + Mathf.Sin(ang) * 11f, 6.5f, mane);
            }
            // Head
            FillCircle(t, 32, 42, 13f, outline);
            FillCircle(t, 32, 42, 11.5f, fur);
            // Pointed cat ears
            for (int i = 0; i < 10; i++)
            {
                FillRect(t, 18 + i / 2, 50 + i, 9 - i, 1, outline);
                FillRect(t, 37 + i / 2, 50 + i, 9 - i, 1, outline);
            }
            // Fierce glowing eyes & forehead mark
            FillRect(t, 24, 42, 5, 3, eye);
            FillRect(t, 35, 42, 5, 3, eye);
            FillRect(t, 31, 46, 2, 5, scar);
            // Big paws
            FillCircle(t, 16, 12, 6f, outline); FillCircle(t, 16, 12, 4.5f, mane);
            FillCircle(t, 48, 12, 6f, outline); FillCircle(t, 48, 12, 4.5f, mane);
            t.Apply();
            return t;
        }

        // 12. Bomb Minion (32x32)
        private static Texture2D CreateBombMinion()
        {
            Texture2D t = NewTex(32, 32);
            Color dark = Hex("#451a03");
            Color body = Hex("#f59e0b");
            Color hat = Hex("#15803d");
            Color eye = Hex("#fef08a");

            FillCircle(t, 16, 13, 10f, dark);
            FillCircle(t, 16, 13, 8.5f, body);
            // Leaf cap
            FillRect(t, 7, 21, 18, 5, hat);
            FillRect(t, 11, 26, 10, 3, hat);
            // Eyes
            FillRect(t, 11, 14, 3, 3, dark); FillRect(t, 12, 15, 1, 1, eye);
            FillRect(t, 18, 14, 3, 3, dark); FillRect(t, 19, 15, 1, 1, eye);
            t.Apply();
            return t;
        }

        // 13. Jungle Bomb (24x24)
        private static Texture2D CreateJungleBomb()
        {
            Texture2D t = NewTex(24, 24);
            Color shell = Hex("#1e293b");
            Color hi = Hex("#64748b");
            Color cap = Hex("#cbd5e1");
            Color spark = Hex("#f97316");
            Color sparkCore = Hex("#fef08a");

            FillCircle(t, 12, 10, 8.5f, shell);
            FillCircle(t, 9, 12, 3f, hi);
            FillRect(t, 9, 18, 6, 3, cap);
            FillRect(t, 11, 20, 3, 2, spark);
            FillRect(t, 13, 21, 2, 2, sparkCore);
            t.Apply();
            return t;
        }

        // 14. Layered Manbo Forest Backdrop (256x128)
        private static Texture2D CreateForestBackdrop()
        {
            Texture2D t = NewTex(256, 128);
            Color skyTop = Hex("#0f2922");
            Color skyBot = Hex("#1f4d3a");
            Color farTree = Hex("#16382b");
            Color midTree = Hex("#102e23");
            Color beam = Hex("#86efac", 0.08f);

            for (int y = 0; y < 128; y++)
            {
                Color row = Color.Lerp(skyBot, skyTop, y / 127f);
                for (int x = 0; x < 256; x++) t.SetPixel(x, y, row);
            }
            // Distant silhouettes
            for (int x = 8; x < 256; x += 28)
            {
                FillRect(t, x, 0, 10, 115, farTree);
                FillCircle(t, x + 5, 110, 18f, farTree);
            }
            // Midground trees
            for (int x = 20; x < 256; x += 48)
            {
                FillRect(t, x, 0, 16, 124, midTree);
                FillCircle(t, x + 8, 118, 22f, midTree);
            }
            // Diagonal sunbeams
            for (int y = 0; y < 128; y++)
            {
                for (int b = 0; b < 3; b++)
                {
                    int bx = 30 + b * 85 + (128 - y) / 3;
                    for (int dx = 0; dx < 14; dx++)
                    {
                        int px = (bx + dx) % 256;
                        Color baseC = t.GetPixel(px, y);
                        t.SetPixel(px, y, Color.Lerp(baseC, beam, 0.25f));
                    }
                }
            }
            t.Apply();
            return t;
        }
    }
}
#endif
