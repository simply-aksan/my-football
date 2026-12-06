# Pitch Legend — Offline Football Career Simulator

[![PitchLegend CI](https://github.com/simply-aksan/my-football/actions/workflows/ci.yml/badge.svg)](https://github.com/simply-aksan/my-football/actions/workflows/ci.yml)
![Unity](https://img.shields.io/badge/Unity-2022.3.62f3-black?logo=unity)
![Platform](https://img.shields.io/badge/Target-Android%20%7C%20Windows%209%3A16-34D399)

An original, 100% offline, zero-ad football player & manager career simulator built in **Unity `2022.3.62f3`** with a procedural broadcast-style UI, 2D tactical match simulation, and built-in JSON modding support.

---

## Key Features

- **Full Player Career (`16+` to Retirement)**: Choose your name, avatar, nationality (12 nations), position (10 positions), archetype (5 archetypes), and **Origin Story** (`Return to Glory`, etc.).
- **30 Real Clubs Across 3 Divisions**: Compete across **Liga 1 Indonesia** (Tier 3), **European Challengers** (Tier 2), and **European Super Elite** (Tier 1) with promotion, relegation, Domestic FA Cup, Champions League, and FIFA-style World Cup.
- **Live 2D Tactical Pitch & Key Moments**: Watch 11v11 tactical play or switch between `1x / 2x / 4x / Fast Sim`, and resolve interactive 3-option Key Moments (Shots, Through Passes, Dribbles, Free Kicks, Defensive Duels) shaped by your attributes and **PlayStyles / PlayStyle+**.
- **Deep Progression & Off-Pitch Economy**:
  - **Personality System** (`Maverick`, `Virtuoso`, `Heartbeat`) & **Interactive Weekly Dilemmas**.
  - **Shop & Lifestyle**, **Business Investments** (passive weekly income), **Agents & Sponsors**, and **Dream Target Club** transfer pathways.
  - **30-Club 18-Player Squad Rosters**, **Deep League Analytics** (Top Scorers, Assists, Golden Glove, Ratings, Team Stats), and a **Reactive Social Media Feed**.
- **Post-Retirement Manager Mode**: Retire into management, set team tactics (`Gegenpress`, etc.), run squad training, sign transfer targets, upgrade facilities, buy majority club ownership, and make live touchline tactical calls.
- **Built-In Sandbox Mods & External JSON**: Customize XP/salary multipliers, stamina, injuries, and club/world definitions via the in-game **MODS** tab or external JSON files.

---

## Repository Structure

```text
my-football/
├── .github/workflows/ci.yml        # GitHub Actions CI (ProjectVersion, JSON & .meta checks)
├── .editorconfig                   # Formatting rules for C#, JSON, YAML, and Markdown
├── .gitattributes                  # Unity YAML merge & LF/binary asset rules
├── .gitignore                      # Ignores Unity cache & local build outputs
├── docs/
│   ├── ARCHITECTURE.md             # Codebase layers, script map & asset loading pipeline
│   └── MODDING.md                  # External JSON & custom club logo guide
└── PitchLegend/                    # Unity 2022.3.62f3 project root
    ├── Assets/
    │   ├── Editor/                 # Scene setup, APK/EXE builder, texture importer & tests
    │   ├── Resources/              # Runtime-loaded Art, Crests, Fonts & UI sprites
    │   ├── Scenes/Main.unity       # Entry scene
    │   ├── Scripts/
    │   │   ├── Data/               # Enums, world/mod DTOs, save models & persistence
    │   │   ├── Simulation/         # Modular CareerEngine partials & MatchSimulator
    │   │   └── UI/                 # GameAppController, Tabs, Screens, Views & Components
    │   └── StreamingAssets/        # Default mod_config.json, world_config.json & Crests/
    ├── Packages/                   # Unity package manifest & lockfile
    └── ProjectSettings/            # Unity project & build settings
```

---

## Getting Started (Unity `2022.3.62f3`)

1. Open **Unity Hub** and add the `PitchLegend/` folder using **Unity `2022.3.62f3`**.
2. Use the top menu bar **PitchLegend** tools:
   - `PitchLegend → 1. Setup Main Scene & Project Settings` — Configures `Main.unity`, Android IL2CPP settings, and Windows `486×864` 9:16 preview defaults.
   - `PitchLegend → 2. Build Windows 9:16 Mobile Preview (.exe)` — Outputs `PitchLegend/Builds/WinPreview/PitchLegend-Preview.exe`.
   - `PitchLegend → 3. Build Debug Android APK` — Outputs `PitchLegend/Builds/PitchLegend-v3.0-m1-debug.apk`.
   - `PitchLegend → Run Headless Simulation Tests (v3.0 M1)` — Runs end-to-end verification across assets, economy, season simulation, Ballon d'Or, deep stats, and Manager Mode.

---

## Documentation

- [Architecture & Script Map](docs/ARCHITECTURE.md)
- [Modding & Custom Club Logos Guide](docs/MODDING.md)
- [Unity Project Quick Reference](PitchLegend/README.md)
