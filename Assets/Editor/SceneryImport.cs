using UnityEditor;

namespace Paws.Editor {
    public sealed class SceneryImport : AssetPostprocessor {
        // Only full-resolution painted skies are sampled smoothly. Keep the
        // original point sampling for gameplay pixels and light masks.
        static bool PaintedSky(string path) {
            switch (path) {
                case "Assets/Resources/Scenery/Market/SoftPanorama.png":
                case "Assets/Resources/Scenery/Market/SoftCourt.png":
                case "Assets/Resources/Scenery/Forest/SoftGrove.png":
                case "Assets/Resources/Scenery/Forest/SoftPool.png":
                case "Assets/Resources/Scenery/Works/Horizon.png":
                case "Assets/Resources/Scenery/Works/Hall.png":
                case "Assets/Resources/Scenery/Neon/Sky.png":
                case "Assets/Resources/Scenery/Neon/Station.png":
                case "Assets/Resources/Scenery/Orbit/Harbor.png":
                case "Assets/Resources/Scenery/Orbit/Cabin0.png":
                case "Assets/Resources/Scenery/Orbit/Cabin1.png":
                case "Assets/Resources/Scenery/Orbit/Cabin2.png":
                case "Assets/Resources/Scenery/Orbit/Cabin3.png":
                case "Assets/Resources/Scenery/Orbit/Cabin4.png":
                case "Assets/Resources/Scenery/Orbit/CabinLit.png":
                    return true;
                default: return false;
            }
        }
        void OnPreprocessTexture() {
            if (!assetPath.EndsWith(".png")) return;
            bool entrance=assetPath.StartsWith("Assets/Resources/Entrance/");
            if (!entrance&&!assetPath.StartsWith("Assets/Resources/Scenery/")) return;
            var i=(TextureImporter)assetImporter;
            i.textureType=TextureImporterType.Default;
            i.maxTextureSize=8192;
            i.npotScale=TextureImporterNPOTScale.None;
            i.textureCompression=TextureImporterCompression.Uncompressed;
            i.isReadable=false;
            i.sRGBTexture=true;
            i.alphaIsTransparency=true;
            i.mipmapEnabled=false;
            bool smooth=PaintedSky(assetPath)||(entrance&&!assetPath.Contains("/FX/"));
            i.filterMode=smooth?UnityEngine.FilterMode.Bilinear:UnityEngine.FilterMode.Point;
            i.wrapMode=UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
