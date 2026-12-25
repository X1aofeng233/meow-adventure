using UnityEngine;
using UnityEditor;
using System.IO;

namespace Level2ManboForest
{
    public class ForestArt : AssetPostprocessor
    {
        const string Folder = "Assets/Level2_ManboForest/Resources/Forest/";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var t = (TextureImporter)assetImporter;
            var n = Path.GetFileNameWithoutExtension(assetPath);
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.alphaIsTransparency = true;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.spritePixelsPerUnit = n.StartsWith("Tile") ? 32 : n == "Vine" || n == "Door" ? 64 :
                n.StartsWith("Hold") || n.StartsWith("Climb") || n.StartsWith("Slide") || n.StartsWith("Leap") ? 128 :
                n.StartsWith("OwlFX") ? 55 : n.StartsWith("Owl") ? 84 : n.StartsWith("N0") ? 78 : 96;
            var s = new TextureImporterSettings();
            t.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            t.SetTextureSettings(s);
        }

        public static Sprite Get(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + key + ".png");
            if (!sprite) throw new InvalidDataException("Missing forest sprite " + key);
            return sprite;
        }

        public static void Skin(XuEnemyAgent a, string id)
        {
            a.customPortrait = Get(id);
            a.customAttack = Frames(id + "A", 5);
            if (id == "E08") a.customSecondary = Frames(id + "B", 5);
            if (id == "E07" || id == "E08") a.customProjectile = Get(id + "Shot");
            a.GetComponentInChildren<SpriteRenderer>().sprite = a.customPortrait;
            PrefabUtility.RecordPrefabInstancePropertyModifications(a);
        }

        public static Sprite[] Frames(string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) frames[i] = Get(prefix + (i+1).ToString("00"));
            return frames;
        }

        public static SpriteRenderer Place(string key, Transform parent, float x, float y, int order, float width=0, float height=0)
        {
            var r = new GameObject(key).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent, false);
            r.transform.localPosition = new Vector3(x,y,0);
            r.sprite = Get(key);
            r.sortingOrder = order;
            if (width > 0) r.transform.localScale = new Vector3(width/r.sprite.bounds.size.x,height/r.sprite.bounds.size.y,1);
            return r;
        }

        public static void Background(Camera camera)
        {
            Place("L02-BG-FAR",camera.transform,0,0,-24,55,18).transform.localPosition += Vector3.forward * 12;
            var mid = Place("L02-BG-MID",camera.transform,0,-1,-23,48,16);
            mid.color = new Color(.67f,.77f,.8f,.88f);
            mid.transform.localPosition += Vector3.forward * 11;
            mid.gameObject.AddComponent<ForestParallax>();
        }

        public static void Surface(GameObject obj, float width, float height, bool thin)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(width / (thin ? .8f : 1f)));
            float step = width/count;
            for (int i=0;i<count;i++)
            {
                int tile=(thin?11:1)+(i==0?0:i==count-1?2:1);
                Place("Tile"+tile.ToString("00"),obj.transform,(i+.5f)*step-width/2,thin?-.13f:0,1,step+.006f,thin?.82f:height);
            }
            if (!thin && width>3)
            {
                Place("L02-DEC2",obj.transform,-width/2+.68f,height/2+.36f,-1,1.4f,1.4f);
                Place("L02-DEC3",obj.transform,width/2-.55f,height/2+.25f,-1,1.1f,1.1f);
            }
        }
    }
}
