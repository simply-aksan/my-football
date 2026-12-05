using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public class CareerEngine
    {
        public WorldConfig World { get; private set; }
        public ModConfig Mod { get; private set; }
        public CareerSaveData Save { get; private set; }

        private readonly System.Random _rng;
        private readonly List<ShopItemConfig> _shopCatalog;

        private static readonly string[] NpcFirstNames =
        {
            "Lucas", "Mateo", "Kenji", "Rafael", "Dimas", "Soren", "Marco", "Liam",
            "Hugo", "Tariq", "Bima", "Tomas", "Nico", "Julian", "Kaito", "Enzo",
            "Gabriel", "Viktor", "Arjun", "Rizky", "Diego", "Noah", "Stefan", "Yusuf"
        };

        private static readonly string[] NpcLastNames =
        {
            "Silva", "Moreno", "Vance", "Kowalski", "Pratama", "Lindholm", "Rossi", "Bauer",
            "Alvarez", "Tanaka", "Santoso", "Mercier", "Costa", "Novak", "Ferreira", "Sato",
            "Mendez", "Hadi", "Olsen", "Delgado", "Keller", "Ramos", "Wijaya", "Conti"
        };

        private static readonly string[] SponsorBrands =
        {
            "VoltSport Athletics", "AeroStride Footwear", "HyperFuel Energy",
            "ChronoLux Watches", "NordicAir Global", "ApexTech Mobile", "Solaris Motors"
        };

        public CareerEngine(WorldConfig world, ModConfig mod, CareerSaveData save = null, int? seed = null)
        {
            World = world ?? ConfigAndSaveService.BuildFallbackWorldConfig();
            Mod = mod ?? new ModConfig();
            Mod.Clamp();
            Save = save;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            _shopCatalog = ConfigAndSaveService.GetShopCatalog();
        }

        public List<ShopItemConfig> GetShopCatalog() => _shopCatalog;

        public void SetModConfig(ModConfig mod)
        {
            Mod = mod ?? new ModConfig();
            Mod.Clamp();
            if (Save != null && Mod.unlimitedStamina) Save.stamina = 100f;
            if (Save != null && Mod.noInjuries && Save.injuryWeeksRemaining > 0) Save.injuryWeeksRemaining = 0;
        }

        public void SetWorldConfig(WorldConfig world)
        {
            if (world != null && world.clubs != null && world.clubs.Count >= 30) World = world;
        }

        public CareerSaveData CreateNewCareer(
            int slotIndex,
            string playerName,
            string nationality,
            PlayerPosition position,
            PlayerArchetype archetype)
        {
            CareerSaveData data = new CareerSaveData
            {
                saveVersion = 2,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3),
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Alex Pratama" : playerName.Trim(),
                nationality = string.IsNullOrWhiteSpace(nationality) ? "Indonesia" : nationality,
                position = position,
                archetype = archetype,
                age = 16,
                seasonNumber = 1,
                currentWeek = 1,
                stamina = 100f,
                morale = 78f,
                coachTrust = 46f,
                money = 5000,
                fans = 250,
                trainingSessionsLeftThisWeek = 2
            };

            InitializeStartingStats(data.stats, position, archetype);

            data.clubStates.Clear();
            List<ClubConfig> div3Clubs = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                data.clubStates.Add(new ClubDivisionOverride
                {
                    clubId = c.id,
                    divisionTier = c.divisionTier,
                    rating = c.rating,
                    facilities = c.facilities
                });
                if (c.divisionTier == 3) div3Clubs.Add(c);
            }

            ClubConfig startClub = div3Clubs.Count > 0
                ? div3Clubs[_rng.Next(div3Clubs.Count)]
                : World.clubs[World.clubs.Count - 1];

            data.contract = new ContractData
            {
                clubId = startClub.id,
                weeklySalary = 2800,
                goalBonus = 500,
                weeksRemaining = 24,
                role = SquadRole.Rotation
            };

            Save = data;
            InitializeSeasonWorld(Save);
            RefreshSponsorOffers();
            AddNews($"Signed Youth Contract at {startClub.name}!",
                $"Age 16 wonderkid {Save.playerName} ({Save.position}) joins {startClub.name} in Division 3. Train hard, earn money, and chase glory!");
            return Save;
        }

        private void InitializeStartingStats(PlayerStats s, PlayerPosition pos, PlayerArchetype arch)
        {
            int sh = 50, pa = 50, dr = 50, pc = 52, ph = 48, df = 46;

            switch (pos)
            {
                case PlayerPosition.ST: sh += 7; pc += 4; dr += 3; df -= 8; break;
                case PlayerPosition.LW:
                case PlayerPosition.RW: pc += 8; dr += 7; sh += 3; df -= 7; break;
                case PlayerPosition.CAM: pa += 7; dr += 6; sh += 4; df -= 5; break;
                case PlayerPosition.CM: pa += 6; ph += 4; dr += 3; df += 3; break;
                case PlayerPosition.CDM: df += 7; ph += 6; pa += 4; sh -= 5; break;
                case PlayerPosition.CB: df += 9; ph += 8; sh -= 9; dr -= 6; break;
                case PlayerPosition.LB:
                case PlayerPosition.RB: pc += 6; df += 6; ph += 4; sh -= 5; break;
                case PlayerPosition.GK: df += 10; ph += 7; pa += 2; sh -= 12; dr -= 8; break;
            }

            switch (arch)
            {
                case PlayerArchetype.Finisher: sh += 6; pc += 2; break;
                case PlayerArchetype.Playmaker: pa += 6; dr += 4; break;
                case PlayerArchetype.Speedster: pc += 7; dr += 4; break;
                case PlayerArchetype.Wall: df += 6; ph += 6; break;
                case PlayerArchetype.AllRounder: sh += 2; pa += 2; dr += 2; pc += 2; ph += 2; df += 2; break;
            }

            s.shooting = new AttributeValue(sh);
            s.passing = new AttributeValue(pa);
            s.dribbling = new AttributeValue(dr);
            s.pace = new AttributeValue(pc);
            s.physical = new AttributeValue(ph);
            s.defending = new AttributeValue(df);
        }

        // =====================================================================
        // ECONOMY: SHOP, GEAR, LIFESTYLE, AGENTS & SPONSORS
        // =====================================================================
        public float GetShopXpMultiplier()
        {
            float mult = 1f;
            if (Save == null) return mult;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    mult += _shopCatalog[i].xpBonusPct;
            }
            return mult;
        }

        public float GetShopStaminaDrainDiscount()
        {
            float d = 0f;
            if (Save == null) return d;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    d += _shopCatalog[i].staminaDrainReductionPct;
            }
            return Mathf.Clamp(d, 0f, 0.65f);
        }

        public float GetShopWeeklyStaminaBonus()
        {
            float bonus = 0f;
            if (Save == null) return bonus;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    bonus += _shopCatalog[i].weeklyStaminaBonus;
            }
            return bonus;
        }

        public float GetShopKeyMomentBonus()
        {
            float bonus = 0f;
            if (Save == null) return bonus;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    bonus += _shopCatalog[i].keyMomentOddsBonus;
            }
            return bonus;
        }

        public float GetSponsorPayoutMultiplier()
        {
            float mult = 1f + Save.agentTier * 0.15f;
            if (Save == null) return mult;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    mult += _shopCatalog[i].sponsorPayoutPct;
            }
            return mult;
        }

        public int GetWeeklyTrainingAllowance()
        {
            int slots = 2;
            if (Save == null) return slots;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    slots += _shopCatalog[i].extraTrainingSessions;
            }
            return slots;
        }

        public string BuyShopItem(string itemId)
        {
            if (Save == null) return "No active career.";
            ShopItemConfig item = null;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (_shopCatalog[i].id == itemId) { item = _shopCatalog[i]; break; }
            }
            if (item == null) return "Item not found.";
            if (!item.isConsumable && Save.OwnsItem(item.id)) return "Already owned!";

            int price = Mod.freeShopItems ? 0 : item.cost;
            if (Save.money < price) return $"Need ${price:N0} (you have ${Save.money:N0}).";

            Save.money -= price;
            if (!item.isConsumable) Save.ownedShopItemIds.Add(item.id);

            if (item.shootingBonus > 0) Save.stats.shooting.level = Mathf.Min(99, Save.stats.shooting.level + item.shootingBonus);
            if (item.passingBonus > 0) Save.stats.passing.level = Mathf.Min(99, Save.stats.passing.level + item.passingBonus);
            if (item.dribblingBonus > 0) Save.stats.dribbling.level = Mathf.Min(99, Save.stats.dribbling.level + item.dribblingBonus);
            if (item.paceBonus > 0) Save.stats.pace.level = Mathf.Min(99, Save.stats.pace.level + item.paceBonus);
            if (item.physicalBonus > 0) Save.stats.physical.level = Mathf.Min(99, Save.stats.physical.level + item.physicalBonus);
            if (item.defendingBonus > 0) Save.stats.defending.level = Mathf.Min(99, Save.stats.defending.level + item.defendingBonus);

            if (item.fanGrant > 0) Save.fans += item.fanGrant;
            if (item.moraleGrant > 0f) Save.morale = Mathf.Clamp(Save.morale + item.moraleGrant, 0f, 100f);
            if (item.coachTrustGrant > 0f) Save.coachTrust = Mathf.Clamp(Save.coachTrust + item.coachTrustGrant, 0f, 100f);
            if (item.instantStamina > 0f) Save.stamina = Mathf.Clamp(Save.stamina + item.instantStamina, 0f, 100f);
            if (item.clearsInjury) Save.injuryWeeksRemaining = 0;
            if (item.extraTrainingSessions > 0) Save.trainingSessionsLeftThisWeek += item.extraTrainingSessions;

            RefreshSponsorOffers();
            AddNews($"Purchased: {item.name}", item.description);
            return $"Bought {item.name}!";
        }

        public static string GetAgentTitle(int tier)
        {
            switch (tier)
            {
                case 1: return "Regional Agent (+18% Salary & Better Bids)";
                case 2: return "Continental Agent (+38% Salary & Div 1/2 Access)";
                case 3: return "Global Super-Agent (+65% Salary & Top Sponsors)";
                default: return "Self-Represented (No Agent Bonus)";
            }
        }

        public static int GetAgentHireCost(int nextTier)
        {
            switch (nextTier)
            {
                case 1: return 15000;
                case 2: return 85000;
                case 3: return 320000;
                default: return 0;
            }
        }

        public float GetAgentSalaryMultiplier()
        {
            switch (Save != null ? Save.agentTier : 0)
            {
                case 1: return 1.18f;
                case 2: return 1.38f;
                case 3: return 1.65f;
                default: return 1.0f;
            }
        }

        public string HireNextAgent()
        {
            if (Save == null) return "No active career.";
            if (Save.agentTier >= 3) return "You already have a Global Super-Agent!";
            int nextTier = Save.agentTier + 1;
            int cost = Mod.freeShopItems ? 0 : GetAgentHireCost(nextTier);
            if (Save.money < cost) return $"Need ${cost:N0} to hire {GetAgentTitle(nextTier)}.";

            Save.money -= cost;
            Save.agentTier = nextTier;
            RefreshSponsorOffers();
            TryGenerateTransferOffer();
            AddNews($"Hired {GetAgentTitle(nextTier)}", "Your new agent is already negotiating bigger contracts, transfer bids, and sponsor deals!");
            return $"Hired Tier {nextTier} Agent!";
        }

        public void RefreshSponsorOffers()
        {
            if (Save == null) return;
            Save.sponsorOffers.Clear();
            float mult = GetSponsorPayoutMultiplier();
            long fans = Save.fans;

            // Tier 1 (always accessible), Tier 2 (2,500+ fans), Tier 3 (18,000+ fans)
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_local",
                brandName = SponsorBrands[_rng.Next(0, 3)],
                tierLabel = "Local Brand",
                weeklyPay = Mathf.RoundToInt(1400 * mult),
                goalBonus = Mathf.RoundToInt(400 * mult),
                weeksRemaining = 12,
                minFansRequired = 0
            });
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_national",
                brandName = SponsorBrands[_rng.Next(2, 5)],
                tierLabel = "National Partner",
                weeklyPay = Mathf.RoundToInt((4200 + Math.Min(fans / 10, 4000)) * mult),
                goalBonus = Mathf.RoundToInt(1200 * mult),
                weeksRemaining = 14,
                minFansRequired = 2500
            });
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_global",
                brandName = SponsorBrands[_rng.Next(4, SponsorBrands.Length)],
                tierLabel = "Global Icon Deal",
                weeklyPay = Mathf.RoundToInt((14500 + Math.Min(fans / 6, 25000)) * mult),
                goalBonus = Mathf.RoundToInt(3500 * mult),
                weeksRemaining = 18,
                minFansRequired = 18000
            });
        }

        public string SignSponsorDeal(string sponsorId)
        {
            if (Save == null) return "No active career.";
            SponsorDeal found = null;
            for (int i = 0; i < Save.sponsorOffers.Count; i++)
            {
                if (Save.sponsorOffers[i].id == sponsorId) { found = Save.sponsorOffers[i]; break; }
            }
            if (found == null) return "Sponsor offer not found.";
            if (Save.fans < found.minFansRequired && !Mod.freeShopItems)
                return $"Requires {found.minFansRequired:N0} fans (buy Lifestyle assets or score goals to grow fans!).";

            Save.activeSponsor = new SponsorDeal
            {
                id = found.id,
                brandName = found.brandName,
                tierLabel = found.tierLabel,
                weeklyPay = found.weeklyPay,
                goalBonus = found.goalBonus,
                weeksRemaining = found.weeksRemaining,
                minFansRequired = found.minFansRequired
            };
            AddNews($"Signed Sponsor: {found.brandName}", $"${found.weeklyPay:N0}/wk + ${found.goalBonus:N0} per goal for {found.weeksRemaining} weeks!");
            return $"Signed with {found.brandName}!";
        }

        // =====================================================================
        // TRAINING (PLAYER MODE)
        // =====================================================================
        public string PerformTraining(TrainingType type)
        {
            if (Save == null || Save.isRetired || Save.manager.isActive) return "Player training unavailable.";
            if (Save.seasonEndedWaitingSummary) return "Review your season summary first.";
            if (Save.trainingSessionsLeftThisWeek <= 0) return "No training sessions left this week.";

            if (type == TrainingType.RestRecovery)
            {
                Save.trainingSessionsLeftThisWeek--;
                float before = Save.stamina;
                Save.stamina = Mathf.Clamp(Save.stamina + 34f + GetShopWeeklyStaminaBonus() * 0.5f, 0f, 100f);
                Save.morale = Mathf.Clamp(Save.morale + 5f, 0f, 100f);
                string healMsg = "";
                if (Save.injuryWeeksRemaining > 0)
                {
                    Save.injuryWeeksRemaining = Mathf.Max(0, Save.injuryWeeksRemaining - 1);
                    healMsg = Save.injuryWeeksRemaining == 0 ? " Fully recovered!" : $" Injury now {Save.injuryWeeksRemaining}w.";
                }
                return $"Rest & Recovery: Stamina {Mathf.RoundToInt(before)}% -> {Mathf.RoundToInt(Save.stamina)}%.{healMsg}";
            }

            if (Save.injuryWeeksRemaining > 0 && !Mod.noInjuries)
            {
                return $"Injured ({Save.injuryWeeksRemaining}w left). Use Rest or Sports Surgery in SHOP.";
            }

            float staminaCost = Mod.unlimitedStamina ? 0f : 18f * (1f - GetShopStaminaDrainDiscount() * 0.5f);
            if (!Mod.unlimitedStamina && Save.stamina < 15f)
            {
                return "Stamina too low (<15%). Rest, buy Recovery Pack in SHOP, or enable Unlimited Stamina.";
            }

            Save.trainingSessionsLeftThisWeek--;
            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina - staminaCost, 0f, 100f);

            ClubConfig club = GetUserClub();
            int facilities = Save.GetClubFacilities(Save.contract.clubId, club != null ? club.facilities : 1);
            float facilityBonus = 1f + (facilities - 1) * 0.14f;
            float ageFactor = Save.age <= 21 ? 1.18f : (Save.age <= 28 ? 1.0f : 0.85f);
            float baseXp = 38f * facilityBonus * ageFactor * GetShopXpMultiplier() * Mod.xpMultiplier;

            AttributeValue attr = Save.stats.GetByTraining(type);
            int levelUps = attr.AddXp(baseXp);
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + 1.8f, 0f, 100f);

            string injuryNote = "";
            float injuryChance = Save.OwnsItem("coach_cryo") ? 0.08f : 0.14f;
            if (!Mod.noInjuries && Save.stamina < 25f && _rng.NextDouble() < injuryChance)
            {
                Save.injuryWeeksRemaining = _rng.Next(1, 3);
                injuryNote = $" Pulled a muscle! Out {Save.injuryWeeksRemaining}w.";
                AddNews("Training Knock", $"{Save.playerName} overtrained on low stamina ({Save.injuryWeeksRemaining}w injury).");
            }

            string lvlText = levelUps > 0 ? $" LEVEL UP! (+{levelUps} -> {attr.level})" : $" (+{Mathf.RoundToInt(baseXp)} XP)";
            return $"{type} Drill complete{lvlText}.{injuryNote}";
        }

        // =====================================================================
        // CLUB, MATCH PREPARATION & PROGRESSION
        // =====================================================================
        public ClubConfig GetUserClub()
        {
            if (Save == null) return null;
            return World.GetClub(Save.ActiveClubId);
        }

        public int GetUserDivisionTier()
        {
            if (Save == null) return 3;
            return Save.GetClubTier(Save.ActiveClubId);
        }

        public bool IsUserStarter()
        {
            if (Save == null) return false;
            if (Save.manager.isActive) return true;
            if (Mod.alwaysStarter) return true;
            if (Save.injuryWeeksRemaining > 0 && !Mod.noInjuries) return false;
            int clubRating = Save.GetClubRating(Save.contract.clubId);
            int ovr = Save.GetOverall();
            return Save.coachTrust >= 58f || ovr >= clubRating - 2 || Save.contract.role >= SquadRole.Starter;
        }

        public MatchContext PrepareCurrentWeekMatch()
        {
            if (Save == null || Save.isRetired || Save.seasonEndedWaitingSummary) return null;

            // World Cup Match Check (Weeks 21..23, Player Mode only)
            if (!Save.manager.isActive && Save.worldCup != null && Save.worldCup.active && Save.currentWeek >= 21 && Save.currentWeek <= 23)
            {
                return PrepareWorldCupMatch();
            }

            FixtureData userFixture = FindUserFixtureForWeek(Save.currentWeek);
            if (userFixture == null) return null;

            ClubConfig home = World.GetClub(userFixture.homeClubId);
            ClubConfig away = World.GetClub(userFixture.awayClubId);
            bool userIsHome = userFixture.homeClubId == Save.ActiveClubId;
            bool injured = !Save.manager.isActive && Save.injuryWeeksRemaining > 0 && !Mod.noInjuries;

            string compTitle;
            switch (userFixture.competition)
            {
                case CompetitionType.ContinentalSemi:
                    compTitle = $"{World.continentalCupName} • Semi-Final"; break;
                case CompetitionType.ContinentalFinal:
                    compTitle = $"{World.continentalCupName} • GRAND FINAL"; break;
                case CompetitionType.NationalCupQF:
                    compTitle = $"{World.nationalCupName} • Quarter-Final"; break;
                case CompetitionType.NationalCupSF:
                    compTitle = $"{World.nationalCupName} • Semi-Final"; break;
                case CompetitionType.NationalCupFinal:
                    compTitle = $"{World.nationalCupName} • CUP FINAL"; break;
                default:
                    DivisionConfig div = World.GetDivision(userFixture.divisionTier);
                    compTitle = $"{(div != null ? div.name : "League")} • Matchday {userFixture.week}";
                    break;
            }

            return new MatchContext
            {
                fixture = userFixture,
                homeClub = home,
                awayClub = away,
                homeRating = Save.GetClubRating(userFixture.homeClubId),
                awayRating = Save.GetClubRating(userFixture.awayClubId),
                userIsHome = userIsHome,
                userIsStarter = IsUserStarter(),
                userInjured = injured,
                userOverall = Save.GetOverall(),
                competitionTitle = compTitle,
                isManagerMatch = Save.manager.isActive,
                managerTactic = Save.manager.tactic,
                gearOddsBonus = GetShopKeyMomentBonus(),
                gearStaminaDiscount = GetShopStaminaDrainDiscount()
            };
        }

        private MatchContext PrepareWorldCupMatch()
        {
            CompetitionType ct = Save.worldCup.stage == 1 ? CompetitionType.WorldCupQF
                : (Save.worldCup.stage == 2 ? CompetitionType.WorldCupSF : CompetitionType.WorldCupFinal);
            string stageLabel = Save.worldCup.stage == 1 ? "QUARTER-FINAL"
                : (Save.worldCup.stage == 2 ? "SEMI-FINAL" : "WORLD CUP FINAL");

            string userNat = Save.worldCup.userNation;
            string oppNat = Save.worldCup.currentOpponentNation;
            int userTeamRating = Mathf.Clamp(Mathf.RoundToInt(Save.GetOverall() * 0.55f + 36f), 72, 92);

            FixtureData wcFix = new FixtureData
            {
                week = Save.currentWeek,
                divisionTier = 0,
                competition = ct,
                homeClubId = "wc_user",
                awayClubId = "wc_opp",
                homeDisplayName = userNat,
                awayDisplayName = oppNat
            };

            return new MatchContext
            {
                fixture = wcFix,
                homeNameOverride = $"{userNat} NT",
                awayNameOverride = $"{oppNat} NT",
                homeShortOverride = ShortNationCode(userNat),
                awayShortOverride = ShortNationCode(oppNat),
                homeColorOverride = new Color(0.08f, 0.72f, 0.50f, 1f),
                awayColorOverride = new Color(0.92f, 0.28f, 0.28f, 1f),
                hasCustomColors = true,
                homeRating = userTeamRating,
                awayRating = Save.worldCup.currentOpponentRating,
                userIsHome = true,
                userIsStarter = true,
                userInjured = false,
                userOverall = Save.GetOverall(),
                competitionTitle = $"WORLD CUP • {stageLabel}",
                isWorldCupMatch = true,
                gearOddsBonus = GetShopKeyMomentBonus(),
                gearStaminaDiscount = GetShopStaminaDrainDiscount()
            };
        }

        private string ShortNationCode(string nation)
        {
            if (string.IsNullOrEmpty(nation)) return "NAT";
            string clean = nation.Replace(" ", "").ToUpperInvariant();
            return clean.Length >= 3 ? clean.Substring(0, 3) : clean;
        }

        public MatchOutcome CompleteMatchAndAdvanceWeek(MatchOutcome outcome)
        {
            if (Save == null || Save.isRetired) return outcome;

            // Handle World Cup match path cleanly
            if (outcome != null && outcome.isWorldCupMatch)
            {
                ResolveWorldCupMatchOutcome(outcome);
                return outcome;
            }

            if (outcome != null && outcome.fixture != null)
            {
                ApplyFixtureResult(outcome.fixture, outcome.homeGoals, outcome.awayGoals);
                if (outcome.isManagerMatch) ApplyManagerMatchResult(outcome);
                else ApplyUserMatchRewards(outcome);

                // Handle National FA Cup progression immediately when a FA Cup match finishes
                if (outcome.fixture.competition == CompetitionType.NationalCupQF ||
                    outcome.fixture.competition == CompetitionType.NationalCupSF ||
                    outcome.fixture.competition == CompetitionType.NationalCupFinal)
                {
                    ResolveNationalCupMatch(outcome.fixture);
                }
            }

            // If user still has another fixture in the same week (e.g. League + FA Cup double-header), stop here without advancing week!
            if (FindUserFixtureForWeek(Save.currentWeek) != null)
            {
                return outcome;
            }

            // Simulate all remaining unplayed fixtures for this week
            SimulateOtherFixturesForWeek(Save.currentWeek);

            // Weekly economy, upkeep & monthly awards
            if (Save.manager.isActive)
            {
                ProcessManagerWeeklyUpkeep();
            }
            else
            {
                ProcessPlayerWeeklyUpkeep();
            }

            // Monthly award checks (Weeks 4, 8, 12, 16)
            if (Save.currentWeek == 4 || Save.currentWeek == 8 || Save.currentWeek == 12 || Save.currentWeek == 16)
            {
                EvaluateMonthlyAward(Save.currentWeek);
            }

            // Calendar advancement
            if (Save.currentWeek == 18)
            {
                SetupContinentalCupFromDiv1();
                Save.currentWeek = 19;
                if (FindUserFixtureForWeek(19) == null)
                {
                    SimulateOtherFixturesForWeek(19);
                    SetupContinentalFinal();
                    SimulateOtherFixturesForWeek(20);
                    TryStartWorldCupOrFinalizeSeason();
                }
            }
            else if (Save.currentWeek == 19)
            {
                SetupContinentalFinal();
                Save.currentWeek = 20;
                if (FindUserFixtureForWeek(20) == null)
                {
                    SimulateOtherFixturesForWeek(20);
                    TryStartWorldCupOrFinalizeSeason();
                }
            }
            else if (Save.currentWeek == 20)
            {
                TryStartWorldCupOrFinalizeSeason();
            }
            else
            {
                Save.currentWeek++;
            }

            return outcome;
        }

        public void AdvanceWeekWithoutMatch()
        {
            CompleteMatchAndAdvanceWeek(null);
        }

        private void ProcessPlayerWeeklyUpkeep()
        {
            int paidSalary = Mathf.RoundToInt(Save.contract.weeklySalary * Mod.salaryMultiplier);
            int sponsorPay = 0;
            if (Save.activeSponsor != null && Save.activeSponsor.weeksRemaining > 0 && !string.IsNullOrEmpty(Save.activeSponsor.brandName))
            {
                sponsorPay = Mathf.RoundToInt(Save.activeSponsor.weeklyPay * Mod.salaryMultiplier);
                Save.activeSponsor.weeksRemaining--;
                if (Save.activeSponsor.weeksRemaining == 0)
                {
                    AddNews("Sponsor Contract Expired", $"Your deal with {Save.activeSponsor.brandName} has ended. Sign a new sponsor in SHOP!");
                }
            }

            Save.money += paidSalary + sponsorPay;
            Save.contract.weeksRemaining = Mathf.Max(0, Save.contract.weeksRemaining - 1);

            if (Save.injuryWeeksRemaining > 0)
            {
                Save.injuryWeeksRemaining = Mod.noInjuries ? 0 : Mathf.Max(0, Save.injuryWeeksRemaining - 1);
            }

            float weeklyRec = 24f + GetShopWeeklyStaminaBonus();
            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina + weeklyRec, 0f, 100f);
            Save.trainingSessionsLeftThisWeek = GetWeeklyTrainingAllowance();

            UpdateSquadRole();
            CheckNationalTeamCallUp();
            CheckWeeklyTransfersAndEvents();
        }

        private void CheckNationalTeamCallUp()
        {
            if (Save.international.calledUp) return;
            if (Save.GetOverall() >= 68 || Mod.alwaysStarter || Mod.forceWorldCupThisSeason)
            {
                Save.international.calledUp = true;
                Save.fans += 3500;
                AddNews($"NATIONAL TEAM CALL-UP: {Save.nationality}!",
                    $"The {Save.nationality} manager called up {Save.playerName} to the senior international squad!");
            }
        }

        private void ApplyUserMatchRewards(MatchOutcome outcome)
        {
            if (!outcome.userPlayed) return;

            Save.currentSeasonStats.appearances++;
            Save.currentSeasonStats.goals += outcome.userGoals;
            Save.currentSeasonStats.assists += outcome.userAssists;
            Save.currentSeasonStats.spectacularGoals += outcome.spectacularGoals;
            Save.currentSeasonStats.ratingSum += outcome.userRating;
            if (outcome.userMotm) Save.currentSeasonStats.motmCount++;

            // Clean sheet check for defenders / GK
            int goalsConceded = outcome.fixture.homeClubId == Save.contract.clubId ? outcome.awayGoals : outcome.homeGoals;
            if (goalsConceded == 0) Save.currentSeasonStats.cleanSheets++;

            // Monthly POTM tracking (League matches)
            if (outcome.fixture.competition == CompetitionType.League)
            {
                Save.currentSeasonStats.monthApps++;
                Save.currentSeasonStats.monthGoals += outcome.userGoals;
                Save.currentSeasonStats.monthAssists += outcome.userAssists;
                Save.currentSeasonStats.monthRatingSum += outcome.userRating;
            }

            Save.careerAppearances++;
            Save.careerGoals += outcome.userGoals;
            Save.careerAssists += outcome.userAssists;
            if (outcome.userMotm) Save.careerMotm++;

            // Goal & assist bonuses (Club + Sponsor!)
            int clubBonus = outcome.userGoals * Save.contract.goalBonus + outcome.userAssists * (Save.contract.goalBonus / 2);
            int sponsorGoalBonus = (Save.activeSponsor != null && Save.activeSponsor.weeksRemaining > 0)
                ? outcome.userGoals * Save.activeSponsor.goalBonus
                : 0;
            Save.money += Mathf.RoundToInt((clubBonus + sponsorGoalBonus) * Mod.salaryMultiplier);

            float ratingDelta = outcome.userRating - 6.6f;
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + ratingDelta * 4.5f + (outcome.userMotm ? 5f : 0f), 0f, 100f);
            Save.morale = Mathf.Clamp(Save.morale + ratingDelta * 3.5f, 15f, 100f);

            int tierMult = 4 - GetUserDivisionTier();
            long fanGain = Math.Max(0, (long)((outcome.userGoals * 220 + outcome.userAssists * 120 + (outcome.userMotm ? 450 : 50)) * tierMult));
            Save.fans += fanGain;

            float matchXp = Mathf.Max(14f, outcome.xpEarned) * GetShopXpMultiplier() * Mod.xpMultiplier;
            DistributeMatchXp(matchXp);

            if (!Mod.unlimitedStamina)
            {
                float discountedStam = outcome.staminaSpent * (1f - GetShopStaminaDrainDiscount());
                Save.stamina = Mathf.Clamp(Save.stamina - discountedStam, 5f, 100f);
            }
            if (!Mod.noInjuries && outcome.userInjuredInMatch)
            {
                Save.injuryWeeksRemaining = Mathf.Max(Save.injuryWeeksRemaining, outcome.injuryWeeks);
                AddNews("Match Injury", $"{Save.playerName} picked up a knock during the match ({outcome.injuryWeeks}w out).");
            }

            if (outcome.fixture.competition == CompetitionType.League)
            {
                ScorerEntry userEntry = FindOrCreateUserScorerEntry(outcome.fixture.divisionTier);
                userEntry.goals += outcome.userGoals;
                userEntry.assists += outcome.userAssists;
            }
        }

        private void EvaluateMonthlyAward(int week)
        {
            int monthNum = week / 4;
            if (Save.manager.isActive)
            {
                if (Save.manager.monthMatches >= 3 && Save.manager.monthWins >= 3)
                {
                    Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 8f, 0f, 100f);
                    AddAward(AwardCategory.ManagerAward, $"Manager of the Month (M{monthNum})",
                        $"Led {GetUserClub()?.name} to {Save.manager.monthWins} wins in {Save.manager.monthMatches} matches!", "manager_clipboard");
                }
                Save.manager.monthWins = 0;
                Save.manager.monthMatches = 0;
            }
            else
            {
                if (Save.currentSeasonStats.monthApps >= 3 &&
                    (Save.currentSeasonStats.MonthAverageRating >= 7.50f || (Save.currentSeasonStats.monthGoals + Save.currentSeasonStats.monthAssists) >= 5))
                {
                    Save.potmCount++;
                    int bonus = Mathf.RoundToInt((4 - GetUserDivisionTier()) * 4500 * Mod.salaryMultiplier);
                    Save.money += bonus;
                    Save.fans += 1200 * (4 - GetUserDivisionTier());
                    AddAward(AwardCategory.IndividualMonthly, $"Div {GetUserDivisionTier()} Player of the Month (M{monthNum})",
                        $"Avg {Save.currentSeasonStats.MonthAverageRating:0.00} • {Save.currentSeasonStats.monthGoals}G {Save.currentSeasonStats.monthAssists}A (+${bonus:N0})",
                        "trophy_goldenboot");
                }
                Save.currentSeasonStats.ResetMonth();
            }
        }

        // =====================================================================
        // NATIONAL FA CUP (Weeks 6, 12, 17)
        // =====================================================================
        private void SeedNationalCupQuarterFinal()
        {
            Save.nationalCup = new NationalCupState { active = true, userRoundReached = 1 };
            ClubConfig opp = PickRandomOpponentClub(Save.ActiveClubId);
            Save.fixtures.Add(new FixtureData
            {
                week = 6,
                divisionTier = 0,
                competition = CompetitionType.NationalCupQF,
                homeClubId = Save.ActiveClubId,
                awayClubId = opp.id
            });
        }

        private void ResolveNationalCupMatch(FixtureData f)
        {
            string winner = DetermineKnockoutWinner(f);
            bool userWon = winner == Save.ActiveClubId;

            if (f.competition == CompetitionType.NationalCupQF)
            {
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 2;
                    ClubConfig opp = PickRandomOpponentClub(Save.ActiveClubId, preferHigherTier: true);
                    Save.fixtures.Add(new FixtureData
                    {
                        week = 12,
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupSF,
                        homeClubId = opp.id,
                        awayClubId = Save.ActiveClubId
                    });
                    AddNews($"{World.nationalCupName}: Into the Semis!", $"{GetUserClub()?.name} advanced to the Semi-Final!");
                }
                else
                {
                    Save.nationalCup.championClubId = PickRandomDiv1ClubId(Save.ActiveClubId);
                    AddNews($"{World.nationalCupName}: Knocked Out", $"{GetUserClub()?.name} exited in the Quarter-Finals.");
                }
            }
            else if (f.competition == CompetitionType.NationalCupSF)
            {
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 3;
                    ClubConfig opp = World.GetClub(PickRandomDiv1ClubId(Save.ActiveClubId));
                    Save.fixtures.Add(new FixtureData
                    {
                        week = 17,
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupFinal,
                        homeClubId = Save.ActiveClubId,
                        awayClubId = opp.id
                    });
                    AddNews($"{World.nationalCupName}: FINALISTS!", $"{GetUserClub()?.name} reached the {World.nationalCupName} Final against {opp.name}!");
                }
                else
                {
                    Save.nationalCup.championClubId = PickRandomDiv1ClubId(Save.ActiveClubId);
                }
            }
            else if (f.competition == CompetitionType.NationalCupFinal)
            {
                Save.nationalCup.championClubId = winner;
                Save.nationalCup.runnerUpClubId = winner == f.homeClubId ? f.awayClubId : f.homeClubId;
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 4;
                    int prize = Mathf.RoundToInt(120000 * Mod.salaryMultiplier);
                    if (Save.manager.isActive)
                    {
                        Save.manager.clubBudget += 650000;
                        Save.manager.managerTrophies++;
                    }
                    else
                    {
                        Save.money += prize;
                        Save.fans += 7500;
                        Save.careerTrophies++;
                    }
                    AddAward(AwardCategory.ClubTrophy, $"{World.nationalCupName} Winner",
                        $"{GetUserClub()?.name} lifted the domestic cup trophy!", "trophy_continental");
                }
            }
        }

        private ClubConfig PickRandomOpponentClub(string excludeId, bool preferHigherTier = false)
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                if (World.clubs[i].id == excludeId) continue;
                if (preferHigherTier && Save.GetClubTier(World.clubs[i].id) > 2) continue;
                pool.Add(World.clubs[i]);
            }
            if (pool.Count == 0) return World.clubs[0];
            return pool[_rng.Next(pool.Count)];
        }

        private string PickRandomDiv1ClubId(string excludeId)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                string id = World.clubs[i].id;
                if (id != excludeId && Save.GetClubTier(id) == 1) ids.Add(id);
            }
            return ids.Count > 0 ? ids[_rng.Next(ids.Count)] : World.clubs[0].id;
        }

        // =====================================================================
        // NATIONAL TEAM & WORLD CUP (Weeks 21..23)
        // =====================================================================
        private void TryStartWorldCupOrFinalizeSeason()
        {
            bool isWorldCupSeason = (Save.seasonNumber % 4 == 0) || Mod.forceWorldCupThisSeason;
            if (!Save.manager.isActive && isWorldCupSeason)
            {
                if (!Save.international.calledUp && (Save.GetOverall() >= 68 || Mod.alwaysStarter || Mod.forceWorldCupThisSeason))
                {
                    Save.international.calledUp = true;
                }

                if (Save.international.calledUp)
                {
                    StartWorldCupTournament();
                    return;
                }
            }
            FinalizeSeason();
        }

        private void StartWorldCupTournament()
        {
            Save.currentWeek = 21;
            Save.international.worldCupGoalsThisTournament = 0;
            Save.international.worldCupAssistsThisTournament = 0;
            Save.international.worldCupRatingSum = 0f;
            Save.international.worldCupAppsThisTournament = 0;

            string opp = PickWorldCupOpponent(Save.nationality);
            Save.worldCup = new WorldCupState
            {
                active = true,
                stage = 1,
                userNation = Save.nationality,
                currentOpponentNation = opp,
                currentOpponentRating = _rng.Next(75, 83)
            };
            Save.worldCup.logLines.Add($"Called up for {Save.nationality} in the World Cup Quarter-Final vs {opp}!");
            AddNews("WORLD CUP KICKOFF!", $"{Save.playerName} joins {Save.nationality} for the World Cup Quarter-Final against {opp}!");
        }

        private void ResolveWorldCupMatchOutcome(MatchOutcome outcome)
        {
            Save.international.caps++;
            Save.international.goals += outcome.userGoals;
            Save.international.assists += outcome.userAssists;
            Save.international.worldCupGoalsThisTournament += outcome.userGoals;
            Save.international.worldCupAssistsThisTournament += outcome.userAssists;
            Save.international.worldCupRatingSum += outcome.userRating;
            Save.international.worldCupAppsThisTournament++;
            Save.fans += 4500 + outcome.userGoals * 2500;
            Save.money += Mathf.RoundToInt(40000 * Mod.salaryMultiplier);

            bool userWon = outcome.homeGoals > outcome.awayGoals;
            if (outcome.homeGoals == outcome.awayGoals)
            {
                // Penalty shootout!
                userWon = _rng.NextDouble() < (Mod.boostKeyMomentOdds ? 0.72 : 0.55);
                Save.worldCup.logLines.Add(userWon ? "Won dramatic Penalty Shootout!" : "Lost on penalties.");
            }

            string stageName = Save.worldCup.stage == 1 ? "Quarter-Final" : (Save.worldCup.stage == 2 ? "Semi-Final" : "Final");
            Save.worldCup.logLines.Add($"{stageName}: {Save.worldCup.userNation} {outcome.homeGoals}-{outcome.awayGoals} {Save.worldCup.currentOpponentNation} ({(userWon ? "WIN" : "OUT")})");

            if (!userWon)
            {
                Save.worldCup.active = false;
                Save.worldCup.stage = 4;
                Save.worldCup.championNation = PickWorldCupOpponent(Save.nationality);
                AddNews("World Cup Campaign Ends", $"{Save.nationality} exited in the {stageName}. {Save.worldCup.championNation} won the trophy.");
                FinalizeSeason();
                return;
            }

            if (Save.worldCup.stage < 3)
            {
                Save.worldCup.stage++;
                Save.currentWeek++;
                string nextOpp = PickWorldCupOpponent(Save.nationality, Save.worldCup.currentOpponentNation);
                Save.worldCup.currentOpponentNation = nextOpp;
                Save.worldCup.currentOpponentRating = Save.worldCup.stage == 2 ? _rng.Next(80, 87) : _rng.Next(84, 91);
                Save.stamina = Mathf.Clamp(Save.stamina + 35f, 0f, 100f);
                AddNews($"World Cup {(Save.worldCup.stage == 2 ? "Semi-Final" : "FINAL")}!",
                    $"{Save.nationality} advance to face {nextOpp}!");
            }
            else
            {
                // WORLD CUP CHAMPIONS!!
                Save.worldCup.active = false;
                Save.worldCup.stage = 4;
                Save.worldCup.championNation = Save.nationality;
                Save.international.worldCupTitles++;
                Save.careerTrophies++;
                Save.fans += 50000;
                Save.money += Mathf.RoundToInt(500000 * Mod.salaryMultiplier);

                AddAward(AwardCategory.WorldHonor, "WORLD CUP CHAMPION",
                    $"Lifted the World Cup with {Save.nationality}! ({Save.international.worldCupGoalsThisTournament}G {Save.international.worldCupAssistsThisTournament}A)",
                    "trophy_worldcup");

                float wcAvg = Save.international.worldCupAppsThisTournament > 0
                    ? Save.international.worldCupRatingSum / Save.international.worldCupAppsThisTournament
                    : 0f;
                if (wcAvg >= 7.5f)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "World Cup Golden Ball",
                        $"Best Player of the Tournament (Avg {wcAvg:0.00})", "trophy_ballondor");
                }
                if (Save.international.worldCupGoalsThisTournament >= 3)
                {
                    AddAward(AwardCategory.WorldHonor, "World Cup Golden Boot",
                        $"Top Scorer with {Save.international.worldCupGoalsThisTournament} goals!", "trophy_goldenboot");
                }

                FinalizeSeason();
            }
        }

        private string PickWorldCupOpponent(string exclude1, string exclude2 = "")
        {
            List<string> pool = new List<string>();
            for (int i = 0; i < World.nationalities.Count; i++)
            {
                string n = World.nationalities[i];
                if (n != exclude1 && n != exclude2) pool.Add(n);
            }
            return pool.Count > 0 ? pool[_rng.Next(pool.Count)] : "Brazil";
        }

        // =====================================================================
        // REALISTIC END-OF-SEASON CLUB, INDIVIDUAL & BALLON D'OR AWARDS
        // =====================================================================
        private void FinalizeSeason()
        {
            if (Save.seasonEndedWaitingSummary) return;

            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == 20 && f.competition == CompetitionType.ContinentalFinal && f.played)
                {
                    Save.continentalCup.finalPlayed = true;
                    Save.continentalCup.finalHomeGoals = f.homeGoals;
                    Save.continentalCup.finalAwayGoals = f.awayGoals;
                    Save.continentalCup.championClubId = DetermineKnockoutWinner(f);
                }
            }

            int userTier = GetUserDivisionTier();
            List<ClubStanding> userDivStandings = GetSortedStandings(userTier);
            int userClubPos = 1;
            ClubStanding myStanding = null;
            for (int i = 0; i < userDivStandings.Count; i++)
            {
                if (userDivStandings[i].clubId == Save.ActiveClubId)
                {
                    userClubPos = i + 1;
                    myStanding = userDivStandings[i];
                    break;
                }
            }

            List<string> highlights = new List<string>();
            DivisionConfig userDiv = World.GetDivision(userTier);
            bool wonLeague = userClubPos == 1;
            bool wonNationalCup = Save.nationalCup != null && Save.nationalCup.championClubId == Save.ActiveClubId;
            bool wonContinental = Save.continentalCup != null && Save.continentalCup.finalPlayed && Save.continentalCup.championClubId == Save.ActiveClubId;
            bool unbeaten = myStanding != null && myStanding.played >= 18 && myStanding.lost == 0;

            // --- CLUB HONORS ---
            if (wonLeague)
            {
                int prize = Mathf.RoundToInt((userDiv != null ? userDiv.championPrize : 50000) * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += prize * 4;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += prize;
                    Save.fans += (4 - userTier) * 3000;
                }
                string title = $"{(userDiv != null ? userDiv.name : "League")} Champion";
                AddAward(AwardCategory.ClubTrophy, title, $"{GetUserClub()?.name} finished 1st with {myStanding?.points ?? 0} pts!", "trophy_continental");
                highlights.Add($"CHAMPION: {title}");
            }

            if (unbeaten)
            {
                AddAward(AwardCategory.ClubTrophy, "Invincibles Shield", $"{GetUserClub()?.name} went all 18 league matches UNBEATEN!", "trophy_continental");
                highlights.Add("INVINCIBLES SEASON (0 Losses)!");
            }

            if (wonContinental)
            {
                int cupPrize = Mathf.RoundToInt(350000 * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += 2500000;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += cupPrize;
                    Save.fans += 16000;
                }
                AddAward(AwardCategory.ClubTrophy, World.continentalCupName, $"Champions of the Continent with {GetUserClub()?.name}!", "trophy_continental");
                highlights.Add($"CONTINENTAL CHAMPIONS!");
            }

            if (wonLeague && wonNationalCup && wonContinental && userTier == 1)
            {
                if (Save.manager.isActive) Save.manager.managerTrophies++;
                else Save.careerTrophies++;
                AddAward(AwardCategory.ClubTrophy, "THE CONTINENTAL TREBLE", $"Historic Triple Crown: Div 1 + {World.nationalCupName} + {World.continentalCupName}!", "trophy_ballondor");
                highlights.Add("HISTORIC CONTINENTAL TREBLE!");
            }
            else if (wonLeague && wonNationalCup)
            {
                AddAward(AwardCategory.ClubTrophy, "Domestic Double", $"Won both League Title & {World.nationalCupName} in Season {Save.seasonNumber}!", "trophy_continental");
                highlights.Add("DOMESTIC DOUBLE!");
            }

            // --- INDIVIDUAL / MANAGER HONORS ---
            if (Save.manager.isActive)
            {
                if (wonLeague || userClubPos <= 2 || wonContinental)
                {
                    Save.manager.managerTrophies++;
                    AddAward(AwardCategory.ManagerAward, $"Div {userTier} Manager of the Season",
                        $"Guided {GetUserClub()?.name} to #{userClubPos} ({Save.manager.seasonWins}W-{Save.manager.seasonDraws}D-{Save.manager.seasonLosses}L)", "manager_clipboard");
                    highlights.Add($"Div {userTier} Manager of the Season");
                }
            }
            else
            {
                List<ScorerEntry> scorers = GetSortedScorers(userTier);
                if (scorers.Count > 0 && scorers[0].isUser && scorers[0].goals > 0)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Golden Boot", $"{scorers[0].goals} league goals in Season {Save.seasonNumber}", "trophy_goldenboot");
                    highlights.Add($"Golden Boot ({scorers[0].goals}G)");

                    if (userTier == 1 && scorers[0].goals >= 14)
                    {
                        Save.careerTrophies++;
                        AddAward(AwardCategory.WorldHonor, "Continental Golden Shoe", $"Top marksman in top-flight football ({scorers[0].goals} goals)!", "trophy_goldenboot");
                        highlights.Add("Continental Golden Shoe!");
                    }
                }

                // Playmaker Award (Most Assists)
                List<ScorerEntry> byAssists = new List<ScorerEntry>(scorers);
                byAssists.Sort((a, b) => b.assists.CompareTo(a.assists));
                if (byAssists.Count > 0 && byAssists[0].isUser && byAssists[0].assists >= 6)
                {
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Playmaker of the Season", $"{byAssists[0].assists} league assists!", "trophy_goldenboot");
                    highlights.Add($"Playmaker Award ({byAssists[0].assists}A)");
                }

                // Golden Glove / Best Defender
                bool isDefPos = Save.position == PlayerPosition.GK || Save.position == PlayerPosition.CB ||
                                Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM;
                if (isDefPos && Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.3f && Save.currentSeasonStats.cleanSheets >= 5)
                {
                    string title = Save.position == PlayerPosition.GK ? "Golden Glove Award" : "Defender of the Season";
                    AddAward(AwardCategory.IndividualSeason, title, $"{Save.currentSeasonStats.cleanSheets} clean sheets • Avg {Save.currentSeasonStats.AverageRating:0.00}", "trophy_continental");
                    highlights.Add(title);
                }

                // Golden Boy (U21)
                if (Save.age <= 21 && Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.30f)
                {
                    AddAward(AwardCategory.IndividualSeason, "Golden Boy Award (U21)", $"Best young talent of Season {Save.seasonNumber} (Age {Save.age}, Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_ballondor");
                    highlights.Add("Golden Boy (U21)");
                }

                // Team of the Season (TOTS XI)
                if (Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.25f)
                {
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Team of the Season (XI)", $"Selected as best {Save.position} in Division {userTier}!", "trophy_continental");
                }

                // League MVP
                if (Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.60f)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Player of the Season", $"League MVP (Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_ballondor");
                    highlights.Add($"Div {userTier} MVP");
                }

                // Puskas Goal of the Season
                if (Save.currentSeasonStats.spectacularGoals >= 2 || Save.currentSeasonStats.goals >= 20)
                {
                    AddAward(AwardCategory.WorldHonor, "Puskas Goal of the Season", "Awarded for breathtaking wonder-strikes across the season!", "trophy_goldenboot");
                    highlights.Add("Puskas Goal of the Season");
                }

                // BALLON D'OR TOP-3 CEREMONY
                string ballonMsg = RunBallonDorCeremony(userTier, wonLeague, wonContinental, Save.worldCup?.championNation == Save.nationality);
                if (!string.IsNullOrEmpty(ballonMsg)) highlights.Add(ballonMsg);
            }

            // Promotion / Relegation
            string moveNote = ApplyPromotionAndRelegation();
            if (!string.IsNullOrEmpty(moveNote)) highlights.Add(moveNote);

            // Archive season record
            Save.seasonHistory.Add(new CareerSeasonRecord
            {
                seasonNumber = Save.seasonNumber,
                age = Save.age,
                clubName = GetUserClub()?.name ?? Save.ActiveClubId,
                divisionTier = userTier,
                finalLeaguePosition = userClubPos,
                overallAtEnd = Save.GetOverall(),
                appearances = Save.manager.isActive ? (Save.manager.seasonWins + Save.manager.seasonDraws + Save.manager.seasonLosses) : Save.currentSeasonStats.appearances,
                goals = Save.manager.isActive ? Save.manager.seasonWins : Save.currentSeasonStats.goals,
                assists = Save.manager.isActive ? Save.manager.seasonDraws : Save.currentSeasonStats.assists,
                averageRating = Save.currentSeasonStats.AverageRating,
                isManagerSeason = Save.manager.isActive,
                highlights = highlights.Count > 0 ? string.Join(" | ", highlights) : $"Finished #{userClubPos} in Div {userTier}"
            });

            string cupChampName = !string.IsNullOrEmpty(Save.continentalCup.championClubId)
                ? World.GetClub(Save.continentalCup.championClubId)?.name
                : "N/A";

            string ballonBlock = "";
            if (!Save.manager.isActive && Save.lastBallonDorRanking.Count >= 3)
            {
                ballonBlock = $"\nBallon d'Or Top 3:\n" +
                    $"1. {Save.lastBallonDorRanking[0].playerName} ({Save.lastBallonDorRanking[0].votePoints} pts)\n" +
                    $"2. {Save.lastBallonDorRanking[1].playerName} ({Save.lastBallonDorRanking[1].votePoints} pts)\n" +
                    $"3. {Save.lastBallonDorRanking[2].playerName} ({Save.lastBallonDorRanking[2].votePoints} pts)\n";
            }

            Save.pendingSeasonSummaryText =
                $"SEASON {Save.seasonNumber} COMPLETE ({(Save.manager.isActive ? "MANAGER" : "PLAYER")})\n" +
                $"Club: {GetUserClub()?.name} (Finished #{userClubPos} in Div {userTier})\n" +
                (Save.manager.isActive
                    ? $"Record: {Save.manager.seasonWins}W - {Save.manager.seasonDraws}D - {Save.manager.seasonLosses}L\n"
                    : $"Apps: {Save.currentSeasonStats.appearances}  |  Goals: {Save.currentSeasonStats.goals}  |  Assists: {Save.currentSeasonStats.assists}  |  Avg: {Save.currentSeasonStats.AverageRating:0.00}\n") +
                $"{World.continentalCupName} Winner: {cupChampName}\n" +
                ballonBlock +
                (highlights.Count > 0 ? "\nHonors & Highlights:\n• " + string.Join("\n• ", highlights) : "");

            Save.seasonEndedWaitingSummary = true;
            AddNews($"Season {Save.seasonNumber} Ceremony", Save.seasonHistory[Save.seasonHistory.Count - 1].highlights);
        }

        private string RunBallonDorCeremony(int userTier, bool wonLeague, bool wonContinental, bool wonWorldCup)
        {
            Save.lastBallonDorRanking.Clear();

            // Compute realistic voting score for User
            int userScore = 0;
            if (userTier == 1) userScore += 180;
            else if (userTier == 2) userScore += 65;
            else userScore += 15;

            userScore += Mathf.RoundToInt(Save.currentSeasonStats.AverageRating * 30f);
            userScore += Save.currentSeasonStats.goals * 8 + Save.currentSeasonStats.assists * 6;
            if (wonLeague && userTier == 1) userScore += 85;
            if (wonContinental) userScore += 130;
            if (wonWorldCup) userScore += 160;

            // 2 rival world-class NPC stars from Div 1 clubs
            List<ClubStanding> d1 = GetSortedStandings(1);
            string c1Name = d1.Count > 0 ? d1[0].clubName : "Real Solaris";
            string c2Name = d1.Count > 1 ? d1[1].clubName : "Royal Albion FC";

            int npc1Score = _rng.Next(415, 520);
            int npc2Score = _rng.Next(370, 470);

            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = Save.playerName,
                clubName = GetUserClub()?.name ?? "Club",
                votePoints = userScore,
                summary = $"{Save.currentSeasonStats.goals}G {Save.currentSeasonStats.assists}A • Avg {Save.currentSeasonStats.AverageRating:0.00}",
                isUser = true
            });
            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                clubName = c1Name,
                votePoints = npc1Score,
                summary = "World Superstar • Div 1 Standout",
                isUser = false
            });
            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                clubName = c2Name,
                votePoints = npc2Score,
                summary = "Continental Star • Elite Playmaker",
                isUser = false
            });

            Save.lastBallonDorRanking.Sort((a, b) => b.votePoints.CompareTo(a.votePoints));

            if (Save.lastBallonDorRanking[0].isUser)
            {
                Save.careerTrophies++;
                Save.fans += 45000;
                Save.money += Mathf.RoundToInt(250000 * Mod.salaryMultiplier);
                AddAward(AwardCategory.WorldHonor, "BALLON D'OR WINNER!",
                    $"Voted #1 World Footballer of the Year ({userScore} votes)!", "trophy_ballondor");
                return $"BALLON D'OR WINNER! (#1 with {userScore} pts)";
            }
            if (Save.lastBallonDorRanking[1].isUser || Save.lastBallonDorRanking[2].isUser)
            {
                int pos = Save.lastBallonDorRanking[1].isUser ? 2 : 3;
                AddAward(AwardCategory.WorldHonor, $"Ballon d'Or Podium (#{pos})",
                    $"Finished #{pos} in World Footballer of the Year voting ({userScore} pts)!", "trophy_ballondor");
                return $"Ballon d'Or Top-3 Finalist (#{pos})";
            }
            return "";
        }

        private void AddAward(AwardCategory cat, string title, string detail, string iconKey)
        {
            Save.awards.Add(new AwardRecord
            {
                seasonNumber = Save.seasonNumber,
                week = Save.currentWeek,
                category = cat,
                title = title,
                detail = detail,
                iconKey = iconKey
            });
        }

        // =====================================================================
        // MANAGER / COACH MODE (POST-RETIREMENT OR TRANSITION)
        // =====================================================================
        public List<ManagerJobOffer> GenerateManagerJobOffers()
        {
            List<ManagerJobOffer> offers = new List<ManagerJobOffer>();
            if (Save == null) return offers;

            // Offer one club from each eligible tier based on career reputation
            int minTier = (Save.careerTrophies >= 4 || Save.GetOverall() >= 82 || Save.money >= 500000) ? 1
                        : (Save.careerTrophies >= 1 || Save.GetOverall() >= 72 ? 2 : 3);

            for (int tier = 3; tier >= minTier; tier--)
            {
                List<ClubConfig> pool = new List<ClubConfig>();
                for (int i = 0; i < World.clubs.Count; i++)
                {
                    if (Save.GetClubTier(World.clubs[i].id) == tier) pool.Add(World.clubs[i]);
                }
                if (pool.Count == 0) continue;
                ClubConfig chosen = pool[_rng.Next(pool.Count)];
                offers.Add(new ManagerJobOffer
                {
                    clubId = chosen.id,
                    clubName = chosen.name,
                    divisionTier = tier,
                    clubRating = Save.GetClubRating(chosen.id),
                    transferBudget = tier == 1 ? 4500000 : (tier == 2 ? 1500000 : 450000)
                });
            }

            Save.manager.jobOffers = offers;
            return offers;
        }

        public string StartManagerCareer(string clubId)
        {
            if (Save == null) return "No save active.";
            ClubConfig club = World.GetClub(clubId);
            if (club == null) return "Club not found.";

            int tier = Save.GetClubTier(clubId);
            Save.isRetired = false;
            Save.seasonEndedWaitingSummary = false;
            Save.manager.isActive = true;
            Save.manager.clubId = clubId;
            Save.manager.clubBudget = tier == 1 ? 4500000 : (tier == 2 ? 1500000 : 450000);
            Save.manager.boardConfidence = 70f;
            Save.manager.squadMorale = 76f;
            Save.manager.squadSessionsLeftThisWeek = 1;
            Save.manager.seasonWins = 0;
            Save.manager.seasonDraws = 0;
            Save.manager.seasonLosses = 0;
            Save.manager.monthWins = 0;
            Save.manager.monthMatches = 0;

            RefreshManagerTransferMarket();
            AddNews($"APPOINTED MANAGER: {club.name}",
                $"Club legend {Save.playerName} takes charge of {club.name} in Division {tier} with a ${Save.manager.clubBudget:N0} transfer warchest!");
            return $"Appointed Head Coach of {club.name}!";
        }

        public void RefreshManagerTransferMarket()
        {
            if (Save == null || !Save.manager.isActive) return;
            Save.manager.transferMarket.Clear();
            int clubRating = Save.GetClubRating(Save.manager.clubId);
            Array posArr = Enum.GetValues(typeof(PlayerPosition));

            for (int i = 0; i < 4; i++)
            {
                int targetRating = Mathf.Clamp(clubRating + _rng.Next(0, 8), 58, 94);
                int boost = targetRating >= clubRating + 5 ? 2 : 1;
                int fee = Mathf.RoundToInt((150000 + Mathf.Pow(Mathf.Max(1, targetRating - 52), 2.35f) * 320f));
                Save.manager.transferMarket.Add(new ManagerTransferTarget
                {
                    id = Guid.NewGuid().ToString("N").Substring(0, 6),
                    playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                    position = (PlayerPosition)posArr.GetValue(_rng.Next(posArr.Length)),
                    age = _rng.Next(18, 29),
                    rating = targetRating,
                    fee = fee,
                    squadRatingBoost = boost
                });
            }
        }

        public string ManagerSetTactic(ManagerTactic tactic)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            Save.manager.tactic = tactic;
            return $"Match Tactic set to {tactic}.";
        }

        public string ManagerTrainSquad(ManagerTrainFocus focus)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            if (Save.manager.squadSessionsLeftThisWeek <= 0) return "Squad session already completed this week.";

            Save.manager.squadSessionsLeftThisWeek--;
            Save.manager.trainingFocus = focus;
            Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 5f, 20f, 100f);

            string extra = "";
            if (_rng.NextDouble() < 0.28 * Mod.xpMultiplier)
            {
                BoostClubRating(Save.manager.clubId, 1);
                extra = " Squad Rating improved +1!";
            }
            return $"Squad {focus} Training complete (+5 Morale).{extra}";
        }

        public string ManagerSignPlayer(string targetId)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            ManagerTransferTarget target = null;
            for (int i = 0; i < Save.manager.transferMarket.Count; i++)
            {
                if (Save.manager.transferMarket[i].id == targetId) { target = Save.manager.transferMarket[i]; break; }
            }
            if (target == null) return "Player no longer available.";

            int fee = Mod.freeShopItems ? 0 : target.fee;
            if (Save.manager.clubBudget < fee) return $"Club budget too low (Need ${fee:N0}).";

            Save.manager.clubBudget -= fee;
            BoostClubRating(Save.manager.clubId, target.squadRatingBoost);
            Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 6f, 0f, 100f);
            Save.manager.transferMarket.Remove(target);
            AddNews($"Club Signing: {target.playerName}", $"{GetUserClub()?.name} signed {target.playerName} ({target.position}, OVR {target.rating}) for ${fee:N0} (+{target.squadRatingBoost} Team OVR)!");
            return $"Signed {target.playerName}! Team Rating +{target.squadRatingBoost}!";
        }

        public string ManagerUpgradeFacilities()
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            int current = Save.GetClubFacilities(Save.manager.clubId, 1);
            if (current >= 5) return "Club facilities are already Level 5 (World Class)!";
            int cost = Mod.freeShopItems ? 0 : current * 450000;
            if (Save.manager.clubBudget < cost) return $"Need ${cost:N0} in Club Budget.";

            Save.manager.clubBudget -= cost;
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == Save.manager.clubId)
                {
                    Save.clubStates[i].facilities = Mathf.Min(5, current + 1);
                    Save.clubStates[i].rating = Mathf.Min(96, Save.clubStates[i].rating + 1);
                    break;
                }
            }
            AddNews("Club Facilities Upgraded!", $"{GetUserClub()?.name} upgraded training complex to Level {current + 1}/5 (+1 Team OVR)!");
            return $"Facilities upgraded to Level {current + 1}!";
        }

        public string ManagerInjectPersonalFunds(long amount)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            if (Save.money < amount) return $"You only have ${Save.money:N0} personal funds.";
            Save.money -= amount;
            Save.manager.clubBudget += amount;
            Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 10f, 0f, 100f);
            return $"Injected ${amount:N0} personal fortune into Club Budget!";
        }

        public string BuyClubOwnership()
        {
            if (Save == null || !Save.manager.isActive) return "Enter Manager Mode first.";
            if (Save.manager.ownsClub) return "You already own this club!";
            long price = Mod.freeShopItems ? 0 : 2000000;
            if (Save.money < price) return $"Need ${price:N0} personal wealth to buy majority club ownership.";
            Save.money -= price;
            Save.manager.ownsClub = true;
            Save.manager.boardConfidence = 100f;
            Save.manager.clubBudget += 3000000;
            AddAward(AwardCategory.ManagerAward, "Club Owner & Chairman", $"Purchased majority ownership of {GetUserClub()?.name}!", "trophy_ballondor");
            return $"You now OWN {GetUserClub()?.name} (+$3M club capital)!";
        }

        private void BoostClubRating(string clubId, int delta)
        {
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == clubId)
                {
                    Save.clubStates[i].rating = Mathf.Clamp(Save.clubStates[i].rating + delta, 50, 97);
                    return;
                }
            }
        }

        private void ApplyManagerMatchResult(MatchOutcome outcome)
        {
            bool isHome = outcome.fixture.homeClubId == Save.manager.clubId;
            int myG = isHome ? outcome.homeGoals : outcome.awayGoals;
            int oppG = isHome ? outcome.awayGoals : outcome.homeGoals;

            Save.manager.totalMatches++;
            Save.manager.monthMatches++;
            if (myG > oppG)
            {
                Save.manager.totalWins++;
                Save.manager.seasonWins++;
                Save.manager.monthWins++;
                Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 4f, 0f, 100f);
                Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 3.5f, 0f, 100f);
                Save.manager.clubBudget += 75000;
            }
            else if (myG == oppG)
            {
                Save.manager.totalDraws++;
                Save.manager.seasonDraws++;
                Save.manager.clubBudget += 30000;
            }
            else
            {
                Save.manager.totalLosses++;
                Save.manager.seasonLosses++;
                Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale - 4f, 15f, 100f);
                if (!Save.manager.ownsClub)
                    Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence - 4.5f, 10f, 100f);
            }
        }

        private void ProcessManagerWeeklyUpkeep()
        {
            int tier = GetUserDivisionTier();
            long mgrSalary = Mathf.RoundToInt((4 - tier) * 18000 * Mod.salaryMultiplier);
            Save.money += mgrSalary;
            Save.manager.clubBudget += (4 - tier) * 45000;
            Save.manager.squadSessionsLeftThisWeek = 1;
            if (Save.currentWeek % 4 == 0) RefreshManagerTransferMarket();
        }

        // =====================================================================
        // SHARED SIMULATION HELPERS
        // =====================================================================
        private void DistributeMatchXp(float totalXp)
        {
            switch (Save.position)
            {
                case PlayerPosition.ST:
                    Save.stats.shooting.AddXp(totalXp * 0.42f);
                    Save.stats.pace.AddXp(totalXp * 0.24f);
                    Save.stats.dribbling.AddXp(totalXp * 0.20f);
                    Save.stats.physical.AddXp(totalXp * 0.14f);
                    break;
                case PlayerPosition.LW:
                case PlayerPosition.RW:
                    Save.stats.dribbling.AddXp(totalXp * 0.34f);
                    Save.stats.pace.AddXp(totalXp * 0.32f);
                    Save.stats.shooting.AddXp(totalXp * 0.20f);
                    Save.stats.passing.AddXp(totalXp * 0.14f);
                    break;
                case PlayerPosition.CAM:
                case PlayerPosition.CM:
                    Save.stats.passing.AddXp(totalXp * 0.38f);
                    Save.stats.dribbling.AddXp(totalXp * 0.26f);
                    Save.stats.shooting.AddXp(totalXp * 0.18f);
                    Save.stats.physical.AddXp(totalXp * 0.18f);
                    break;
                default:
                    Save.stats.defending.AddXp(totalXp * 0.42f);
                    Save.stats.physical.AddXp(totalXp * 0.28f);
                    Save.stats.passing.AddXp(totalXp * 0.16f);
                    Save.stats.pace.AddXp(totalXp * 0.14f);
                    break;
            }
        }

        private void UpdateSquadRole()
        {
            int clubRating = Save.GetClubRating(Save.contract.clubId);
            int ovr = Save.GetOverall();
            if (ovr >= clubRating + 4 && Save.coachTrust >= 75f) Save.contract.role = SquadRole.Star;
            else if (IsUserStarter()) Save.contract.role = SquadRole.Starter;
            else if (Save.coachTrust >= 35f) Save.contract.role = SquadRole.Rotation;
            else Save.contract.role = SquadRole.Youth;
        }

        private void CheckWeeklyTransfersAndEvents()
        {
            for (int i = Save.transferOffers.Count - 1; i >= 0; i--)
            {
                if (Save.transferOffers[i].expiresWeek < Save.currentWeek) Save.transferOffers.RemoveAt(i);
            }

            if (Save.contract.weeksRemaining <= 10 && !Save.contractRenewalAvailable)
            {
                Save.contractRenewalAvailable = true;
                int tier = GetUserDivisionTier();
                DivisionConfig div = World.GetDivision(tier);
                int ovr = Save.GetOverall();
                float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
                int targetSal = Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, ratio) * GetAgentSalaryMultiplier());
                Save.renewalSalaryOffer = Mathf.Max(Save.contract.weeklySalary + 500, targetSal);
                Save.renewalGoalBonusOffer = Mathf.Max(500, Save.renewalSalaryOffer / 5);
                AddNews("Contract Renewal Offer", $"{GetUserClub()?.name} offered ${Save.renewalSalaryOffer:N0}/wk for 2 more seasons.");
            }

            bool isWindow = Save.currentWeek == 6 || Save.currentWeek == 12 || Save.currentWeek == 17;
            bool modBoost = (Mod.easyTransferOffers || Save.agentTier >= 2) && (Save.currentWeek % 3 == 0);
            if ((isWindow || modBoost) && Save.transferOffers.Count < 3)
            {
                TryGenerateTransferOffer();
            }

            if (Save.currentWeek % 5 == 0) RefreshSponsorOffers();

            if (_rng.NextDouble() < 0.20)
            {
                int roll = _rng.Next(4);
                if (roll == 0)
                {
                    int sponsorBonus = Mathf.RoundToInt((1400 + (4 - GetUserDivisionTier()) * 2600) * Mod.salaryMultiplier);
                    Save.money += sponsorBonus;
                    Save.fans += 300;
                    AddNews("Media Appearance Fee", $"You earned ${sponsorBonus:N0} for a post-match TV interview!");
                }
                else if (roll == 1)
                {
                    Save.stats.passing.AddXp(26f * Mod.xpMultiplier);
                    Save.stats.dribbling.AddXp(26f * Mod.xpMultiplier);
                    AddNews("Veteran Mentor Session", "A club legend shared secret drills (+XP Passing & Dribbling).");
                }
                else if (roll == 2)
                {
                    Save.morale = Mathf.Clamp(Save.morale + 7f, 0f, 100f);
                    Save.fans += 450;
                    AddNews("Viral Highlight Clip", "Your match skills went viral (+450 fans)!");
                }
                else
                {
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 5f, 0f, 100f);
                    AddNews("Manager Praise", "The head coach praised your professionalism in training.");
                }
            }
        }

        private void TryGenerateTransferOffer()
        {
            int ovr = Save.GetOverall();
            int currentTier = GetUserDivisionTier();
            int agentReach = Save.agentTier * 4;
            List<ClubConfig> candidates = new List<ClubConfig>();

            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == Save.contract.clubId) continue;
                int cTier = Save.GetClubTier(c.id);
                int cRating = Save.GetClubRating(c.id);

                bool attractive = Mod.easyTransferOffers
                    ? (cTier <= currentTier && cRating <= ovr + 16 + agentReach)
                    : (cRating >= ovr - 6 && cRating <= ovr + 6 + agentReach && cTier <= currentTier);

                if (attractive && !HasOfferFrom(c.id)) candidates.Add(c);
            }

            if (candidates.Count == 0) return;

            ClubConfig chosen = candidates[_rng.Next(candidates.Count)];
            int tier = Save.GetClubTier(chosen.id);
            DivisionConfig div = World.GetDivision(tier);
            int cRatingChosen = Save.GetClubRating(chosen.id);
            float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
            int salary = Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, ratio) * GetAgentSalaryMultiplier() * (0.95f + (float)_rng.NextDouble() * 0.25f));
            salary = Mathf.Max(salary, div.baseSalaryMin);

            Save.transferOffers.Add(new TransferOffer
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8),
                clubId = chosen.id,
                clubName = chosen.name,
                divisionTier = tier,
                clubRating = cRatingChosen,
                weeklySalary = salary,
                goalBonus = Mathf.Max(500, salary / 5),
                contractWeeks = 36,
                promisedRole = ovr >= cRatingChosen ? SquadRole.Starter : SquadRole.Rotation,
                expiresWeek = Mathf.Min(20, Save.currentWeek + 4)
            });

            AddNews($"Transfer Bid: {chosen.name}", $"{chosen.name} (Div {tier}, OVR {cRatingChosen}) offered ${salary:N0}/wk!");
        }

        private bool HasOfferFrom(string clubId)
        {
            for (int i = 0; i < Save.transferOffers.Count; i++)
                if (Save.transferOffers[i].clubId == clubId) return true;
            return false;
        }

        public string AcceptTransferOffer(string offerId)
        {
            if (Save == null) return "No active career.";
            TransferOffer found = null;
            for (int i = 0; i < Save.transferOffers.Count; i++)
                if (Save.transferOffers[i].id == offerId) { found = Save.transferOffers[i]; break; }
            if (found == null) return "Offer expired.";

            Save.contract.clubId = found.clubId;
            Save.contract.weeklySalary = found.weeklySalary;
            Save.contract.goalBonus = found.goalBonus;
            Save.contract.weeksRemaining = found.contractWeeks;
            Save.contract.role = found.promisedRole;
            Save.coachTrust = 55f;
            Save.morale = Mathf.Clamp(Save.morale + 12f, 0f, 100f);
            Save.contractRenewalAvailable = false;
            Save.transferOffers.Clear();

            AddNews($"Transfer Completed: {found.clubName}", $"{Save.playerName} joined {found.clubName} (${found.weeklySalary:N0}/wk)!");
            return $"Joined {found.clubName}!";
        }

        public void DeclineTransferOffer(string offerId)
        {
            if (Save == null) return;
            for (int i = Save.transferOffers.Count - 1; i >= 0; i--)
                if (Save.transferOffers[i].id == offerId) Save.transferOffers.RemoveAt(i);
        }

        public string AcceptContractRenewal()
        {
            if (Save == null || !Save.contractRenewalAvailable) return "No renewal pending.";
            Save.contract.weeklySalary = Save.renewalSalaryOffer;
            Save.contract.goalBonus = Save.renewalGoalBonusOffer;
            Save.contract.weeksRemaining = 36;
            Save.contractRenewalAvailable = false;
            Save.morale = Mathf.Clamp(Save.morale + 8f, 0f, 100f);
            AddNews("Contract Renewed", $"Signed 2-season extension at {GetUserClub()?.name} (${Save.contract.weeklySalary:N0}/wk).");
            return "Contract renewed!";
        }

        public string RetireCareer()
        {
            if (Save == null) return "No active career.";
            Save.isRetired = true;
            Save.seasonEndedWaitingSummary = false;
            GenerateManagerJobOffers();
            AddNews("Legend Retires", $"{Save.playerName} retires at age {Save.age} with {Save.careerGoals} goals & {Save.careerTrophies} trophies. Coaching offers have arrived!");
            return "Retired! You can now transition into Manager Mode!";
        }

        private void SetupContinentalCupFromDiv1()
        {
            List<ClubStanding> div1 = GetSortedStandings(1);
            if (div1.Count < 4) return;

            Save.continentalCup = new CupBracketState
            {
                active = true,
                semi1HomeId = div1[0].clubId,
                semi1AwayId = div1[3].clubId,
                semi2HomeId = div1[1].clubId,
                semi2AwayId = div1[2].clubId
            };

            Save.fixtures.Add(new FixtureData { week = 19, divisionTier = 0, competition = CompetitionType.ContinentalSemi, homeClubId = div1[0].clubId, awayClubId = div1[3].clubId });
            Save.fixtures.Add(new FixtureData { week = 19, divisionTier = 0, competition = CompetitionType.ContinentalSemi, homeClubId = div1[1].clubId, awayClubId = div1[2].clubId });
        }

        private void SetupContinentalFinal()
        {
            if (!Save.continentalCup.active) return;
            FixtureData s1 = null, s2 = null;
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == 19 && f.competition == CompetitionType.ContinentalSemi)
                {
                    if (s1 == null) s1 = f; else s2 = f;
                }
            }
            if (s1 == null || s2 == null) return;

            string w1 = DetermineKnockoutWinner(s1);
            string w2 = DetermineKnockoutWinner(s2);

            Save.continentalCup.semi1Played = true;
            Save.continentalCup.semi1HomeGoals = s1.homeGoals;
            Save.continentalCup.semi1AwayGoals = s1.awayGoals;
            Save.continentalCup.semi1WinnerId = w1;

            Save.continentalCup.semi2Played = true;
            Save.continentalCup.semi2HomeGoals = s2.homeGoals;
            Save.continentalCup.semi2AwayGoals = s2.awayGoals;
            Save.continentalCup.semi2WinnerId = w2;

            Save.continentalCup.finalHomeId = w1;
            Save.continentalCup.finalAwayId = w2;

            Save.fixtures.Add(new FixtureData { week = 20, divisionTier = 0, competition = CompetitionType.ContinentalFinal, homeClubId = w1, awayClubId = w2 });
        }

        private string DetermineKnockoutWinner(FixtureData f)
        {
            if (f.homeGoals > f.awayGoals) return f.homeClubId;
            if (f.awayGoals > f.homeGoals) return f.awayClubId;
            int hr = Save.GetClubRating(f.homeClubId);
            int ar = Save.GetClubRating(f.awayClubId);
            double homeProb = Mathf.Clamp(0.5f + (hr - ar) * 0.015f, 0.35f, 0.65f);
            return _rng.NextDouble() < homeProb ? f.homeClubId : f.awayClubId;
        }

        private string ApplyPromotionAndRelegation()
        {
            List<ClubStanding> d1 = GetSortedStandings(1);
            List<ClubStanding> d2 = GetSortedStandings(2);
            List<ClubStanding> d3 = GetSortedStandings(3);

            string userNote = "";
            if (d1.Count >= 10 && d2.Count >= 10 && d3.Count >= 10)
            {
                string[] d1Down = { d1[d1.Count - 1].clubId, d1[d1.Count - 2].clubId };
                string[] d2Up = { d2[0].clubId, d2[1].clubId };
                string[] d2Down = { d2[d2.Count - 1].clubId, d2[d2.Count - 2].clubId };
                string[] d3Up = { d3[0].clubId, d3[1].clubId };

                SetClubTier(d1Down[0], 2); SetClubTier(d1Down[1], 2);
                SetClubTier(d2Up[0], 1); SetClubTier(d2Up[1], 1);
                SetClubTier(d2Down[0], 3); SetClubTier(d2Down[1], 3);
                SetClubTier(d3Up[0], 2); SetClubTier(d3Up[1], 2);

                string myClub = Save.ActiveClubId;
                if (myClub == d2Up[0] || myClub == d2Up[1]) userNote = "PROMOTED to Division 1!";
                else if (myClub == d3Up[0] || myClub == d3Up[1]) userNote = "PROMOTED to Division 2!";
                else if (myClub == d1Down[0] || myClub == d1Down[1]) userNote = "RELEGATED to Division 2.";
                else if (myClub == d2Down[0] || myClub == d2Down[1]) userNote = "RELEGATED to Division 3.";
            }
            return userNote;
        }

        private void SetClubTier(string clubId, int newTier)
        {
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == clubId)
                {
                    Save.clubStates[i].divisionTier = newTier;
                    int delta = newTier == 1 ? 2 : (newTier == 3 ? -1 : 0);
                    Save.clubStates[i].rating = Mathf.Clamp(Save.clubStates[i].rating + delta, 50, 94);
                    return;
                }
            }
        }

        public void StartNextSeason()
        {
            if (Save == null || Save.isRetired) return;

            Save.seasonEndedWaitingSummary = false;
            Save.pendingSeasonSummaryText = "";
            Save.seasonNumber++;
            Save.age++;
            Save.currentWeek = 1;
            Save.stamina = 100f;
            Save.trainingSessionsLeftThisWeek = GetWeeklyTrainingAllowance();
            Save.currentSeasonStats = new SeasonStats();
            Save.continentalCup = new CupBracketState();
            Save.worldCup = new WorldCupState();

            if (!Save.manager.isActive && Save.age >= 40)
            {
                RetireCareer();
                return;
            }

            if (Save.manager.isActive)
            {
                Save.manager.seasonWins = 0;
                Save.manager.seasonDraws = 0;
                Save.manager.seasonLosses = 0;
                Save.manager.squadSessionsLeftThisWeek = 1;
                Save.manager.clubBudget += (4 - GetUserDivisionTier()) * 800000;
                RefreshManagerTransferMarket();
            }
            else
            {
                if (Save.age >= 34 && !Mod.unlimitedStamina)
                {
                    Save.stats.pace.level = Mathf.Max(45, Save.stats.pace.level - 1);
                    Save.stats.physical.level = Mathf.Max(45, Save.stats.physical.level - 1);
                }
                if (Save.contract.weeksRemaining <= 0)
                {
                    Save.contract.weeksRemaining = 24;
                    AddNews("Auto-Extended Contract", $"{GetUserClub()?.name} activated a 1-season extension.");
                }
                RefreshSponsorOffers();
                TryGenerateTransferOffer();
            }

            InitializeSeasonWorld(Save);
            AddNews($"Season {Save.seasonNumber} Kickoff", $"Age {Save.age} • {(Save.manager.isActive ? "Managing" : "Playing for")} {GetUserClub()?.name} in Division {GetUserDivisionTier()}.");
        }

        private void InitializeSeasonWorld(CareerSaveData data)
        {
            data.standings.Clear();
            data.fixtures.Clear();
            data.topScorers.Clear();
            data.continentalCup = new CupBracketState();

            for (int tier = 1; tier <= 3; tier++)
            {
                List<ClubConfig> tierClubs = new List<ClubConfig>();
                for (int i = 0; i < World.clubs.Count; i++)
                {
                    ClubConfig c = World.clubs[i];
                    if (data.GetClubTier(c.id) == tier)
                    {
                        tierClubs.Add(c);
                        data.standings.Add(new ClubStanding
                        {
                            clubId = c.id,
                            clubName = c.name,
                            shortName = c.shortName,
                            divisionTier = tier,
                            rating = data.GetClubRating(c.id)
                        });
                    }
                }
                GenerateDoubleRoundRobinFixtures(data.fixtures, tierClubs, tier);
                SeedNpcScorersForDivision(data.topScorers, tierClubs, tier);
            }

            SeedNationalCupQuarterFinal();
            if (!data.manager.isActive)
                FindOrCreateUserScorerEntry(data.GetClubTier(data.contract.clubId));
        }

        private void GenerateDoubleRoundRobinFixtures(List<FixtureData> fixtures, List<ClubConfig> clubs, int tier)
        {
            int n = clubs.Count;
            if (n < 2) return;
            List<string> ids = new List<string>(n);
            for (int i = 0; i < n; i++) ids.Add(clubs[i].id);

            for (int i = n - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                string tmp = ids[i]; ids[i] = ids[j]; ids[j] = tmp;
            }

            int rounds = n - 1;
            int half = n / 2;
            for (int r = 0; r < rounds; r++)
            {
                for (int m = 0; m < half; m++)
                {
                    string a = ids[m];
                    string b = ids[n - 1 - m];
                    bool swap = (r + m) % 2 == 1;
                    fixtures.Add(new FixtureData { week = r + 1, divisionTier = tier, competition = CompetitionType.League, homeClubId = swap ? b : a, awayClubId = swap ? a : b });
                    fixtures.Add(new FixtureData { week = r + 1 + rounds, divisionTier = tier, competition = CompetitionType.League, homeClubId = swap ? a : b, awayClubId = swap ? b : a });
                }
                string last = ids[n - 1];
                for (int k = n - 1; k > 1; k--) ids[k] = ids[k - 1];
                ids[1] = last;
            }
        }

        private void SeedNpcScorersForDivision(List<ScorerEntry> list, List<ClubConfig> clubs, int tier)
        {
            for (int i = 0; i < clubs.Count; i++)
            {
                list.Add(new ScorerEntry
                {
                    playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                    clubId = clubs[i].id,
                    clubShort = clubs[i].shortName,
                    divisionTier = tier,
                    isUser = false
                });
            }
        }

        private ScorerEntry FindOrCreateUserScorerEntry(int tier)
        {
            for (int i = 0; i < Save.topScorers.Count; i++)
            {
                if (Save.topScorers[i].isUser)
                {
                    Save.topScorers[i].divisionTier = tier;
                    Save.topScorers[i].clubId = Save.contract.clubId;
                    Save.topScorers[i].clubShort = GetUserClub()?.shortName ?? "USR";
                    return Save.topScorers[i];
                }
            }
            ScorerEntry entry = new ScorerEntry
            {
                playerName = Save.playerName,
                clubId = Save.contract.clubId,
                clubShort = GetUserClub()?.shortName ?? "USR",
                divisionTier = tier,
                isUser = true
            };
            Save.topScorers.Add(entry);
            return entry;
        }

        private FixtureData FindUserFixtureForWeek(int week)
        {
            string myClub = Save.ActiveClubId;
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == week && !f.played && (f.homeClubId == myClub || f.awayClubId == myClub))
                    return f;
            }
            return null;
        }

        private void SimulateOtherFixturesForWeek(int week)
        {
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week != week || f.played) continue;

                int hr = Save.GetClubRating(f.homeClubId) + 2;
                int ar = Save.GetClubRating(f.awayClubId);
                int diff = hr - ar;

                int hg = SampleGoals(1.32 + diff * 0.042);
                int ag = SampleGoals(1.12 - diff * 0.038);
                ApplyFixtureResult(f, hg, ag);

                if (f.competition == CompetitionType.League)
                {
                    CreditNpcGoals(f.homeClubId, hg);
                    CreditNpcGoals(f.awayClubId, ag);
                }
            }
        }

        private int SampleGoals(double lambda)
        {
            lambda = Math.Max(0.25, Math.Min(3.6, lambda));
            double L = Math.Exp(-lambda);
            int k = 0;
            double p = 1.0;
            do { k++; p *= _rng.NextDouble(); } while (p > L && k < 8);
            return k - 1;
        }

        private void CreditNpcGoals(string clubId, int goals)
        {
            if (goals <= 0) return;
            for (int i = 0; i < Save.topScorers.Count; i++)
            {
                ScorerEntry s = Save.topScorers[i];
                if (!s.isUser && s.clubId == clubId)
                {
                    int starGoals = 0;
                    for (int g = 0; g < goals; g++) if (_rng.NextDouble() < 0.45) starGoals++;
                    s.goals += starGoals;
                    if (_rng.NextDouble() < 0.34) s.assists += 1;
                    break;
                }
            }
        }

        private void ApplyFixtureResult(FixtureData f, int hg, int ag)
        {
            f.played = true;
            f.homeGoals = hg;
            f.awayGoals = ag;

            if (f.competition != CompetitionType.League) return;

            ClubStanding home = FindStanding(f.homeClubId);
            ClubStanding away = FindStanding(f.awayClubId);
            if (home == null || away == null) return;

            home.played++; away.played++;
            home.goalsFor += hg; home.goalsAgainst += ag;
            away.goalsFor += ag; away.goalsAgainst += hg;

            if (hg > ag) { home.won++; home.points += 3; away.lost++; }
            else if (ag > hg) { away.won++; away.points += 3; home.lost++; }
            else { home.drawn++; away.drawn++; home.points += 1; away.points += 1; }
        }

        private ClubStanding FindStanding(string clubId)
        {
            for (int i = 0; i < Save.standings.Count; i++)
                if (Save.standings[i].clubId == clubId) return Save.standings[i];
            return null;
        }

        public List<ClubStanding> GetSortedStandings(int tier)
        {
            List<ClubStanding> list = new List<ClubStanding>();
            if (Save == null) return list;
            for (int i = 0; i < Save.standings.Count; i++)
                if (Save.standings[i].divisionTier == tier) list.Add(Save.standings[i]);

            list.Sort((a, b) =>
            {
                int cmp = b.points.CompareTo(a.points);
                if (cmp != 0) return cmp;
                cmp = b.GoalDifference.CompareTo(a.GoalDifference);
                if (cmp != 0) return cmp;
                cmp = b.goalsFor.CompareTo(a.goalsFor);
                if (cmp != 0) return cmp;
                return string.Compare(a.clubName, b.clubName, StringComparison.Ordinal);
            });
            return list;
        }

        public int GetUserClubStandingRank()
        {
            List<ClubStanding> table = GetSortedStandings(GetUserDivisionTier());
            for (int i = 0; i < table.Count; i++)
                if (table[i].clubId == Save.ActiveClubId) return i + 1;
            return 1;
        }

        public List<ScorerEntry> GetSortedScorers(int tier)
        {
            List<ScorerEntry> list = new List<ScorerEntry>();
            if (Save == null) return list;
            for (int i = 0; i < Save.topScorers.Count; i++)
                if (Save.topScorers[i].divisionTier == tier) list.Add(Save.topScorers[i]);
            list.Sort((a, b) =>
            {
                int cmp = b.goals.CompareTo(a.goals);
                return cmp != 0 ? cmp : b.assists.CompareTo(a.assists);
            });
            return list;
        }

        public void AddNews(string headline, string body)
        {
            if (Save == null) return;
            Save.newsFeed.Insert(0, new NewsItem { season = Save.seasonNumber, week = Save.currentWeek, headline = headline, body = body });
            if (Save.newsFeed.Count > 30) Save.newsFeed.RemoveRange(30, Save.newsFeed.Count - 30);
        }
    }
}
