using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace TidyRoom.Editor
{
    // Authoring utility for sprite imports only. No changes to scenes, level
    // definitions or player builds. The checked-in atlas is used in Play Mode.
    public static class RoomItemAtlas
    {
        public const string AtlasPath="Assets/_Project/Art/TidyItems.spriteatlasv2";
        const string Items="Assets/_Project/Art/Items";

        [MenuItem("Tidy Room/Art/Configure item atlas")]
        public static void Configure()
        {
            EditorSettings.spritePackerMode=SpritePackerMode.SpriteAtlasV2;
            if (!System.IO.File.Exists(AtlasPath))
            {
                var asset=new SpriteAtlasAsset();
                asset.Add(new Object[]{AssetDatabase.LoadAssetAtPath<DefaultAsset>(Items)});
                SpriteAtlasAsset.Save(asset,AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath,ImportAssetOptions.ForceSynchronousImport);
            }
            var importer=(SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.includeInBuild=true;
            var pack=importer.packingSettings;
            pack.enableRotation=false;
            pack.enableTightPacking=false;
            pack.padding=4;
            importer.packingSettings=pack;
            var tex=importer.textureSettings;
            tex.filterMode=FilterMode.Bilinear;
            tex.readable=false;
            tex.generateMipMaps=false;
            importer.textureSettings=tex;
            var mobile=importer.GetPlatformSettings("Android");
            mobile.name="Android";
            mobile.overridden=true;
            mobile.maxTextureSize=2048;
            mobile.format=TextureImporterFormat.ETC2_RGBA8;
            mobile.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SetPlatformSettings(mobile);
            importer.SaveAndReimport();
            Debug.Log("[ArtCheck] TidyItems Android atlas imported");
        }

        public static void ConfigureAndTest()
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Requires batch mode");
            Configure();
            RoomFlowCheck.Run();
        }
    }
}
