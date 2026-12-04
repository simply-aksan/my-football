# Pitch Legend — Original Offline Football Career Simulator

A 100% original, offline, zero-ad, zero-pay-to-win football player career game built in Unity `2022.3.62f3` for Android.

## Key Features
- **Full Player Career**: Create a 16-year-old player (10 positions, 5 archetypes, 12 nationalities), start in Division 3, train 6 core attributes, manage stamina/morale/coach trust, sign contracts, receive transfer offers, climb the 3-tier football pyramid (Promotion & Relegation), compete in the Continental Champions Cup, win Golden Boots / League MVPs / World Player of the Year, and retire into the Hall of Fame.
- **2D Tactical Pitch + Key Moments**: Watch live 11v11 tactical movement with your highlighted player and make interactive 3-option tactical decisions (Shot, Through Ball, Dribble, Free Kick, Defensive Duel) with transparent stat-based success odds — or use `1x / 2x / 4x / Fast Sim` anytime.
- **Built-In Mod & Sandbox Menu + External JSON Configs**:
  - Toggle `XP Multiplier (0.5x–10x)`, `Salary Multiplier (0.5x–10x)`, `Unlimited Stamina`, `No Injuries`, `Always Starting XI`, `Frequent Transfer Offers`, and `Boost Key Moments (+18%)` directly inside the **MODS** tab.
  - Edit `mod_config.json` or `world_config.json` (club names, colors, ratings, divisions, salaries, nationalities) in your device's persistent data folder and tap **RELOAD EXTERNAL JSON** in-game.
  - Multi-slot saves (`save_slot_1.json` .. `save_slot_3.json`) stored as readable indented JSON.

## Building & Running in Unity `2022.3.62f3`
1. Open Unity Hub and ensure your Unity Personal license is active.
2. Open the project folder `PitchLegend` in Unity `2022.3.62f3`.
3. Use the top menu bar:
   - **PitchLegend → 1. Setup Main Scene & Android Settings**
   - **PitchLegend → Run Headless Simulation Tests**
   - **PitchLegend → 2. Build Debug Android APK** (outputs `Builds/PitchLegend-debug.apk`).
