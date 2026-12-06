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
                    bool validV6 = loaded != null &&
                                   loaded.worldVersion >= 6 &&
                                   loaded.clubs != null && loaded.clubs.Count >= 180 &&
                                   loaded.leagues != null && loaded.leagues.Count >= 11 &&
                                   loaded.nationalities != null && loaded.nationalities.Count >= 48;
                    if (validV6)
                    {
                        if (string.IsNullOrEmpty(loaded.nationalCupName)) loaded.nationalCupName = "Domestic FA Cup";
                        loaded.RebuildLookups();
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
                        fromStreaming.RebuildLookups();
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
                if (world != null && world.clubs != null)
                {
                    List<string> lines = new List<string>
                    {
                        "=== PITCH LEGEND v6.0 — EXTERNAL OFFICIAL CLUB LOGOS FOLDER ===",
                        "Drop transparent PNG logos (256x256 recommended) here with exact filenames below,",
                        "then click 'Reload JSON & Logos' in the MODS tab (or restart the game):",
                        ""
                    };
                    for (int i = 0; i < world.clubs.Count; i++)
                        lines.Add($"{world.clubs[i].id}.png   -> {world.clubs[i].name} ({world.clubs[i].shortName}) [{world.clubs[i].leagueId}]");
                    File.WriteAllLines(guidePath, lines.ToArray());
                }
            }
            catch { }
        }

        public static List<ShopItemConfig> GetShopCatalog()
        {
            return new List<ShopItemConfig>
            {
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
                    name = "Electrolyte Sports Hydration Brand",
                    description = "Signature athlete energy & hydration line. Pays $2,400/wk passive income + Heartbeat.",
                    cost = 32000,
                    weeklyIncome = 2400,
                    fanGrant = 1200,
                    personality = PersonalityType.Heartbeat,
                    personalityPoints = 18,
                    iconKey = "inv_sports_drink"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_futsal_arena",
                    name = "Pro Youth Football Academy & Futsal Park",
                    description = "Floodlit youth academy pitches & community domes. Pays $6,800/wk passive income + Heartbeat.",
                    cost = 95000,
                    weeklyIncome = 6800,
                    fanGrant = 3500,
                    personality = PersonalityType.Heartbeat,
                    personalityPoints = 28,
                    iconKey = "inv_youth_academy"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_media_studio",
                    name = "Pro Football Esports & Media Org",
                    description = "Competitive gaming squad & match broadcast hub. Pays $16,500/wk passive income + Virtuoso.",
                    cost = 240000,
                    weeklyIncome = 16500,
                    fanGrant = 8000,
                    personality = PersonalityType.Virtuoso,
                    personalityPoints = 35,
                    iconKey = "inv_esports_team"
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_streetwear",
                    name = "Signature Carbon Boot & Streetwear Label",
                    description = "Your flagship cleat & apparel empire. Pays $38,000/wk passive income + Maverick.",
                    cost = 580000,
                    weeklyIncome = 38000,
                    fanGrant = 18000,
                    personality = PersonalityType.Maverick,
                    personalityPoints = 45,
                    iconKey = "inv_boot_brand"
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
                },
                new BusinessInvestmentConfig
                {
                    id = "inv_club_stake",
                    name = "Minority Football Club Ownership Stake",
                    description = "Executive boardroom equity in a rising pro club! Pays $185,000/wk passive income + 75K Fans.",
                    cost = 2800000,
                    weeklyIncome = 185000,
                    fanGrant = 75000,
                    personality = PersonalityType.Maverick,
                    personalityPoints = 85,
                    iconKey = "inv_football_club"
                }
            };
        }

        public static List<BarberStyleItem> GetBarberUnlockCatalog()
        {
            return new List<BarberStyleItem>
            {
                new BarberStyleItem { styleId = "hc_8",  category = "HAIR_COLOR", optionIndex = 8,  displayName = "Bleached Gold Tips",     description = "Iconic wonderkid gold-tip ombre dye",         cost = 6500,  freeAtFans = 8000 },
                new BarberStyleItem { styleId = "hc_9",  category = "HAIR_COLOR", optionIndex = 9,  displayName = "Platinum Frosted Tips",  description = "Ice-cold superstar frosted crown dye",        cost = 9000,  freeAtFans = 15000 },
                new BarberStyleItem { styleId = "hc_10", category = "HAIR_COLOR", optionIndex = 10, displayName = "Crimson Volt Dye",       description = "Fearless fiery red stadium statement",        cost = 12000, freeAtFans = 25000 },
                new BarberStyleItem { styleId = "hc_11", category = "HAIR_COLOR", optionIndex = 11, displayName = "Electric Cyan Dye",      description = "Signature neon-cyan icon hair color",         cost = 15000, freeAtFans = 40000 },
                new BarberStyleItem { styleId = "acc_3", category = "ACCESSORY",  optionIndex = 3,  displayName = "Carbon Fiber Face Mask", description = "Pro aerodynamic protective mask",             cost = 14000, freeAtFans = 20000 },
                new BarberStyleItem { styleId = "acc_5", category = "ACCESSORY",  optionIndex = 5,  displayName = "Diamond Ear Studs",      description = "VVS superstar diamond studs",                 cost = 18000, freeAtFans = 30000 },
                new BarberStyleItem { styleId = "acc_6", category = "ACCESSORY",  optionIndex = 6,  displayName = "24K Gold Hoops",         description = "Championship gold ear hoops",                 cost = 22000, freeAtFans = 45000 },
                new BarberStyleItem { styleId = "acc_7", category = "ACCESSORY",  optionIndex = 7,  displayName = "Winged Neck Tattoo",     description = "Custom celebrity ink artist throat wings",    cost = 28000, freeAtFans = 60000 },
                new BarberStyleItem { styleId = "acc_8", category = "ACCESSORY",  optionIndex = 8,  displayName = "Tribal Collarbone Ink",  description = "Iconic geometric warrior neck & collar ink",  cost = 35000, freeAtFans = 85000 }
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
                    return "Wonderkid prodigy (Default Age 16): +3 all base stats, +$10K, +1.5K Fame, +25 Maverick & European Academy Loan path.";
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
                // Premier League & Championship
                case "c_man_city": derbyTitle = "MANCHESTER DERBY"; return "c_man_utd";
                case "c_man_utd": derbyTitle = "NORTH-WEST DERBY"; return "c_liverpool";
                case "c_liverpool": derbyTitle = "MERSEYSIDE / TITLE CLASH"; return "c_man_utd";
                case "c_arsenal": derbyTitle = "NORTH LONDON DERBY"; return "c_tottenham";
                case "c_tottenham": derbyTitle = "NORTH LONDON DERBY"; return "c_arsenal";
                case "c_chelsea": derbyTitle = "WEST LONDON DERBY"; return "c_fulham";
                case "c_fulham": derbyTitle = "WEST LONDON DERBY"; return "c_chelsea";
                case "c_newcastle": derbyTitle = "TYNE-WEAR DERBY"; return "c_sunderland";
                case "c_sunderland": derbyTitle = "TYNE-WEAR DERBY"; return "c_newcastle";
                case "c_aston_villa": derbyTitle = "MIDLANDS CLASH"; return "c_wolves";
                case "c_wolves": derbyTitle = "MIDLANDS CLASH"; return "c_aston_villa";
                case "c_brighton": derbyTitle = "M23 DERBY"; return "c_crystal_palace";
                case "c_crystal_palace": derbyTitle = "M23 DERBY"; return "c_brighton";
                case "c_everton": derbyTitle = "MERSEYSIDE DERBY"; return "c_liverpool";
                case "c_ipswich": derbyTitle = "EAST ANGLIAN DERBY"; return "c_norwich";
                case "c_norwich": derbyTitle = "EAST ANGLIAN DERBY"; return "c_ipswich";
                case "c_leicester": derbyTitle = "M69 DERBY"; return "c_coventry";
                case "c_coventry": derbyTitle = "M69 DERBY"; return "c_leicester";

                // LaLiga
                case "c_real_madrid": derbyTitle = "EL CLASICO"; return "c_barcelona";
                case "c_barcelona": derbyTitle = "EL CLASICO"; return "c_real_madrid";
                case "c_atletico": derbyTitle = "EL DERBI MADRILENO"; return "c_real_madrid";
                case "c_athletic_bilbao": derbyTitle = "BASQUE DERBY"; return "c_real_sociedad";
                case "c_real_sociedad": derbyTitle = "BASQUE DERBY"; return "c_athletic_bilbao";
                case "c_real_betis": derbyTitle = "EL GRAN DERBI"; return "c_sevilla";
                case "c_sevilla": derbyTitle = "EL GRAN DERBI"; return "c_real_betis";
                case "c_valencia": derbyTitle = "DERBI DE LA COMUNITAT"; return "c_villarreal";
                case "c_villarreal": derbyTitle = "DERBI DE LA COMUNITAT"; return "c_valencia";

                // Serie A
                case "c_inter": derbyTitle = "DERBY DELLA MADONNINA"; return "c_ac_milan";
                case "c_ac_milan": derbyTitle = "DERBY DELLA MADONNINA"; return "c_inter";
                case "c_juventus": derbyTitle = "DERBY D'ITALIA"; return "c_inter";
                case "c_roma": derbyTitle = "DERBY DELLA CAPITALE"; return "c_lazio";
                case "c_lazio": derbyTitle = "DERBY DELLA CAPITALE"; return "c_roma";
                case "c_napoli": derbyTitle = "DERBY DEL SOLE"; return "c_roma";
                case "c_torino": derbyTitle = "DERBY DELLA MOLE"; return "c_juventus";

                // Bundesliga
                case "c_bayern": derbyTitle = "DER KLASSIKER"; return "c_dortmund";
                case "c_dortmund": derbyTitle = "DER KLASSIKER"; return "c_bayern";
                case "c_leverkusen": derbyTitle = "RHEINISCHES DERBY"; return "c_koln";
                case "c_koln": derbyTitle = "RHEINISCHES DERBY"; return "c_leverkusen";
                case "c_hamburger": derbyTitle = "HAMBURG CITY DERBY"; return "c_st_pauli";
                case "c_st_pauli": derbyTitle = "HAMBURG CITY DERBY"; return "c_hamburger";
                case "c_werder": derbyTitle = "NORDDERBY"; return "c_hamburger";

                // Ligue 1
                case "c_psg": derbyTitle = "LE CLASSIQUE"; return "c_marseille";
                case "c_marseille": derbyTitle = "LE CLASSIQUE"; return "c_psg";
                case "c_lyon": derbyTitle = "CHOC DES OLYMPIQUES"; return "c_marseille";
                case "c_lille": derbyTitle = "DERBY DU NORD"; return "c_lens";
                case "c_lens": derbyTitle = "DERBY DU NORD"; return "c_lille";
                case "c_monaco": derbyTitle = "COTE D'AZUR DERBY"; return "c_nice";
                case "c_nice": derbyTitle = "COTE D'AZUR DERBY"; return "c_monaco";

                // European Challengers
                case "c_ajax": derbyTitle = "DE KLASSIEKER"; return "c_feyenoord";
                case "c_feyenoord": derbyTitle = "DE KLASSIEKER"; return "c_ajax";
                case "c_psv": derbyTitle = "DE TOPPER"; return "c_ajax";
                case "c_benfica": derbyTitle = "O CLASSICO"; return "c_porto";
                case "c_porto": derbyTitle = "O CLASSICO"; return "c_benfica";
                case "c_sporting": derbyTitle = "DERBY DE LISBOA"; return "c_benfica";
                case "c_galatasaray": derbyTitle = "INTERCONTINENTAL DERBY"; return "c_fenerbahce";
                case "c_fenerbahce": derbyTitle = "INTERCONTINENTAL DERBY"; return "c_galatasaray";
                case "c_celtic": derbyTitle = "THE OLD FIRM"; return "c_rangers";
                case "c_rangers": derbyTitle = "THE OLD FIRM"; return "c_celtic";

                // Liga 1 & Liga 2 Indonesia
                case "c_persib": derbyTitle = "EL CLASICO INDONESIA"; return "c_persija";
                case "c_persija": derbyTitle = "EL CLASICO INDONESIA"; return "c_persib";
                case "c_persebaya": derbyTitle = "SUPER EAST JAVA DERBY"; return "c_arema";
                case "c_arema": derbyTitle = "SUPER EAST JAVA DERBY"; return "c_persebaya";
                case "c_bali_united": derbyTitle = "NUSANTARA DERBY"; return "c_psm_makassar";
                case "c_psm_makassar": derbyTitle = "NUSANTARA DERBY"; return "c_bali_united";
                case "c_borneo": derbyTitle = "LIGA 1 TOP CLASH"; return "c_dewa_united";
                case "c_dewa_united": derbyTitle = "LIGA 1 TOP CLASH"; return "c_borneo";
                case "c_malut_united": derbyTitle = "EASTERN DERBY"; return "c_madura_united";
                case "c_madura_united": derbyTitle = "SURAMADU DERBY"; return "c_persebaya";
                case "c_persis": derbyTitle = "CENTRAL JAVA DERBY"; return "c_psis";
                case "c_psis": derbyTitle = "CENTRAL JAVA DERBY"; return "c_persis";
                case "c_psms": derbyTitle = "SUMATERA DERBY"; return "c_sriwijaya";
                case "c_sriwijaya": derbyTitle = "SUMATERA DERBY"; return "c_psms";
                case "c_persela": derbyTitle = "JATIM LIGA 2 DERBY"; return "c_deltras";
                case "c_deltras": derbyTitle = "JATIM LIGA 2 DERBY"; return "c_persela";

                // Asian Elite
                case "c_al_hilal": derbyTitle = "RIYADH DERBY"; return "c_al_nassr";
                case "c_al_nassr": derbyTitle = "RIYADH DERBY"; return "c_al_hilal";
                case "c_al_ittihad": derbyTitle = "JEDDAH DERBY"; return "c_al_ahli";
                case "c_al_ahli": derbyTitle = "JEDDAH DERBY"; return "c_al_ittihad";
                case "c_yokohama_fm": derbyTitle = "KANAGAWA DERBY"; return "c_kawasaki";
                case "c_kawasaki": derbyTitle = "KANAGAWA DERBY"; return "c_yokohama_fm";
                case "c_ulsan": derbyTitle = "HYUNDAI DERBY"; return "c_jeonbuk";
                case "c_jeonbuk": derbyTitle = "HYUNDAI DERBY"; return "c_ulsan";
                case "c_jdt": derbyTitle = "ASEAN SUPER CLASH"; return "c_buriram";
                case "c_buriram": derbyTitle = "ASEAN SUPER CLASH"; return "c_jdt";

                // Americas Pro
                case "c_river_plate": derbyTitle = "SUPERCLASICO"; return "c_boca_juniors";
                case "c_boca_juniors": derbyTitle = "SUPERCLASICO"; return "c_river_plate";
                case "c_flamengo": derbyTitle = "SUPERCLASICO DO BRASIL"; return "c_palmeiras";
                case "c_palmeiras": derbyTitle = "SUPERCLASICO DO BRASIL"; return "c_flamengo";
                case "c_corinthians": derbyTitle = "MAJESTOSO DERBY"; return "c_sao_paulo";
                case "c_sao_paulo": derbyTitle = "MAJESTOSO DERBY"; return "c_corinthians";
                case "c_lafc": derbyTitle = "EL TRAFICO"; return "c_la_galaxy";
                case "c_la_galaxy": derbyTitle = "EL TRAFICO"; return "c_lafc";
                case "c_inter_miami": derbyTitle = "MLS CUP CLASH"; return "c_columbus_crew";
                default: return "";
            }
        }

        public static void SaveCareer(CareerSaveData data)
        {
            if (data == null) return;
            EnsureDir();
            data.saveVersion = 5;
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
            if (s.loan == null) s.loan = new LoanContractState();
            if (s.international == null) s.international = new InternationalStats();
            if (s.worldCup == null) s.worldCup = new WorldCupState();
            if (s.worldCup.userGroupTable == null) s.worldCup.userGroupTable = new List<InternationalGroupRow>();
            if (s.worldCup.knockoutBracketLines == null) s.worldCup.knockoutBracketLines = new List<string>();
            if (s.worldCup.logLines == null) s.worldCup.logLines = new List<string>();
            if (s.nationalCup == null) s.nationalCup = new NationalCupState();
            if (s.lastBallonDorRanking == null) s.lastBallonDorRanking = new List<BallonDorNominee>();
            if (s.lastGalaDigest == null) s.lastGalaDigest = new GalaAwardsDigest();
            if (s.continentalCups == null) s.continentalCups = new List<CupBracketState>();
            if (s.clubWorldCup == null) s.clubWorldCup = new CupBracketState();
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
                s.appearance.isCustom = false;
            }
            if (s.openingOffers == null) s.openingOffers = new List<OpeningClubOffer>();
            if (s.pendingPopupEvent == null) s.pendingPopupEvent = new CareerStoryEvent();
            if (s.pendingPopupEvent.optionCosts == null || s.pendingPopupEvent.optionCosts.Length < 3)
                s.pendingPopupEvent.optionCosts = new int[3];
            if (s.seenStoryEventIds == null) s.seenStoryEventIds = new List<string>();
            if (s.unlockedStyleIds == null) s.unlockedStyleIds = new List<string>();
            if (s.maxLeagueWeeks <= 0) s.maxLeagueWeeks = 38;
            if (s.marketValue <= 0) s.marketValue = 180000;

            // v7.0 Character Appearance & VIP Barber Style migration (remaps old v4-v6 accessory & dye indices safely)
            if (s.saveVersion < 7 && s.appearance != null)
            {
                if (s.appearance.accessory == 3) s.appearance.accessory = 4; // Goggles
                else if (s.appearance.accessory == 4) { s.appearance.accessory = 5; if (!s.unlockedStyleIds.Contains("acc_5")) s.unlockedStyleIds.Add("acc_5"); } // Diamond Studs
                else if (s.appearance.accessory == 5) { s.appearance.accessory = 7; if (!s.unlockedStyleIds.Contains("acc_7")) s.unlockedStyleIds.Add("acc_7"); } // Neck Tattoo

                if (s.appearance.hairColor == 5) { s.appearance.hairColor = 10; if (!s.unlockedStyleIds.Contains("hc_10")) s.unlockedStyleIds.Add("hc_10"); } // Crimson
                else if (s.appearance.hairColor == 6) { s.appearance.hairColor = 11; if (!s.unlockedStyleIds.Contains("hc_11")) s.unlockedStyleIds.Add("hc_11"); } // Cyan
                else if (s.appearance.hairColor == 7) s.appearance.hairColor = 6; // Copper Red
            }
            if (s.appearance != null)
            {
                s.appearance.skinTone = Mathf.Clamp(s.appearance.skinTone, 0, 9);
                s.appearance.faceShape = Mathf.Clamp(s.appearance.faceShape, 0, 5);
                s.appearance.eyeShape = Mathf.Clamp(s.appearance.eyeShape, 0, 5);
                s.appearance.eyeColor = Mathf.Clamp(s.appearance.eyeColor, 0, 7);
                s.appearance.eyebrowStyle = Mathf.Clamp(s.appearance.eyebrowStyle, 0, 5);
                s.appearance.noseStyle = Mathf.Clamp(s.appearance.noseStyle, 0, 4);
                s.appearance.mouthStyle = Mathf.Clamp(s.appearance.mouthStyle, 0, 5);
                s.appearance.hairStyle = Mathf.Clamp(s.appearance.hairStyle, 0, 15);
                s.appearance.hairColor = Mathf.Clamp(s.appearance.hairColor, 0, 11);
                s.appearance.facialHair = Mathf.Clamp(s.appearance.facialHair, 0, 7);
                s.appearance.faceDetail = Mathf.Clamp(s.appearance.faceDetail, 0, 6);
                s.appearance.accessory = Mathf.Clamp(s.appearance.accessory, 0, 8);
                s.appearance.kitPattern = Mathf.Clamp(s.appearance.kitPattern, 0, 4);
            }

            WorldConfig w = LoadWorldConfig();
            if (s.contract != null) s.contract.clubId = MapClubId(s.contract.clubId);
            if (s.loan != null)
            {
                s.loan.parentClubId = MapClubId(s.loan.parentClubId);
                s.loan.loanClubId = MapClubId(s.loan.loanClubId);
            }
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
                    if (c != null)
                    {
                        s.openingOffers[i].clubName = c.name;
                        if (string.IsNullOrEmpty(s.openingOffers[i].leagueId)) s.openingOffers[i].leagueId = c.leagueId;
                    }
                }
            }

            if (s.clubStates != null)
            {
                HashSet<string> existing = new HashSet<string>();
                for (int i = 0; i < s.clubStates.Count; i++)
                {
                    s.clubStates[i].clubId = MapClubId(s.clubStates[i].clubId);
                    ClubConfig c = w.TryGetClub(s.clubStates[i].clubId);
                    if (c != null && string.IsNullOrEmpty(s.clubStates[i].leagueId))
                        s.clubStates[i].leagueId = c.leagueId;
                    existing.Add(s.clubStates[i].clubId);
                }
                for (int i = 0; i < w.clubs.Count; i++)
                {
                    ClubConfig c = w.clubs[i];
                    if (!existing.Contains(c.id))
                    {
                        s.clubStates.Add(new ClubDivisionOverride
                        {
                            clubId = c.id,
                            leagueId = c.leagueId,
                            divisionTier = c.divisionTier,
                            rating = c.rating,
                            facilities = c.facilities
                        });
                    }
                }
                s.RebuildStateLookup();
            }

            if (s.standings != null)
            {
                for (int i = 0; i < s.standings.Count; i++)
                {
                    if (s.standings[i].recentForm == null) s.standings[i].recentForm = new List<string>();
                    s.standings[i].clubId = MapClubId(s.standings[i].clubId);
                    ClubConfig c = w.TryGetClub(s.standings[i].clubId);
                    if (c != null)
                    {
                        s.standings[i].clubName = c.name;
                        s.standings[i].shortName = c.shortName;
                        if (string.IsNullOrEmpty(s.standings[i].leagueId)) s.standings[i].leagueId = c.leagueId;
                    }
                }
            }
            if (s.fixtures != null)
            {
                for (int i = 0; i < s.fixtures.Count; i++)
                {
                    s.fixtures[i].homeClubId = MapClubId(s.fixtures[i].homeClubId);
                    s.fixtures[i].awayClubId = MapClubId(s.fixtures[i].awayClubId);
                    if (string.IsNullOrEmpty(s.fixtures[i].leagueId))
                    {
                        ClubConfig hc = w.TryGetClub(s.fixtures[i].homeClubId);
                        if (hc != null) s.fixtures[i].leagueId = hc.leagueId;
                    }
                }
            }
            if (s.topScorers != null)
            {
                for (int i = 0; i < s.topScorers.Count; i++)
                {
                    s.topScorers[i].clubId = MapClubId(s.topScorers[i].clubId);
                    ClubConfig c = w.TryGetClub(s.topScorers[i].clubId);
                    if (c != null)
                    {
                        s.topScorers[i].clubShort = c.shortName;
                        if (string.IsNullOrEmpty(s.topScorers[i].leagueId)) s.topScorers[i].leagueId = c.leagueId;
                    }
                }
            }
            if (s.transferOffers != null)
            {
                for (int i = 0; i < s.transferOffers.Count; i++)
                {
                    s.transferOffers[i].clubId = MapClubId(s.transferOffers[i].clubId);
                    ClubConfig c = w.TryGetClub(s.transferOffers[i].clubId);
                    if (c != null)
                    {
                        s.transferOffers[i].clubName = c.name;
                        if (string.IsNullOrEmpty(s.transferOffers[i].leagueId)) s.transferOffers[i].leagueId = c.leagueId;
                    }
                }
            }

            s.saveVersion = 7;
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
            try
            {
                string streamingJson = ReadStreamingAssetText(WorldConfigFileName);
                if (!string.IsNullOrEmpty(streamingJson))
                {
                    WorldConfig parsed = JsonUtility.FromJson<WorldConfig>(streamingJson);
                    if (parsed != null && parsed.clubs != null && parsed.clubs.Count >= 30)
                    {
                        parsed.RebuildLookups();
                        return parsed;
                    }
                }
            }
            catch { }

            WorldConfig w = new WorldConfig
            {
                worldVersion = 6,
                worldName = "Real World Football Universe (2025/26)",
                continentalCupName = "UEFA Champions League",
                nationalCupName = "Domestic FA Cup"
            };
            w.nationalities.AddRange(new[]
            {
                "Indonesia", "England", "Spain", "Brazil", "Argentina", "France", "Germany", "Italy",
                "Portugal", "Netherlands", "Japan", "South Korea", "Belgium", "Croatia", "Morocco", "Nigeria",
                "Senegal", "USA", "Mexico", "Uruguay", "Colombia", "Norway", "Sweden", "Egypt",
                "Australia", "Saudi Arabia", "Thailand", "Malaysia",
                "Vietnam", "Singapore", "Philippines", "Iran", "Qatar", "Uzbekistan", "Iraq",
                "Turkey", "Switzerland", "Denmark", "Austria", "Poland", "Scotland", "Serbia", "Ukraine",
                "Chile", "Ecuador", "Canada", "Ivory Coast", "Cameroon"
            });
            w.divisions.Add(new DivisionConfig { tier = 1, id = "div_1", name = "European Top-5 Elite", shortName = "TOP 5", promoteCount = 0, relegateCount = 2, continentalSpots = 4, baseSalaryMin = 30000, baseSalaryMax = 175000, championPrize = 320000 });
            w.divisions.Add(new DivisionConfig { tier = 2, id = "div_2", name = "Challengers & Global Pro", shortName = "GLOBAL", promoteCount = 2, relegateCount = 2, continentalSpots = 2, baseSalaryMin = 11000, baseSalaryMax = 75000, championPrize = 150000 });
            w.divisions.Add(new DivisionConfig { tier = 3, id = "div_3", name = "Indonesian Pro Pyramid", shortName = "INDO", promoteCount = 2, relegateCount = 0, continentalSpots = 2, baseSalaryMin = 1200, baseSalaryMax = 14500, championPrize = 55000 });

            w.leagues.Add(new LeagueConfig { id = "lg_epl", name = "Premier League", shortName = "EPL", country = "England", confederation = Confederation.UEFA, tier = 1, legacyTier = 1, leagueCoefficient = 2.0f, relegateCount = 3, relegateToLeagueId = "lg_championship", continentalSpots = 4, baseSalaryMin = 38000, baseSalaryMax = 175000, championPrize = 350000 });
            w.leagues.Add(new LeagueConfig { id = "lg_championship", name = "EFL Championship", shortName = "CHAMP", country = "England", confederation = Confederation.UEFA, tier = 2, legacyTier = 2, leagueCoefficient = 1.0f, promoteCount = 3, promoteToLeagueId = "lg_epl", baseSalaryMin = 9000, baseSalaryMax = 32000, championPrize = 95000 });
            w.leagues.Add(new LeagueConfig { id = "lg_laliga", name = "LaLiga EA Sports", shortName = "LALIGA", country = "Spain", confederation = Confederation.UEFA, tier = 1, legacyTier = 1, leagueCoefficient = 2.0f, continentalSpots = 4, baseSalaryMin = 32000, baseSalaryMax = 170000, championPrize = 330000 });
            w.leagues.Add(new LeagueConfig { id = "lg_seriea", name = "Serie A Enilive", shortName = "SERIE A", country = "Italy", confederation = Confederation.UEFA, tier = 1, legacyTier = 1, leagueCoefficient = 2.0f, continentalSpots = 4, baseSalaryMin = 28000, baseSalaryMax = 145000, championPrize = 290000 });
            w.leagues.Add(new LeagueConfig { id = "lg_bundesliga", name = "Bundesliga", shortName = "BUNDES", country = "Germany", confederation = Confederation.UEFA, tier = 1, legacyTier = 1, leagueCoefficient = 2.0f, continentalSpots = 4, baseSalaryMin = 28000, baseSalaryMax = 150000, championPrize = 300000 });
            w.leagues.Add(new LeagueConfig { id = "lg_ligue1", name = "Ligue 1 McDonald's", shortName = "LIGUE 1", country = "France", confederation = Confederation.UEFA, tier = 1, legacyTier = 1, leagueCoefficient = 2.0f, continentalSpots = 3, baseSalaryMin = 22000, baseSalaryMax = 140000, championPrize = 260000 });
            w.leagues.Add(new LeagueConfig { id = "lg_euro_challengers", name = "European Challengers", shortName = "EURO CH", country = "Europe", confederation = Confederation.UEFA, tier = 1, legacyTier = 2, leagueCoefficient = 1.5f, continentalSpots = 3, baseSalaryMin = 14000, baseSalaryMax = 52000, championPrize = 145000 });
            w.leagues.Add(new LeagueConfig { id = "lg_liga1", name = "BRI Liga 1 Indonesia", shortName = "LIGA 1", country = "Indonesia", confederation = Confederation.AFC, tier = 1, legacyTier = 3, leagueCoefficient = 1.0f, relegateCount = 3, relegateToLeagueId = "lg_liga2", continentalSpots = 2, baseSalaryMin = 2600, baseSalaryMax = 14500, championPrize = 55000 });
            w.leagues.Add(new LeagueConfig { id = "lg_liga2", name = "Pegadaian Liga 2", shortName = "LIGA 2", country = "Indonesia", confederation = Confederation.AFC, tier = 2, legacyTier = 3, leagueCoefficient = 1.0f, promoteCount = 3, promoteToLeagueId = "lg_liga1", baseSalaryMin = 1100, baseSalaryMax = 4200, championPrize = 22000 });
            w.leagues.Add(new LeagueConfig { id = "lg_asia_elite", name = "Asian Elite League", shortName = "ASIA", country = "Asia", confederation = Confederation.AFC, tier = 1, legacyTier = 2, leagueCoefficient = 1.5f, continentalSpots = 6, baseSalaryMin = 12000, baseSalaryMax = 95000, championPrize = 180000 });
            w.leagues.Add(new LeagueConfig { id = "lg_americas", name = "Americas Pro League", shortName = "AMERICAS", country = "Americas", confederation = Confederation.Americas, tier = 1, legacyTier = 2, leagueCoefficient = 1.5f, continentalSpots = 8, baseSalaryMin = 11000, baseSalaryMax = 68000, championPrize = 160000 });

            w.RebuildLookups();
            return w;
        }
    }
}
