using UnityEditor;
using UnityEngine;

namespace PitchLegend.Editor
{
    public class ArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("Assets/AppIcons/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (p.Contains("Assets/Resources/Art/") || p.Contains("Assets/Resources/Crests/") || p.Contains("Assets/Resources/Flags/"))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;

                bool isSmallBadge = p.Contains("Assets/Resources/Crests/") || p.Contains("Assets/Resources/Flags/");
                bool is2KBackdrop = p.Contains("/bg_") || p.Contains("/evt_") || p.Contains("/km_") || p.Contains("/pitch_stadium_2d");

                if (isSmallBadge)
                {
                    importer.maxTextureSize = 512;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                }
                else if (is2KBackdrop)
                {
                    importer.maxTextureSize = 2048;
                    importer.compressionQuality = 100;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;

                    TextureImporterPlatformSettings android2K = importer.GetPlatformTextureSettings("Android");
                    android2K.overridden = true;
                    android2K.maxTextureSize = 2048;
                    android2K.format = TextureImporterFormat.ASTC_6x6;
                    android2K.compressionQuality = 100;
                    importer.SetPlatformTextureSettings(android2K);
                }
                else
                {
                    importer.maxTextureSize = 1024;
                    importer.compressionQuality = 100;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;

                    TextureImporterPlatformSettings androidArt = importer.GetPlatformTextureSettings("Android");
                    androidArt.overridden = true;
                    androidArt.maxTextureSize = 1024;
                    androidArt.format = TextureImporterFormat.ASTC_4x4;
                    androidArt.compressionQuality = 100;
                    importer.SetPlatformTextureSettings(androidArt);
                }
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
                importer.anisoLevel = 2;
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
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;

                // 2K Retina 2x 9-Slice Sprites (spritePixelsPerUnit = 200 keeps logical corner sizes identical at 2x sharpness!)
                if (p.EndsWith("card_hairline.png") || p.EndsWith("card_elevated.png") || p.EndsWith("card_focus_cyan.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(48, 48, 48, 48);
                }
                else if (p.EndsWith("pill_hairline.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(60, 60, 60, 60);
                }
                else if (p.EndsWith("game_panel_obsidian.png") || p.EndsWith("game_panel_elevated.png") || p.EndsWith("game_panel_gold.png") || p.EndsWith("game_panel_cyan_focus.png") || p.EndsWith("game_panel_danger.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(76, 76, 76, 76);
                }
                else if (p.EndsWith("game_btn_volt.png") || p.EndsWith("game_btn_gold.png") || p.EndsWith("game_btn_steel.png") || p.EndsWith("game_btn_danger.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(72, 64, 72, 64);
                }
                else if (p.EndsWith("game_pill_glass.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(64, 40, 64, 40);
                }
                else if (p.EndsWith("game_dock_bar.png") || p.EndsWith("game_scorebug_plate.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(88, 48, 88, 48);
                }
                else if (p.EndsWith("game_dock_active_pill.png") || p.EndsWith("game_hud_bar.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(64, 48, 64, 48);
                }
                else if (p.EndsWith("game_ribbon_banner.png"))
                {
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = new Vector4(96, 40, 96, 40);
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
