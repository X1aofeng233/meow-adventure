using UnityEngine;
using UnityEditor;
using System.IO;

namespace Level1CanMarket
{
    public class MarketSprites : AssetPostprocessor
    {
        const string Root = "Assets/Level1_CanMarket/Resources/Market/";
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith(Root)) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Sprite;
            t.spriteImportMode=SpriteImportMode.Single;
            t.filterMode=FilterMode.Point;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.mipmapEnabled=false;
            string n=Path.GetFileNameWithoutExtension(assetPath);
            t.spritePixelsPerUnit=n.StartsWith("FX")?70:n.StartsWith("E")?96:80;
        }
        public static Sprite Get(string key)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+key+".png");
            if(!sprite) throw new InvalidDataException(key);
            return sprite;
        }
        public static Sprite[] Attack(string key)
        {
            var frames=new Sprite[5];
            for(int i=0;i<5;i++)frames[i]=Get(key+"0"+(i+1));
            return frames;
        }
        public static void Backdrop(Camera cam)
        {
            foreach(string key in new[]{"L01-BG-FAR","L01-BG-MID"})
            {
                var r=new GameObject(key).AddComponent<SpriteRenderer>();
                r.transform.SetParent(cam.transform,false);
                r.transform.localPosition=Vector3.forward*12;
                r.sprite=Get(key);
                r.sortingOrder=key.EndsWith("MID")?-18:-19;
                r.transform.localScale=Vector3.one*(12/r.sprite.bounds.size.y);
                r.color=new Color(.74f,.75f,.85f);
            }
        }
    }
}