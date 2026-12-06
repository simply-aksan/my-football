# Architecture & Script Map

Pitch Legend separates **data models & persistence**, **pure C# football simulation**, and **programmatic Unity UI** so simulation logic can be tested headlessly without scene coupling.

## Layer Overview

```text
PitchLegend/Assets/Scripts/
├── Data/                                   # Namespace: PitchLegend.Data
│   ├── GameEnums.cs                        # Positions, archetypes, competitions, PlayStyles, tactics
│   ├── WorldAndModModels.cs                # ModConfig, WorldConfig, DivisionConfig, ClubConfig, Shop/Investment DTOs
│   ├── MatchModels.cs                      # MatchContext, MatchChoiceOption, MatchKeyMoment, MatchOutcome
│   ├── GameModels.cs                       # CareerSaveData, PlayerStats, SquadMember, ManagerState, Awards
│   └── ConfigAndSaveService.cs             # JSON persistence (save slots 1-3, mod_config, world_config) & rivalry map
│
├── Simulation/                             # Namespace: PitchLegend.Simulation
│   ├── CareerEngine.cs                     # Core engine state, career creation, training & weekly match loop
│   ├── CareerEngine.Economy.cs             # Shop perks, gear, lifestyle, agents & sponsor contracts
│   ├── CareerEngine.Competitions.cs        # National FA Cup, World Cup, season finalization & Ballon d'Or
│   ├── CareerEngine.Manager.cs             # Post-retirement Manager Mode, tactics, market & club ownership
│   ├── CareerEngine.Progression.cs         # Origin story, Personality, PlayStyles+, Target Club, Dilemmas & Social Feed
│   ├── CareerEngine.SquadsAndStats.cs      # 30-club 18-player rosters, NPC match stats & deep league leaderboards
│   └── MatchSimulator.cs                   # 90-minute 2D tactical match tick engine & interactive Key Moments
│
└── UI/                                     # Namespace: PitchLegend.UI (.Views)
    ├── GameAppController.cs                # Entry MonoBehaviour, safe-area Canvas, CareerHub shell & tab routing
    ├── UIStyle.cs                          # Palette tokens, Inter/RobotoMono fonts & UI factory helpers
    ├── UITweener.cs                        # Button punch, fade-in, smooth bars & desktop 9:16 preview controller
    ├── ProceduralVectorAssets.cs           # 3-tier crest loader, procedural vector icons & tiered player card frames
    ├── Components/
    │   ├── PlayerCardWidget.cs             # Tiered FUT-style player card renderer
    │   ├── RadarChartGraphic.cs            # 6-attribute MaskableGraphic radar chart
    │   └── TacticalPitchView.cs            # Live 2D pitch, ball & 22-player tactical dot renderer
    ├── Views/
    │   ├── TopHudView.cs                   # Persistent 144px broadcast header (avatar, OVR, club crest, cash)
    │   └── BottomDockView.cs               # 5-tab minimalist bottom navigation bar
    ├── Screens/
    │   ├── GameAppController.TitleAndCreate.cs  # Title screen, 3 save slots & player creation flow
    │   ├── GameAppController.LiveMatch.cs       # Live 2D match broadcast screen & Key Moment choice UI
    │   └── GameAppController.Modals.cs          # Profile, post-match, club squad, target club, season & job modals
    └── Tabs/
        ├── GameAppController.HomeTab.cs         # Matchday hero card, status strip, objectives, timeline & social feed
        ├── GameAppController.TrainTab.cs        # Player training drills, PlayStyles+ & Manager tactics tab
        ├── GameAppController.ShopTab.cs         # Gear/lifestyle/medical shop, investments, agent/sponsor & market
        ├── GameAppController.LeagueTab.cs       # Division tables, deep player/team analytics & cup brackets
        ├── GameAppController.ClubTab.cs         # My squad roster, contract/target club & trophy cabinet
        └── GameAppController.ModTab.cs          # Sandbox multipliers, toggles & external JSON/logo reload
```

## Asset Loading Pipeline

- **`Resources/Art/`**, **`Resources/UI/`**, **`Resources/Fonts/`**: Loaded at runtime via `Resources.Load<T>()`. Texture import settings (Sprite mode, 9-slice borders, compression) are enforced automatically by `Assets/Editor/ArtImporter.cs`.
- **Club Crests (3-Tier Fallback)** in `ProceduralVectorAssets.GetClubCrest`:
  1. `Application.persistentDataPath/Crests/<clubId>.png` (user drop-in on device)
  2. `Application.streamingAssetsPath/Crests/<clubId>.png` (bundled/desktop drop-in)
  3. `Resources/Crests/<clubId>` (built-in 256×256 emblems)
