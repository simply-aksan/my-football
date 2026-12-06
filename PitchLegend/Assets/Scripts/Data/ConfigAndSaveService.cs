using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace PitchLegend.Data
{
    public static class ConfigAndSaveService
    {
        private const string WorldConfigFileName = "world_config.json";
        private const string ModConfigFileName = "mod_config.json";

        public static string PersistentDir => Application.persistentDataPath;
        public static string ModConfigPath => Path.Combine(PersistentDir, ModConfigFileName);
        public static string WorldConfigPath => Path.Combine(PersistentDir, WorldConfigFileName);
        public static string CrestsDir => Path.Combine(PersistentDir, "Crests");

        public static string GetSaveSlotPath(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 1, 3);
            return Path.Combine(PersistentDir, $"save_slot_{clamped}.json");
        }

        public static ModConfig LoadModConfig()
        {
            EnsureDir();
            try
            {
                if (File.Exists(ModConfigPath))
                {
                    string json = File.ReadAllText(ModConfigPath);
                    ModConfig loaded = JsonUtility.FromJson<ModConfig>(json);
                    if (loaded != null)
                    {
                        loaded.Clamp();
                        return loaded;
                    }
                }

                string streamingJson = ReadStreamingAssetText(ModConfigFileName);
                if (!string.IsNullOrEmpty(streamingJson))
                {
                    ModConfig fromStreaming = JsonUtility.FromJson<ModConfig>(streamingJson);
                    if (fromStreaming != null)
                    {
                        fromStreaming.Clamp();
                        SaveModConfig(fromStreaming);
                        return fromStreaming;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ConfigAndSaveService] LoadModConfig fallback: {ex.Message}");
            }

            ModConfig def = new ModConfig();
            SaveModConfig(def);
            return def;
        }

        public static void SaveModConfig(ModConfig config)
        {
            if (config == null) return;
            EnsureDir();
            config.Clamp();
            try
            {
                File.WriteAllText(ModConfigPath, JsonUtility.ToJson(config, true));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConfigAndSaveService] Failed to save mod_config.json: {ex.Message}");
            }
        }

        public static WorldConfig LoadWorldConfig(bool forceResetFromStreaming = false)
        {
            EnsureDir();
            try
            {
                if (!forceResetFromStreaming && File.Exists(WorldConfigPath))
                {
                    string json = File.ReadAllText(WorldConfigPath);
                    WorldConfig loaded = JsonUtility.FromJson<WorldConfig>(json);
                    bool isOldFictional = loaded != null && (loaded.worldName == "Euro-Global Football Pyramid" || (loaded.clubs != null && loaded.clubs.Count > 0 && loaded.clubs[0].id == "c_solaris"));
                    bool outdatedNations = loaded != null && (loaded.nationalities == null || loaded.nationalities.Count < 24);
                    if (!isOldFictional && !outdatedNations && loaded != null && loaded.clubs != null && loaded.clubs.Count >= 30 && loaded.divisions != null && loaded.divisions.Count >= 3)
                    {
                        if (string.IsNullOrEmpty(loaded.nationalCupName)) loaded.nationalCupName = "Domestic FA Cup";
                        EnsureCrestsFolder(loaded);
                        return loaded;
                    }
                }

                string streamingJson = ReadStreamingAssetText(WorldConfigFileName);
                if (!string.IsNullOrEmpty(streamingJson))
                {
                    WorldConfig fromStreaming = JsonUtility.FromJson<WorldConfig>(streamingJson);
                    if (fromStreaming != null && fromStreaming.clubs != null && fromStreaming.clubs.Count >= 30)
                    {
                        if (string.IsNullOrEmpty(fromStreaming.nationalCupName)) fromStreaming.nationalCupName = "Domestic FA Cup";
                        File.WriteAllText(WorldConfigPath, JsonUtility.ToJson(fromStreaming, true));
                        EnsureCrestsFolder(fromStreaming);
                        return fromStreaming;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ConfigAndSaveService] LoadWorldConfig fallback: {ex.Message}");
            }

            WorldConfig fallback = BuildFallbackWorldConfig();
            try
            {
                File.WriteAllText(WorldConfigPath, JsonUtility.ToJson(fallback, true));
                EnsureCrestsFolder(fallback);
            }
            catch { }
            return fallback;
        }

        private static void EnsureCrestsFolder(WorldConfig world)
        {
            try
            {
                if (!Directory.Exists(CrestsDir)) Directory.CreateDirectory(CrestsDir);
                string guidePath = Path.Combine(CrestsDir, "LOGOS_GUIDE.txt");
                if (!File.Exists(guidePath) && world != null && world.clubs != null)
                {
                    List<string> lines = new List<string>
                    {
                        "=== PITCH LEGEND — EXTERNAL OFFICIAL CLUB LOGOS FOLDER ===",
                        "Drop transparent PNG logos (256x256 recommended) here with exact filenames below,",
                        "then click 'Reload JSON & Logos' in the MODS tab (or restart the game):",
                        ""
                    };
                    for (int i = 0; i < world.clubs.Count; i++)
                        lines.Add($"{world.clubs[i].id}.png   -> {world.clubs[i].name} ({world.clubs[i].shortName})");
                    File.WriteAllLines(guidePath, lines.ToArray());
                }
            }
            catch { }
        }

        public static List<ShopItemConfig> GetShopCatalog()
        {
            return new List<ShopItemConfig>
            {
                // GEAR (permanent boosts)
                new ShopItemConfig
                {
                    id = "gear_speed_boots",
                    name = "Aero Carbon Cleats",
                    description = "Lightweight carbon-plate boots. Permanently +2 Pace & +2 Dribbling.",
                    category = ShopCategory.Gear,
                    cost = 15000,
                    iconKey = "item_speed_boots",
                    paceBonus = 2,
                    dribblingBonus = 2
                },
                new ShopItemConfig
                {
                    id = "gear_strike_boots",
                    name = "Vortex Strike Boots",
                    description = "Grip-textured shooting boots. Permanently +3 Shooting & +2 Passing.",
                    category = ShopCategory.Gear,
                    cost = 38000,
                    iconKey = "item_strike_boots",
                    shootingBonus = 3,
                    passingBonus = 2
                },
                new ShopItemConfig
                {
                    id = "gear_biometric_vest",
                    name = "Pro Biometric GPS Vest",
                    description = "Optimizes match pacing: -20% match stamina drain & +2 Physical.",
                    category = ShopCategory.Gear,
                    cost = 48000,
                    iconKey = "item_gps_vest",
                    physicalBonus = 2,
                    staminaDrainReductionPct = 0.20f
                },
                new ShopItemConfig
                {
                    id = "gear_apex_signature",
                    name = "Apex Legend Signature Boots",
                    description = "Custom-molded elite boots. Permanently +4 Shooting, +3 Dribbling, +3 Pace.",
                    category = ShopCategory.Gear,
                    cost = 140000,
                    iconKey = "item_apex_boots",
                    shootingBonus = 4,
                    dribblingBonus = 3,
                    paceBonus = 3
                },

                // PRIVATE COACHING & RECOVERY
                new ShopItemConfig
                {
                    id = "coach_fitness",
                    name = "Personal Conditioning Coach",
                    description = "Permanent +18% Training XP & +10% weekly stamina recovery.",
                    category = ShopCategory.Coaching,
                    cost = 28000,
                    iconKey = "item_fitness_coach",
                    xpBonusPct = 0.18f,
                    weeklyStaminaBonus = 10f
                },
                new ShopItemConfig
                {
                    id = "coach_cryo",
                    name = "Home Cryotherapy Chamber",
                    description = "Pro recovery pod: +16 weekly stamina recovery & +2 Defending/Physical.",
                    category = ShopCategory.Coaching,
                    cost = 85000,
                    iconKey = "item_cryo_chamber",
                    weeklyStaminaBonus = 16f,
                    physicalBonus = 2,
                    defendingBonus = 2
                },
                new ShopItemConfig
                {
                    id = "coach_analyst",
                    name = "Private Video Tactical Analyst",
                    description = "Studies opponent keepers & defenders: +7% Key Moment odds & +20% XP.",
                    category = ShopCategory.Coaching,
                    cost = 165000,
                    iconKey = "item_video_analyst",
                    xpBonusPct = 0.20f,
                    keyMomentOddsBonus = 0.07f
                },
                new ShopItemConfig
                {
                    id = "coach_private_pitch",
                    name = "Private Elite Training Ground",
                    description = "Unlock +1 EXTRA weekly training session every week (3 sessions/wk)!",
                    category = ShopCategory.Coaching,
                    cost = 420000,
                    iconKey = "item_private_pitch",
                    extraTrainingSessions = 1,
                    xpBonusPct = 0.15f
                },

                // LIFESTYLE & PRESTIGE (boosts Fans + Sponsor Value!)
                new ShopItemConfig
                {
                    id = "life_coupe",
                    name = "GT Sport Coupe",
                    description = "Turn heads at training: +3,000 Fans, +6 Morale, +12% Sponsor payouts.",
                    category = ShopCategory.Lifestyle,
                    cost = 65000,
                    iconKey = "item_sport_car",
                    fanGrant = 3000,
                    moraleGrant = 6f,
                    sponsorPayoutPct = 0.12f
                },
                new ShopItemConfig
                {
                    id = "life_penthouse",
                    name = "Skyline City Penthouse",
                    description = "Prime city living: +10,000 Fans, +10 Morale, +22% Sponsor payouts.",
                    category = ShopCategory.Lifestyle,
                    cost = 260000,
                    iconKey = "item_penthouse",
                    fanGrant = 10000,
                    moraleGrant = 10f,
                    sponsorPayoutPct = 0.22f
                },
                new ShopItemConfig
                {
                    id = "life_villa",
                    name = "Mediterranean Cliff Villa",
                    description = "Iconic superstar estate: +30,000 Fans, +35% Sponsor payouts, +8% recovery.",
                    category = ShopCategory.Lifestyle,
                    cost = 850000,
                    iconKey = "shop_villa",
                    fanGrant = 30000,
                    moraleGrant = 12f,
                    weeklyStaminaBonus = 8f,
                    sponsorPayoutPct = 0.35f
                },
                new ShopItemConfig
                {
                    id = "life_jet",
                    name = "Private Superstar Jet",
                    description = "Global icon status: +75,000 Fans, +55% Sponsor payouts, +10% recovery.",
                    category = ShopCategory.Lifestyle,
                    cost = 2400000,
                    iconKey = "item_private_jet",
                    fanGrant = 75000,
                    moraleGrant = 15f,
                    weeklyStaminaBonus = 10f,
                    sponsorPayoutPct = 0.55f
                },

                // MEDICAL & CONSUMABLES
                new ShopItemConfig
                {
                    id = "med_isotonic",
                    name = "Pro Recovery Shake Pack",
                    description = "Consumable: Instantly restore +38% Stamina & +4 Morale.",
                    category = ShopCategory.Medical,
                    cost = 1800,
                    isConsumable = true,
                    iconKey = "item_energy_pack",
                    instantStamina = 38f,
                    moraleGrant = 4f
                },
                new ShopItemConfig
                {
                    id = "med_rehab",
                    name = "Private Sports Surgery & Rehab",
                    description = "Consumable: Immediately heals active injury and restores +50% Stamina.",
                    category = ShopCategory.Medical,
                    cost = 14000,
                    isConsumable = true,
                    iconKey = "item_rehab_clinic",
                    clearsInjury = true,
                    instantStamina = 50f
                },
                new ShopItemConfig
                {
                    id = "med_charity",
                    name = "Host Youth Football Charity Clinic",
                    description = "Consumable: Give back to fans (+4,500 Fans, +10 Morale, +8 Coach Trust).",
                    category = ShopCategory.Medical,
                    cost = 22000,
                    isConsumable = true,
                    iconKey = "item_charity_camp",
                    fanGrant = 4500,
                    moraleGrant = 10f,
                    coachTrustGrant = 8f
                }
            };
        }

        public static List<PlayStyleDefinition> GetPlayStyleDefinitions()
        {
            return new List<PlayStyleDefinition>
            {
                new PlayStyleDefinition
                {
                    id = PlayStyleId.FinesseShot,
                    name = "Finesse Shot",
                    plusName = "Finesse Shot+",
                    shortCode = "FIN",
                    description = "Curled shots & box finishes gain +7% (+14% with PlayStyle+) accuracy.",
                    personality = PersonalityType.Maverick,
                    requiredStat = TrainingType.Shooting,
                    baseStatThreshold = 62,
                    plusStatThreshold = 78,
                    basePersonalityReq = 45,
                    plusPersonalityReq = 140
                },
                new PlayStyleDefinition
                {
                    id = PlayStyleId.DeadBall,
                    name = "Dead-Ball Specialist",
                    plusName = "Dead-Ball+",
                    shortCode = "FK",
                    description = "Direct free kicks & set-piece curls gain +9% (+16% with PlayStyle+) odds.",
                    personality = PersonalityType.Maverick,
                    requiredStat = TrainingType.Shooting,
                    baseStatThreshold = 60,
                    plusStatThreshold = 76,
                    basePersonalityReq = 40,
                    plusPersonalityReq = 130
                },
                new PlayStyleDefinition
                {
                    id = PlayStyleId.IncisivePass,
                    name = "Incisive Pass",
                    plusName = "Incisive Pass+",
                    shortCode = "PAS",
                    description = "Killer through balls & whipped crosses gain +7% (+14% with PlayStyle+) precision.",
                    personality = PersonalityType.Virtuoso,
                    requiredStat = TrainingType.Passing,
                    baseStatThreshold = 60,
                    plusStatThreshold = 77,
                    basePersonalityReq = 45,
                    plusPersonalityReq = 140
                },
                new PlayStyleDefinition
                {
                    id = PlayStyleId.QuickStep,
                    name = "Quick Step",
                    plusName = "Quick Step+",
                    shortCode = "SPD",
                    description = "1v1 dribbles & sprint bursts past markers gain +7% (+14% with PlayStyle+) edge.",
                    personality = PersonalityType.Virtuoso,
                    requiredStat = TrainingType.Pace,
                    baseStatThreshold = 62,
                    plusStatThreshold = 78,
                    basePersonalityReq = 45,
                    plusPersonalityReq = 140
                },
                new PlayStyleDefinition
                {
                    id = PlayStyleId.SlideTackle,
                    name = "Anticipate",
                    plusName = "Anticipate+",
                    shortCode = "DEF",
                    description = "Crucial defensive duels & interceptions gain +8% (+15% with PlayStyle+) success.",
                    personality = PersonalityType.Heartbeat,
                    requiredStat = TrainingType.Defending,
                    baseStatThreshold = 58,
                    plusStatThreshold = 76,
                    basePersonalityReq = 45,
                    plusPersonalityReq = 140
                },
                new PlayStyleDefinition
                {
                    id = PlayStyleId.BigGameClutch,
                    name = "Big-Game Clutch",
                    plusName = "Clutch+",
                    shortCode = "CLU",
                    description = "Derbies, Cup Finals & 70'+ late moments gain +8% (+15% with PlayStyle+) boost.",
                    personality = PersonalityType.Heartbeat,
                    requiredStat = TrainingType.Physical,
                    baseStatThreshold = 60,
                    plusStatThreshold = 76,
                    basePersonalityReq = 50,
                    plusPersonalityReq = 150
                }
            };
        }

        public static List<BusinessInvestmentConfig> GetInvestmentCatalog()
        {
            return new List<BusinessInvestmentConfig>
            {
                new BusinessInvestmentConfig
                {
                    id = "inv_coffee_bar",
                    name = "Athlete Recovery Espresso Bar",
                    description = "Specialty recovery café near the stadium. Pays $2,400/wk passive income + Heartbeat.",
                    cost = 32000,
                    weeklyIncome = 2400,
                    fanGrant = 1200,
                    personality = PersonalityType.Heartbeat,
                    personalityPoints = 18,
                    iconKey = "item_energy_pack"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_futsal_arena",
                    name = "Urban 5-a-Side Futsal Complex",
                    description = "Community turf domes booked nightly. Pays $6,800/wk passive income + Heartbeat.",
                    cost = 95000,
                    weeklyIncome = 6800,
                    fanGrant = 3500,
                    personality = PersonalityType.Heartbeat,
                    personalityPoints = 28,
                    iconKey = "item_private_pitch"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_media_studio",
                    name = "Football Analytics & Podcast Studio",
                    description = "Match breakdowns & digital syndication. Pays $16,500/wk passive income + Virtuoso.",
                    cost = 240000,
                    weeklyIncome = 16500,
                    fanGrant = 8000,
                    personality = PersonalityType.Virtuoso,
                    personalityPoints = 35,
                    iconKey = "item_video_analyst"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_streetwear",
                    name = "Signature Athletics & Streetwear Label",
                    description = "Your personal lifestyle apparel brand. Pays $38,000/wk passive income + Maverick.",
                    cost = 580000,
                    weeklyIncome = 38000,
                    fanGrant = 18000,
                    personality = PersonalityType.Maverick,
                    personalityPoints = 45,
                    iconKey = "item_apex_boots"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_biotech_lab",
                    name = "Pro Sports Performance & Cryo Chain",
                    description = "Franchise recovery clinics worldwide. Pays $92,000/wk passive income + Virtuoso.",
                    cost = 1450000,
                    weeklyIncome = 92000,
                    fanGrant = 32000,
                    personality = PersonalityType.Virtuoso,
                    personalityPoints = 60,
                    iconKey = "item_cryo_chamber"
                }
            };
        }

        public static string GetOriginStoryTitle(OriginStory story)
        {
            switch (story)
            {
                case OriginStory.GreatExpectations: return "Great Expectations";
                case OriginStory.ClimbToTheTop: return "Climb to the Top";
                case OriginStory.ReturnToGlory: return "Return to Glory";
                default: return "Clean Slate";
            }
        }

        public static int GetOriginDefaultAge(OriginStory story)
        {
            switch (story)
            {
                case OriginStory.GreatExpectations: return 16;
                case OriginStory.CleanSlate: return 17;
                case OriginStory.ClimbToTheTop: return 18;
                case OriginStory.ReturnToGlory: return 22;
                default: return 17;
            }
        }

        public static string GetOriginStoryDesc(OriginStory story)
        {
            switch (story)
            {
                case OriginStory.GreatExpectations:
                    return "Wonderkid prodigy (Default Age 16): +3 all base stats, +$10K, +1.5K Fame, +25 Maverick & European club interest.";
                case OriginStory.ClimbToTheTop:
                    return "Late-blooming grinder (Default Age 18): -2 base stats, +28% permanent XP growth ceiling & +25 Heartbeat.";
                case OriginStory.ReturnToGlory:
                    return "Comeback technician (Default Age 22): +4 Passing/Physical/Defending, +30 Virtuoso & 1 PlayStyle unlocked immediately.";
                default:
                    return "Fresh academy graduate (Default Age 17): balanced stats, steady progression, zero media pressure.";
            }
        }

        public static string GetRivalClubId(string clubId, out string derbyTitle)
        {
            derbyTitle = "RIVALRY DERBY";
            switch (clubId)
            {
                case "c_real_madrid": derbyTitle = "EL CLÁSICO"; return "c_barcelona";
                case "c_barcelona": derbyTitle = "EL CLÁSICO"; return "c_real_madrid";
                case "c_atletico": derbyTitle = "MADRID DERBY"; return "c_real_madrid";
                case "c_liverpool": derbyTitle = "TITLE CLASH"; return "c_man_city";
                case "c_man_city": derbyTitle = "TITLE CLASH"; return "c_liverpool";
                case "c_arsenal": derbyTitle = "LONDON DERBY"; return "c_chelsea";
                case "c_chelsea": derbyTitle = "LONDON DERBY"; return "c_arsenal";
                case "c_bayern": derbyTitle = "DER KLASSIKER"; return "c_dortmund";
                case "c_dortmund": derbyTitle = "DER KLASSIKER"; return "c_bayern";
                case "c_inter": derbyTitle = "DERBY DELLA MADONNINA"; return "c_ac_milan";
                case "c_ac_milan": derbyTitle = "DERBY DELLA MADONNINA"; return "c_inter";
                case "c_juventus": derbyTitle = "DERBY D'ITALIA"; return "c_inter";
                case "c_napoli": derbyTitle = "SOUTHERN CLASH"; return "c_juventus";
                case "c_tottenham": derbyTitle = "NORTH LONDON DERBY"; return "c_arsenal";
                case "c_leverkusen": derbyTitle = "RHEIN-RUHR CLASH"; return "c_dortmund";
                case "c_aston_villa": derbyTitle = "PREMIER RIVALRY"; return "c_newcastle";
                case "c_newcastle": derbyTitle = "PREMIER RIVALRY"; return "c_aston_villa";
                case "c_benfica": derbyTitle = "EUROPEAN CLASSIC"; return "c_ajax";
                case "c_ajax": derbyTitle = "EUROPEAN CLASSIC"; return "c_benfica";
                case "c_psg": derbyTitle = "EUROPEAN HEAVYWEIGHT"; return "c_real_madrid";
                case "c_persib": derbyTitle = "EL CLÁSICO INDONESIA"; return "c_persija";
                case "c_persija": derbyTitle = "EL CLÁSICO INDONESIA"; return "c_persib";
                case "c_persebaya": derbyTitle = "SUPER EAST JAVA DERBY"; return "c_arema";
                case "c_arema": derbyTitle = "SUPER EAST JAVA DERBY"; return "c_persebaya";
                case "c_bali_united": derbyTitle = "NUSANTARA DERBY"; return "c_psm_makassar";
                case "c_psm_makassar": derbyTitle = "NUSANTARA DERBY"; return "c_bali_united";
                case "c_borneo": derbyTitle = "LIGA 1 TOP CLASH"; return "c_dewa_united";
                case "c_dewa_united": derbyTitle = "LIGA 1 TOP CLASH"; return "c_borneo";
                case "c_malut_united": derbyTitle = "EASTERN DERBY"; return "c_madura_united";
                case "c_madura_united": derbyTitle = "EASTERN DERBY"; return "c_malut_united";
                default: return "";
            }
        }

        public static void SaveCareer(CareerSaveData data)
        {
            if (data == null) return;
            EnsureDir();
            data.saveVersion = 4;
            data.lastSavedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            string path = GetSaveSlotPath(data.slotIndex);
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConfigAndSaveService] SaveCareer error: {ex.Message}");
            }
        }

        public static CareerSaveData LoadCareer(int slotIndex)
        {
            string path = GetSaveSlotPath(slotIndex);
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                CareerSaveData loaded = JsonUtility.FromJson<CareerSaveData>(json);
                if (loaded != null)
                {
                    loaded.slotIndex = Mathf.Clamp(slotIndex, 1, 3);
                    MigrateSaveIfNeeded(loaded);
                }
                return loaded;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConfigAndSaveService] LoadCareer error: {ex.Message}");
                return null;
            }
        }

        private static readonly Dictionary<string, string> LegacyClubIdMap = new Dictionary<string, string>
        {
            { "c_solaris", "c_real_madrid" }, { "c_albion", "c_man_city" }, { "c_nordic", "c_liverpool" },
            { "c_lumiere", "c_arsenal" }, { "c_valoria", "c_barcelona" }, { "c_ironport", "c_bayern" },
            { "c_verona", "c_inter" }, { "c_caspian", "c_psg" }, { "c_redstone", "c_chelsea" }, { "c_harbor", "c_atletico" },
            { "c_westbridge", "c_leverkusen" }, { "c_kestrel", "c_ac_milan" }, { "c_silverlake", "c_juventus" },
            { "c_montclair", "c_dortmund" }, { "c_oakfield", "c_napoli" }, { "c_brimstone", "c_tottenham" },
            { "c_marina", "c_aston_villa" }, { "c_highland", "c_newcastle" }, { "c_castleton", "c_benfica" }, { "c_rivermouth", "c_ajax" },
            { "c_pinewood", "c_persib" }, { "c_eastvale", "c_persija" }, { "c_millbrook", "c_dewa_united" },
            { "c_sunridge", "c_borneo" }, { "c_garuda", "c_persebaya" }, { "c_stonegate", "c_bali_united" },
            { "c_clearwater", "c_psm_makassar" }, { "c_meadows", "c_arema" }, { "c_brookside", "c_malut_united" }, { "c_portside", "c_madura_united" }
        };

        private static string MapClubId(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            return LegacyClubIdMap.TryGetValue(id, out string mapped) ? mapped : id;
        }

        private static void MigrateSaveIfNeeded(CareerSaveData s)
        {
            if (s.ownedShopItemIds == null) s.ownedShopItemIds = new List<string>();
            if (s.sponsorOffers == null) s.sponsorOffers = new List<SponsorDeal>();
            if (s.activeSponsor == null) s.activeSponsor = new SponsorDeal();
            if (s.international == null) s.international = new InternationalStats();
            if (s.worldCup == null) s.worldCup = new WorldCupState();
            if (s.nationalCup == null) s.nationalCup = new NationalCupState();
            if (s.lastBallonDorRanking == null) s.lastBallonDorRanking = new List<BallonDorNominee>();
            if (s.manager == null) s.manager = new ManagerState();
            if (s.manager.transferMarket == null) s.manager.transferMarket = new List<ManagerTransferTarget>();
            if (s.manager.jobOffers == null) s.manager.jobOffers = new List<ManagerJobOffer>();
            if (s.personality == null) s.personality = new PersonalityProfile();
            if (s.equippedPlayStyles == null) s.equippedPlayStyles = new List<int>();
            if (s.targetClub == null) s.targetClub = new TargetClubPlan();
            if (s.currentMatchObjectives == null) s.currentMatchObjectives = new List<MatchObjective>();
            if (s.ownedInvestmentIds == null) s.ownedInvestmentIds = new List<string>();
            if (s.activeDilemma == null) s.activeDilemma = new CareerDilemma();
            if (s.socialFeed == null) s.socialFeed = new List<SocialPost>();
            if (s.clubSquads == null) s.clubSquads = new List<ClubSquadData>();
            if (s.appearance == null) s.appearance = new CharacterAppearance { isCustom = false };
            if (s.saveVersion < 4)
            {
                // Preserve pre-v4 static portrait avatarIndex instead of overriding with default custom face
                s.appearance.isCustom = false;
                s.saveVersion = 4;
            }
            if (s.openingOffers == null) s.openingOffers = new List<OpeningClubOffer>();
            if (s.pendingPopupEvent == null) s.pendingPopupEvent = new CareerStoryEvent();
            if (s.pendingPopupEvent.optionCosts == null || s.pendingPopupEvent.optionCosts.Length < 3)
                s.pendingPopupEvent.optionCosts = new int[3];
            if (s.seenStoryEventIds == null) s.seenStoryEventIds = new List<string>();

            // Seamlessly migrate legacy fictional club IDs in existing saves to 2025/26 real clubs
            WorldConfig w = BuildFallbackWorldConfig();
            if (s.contract != null) s.contract.clubId = MapClubId(s.contract.clubId);
            if (!string.IsNullOrEmpty(s.manager.clubId)) s.manager.clubId = MapClubId(s.manager.clubId);
            if (!string.IsNullOrEmpty(s.targetClub.clubId)) s.targetClub.clubId = MapClubId(s.targetClub.clubId);
            if (!string.IsNullOrEmpty(s.pendingPopupEvent.targetClubId)) s.pendingPopupEvent.targetClubId = MapClubId(s.pendingPopupEvent.targetClubId);

            if (s.continentalCup != null)
            {
                s.continentalCup.semi1HomeId = MapClubId(s.continentalCup.semi1HomeId);
                s.continentalCup.semi1AwayId = MapClubId(s.continentalCup.semi1AwayId);
                s.continentalCup.semi1WinnerId = MapClubId(s.continentalCup.semi1WinnerId);
                s.continentalCup.semi2HomeId = MapClubId(s.continentalCup.semi2HomeId);
                s.continentalCup.semi2AwayId = MapClubId(s.continentalCup.semi2AwayId);
                s.continentalCup.semi2WinnerId = MapClubId(s.continentalCup.semi2WinnerId);
                s.continentalCup.finalHomeId = MapClubId(s.continentalCup.finalHomeId);
                s.continentalCup.finalAwayId = MapClubId(s.continentalCup.finalAwayId);
                s.continentalCup.championClubId = MapClubId(s.continentalCup.championClubId);
            }
            if (s.nationalCup != null)
            {
                s.nationalCup.championClubId = MapClubId(s.nationalCup.championClubId);
                s.nationalCup.runnerUpClubId = MapClubId(s.nationalCup.runnerUpClubId);
            }
            if (s.clubSquads != null)
            {
                for (int i = 0; i < s.clubSquads.Count; i++)
                    s.clubSquads[i].clubId = MapClubId(s.clubSquads[i].clubId);
            }
            if (s.openingOffers != null)
            {
                for (int i = 0; i < s.openingOffers.Count; i++)
                {
                    s.openingOffers[i].clubId = MapClubId(s.openingOffers[i].clubId);
                    ClubConfig c = w.TryGetClub(s.openingOffers[i].clubId);
                    if (c != null) s.openingOffers[i].clubName = c.name;
                }
            }

            if (s.clubStates != null)
                for (int i = 0; i < s.clubStates.Count; i++) s.clubStates[i].clubId = MapClubId(s.clubStates[i].clubId);

            if (s.standings != null)
            {
                for (int i = 0; i < s.standings.Count; i++)
                {
                    if (s.standings[i].recentForm == null) s.standings[i].recentForm = new List<string>();
                    s.standings[i].clubId = MapClubId(s.standings[i].clubId);
                    ClubConfig c = w.GetClub(s.standings[i].clubId);
                    if (c != null && c.id == s.standings[i].clubId)
                    {
                        s.standings[i].clubName = c.name;
                        s.standings[i].shortName = c.shortName;
                    }
                }
            }
            if (s.fixtures != null)
            {
                for (int i = 0; i < s.fixtures.Count; i++)
                {
                    s.fixtures[i].homeClubId = MapClubId(s.fixtures[i].homeClubId);
                    s.fixtures[i].awayClubId = MapClubId(s.fixtures[i].awayClubId);
                }
            }
            if (s.topScorers != null)
            {
                for (int i = 0; i < s.topScorers.Count; i++)
                {
                    s.topScorers[i].clubId = MapClubId(s.topScorers[i].clubId);
                    ClubConfig c = w.GetClub(s.topScorers[i].clubId);
                    if (c != null && c.id == s.topScorers[i].clubId) s.topScorers[i].clubShort = c.shortName;
                }
            }
            if (s.transferOffers != null)
            {
                for (int i = 0; i < s.transferOffers.Count; i++)
                {
                    s.transferOffers[i].clubId = MapClubId(s.transferOffers[i].clubId);
                    ClubConfig c = w.GetClub(s.transferOffers[i].clubId);
                    if (c != null && c.id == s.transferOffers[i].clubId) s.transferOffers[i].clubName = c.name;
                }
            }
        }

        public static void DeleteCareer(int slotIndex)
        {
            string path = GetSaveSlotPath(slotIndex);
            if (File.Exists(path))
            {
                try { File.Delete(path); } catch { }
            }
        }

        public static SaveSlotSummary BuildSlotSummary(CareerSaveData save, int slotIndex, WorldConfig world)
        {
            if (save == null)
            {
                return new SaveSlotSummary { slotIndex = slotIndex, exists = false };
            }

            ClubConfig club = world != null ? world.TryGetClub(save.ActiveClubId) : null;
            return new SaveSlotSummary
            {
                slotIndex = slotIndex,
                exists = true,
                playerName = save.playerName,
                positionLabel = save.manager != null && save.manager.isActive ? "MGR" : save.position.ToString(),
                clubName = club != null ? club.name : save.ActiveClubId,
                overall = save.GetOverall(),
                age = save.age,
                seasonNumber = save.seasonNumber,
                currentWeek = save.currentWeek,
                isRetired = save.isRetired,
                isManagerMode = save.manager != null && save.manager.isActive
            };
        }

        public static SaveSlotSummary GetSlotSummary(int slotIndex, WorldConfig world)
        {
            return BuildSlotSummary(LoadCareer(slotIndex), slotIndex, world);
        }

        private static string ReadStreamingAssetText(string fileName)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, fileName);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (fullPath.Contains("://") || fullPath.Contains(":///"))
            {
                using (UnityWebRequest req = UnityWebRequest.Get(fullPath))
                {
                    var op = req.SendWebRequest();
                    int guard = 0;
                    while (!op.isDone && guard < 2000)
                    {
                        System.Threading.Thread.Sleep(2);
                        guard++;
                    }
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        return req.downloadHandler.text;
                    }
                }
                return null;
            }
