using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        public WorldConfig World { get; private set; }
        public ModConfig Mod { get; private set; }
        public CareerSaveData Save { get; private set; }

        private readonly System.Random _rng;
        private readonly List<ShopItemConfig> _shopCatalog;
        private readonly List<BusinessInvestmentConfig> _investmentCatalog;
        private readonly List<PlayStyleDefinition> _playStyleDefs;

        private static readonly string[] NpcFirstNames =
        {
            "Lucas", "Mateo", "Kenji", "Rafael", "Dimas", "Soren", "Marco", "Liam",
            "Hugo", "Tariq", "Bima", "Tomas", "Nico", "Julian", "Kaito", "Enzo",
            "Gabriel", "Viktor", "Arjun", "Rizky", "Diego", "Noah", "Stefan", "Yusuf",
            "Thiago", "Jude", "Florian", "Pedri", "Federico", "Bukayo", "Mikel", "Theo"
        };

        private static readonly string[] NpcLastNames =
        {
            "Silva", "Moreno", "Vance", "Kowalski", "Pratama", "Lindholm", "Rossi", "Bauer",
            "Alvarez", "Tanaka", "Santoso", "Mercier", "Costa", "Novak", "Ferreira", "Sato",
            "Mendez", "Hadi", "Olsen", "Delgado", "Keller", "Ramos", "Wijaya", "Conti",
            "Valverde", "Gomez", "Barella", "Kimmich", "Saka", "Diallo", "Fernandes", "Molina"
        };

        private static readonly string[] IndoFirstNames =
        {
            "Rizky", "Marselino", "Pratama", "Asnawi", "Dimas", "Egy", "Witan", "Bagas",
            "Beckham", "Rachmat", "Nadeo", "Ernando", "Yakob", "Ramadhan", "Hokky", "Kadek",
            "Fajar", "Saddil", "Wahyu", "Alfeandra", "Arkhan", "Ricky", "Marc", "Stefano"
        };

        private static readonly string[] IndoLastNames =
        {
            "Ridho", "Ferdinan", "Arhan", "Mangkualam", "Drajad", "Maulana", "Sulaeman", "Kaffa",
            "Putra", "Irianto", "Argawinata", "Ari", "Sayuri", "Sananta", "Caraka", "Arel",
            "Fathur", "Ramdani", "Prasetyo", "Dewangga", "Fikri", "Kambuaya", "Klok", "Lilipaly"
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
            _investmentCatalog = ConfigAndSaveService.GetInvestmentCatalog();
            _playStyleDefs = ConfigAndSaveService.GetPlayStyleDefinitions();
            if (Save != null) EnsureModernCareerState();
        }

        public List<ShopItemConfig> GetShopCatalog() => _shopCatalog;
        public List<BusinessInvestmentConfig> GetInvestmentCatalog() => _investmentCatalog;
        public List<PlayStyleDefinition> GetPlayStyleDefinitions() => _playStyleDefs;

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
            PlayerArchetype archetype,
            OriginStory originStory = OriginStory.CleanSlate,
            int customStartingAge = 0,
            CharacterAppearance customAppearance = null)
        {
            int startAge = customStartingAge >= 16
                ? Mathf.Clamp(customStartingAge, 16, 28)
                : ConfigAndSaveService.GetOriginDefaultAge(originStory);

            CareerSaveData data = new CareerSaveData
            {
                saveVersion = 4,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3),
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Alex Pratama" : playerName.Trim(),
                nationality = string.IsNullOrWhiteSpace(nationality) ? "Indonesia" : nationality,
                position = position,
                archetype = archetype,
                originStory = originStory,
                age = startAge,
                seasonNumber = 1,
                currentWeek = 1,
                stamina = 100f,
                morale = 78f,
                coachTrust = originStory == OriginStory.GreatExpectations ? 54f : 46f,
                money = originStory == OriginStory.GreatExpectations ? 15000 : 5000,
                fans = originStory == OriginStory.GreatExpectations ? 1750 : 250,
                trainingSessionsLeftThisWeek = 2,
                appearance = customAppearance != null ? customAppearance.Clone() : new CharacterAppearance()
            };

            InitializeStartingStats(data.stats, position, archetype);
            ApplyOriginStoryModifiers(data, originStory);

            // Experienced starting age bonus (+1 maturity per 2 years above 17)
            int agePolish = Mathf.Clamp((startAge - 17) / 2, 0, 4);
            if (agePolish > 0)
            {
                data.stats.passing.level = Mathf.Min(99, data.stats.passing.level + agePolish);
                data.stats.physical.level = Mathf.Min(99, data.stats.physical.level + agePolish);
                if (position == PlayerPosition.CB || position == PlayerPosition.LB || position == PlayerPosition.RB || position == PlayerPosition.CDM || position == PlayerPosition.GK)
                    data.stats.defending.level = Mathf.Min(99, data.stats.defending.level + agePolish);
                else
                    data.stats.shooting.level = Mathf.Min(99, data.stats.shooting.level + agePolish);
            }

            data.clubStates.Clear();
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
            }

            Save = data;
            EnsureClubSquadsPopulated(true);
            GenerateOpeningClubOffers();

            // Pre-assign Offer #0 cleanly as default (while UI opens Opening Club Offers Popup for user to choose!)
            OpeningClubOffer defOffer = Save.openingOffers.Count > 0 ? Save.openingOffers[0] : null;
            ClubConfig startClub = defOffer != null ? World.GetClub(defOffer.clubId) : World.clubs[World.clubs.Count - 1];
            data.contract = new ContractData
            {
                clubId = startClub.id,
                weeklySalary = defOffer != null ? defOffer.weeklySalary : 3200,
                goalBonus = defOffer != null ? defOffer.goalBonus : 600,
                weeksRemaining = 36,
                role = defOffer != null ? defOffer.promisedRole : SquadRole.Starter
            };

            InitializeSeasonWorld(Save);
            SyncUserInClubSquad();
            AutoEquipUnlockedPlayStyles();
            RefreshSponsorOffers();
            AddNews($"Scouting Showcase Complete ({Save.playerName}, Age {Save.age})",
                $"[{ConfigAndSaveService.GetOriginStoryTitle(originStory)}] {Save.openingOffers.Count} clubs across global leagues tabled contract offers for OVR {Save.GetOverall()} {Save.position}!");
            AddSocialPost("@EuroScoutHQ", "Global Scouting Wire", "SHOWCASE", "#10B981",
                $"SCOUT REPORT: {Save.age}-year-old {Save.nationality} {Save.position} {Save.playerName} (OVR {Save.GetOverall()}) has {Save.openingOffers.Count} club offers on the table ahead of Matchday 1! #PitchLegend",
                _rng.Next(1200, 7400), "evt_scouting_trial");
            return Save;
        }

        private void ApplyOriginStoryModifiers(CareerSaveData data, OriginStory origin)
        {
            if (data.personality == null) data.personality = new PersonalityProfile();
            switch (origin)
            {
                case OriginStory.GreatExpectations:
                    data.stats.shooting.level = Mathf.Min(99, data.stats.shooting.level + 3);
                    data.stats.passing.level = Mathf.Min(99, data.stats.passing.level + 3);
                    data.stats.dribbling.level = Mathf.Min(99, data.stats.dribbling.level + 3);
                    data.stats.pace.level = Mathf.Min(99, data.stats.pace.level + 3);
                    data.stats.physical.level = Mathf.Min(99, data.stats.physical.level + 3);
                    data.stats.defending.level = Mathf.Min(99, data.stats.defending.level + 3);
                    data.personality.maverick += 25;
                    break;
                case OriginStory.ClimbToTheTop:
                    data.stats.shooting.level = Mathf.Max(35, data.stats.shooting.level - 2);
                    data.stats.passing.level = Mathf.Max(35, data.stats.passing.level - 2);
                    data.stats.dribbling.level = Mathf.Max(35, data.stats.dribbling.level - 2);
                    data.stats.pace.level = Mathf.Max(35, data.stats.pace.level - 2);
                    data.stats.physical.level = Mathf.Max(35, data.stats.physical.level - 2);
                    data.stats.defending.level = Mathf.Max(35, data.stats.defending.level - 2);
                    data.personality.heartbeat += 25;
                    break;
                case OriginStory.ReturnToGlory:
                    data.stats.passing.level = Mathf.Min(99, data.stats.passing.level + 4);
                    data.stats.physical.level = Mathf.Min(99, data.stats.physical.level + 4);
                    data.stats.defending.level = Mathf.Min(99, data.stats.defending.level + 4);
                    data.personality.virtuoso += 30;
                    break;
            }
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
            float baseXp = 38f * facilityBonus * ageFactor * GetTotalXpMultiplier();

            AttributeValue attr = Save.stats.GetByTraining(type);
            int levelUps = attr.AddXp(baseXp);
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + 1.8f * GetPersonalityTrustMultiplier(), 0f, 100f);

            if (type == TrainingType.Shooting || type == TrainingType.Pace) AddPersonalityPoints(PersonalityType.Maverick, 6);
            else if (type == TrainingType.Passing || type == TrainingType.Dribbling) AddPersonalityPoints(PersonalityType.Virtuoso, 6);
            else AddPersonalityPoints(PersonalityType.Heartbeat, 6);
            SyncUserInClubSquad();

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

            bool isRivalry = false;
            string rivalLabel = "";
            string myClubId = Save.ActiveClubId;
            string oppClubId = userIsHome ? userFixture.awayClubId : userFixture.homeClubId;
            string rivalId = ConfigAndSaveService.GetRivalClubId(myClubId, out string derbyTitle);
            if (!string.IsNullOrEmpty(rivalId) && rivalId == oppClubId)
            {
                isRivalry = true;
                rivalLabel = derbyTitle;
            }

            List<PlayStyleId> basePs = new List<PlayStyleId>();
            List<PlayStyleId> plusPs = new List<PlayStyleId>();
            if (!Save.manager.isActive && Save.equippedPlayStyles != null)
            {
                for (int i = 0; i < Save.equippedPlayStyles.Count; i++)
                {
                    PlayStyleId ps = (PlayStyleId)Save.equippedPlayStyles[i];
                    PlayStyleRank rk = GetPlayStyleRank(ps);
                    if (rk == PlayStyleRank.Plus) plusPs.Add(ps);
                    else if (rk == PlayStyleRank.Base) basePs.Add(ps);
                }
            }

            if (!Save.manager.isActive)
            {
                EnsureMatchObjectivesForWeek(userFixture, isRivalry, isRivalry ? (userIsHome ? away?.name : home?.name) : "");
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
                competitionTitle = isRivalry ? $"{rivalLabel} • {compTitle}" : compTitle,
                isManagerMatch = Save.manager.isActive,
                isRivalryMatch = isRivalry,
                rivalryLabel = rivalLabel,
                managerTactic = Save.manager.tactic,
                gearOddsBonus = GetShopKeyMomentBonus(),
                gearStaminaDiscount = GetShopStaminaDrainDiscount(),
                activeBasePlayStyles = basePs,
                activePlusPlayStyles = plusPs,
                matchObjectives = Save.currentMatchObjectives != null ? new List<MatchObjective>(Save.currentMatchObjectives) : new List<MatchObjective>()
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

            List<PlayStyleId> wcBase = new List<PlayStyleId>();
            List<PlayStyleId> wcPlus = new List<PlayStyleId>();
            if (Save.equippedPlayStyles != null)
            {
                for (int i = 0; i < Save.equippedPlayStyles.Count; i++)
                {
                    PlayStyleId ps = (PlayStyleId)Save.equippedPlayStyles[i];
                    PlayStyleRank rk = GetPlayStyleRank(ps);
                    if (rk == PlayStyleRank.Plus) wcPlus.Add(ps);
                    else if (rk == PlayStyleRank.Base) wcBase.Add(ps);
                }
            }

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
                gearStaminaDiscount = GetShopStaminaDrainDiscount(),
                activeBasePlayStyles = wcBase,
                activePlusPlayStyles = wcPlus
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
                ApplyFixtureResult(outcome.fixture, outcome.homeGoals, outcome.awayGoals, outcome.userPlayed ? outcome.userGoals : 0, outcome.userPlayed ? outcome.userAssists : 0);
                if (outcome.isManagerMatch) ApplyManagerMatchResult(outcome);
                else ApplyUserMatchRewards(outcome);

                // Handle National FA Cup progression immediately when a FA Cup match finishes
                if (outcome.fixture.competition == CompetitionType.NationalCupQF ||
                    outcome.fixture.competition == CompetitionType.NationalCupSF ||
                    outcome.fixture.competition == CompetitionType.NationalCupFinal)
                {
                    ResolveNationalCupMatch(outcome.fixture, outcome);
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

            int investmentPay = GetWeeklyInvestmentIncome();
            Save.money += paidSalary + sponsorPay + investmentPay;
            Save.contract.weeksRemaining = Mathf.Max(0, Save.contract.weeksRemaining - 1);

            if (Save.injuryWeeksRemaining > 0)
            {
                Save.injuryWeeksRemaining = Mod.noInjuries ? 0 : Mathf.Max(0, Save.injuryWeeksRemaining - 1);
            }

            float heartbeatRec = (Save.personality != null && Save.personality.GetDominant() == PersonalityType.Heartbeat)
                ? Save.personality.GetDominantLevel() * 5f
                : 0f;
            float weeklyRec = 24f + GetShopWeeklyStaminaBonus() + heartbeatRec;
            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina + weeklyRec, 0f, 100f);
            Save.trainingSessionsLeftThisWeek = GetWeeklyTrainingAllowance();

            UpdateSquadRole();
            SyncUserInClubSquad();
            EvaluateTargetClubProgress();
            CheckNationalTeamCallUp();
            CheckWeeklyTransfersAndEvents();
            TryTriggerDynamicStoryPopup();
            TryTriggerWeeklyDilemma();
            GenerateWeeklyWorldSocialPost();
            Save.currentMatchObjectives.Clear();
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
            float trustDelta = ratingDelta * 4.5f + (outcome.userMotm ? 5f : 0f);
            if (Save.originStory == OriginStory.GreatExpectations && ratingDelta < 0f) trustDelta *= 1.45f;
            if (trustDelta > 0f) trustDelta *= GetPersonalityTrustMultiplier();
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + trustDelta, 0f, 100f);
            Save.morale = Mathf.Clamp(Save.morale + ratingDelta * 3.5f, 15f, 100f);

            int tierMult = 4 - GetUserDivisionTier();
            float fanMult = GetPersonalityFanMultiplier();
            long fanGain = Math.Max(0, (long)((outcome.userGoals * 220 + outcome.userAssists * 120 + (outcome.userMotm ? 450 : 50)) * tierMult * fanMult));
            Save.fans += fanGain;

            float matchXp = Mathf.Max(14f, outcome.xpEarned) * GetTotalXpMultiplier();
            DistributeMatchXp(matchXp);

            // Apply Personality earned from match decisions & performance
            if (outcome.maverickEarned > 0) AddPersonalityPoints(PersonalityType.Maverick, outcome.maverickEarned);
            if (outcome.virtuosoEarned > 0) AddPersonalityPoints(PersonalityType.Virtuoso, outcome.virtuosoEarned);
            if (outcome.heartbeatEarned > 0) AddPersonalityPoints(PersonalityType.Heartbeat, outcome.heartbeatEarned);

            // Evaluate 3 pre-match objectives & Rivalry bonus
            EvaluateMatchObjectives(outcome);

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

            SyncUserInClubSquad(outcome.userRating);
            EvaluateTargetClubProgress();
            GeneratePostMatchSocialBuzz(outcome);
            if (outcome.userGoals >= 2 || outcome.isRivalryMatch)
                TryTriggerDynamicStoryPopup(outcome);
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
                        "trophy_potm");
                }
                Save.currentSeasonStats.ResetMonth();
            }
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

            string oldClubId = Save.contract.clubId;
            Save.contract.clubId = found.clubId;
            Save.contract.weeklySalary = found.weeklySalary;
            Save.contract.goalBonus = found.goalBonus;
            Save.contract.weeksRemaining = found.contractWeeks;
            Save.contract.role = found.promisedRole;
            Save.coachTrust = 55f;
            Save.morale = Mathf.Clamp(Save.morale + 12f, 0f, 100f);
            Save.contractRenewalAvailable = false;
            Save.transferOffers.Clear();
            Save.currentMatchObjectives.Clear();

            // Re-align any unplayed National Cup fixture for the user's new club (avoid cup-tie orphan)
            if (Save.nationalCup != null && Save.nationalCup.active && !Save.nationalCup.userEliminated)
            {
                for (int i = 0; i < Save.fixtures.Count; i++)
                {
                    FixtureData fx = Save.fixtures[i];
                    if (fx.played) continue;
                    bool isCup = fx.competition == CompetitionType.NationalCupQF || fx.competition == CompetitionType.NationalCupSF || fx.competition == CompetitionType.NationalCupFinal;
                    if (!isCup) continue;
                    if (fx.homeClubId == oldClubId)
                    {
                        fx.homeClubId = found.clubId;
                        if (fx.awayClubId == found.clubId) fx.awayClubId = PickRandomOpponentClub(found.clubId).id;
                    }
                    else if (fx.awayClubId == oldClubId)
                    {
                        fx.awayClubId = found.clubId;
                        if (fx.homeClubId == found.clubId) fx.homeClubId = PickRandomOpponentClub(found.clubId).id;
                    }
                }
            }

            bool wasDreamClub = Save.targetClub != null && Save.targetClub.clubId == found.clubId;
            if (wasDreamClub)
            {
                Save.fans += 6000;
                Save.targetClub = new TargetClubPlan();
            }

            SyncUserInClubSquad();
            ClubConfig joinedClub = World.GetClub(found.clubId);
            AddNews($"Transfer Completed: {found.clubName}", $"{Save.playerName} joined {found.clubName} (${found.weeklySalary:N0}/wk)!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "HERE WE GO", joinedClub != null ? joinedClub.primaryColor : "#F59E0B",
                $"HERE WE GO! {Save.playerName} ({Save.position}, OVR {Save.GetOverall()}) signs for {found.clubName} on ${found.weeklySalary:N0}/wk!{(wasDreamClub ? " Dream Target Club move completed!" : "")} #Transfers",
                _rng.Next(6500, 38000));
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
            Save.awaitingOpeningClubChoice = false;
            if (Save.activeDilemma != null) Save.activeDilemma.active = false;
            if (Save.pendingPopupEvent != null) Save.pendingPopupEvent.active = false;
            Save.currentMatchObjectives.Clear();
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
            if (Save.activeDilemma != null) Save.activeDilemma.active = false;
            if (Save.pendingPopupEvent != null) Save.pendingPopupEvent.active = false;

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
                Save.manager.monthWins = 0;
                Save.manager.monthMatches = 0;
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
            AdvanceAllSquadsForNewSeason();
            Save.currentMatchObjectives.Clear();
            if (Save.targetClub != null && !string.IsNullOrEmpty(Save.targetClub.clubId))
            {
                Save.targetClub.completed = false;
                Save.targetClub.offerSent = false;
            }
            SyncUserInClubSquad();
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

        private void ApplyFixtureResult(FixtureData f, int hg, int ag, int userGoalsScored = 0, int userAssistsMade = 0)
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
            if (ag == 0) home.cleanSheets++;
            if (hg == 0) away.cleanSheets++;

            if (home.recentForm == null) home.recentForm = new List<string>();
            if (away.recentForm == null) away.recentForm = new List<string>();

            if (hg > ag)
            {
                home.won++; home.points += 3; away.lost++;
                PushForm(home.recentForm, "W"); PushForm(away.recentForm, "L");
            }
            else if (ag > hg)
            {
                away.won++; away.points += 3; home.lost++;
                PushForm(home.recentForm, "L"); PushForm(away.recentForm, "W");
            }
            else
            {
                home.drawn++; away.drawn++; home.points += 1; away.points += 1;
                PushForm(home.recentForm, "D"); PushForm(away.recentForm, "D");
            }

            // Update ALL 18-player club rosters for both clubs using exact user goals/assists so no phantom goals occur!
            bool userIsHome = !Save.manager.isActive && f.homeClubId == Save.contract.clubId;
            bool userIsAway = !Save.manager.isActive && f.awayClubId == Save.contract.clubId;
            SimulateClubSquadStatsForMatch(f.homeClubId, hg, ag, userIsHome, userIsHome ? userGoalsScored : 0, userIsHome ? userAssistsMade : 0);
            SimulateClubSquadStatsForMatch(f.awayClubId, ag, hg, userIsAway, userIsAway ? userGoalsScored : 0, userIsAway ? userAssistsMade : 0);
        }

        private static void PushForm(List<string> form, string res)
        {
            form.Add(res);
            while (form.Count > 5) form.RemoveAt(0);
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
            List<LeaguePlayerStatRow> rows = GetLeagueTopScorers(tier, 30);
            List<ScorerEntry> list = new List<ScorerEntry>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                list.Add(new ScorerEntry
                {
                    playerName = rows[i].playerName,
                    clubId = rows[i].clubId,
                    clubShort = rows[i].clubShort,
                    divisionTier = tier,
                    goals = rows[i].goals,
                    assists = rows[i].assists,
                    isUser = rows[i].isUser
                });
            }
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