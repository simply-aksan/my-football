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
                    if (loaded != null && loaded.clubs != null && loaded.clubs.Count >= 30 && loaded.divisions != null && loaded.divisions.Count >= 3)
                    {
                        if (string.IsNullOrEmpty(loaded.nationalCupName)) loaded.nationalCupName = "National FA Cup";
                        return loaded;
                    }
                }

                string streamingJson = ReadStreamingAssetText(WorldConfigFileName);
                if (!string.IsNullOrEmpty(streamingJson))
                {
                    WorldConfig fromStreaming = JsonUtility.FromJson<WorldConfig>(streamingJson);
                    if (fromStreaming != null && fromStreaming.clubs != null && fromStreaming.clubs.Count >= 30)
                    {
                        if (string.IsNullOrEmpty(fromStreaming.nationalCupName)) fromStreaming.nationalCupName = "National FA Cup";
                        File.WriteAllText(WorldConfigPath, JsonUtility.ToJson(fromStreaming, true));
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
            }
            catch { }
            return fallback;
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
                    iconKey = "shop_boots",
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
                    iconKey = "shop_boots",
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
                    iconKey = "shop_boots",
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
                    iconKey = "shop_boots",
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
                    iconKey = "manager_clipboard",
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
                    iconKey = "manager_clipboard",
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
                    iconKey = "manager_clipboard",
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
                    iconKey = "pitch_stadium_2d",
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
                    iconKey = "shop_villa",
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
                    iconKey = "shop_villa",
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
                    iconKey = "shop_villa",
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
                    iconKey = "shop_boots",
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
                    iconKey = "manager_clipboard",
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
                    iconKey = "avatar_player",
                    fanGrant = 4500,
                    moraleGrant = 10f,
                    coachTrustGrant = 8f
                }
            };
        }

        public static void SaveCareer(CareerSaveData data)
        {
            if (data == null) return;
            EnsureDir();
            data.saveVersion = 2;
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
        }

        public static void DeleteCareer(int slotIndex)
        {
            string path = GetSaveSlotPath(slotIndex);
            if (File.Exists(path))
            {
                try { File.Delete(path); } catch { }
            }
        }

        public static SaveSlotSummary GetSlotSummary(int slotIndex, WorldConfig world)
        {
            CareerSaveData save = LoadCareer(slotIndex);
            if (save == null)
            {
                return new SaveSlotSummary { slotIndex = slotIndex, exists = false };
            }

            ClubConfig club = world != null ? world.GetClub(save.ActiveClubId) : null;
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
                worldName = "Euro-Global Football Pyramid",
                continentalCupName = "Continental Champions Cup",
                nationalCupName = "National FA Cup"
            };
            w.nationalities.AddRange(new[] { "Indonesia", "England", "Spain", "Brazil", "Argentina", "France", "Germany", "Italy", "Japan", "South Korea", "Netherlands", "Portugal" });
            w.divisions.Add(new DivisionConfig { tier = 1, id = "div_1", name = "Apex Premier Division", shortName = "DIV 1", promoteCount = 0, relegateCount = 2, continentalSpots = 4, baseSalaryMin = 35000, baseSalaryMax = 120000, championPrize = 250000 });
            w.divisions.Add(new DivisionConfig { tier = 2, id = "div_2", name = "National Championship", shortName = "DIV 2", promoteCount = 2, relegateCount = 2, continentalSpots = 0, baseSalaryMin = 12000, baseSalaryMax = 35000, championPrize = 100000 });
            w.divisions.Add(new DivisionConfig { tier = 3, id = "div_3", name = "Regional Development League", shortName = "DIV 3", promoteCount = 2, relegateCount = 0, continentalSpots = 0, baseSalaryMin = 2500, baseSalaryMax = 11000, championPrize = 35000 });

            string[] d1 = { "Real Solaris|SOL|88|5|#F59E0B|#1E293B", "Royal Albion FC|ALB|86|5|#EF4444|#FFFFFF", "Nordic Bayern|NOR|85|5|#DC2626|#0F172A", "Olympique Lumiere|LUM|84|4|#2563EB|#F8FAFC", "AC Valoria|VAL|82|4|#7C3AED|#F8FAFC", "Ironport United|IRN|80|4|#0EA5E9|#0F172A", "Atletico Verona|VER|78|4|#10B981|#064E3B", "Caspian Sporting|CAS|76|3|#14B8A6|#F8FAFC", "Redstone Rovers|RED|75|3|#E11D48|#1E293B", "Harbor Athletic|HAR|74|3|#3B82F6|#FACC15" };
            string[] d2 = { "Westbridge Town|WST|72|3|#F97316|#1E293B", "Kestrel Wanderers|KES|71|3|#06B6D4|#0F172A", "Silverlake FC|SLV|70|3|#64748B|#F8FAFC", "SC Montclair|MNT|69|3|#8B5CF6|#FFFFFF", "Oakfield Albion|OAK|68|2|#22C55E|#14532D", "Brimstone City|BRM|67|2|#B91C1C|#FEF08A", "Marina Bay FC|MAR|66|2|#0284C7|#E0F2FE", "Highland Thistle|HGH|65|2|#15803D|#FFFFFF", "Castleton County|CST|64|2|#D97706|#1E293B", "Rivermouth FC|RIV|63|2|#4F46E5|#FFFFFF" };
            string[] d3 = { "Pinewood Youth FC|PIN|61|2|#16A34A|#FFFFFF", "Eastvale United|EST|60|2|#2563EB|#DBEAFE", "Millbrook Athletic|MIL|59|2|#EA580C|#FFFFFF", "Sunridge Rovers|SUN|58|1|#CA8A04|#1E293B", "Nusantara Strikers|NUS|58|2|#DC2626|#FFFFFF", "Stonegate FC|STN|57|1|#475569|#F8FAFC", "Clearwater Town|CLR|56|1|#0891B2|#FFFFFF", "Green Meadows FC|GRN|55|1|#059669|#ECFDF5", "Brookside Rangers|BRK|54|1|#9333EA|#FFFFFF", "Portside Juniors|PRT|53|1|#0369A1|#F8FAFC" };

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
                    id = $"c_{tier}_{i}_{parts[1].ToLowerInvariant()}",
                    name = parts[0],
                    shortName = parts[1],
                    divisionTier = tier,
                    rating = int.Parse(parts[2]),
                    facilities = int.Parse(parts[3]),
                    primaryColor = parts[4],
                    secondaryColor = parts[5]
                });
            }
        }
    }
}