#endif
            return File.Exists(fullPath) ? File.ReadAllText(fullPath) : null;
        }

        private static void EnsureDir()
        {
            if (!string.IsNullOrEmpty(PersistentDir) && !Directory.Exists(PersistentDir))
            {
                Directory.CreateDirectory(PersistentDir);
            }
        }

        public static WorldConfig BuildFallbackWorldConfig()
        {
            WorldConfig w = new WorldConfig
            {
                worldName = "World Football Pyramid (2025/26)",
                continentalCupName = "Champions League",
                nationalCupName = "Domestic FA Cup"
            };
            w.nationalities.AddRange(new[]
            {
                "Indonesia", "England", "Spain", "Brazil", "Argentina", "France", "Germany", "Italy",
                "Portugal", "Netherlands", "Japan", "South Korea", "Belgium", "Croatia", "Morocco", "Nigeria",
                "Senegal", "USA", "Mexico", "Uruguay", "Colombia", "Norway", "Sweden", "Egypt",
                "Australia", "Saudi Arabia", "Thailand", "Malaysia"
            });
            w.divisions.Add(new DivisionConfig { tier = 1, id = "div_1", name = "European Super Elite", shortName = "ELITE", promoteCount = 0, relegateCount = 2, continentalSpots = 4, baseSalaryMin = 45000, baseSalaryMax = 160000, championPrize = 300000 });
            w.divisions.Add(new DivisionConfig { tier = 2, id = "div_2", name = "European Challengers", shortName = "EURO 2", promoteCount = 2, relegateCount = 2, continentalSpots = 0, baseSalaryMin = 16000, baseSalaryMax = 45000, championPrize = 120000 });
            w.divisions.Add(new DivisionConfig { tier = 3, id = "div_3", name = "Liga 1 Indonesia", shortName = "LIGA 1", promoteCount = 2, relegateCount = 0, continentalSpots = 0, baseSalaryMin = 3000, baseSalaryMax = 14000, championPrize = 45000 });

            string[] d1 = { "c_real_madrid|Real Madrid|RMA|90|5|#F8FAFC|#D97706", "c_man_city|Manchester City|MCI|89|5|#38BDF8|#1E3A8A", "c_liverpool|Liverpool FC|LIV|88|5|#DC2626|#F8FAFC", "c_arsenal|Arsenal FC|ARS|88|5|#EF4444|#F8FAFC", "c_barcelona|FC Barcelona|BAR|88|5|#1D4ED8|#B91C1C", "c_bayern|Bayern Munich|BAY|87|5|#DC2626|#2563EB", "c_inter|Inter Milan|INT|86|5|#1D4ED8|#0F172A", "c_psg|Paris Saint-Germain|PSG|86|5|#1E3A8A|#DC2626", "c_chelsea|Chelsea FC|CHE|84|4|#1D4ED8|#F8FAFC", "c_atletico|Atletico Madrid|ATM|84|4|#DC2626|#F8FAFC" };
            string[] d2 = { "c_leverkusen|Bayer Leverkusen|LEV|82|4|#111827|#DC2626", "c_ac_milan|AC Milan|ACM|81|4|#DC2626|#111827", "c_juventus|Juventus FC|JUV|81|4|#F8FAFC|#111827", "c_dortmund|Borussia Dortmund|BVB|81|4|#FACC15|#111827", "c_napoli|SSC Napoli|NAP|80|4|#0EA5E9|#F8FAFC", "c_tottenham|Tottenham Hotspur|TOT|80|4|#F8FAFC|#1E293B", "c_aston_villa|Aston Villa|AVL|79|4|#7F1D1D|#38BDF8", "c_newcastle|Newcastle United|NEW|79|4|#111827|#F8FAFC", "c_benfica|SL Benfica|BEN|78|4|#DC2626|#F8FAFC", "c_ajax|AFC Ajax|AJX|77|4|#F8FAFC|#DC2626" };
            string[] d3 = { "c_persib|Persib Bandung|PSB|66|3|#1D4ED8|#F8FAFC", "c_persija|Persija Jakarta|PSJ|65|3|#DC2626|#F97316", "c_dewa_united|Dewa United|DEW|64|3|#111827|#F59E0B", "c_borneo|Borneo FC|BOR|64|2|#EA580C|#111827", "c_persebaya|Persebaya Surabaya|PER|63|2|#15803D|#FACC15", "c_bali_united|Bali United|BAL|63|3|#DC2626|#111827", "c_psm_makassar|PSM Makassar|PSM|62|2|#991B1B|#F8FAFC", "c_arema|Arema FC|ARE|61|2|#1E40AF|#EF4444", "c_malut_united|Malut United|MLT|60|2|#B91C1C|#111827", "c_madura_united|Madura United|MAD|60|2|#DC2626|#F8FAFC" };

            AddClubs(w, d1, 1);
            AddClubs(w, d2, 2);
            AddClubs(w, d3, 3);
            return w;
        }

        private static void AddClubs(WorldConfig w, string[] defs, int tier)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                string[] parts = defs[i].Split('|');
                w.clubs.Add(new ClubConfig
                {
                    id = parts[0],
                    name = parts[1],
                    shortName = parts[2],
                    divisionTier = tier,
                    rating = int.Parse(parts[3]),
                    facilities = int.Parse(parts[4]),
                    primaryColor = parts[5],
                    secondaryColor = parts[6]
                });
            }
        }
    }
}
