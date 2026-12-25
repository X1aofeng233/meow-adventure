using UnityEditor;
using UnityEngine;
namespace Meow05.EditorTools
{
    public sealed class StarImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Meow05/StarArt/")) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Sprite;
            t.spriteImportMode=SpriteImportMode.Single;
            t.spritePixelsPerUnit=64;
            t.mipmapEnabled=false;
            t.alphaIsTransparency=true;
            t.wrapMode=TextureWrapMode.Clamp;
            t.filterMode=FilterMode.Point;
            t.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
}
