using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    // These three sheets are used directly, so all their UI and world
    // sprites share textures without making the texture CPU-readable.
    sealed class RoomTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool sheet = assetPath.StartsWith("Assets/_Project/Resources/Tidy/") && assetPath.EndsWith(".png");
            bool painting = assetPath.StartsWith("Assets/_Project/Art/Rooms/") &&
                (assetPath.EndsWith("_polish.png") || assetPath.EndsWith("_restored.png"));
            if (!painting && !sheet) return;
            var importer = (TextureImporter)assetImporter;
            if (painting)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaSource=TextureImporterAlphaSource.None;
                importer.isReadable=false;
                importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.filterMode=FilterMode.Bilinear;
                var platform=importer.GetPlatformTextureSettings("Android");
                platform.overridden=true;
                platform.maxTextureSize=2048;
                platform.format=TextureImporterFormat.ETC2_RGB4;
                platform.compressionQuality=75;
                importer.SetPlatformTextureSettings(platform);
                return;
            }
            bool reward=assetPath.EndsWith("/star_badge.png") || assetPath.EndsWith("/coin_house.png");
            bool hand=reward || assetPath.EndsWith("/TutorialHand.png");
            importer.textureType = hand ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (hand)
            {
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=238;
            }
            importer.npotScale = hand ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = reward ? 256 : 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var mobile = importer.GetPlatformTextureSettings("Android");
            mobile.overridden = true;
            mobile.maxTextureSize = reward ? 256 : 1024;
            mobile.format = TextureImporterFormat.ETC2_RGBA8;
            importer.SetPlatformTextureSettings(mobile);
        }
    }
}
