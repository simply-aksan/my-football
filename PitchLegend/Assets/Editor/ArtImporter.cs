using UnityEditor;
using UnityEngine;

namespace PitchLegend.Editor
{
    public class ArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("Assets/Resources/Art/") || p.Contains("Assets/Resources/Crests/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = p.Contains("Assets/Resources/Crests/") ? 256 : 1024;
                importer.textureCompression = p.Contains("Assets/Resources/Crests/") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            }
            else if (p.Contains("Assets/Resources/UI/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                if (p.EndsWith("card_hairline.png") || p.EndsWith("card_elevated.png") || p.EndsWith("btn_secondary.png") || p.EndsWith("btn_primary.png"))
                {
                    importer.spriteBorder = new Vector4(24, 24, 24, 24);
                }
                else if (p.EndsWith("pill_hairline.png"))
                {
                    importer.spriteBorder = new Vector4(30, 30, 30, 30);
                }
            }
        }
    }
}
