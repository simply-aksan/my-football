# Pitch Legend (Unity `2022.3.62f3` Project)

This directory contains the Unity project for **Pitch Legend**. For the full repository overview, architecture, and modding guides, see the root [README.md](../README.md), [ARCHITECTURE.md](../docs/ARCHITECTURE.md), and [MODDING.md](../docs/MODDING.md).

## Unity Editor Menu Actions

Open `PitchLegend` in **Unity `2022.3.62f3`** and use the **PitchLegend** top menu:

1. **PitchLegend → 1. Setup Main Scene & Project Settings**
   Rebuilds `Assets/Scenes/Main.unity` and configures Android & Windows 9:16 portrait preview settings.
2. **PitchLegend → 2. Build Windows 9:16 Mobile Preview (.exe)**
   Builds a desktop portrait preview to `Builds/WinPreview/PitchLegend-Preview.exe`.
3. **PitchLegend → 3. Build Debug Android APK**
   Builds a development Android APK to `Builds/PitchLegend-v3.0-m1-debug.apk`.
4. **PitchLegend → Run Headless Simulation Tests (v3.0 M1)**
   Executes `PitchLegend.Editor.PitchLegendTests.RunHeadlessVerification()` covering fonts, vector icons, 42 studio art sprites, 17 UI sprites, 30 club crests, full season/World Cup/Ballon d'Or simulation, deep league stats, and Manager Mode.
