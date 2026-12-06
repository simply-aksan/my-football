# Modding & Custom Club Logos Guide

Pitch Legend supports runtime configuration overrides and custom club crests without recompiling the game.

## 1. Sandbox Settings (`mod_config.json`)

You can edit settings in-game from the **MODS** tab (gear icon in the top-right HUD) or directly modify `mod_config.json` in `Application.persistentDataPath` (default template lives at `PitchLegend/Assets/StreamingAssets/mod_config.json`):

```json
{
  "xpMultiplier": 1.0,
  "salaryMultiplier": 1.0,
  "unlimitedStamina": false,
  "noInjuries": false,
  "alwaysStarter": false,
  "easyTransferOffers": false,
  "boostKeyMomentOdds": false,
  "freeShopItems": false,
  "forceWorldCupThisSeason": false,
  "fastSimSpeed": 1
}
```

## 2. Customizing Clubs, Divisions & Nationalities (`world_config.json`)

`PitchLegend/Assets/StreamingAssets/world_config.json` defines the 12 nationalities, 3 divisions (`tier` 1–3), and 30 clubs (`id`, `name`, `shortName`, `divisionTier`, `rating`, `facilities`, `primaryColor`, `secondaryColor`).

After editing `world_config.json` in your device's persistent data folder, tap **RELOAD EXTERNAL JSON** in the **MODS** tab to apply changes.

## 3. Custom Club Logos (`Crests/*.png`)

Drop transparent PNGs (recommended `256×256`) into either:
- `PitchLegend/Assets/StreamingAssets/Crests/` (for desktop/editor builds)
- `<persistentDataPath>/Crests/` (on Android/Windows runtime)

Use the exact club IDs documented in [`PitchLegend/Assets/StreamingAssets/Crests/LOGOS_GUIDE.txt`](../PitchLegend/Assets/StreamingAssets/Crests/LOGOS_GUIDE.txt) (e.g., `c_real_madrid.png`, `c_persib.png`).
