using UnityEditor;
using UnityEngine;

namespace PitchLegend.Editor
{
    public class ArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("Assets/Resources/Art/") || p.Contains("Assets/Resources/Crests/") || p.Contains("Assets/Resources/Flags/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                bool isSmallBadge = p.Contains("Assets/Resources/Crests/") || p.Contains("Assets/Resources/Flags/");
                importer.maxTextureSize = isSmallBadge ? 256 : 1024;
                importer.textureCompression = isSmallBadge ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            }
            else if (p.Contains("Assets/Resources/Avatar/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (p.Contains("Assets/Resources/UI/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                if (p.EndsWith("card_hairline.png") || p.EndsWith("card_elevated.png") || p.EndsWith("card_focus_cyan.png") || p.EndsWith("btn_secondary.png") || p.EndsWith("btn_primary.png"))
                {
                    importer.spriteBorder = new Vector4(24, 24, 24, 24);
                }
                else if (p.EndsWith("pill_hairline.png"))
                {
                    importer.spriteBorder = new Vector4(30, 30, 30, 30);
                }
                else if (p.EndsWith("game_panel_obsidian.png") || p.EndsWith("game_panel_elevated.png") || p.EndsWith("game_panel_gold.png") || p.EndsWith("game_panel_cyan_focus.png") || p.EndsWith("game_panel_danger.png"))
                {
                    importer.spriteBorder = new Vector4(38, 38, 38, 38);
                }
                else if (p.EndsWith("game_btn_volt.png") || p.EndsWith("game_btn_gold.png") || p.EndsWith("game_btn_steel.png") || p.EndsWith("game_btn_danger.png"))
                {
                    importer.spriteBorder = new Vector4(36, 32, 36, 32);
                }
                else if (p.EndsWith("game_pill_glass.png"))
                {
                    importer.spriteBorder = new Vector4(32, 20, 32, 20);
                }
                else if (p.EndsWith("game_dock_bar.png") || p.EndsWith("game_scorebug_plate.png"))
                {
                    importer.spriteBorder = new Vector4(44, 24, 44, 24);
                }
                else if (p.EndsWith("game_dock_active_pill.png") || p.EndsWith("game_hud_bar.png"))
                {
                    importer.spriteBorder = new Vector4(32, 24, 32, 24);
                }
                else if (p.EndsWith("game_ribbon_banner.png"))
                {
                    importer.spriteBorder = new Vector4(48, 20, 48, 20);
                }
                else if (p.EndsWith("game_progress_track.png") || p.EndsWith("game_progress_fill.png"))
                {
                    importer.spriteBorder = new Vector4(14, 8, 14, 8);
                }
                else if (p.EndsWith("game_rarity_bar.png"))
                {
                    importer.spriteBorder = new Vector4(14, 6, 14, 6);
                }
            }
        }
    }
}
