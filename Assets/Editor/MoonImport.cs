using UnityEditor;
using UnityEngine;

namespace Paws.Editor {
    public sealed class MoonImport : AssetPostprocessor {
        void OnPreprocessTexture(){
            if(!assetPath.EndsWith(".png")||!(assetPath.StartsWith("Assets/Resources/MoonControls/")||
                assetPath.StartsWith("Assets/Resources/MoonHud/")||assetPath.StartsWith("Assets/Resources/MoonStory/")))return;
            var i=(TextureImporter)assetImporter;
            i.textureType=TextureImporterType.Default;
            i.npotScale=TextureImporterNPOTScale.None;
            i.maxTextureSize=4096;
            i.textureCompression=TextureImporterCompression.Uncompressed;
            i.isReadable=false;i.sRGBTexture=true;i.alphaIsTransparency=true;i.mipmapEnabled=false;
            i.filterMode=FilterMode.Bilinear;i.wrapMode=TextureWrapMode.Clamp;
        }
        void OnPreprocessAudio(){
            if(!assetPath.StartsWith("Assets/Resources/MoonScore/"))return;
            var i=(AudioImporter)assetImporter;
            var a=i.defaultSampleSettings;
            a.loadType=AudioClipLoadType.CompressedInMemory;
            a.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            a.compressionFormat=AudioCompressionFormat.Vorbis;
            a.quality=.86f;a.preloadAudioData=true;
            i.defaultSampleSettings=a;
            i.forceToMono=false;i.ambisonic=false;i.loadInBackground=false;
        }
    }
}
