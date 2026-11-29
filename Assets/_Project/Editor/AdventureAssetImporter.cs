using System.IO;
using UnityEditor;
using UnityEngine;
namespace FitQuest.Editor
{
    public class AdventureAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(!assetPath.Contains("Resources/AdventureArt/"))return;
            var importer=(TextureImporter)assetImporter;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.filterMode=FilterMode.Point;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
            if(assetPath.EndsWith("UiRounded.png"))importer.spriteBorder=new Vector4(14,14,14,14);
        }
        [MenuItem("Tools/FitQuest/Import Adventure Art")]
        public static void Import()
        {
            foreach(string file in Directory.GetFiles("Assets/_Project/Resources/AdventureArt","*.png"))AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceUpdate);
        }
    }
}
