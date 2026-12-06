using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {
        public WorldConfig World { get; private set; }
        public ModConfig Mod { get; private set; }
        public CareerSaveData Save { get; private set; }

        private readonly System.Random _rng;
        private readonly List<ShopItemConfig> _shopCatalog;
        private readonly List<BusinessInvestmentConfig> _investmentCatalog;
        private readonly List<PlayStyleDefinition> _playStyleDefs;

        private Dictionary<string, ClubStanding> _standingMap;
        private Dictionary<int, List<FixtureData>> _fixturesByWeek;
        private int _cachedFixtureCount = -1;

        private static readonly string[] NpcFirstNames =
        {
            "Lucas", "Mateo", "Kenji", "Rafael", "Dimas", "Soren", "Marco", "Liam",
            "Hugo", "Tariq", "Bima", "Tomas", "Nico", "Julian", "Kaito", "Enzo",
            "Gabriel", "Viktor", "Arjun", "Rizky", "Diego", "Noah", "Stefan", "Yusuf",
            "Thiago", "Jude", "Florian", "Pedri", "Federico", "Bukayo", "Mikel", "Theo",
            "Lamine", "Cole", "Jamal", "Lautaro", "Vinicius", "Rodri", "Achraf", "Son"
        };

        private static readonly string[] NpcLastNames =
        {
            "Silva", "Moreno", "Vance", "Kowalski", "Pratama", "Lindholm", "Rossi", "Bauer",
            "Alvarez", "Tanaka", "Santoso", "Mercier", "Costa", "Novak", "Ferreira", "Sato",
            "Mendez", "Hadi", "Olsen", "Delgado", "Keller", "Ramos", "Wijaya", "Conti",
            "Valverde", "Gomez", "Barella", "Kimmich", "Saka", "Diallo", "Fernandes", "Molina",
            "Yamal", "Palmer", "Musiala", "Martinez", "Vitinha", "Saliba", "Hakimi", "Min-jae"
        };

        private static readonly string[] IndoFirstNames =
        {
            "Rizky", "Marselino", "Pratama", "Asnawi", "Dimas", "Egy", "Witan", "Bagas",
            "Beckham", "Rachmat", "Nadeo", "Ernando", "Yakob", "Ramadhan", "Hokky", "Kadek",
            "Fajar", "Saddil", "Wahyu", "Alfeandra", "Arkhan", "Ricky", "Thom", "Jay"
        };

        private static readonly string[] IndoLastNames =
        {
            "Ridho", "Ferdinan", "Arhan", "Mangkualam", "Drajad", "Maulana", "Sulaeman", "Kaffa",
            "Putra", "Irianto", "Argawinata", "Ari", "Sayuri", "Sananta", "Caraka", "Arel",
            "Fathur", "Ramdani", "Prasetyo", "Dewangga", "Fikri", "Kambuaya", "Haye", "Idzes"
        };

        private static readonly string[] SponsorBrands =
        {
            "VoltSport Athletics", "AeroStride Footwear", "HyperFuel Energy",
            "ChronoLux Watches", "NordicAir Global", "ApexTech Mobile", "Solaris Motors"
        };

        public CareerEngine(WorldConfig world, ModConfig mod, CareerSaveData save = null, int? seed = null)
        {
            World = world ?? ConfigAndSaveService.LoadWorldConfig();
            World.RebuildLookups();
            Mod = mod ?? new ModConfig();
            Mod.Clamp();
            Save = save;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            _shopCatalog = ConfigAndSaveService.GetShopCatalog();
            _investmentCatalog = ConfigAndSaveService.GetInvestmentCatalog();
            _playStyleDefs = ConfigAndSaveService.GetPlayStyleDefinitions();
            if (Save != null)
            {
                Save.RebuildStateLookup();
                RebuildStandingAndFixtureCaches();
                EnsureModernCareerState();
            }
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
            if (world != null && world.clubs != null && world.clubs.Count >= 30)
            {
                World = world;
                World.RebuildLookups();
            }
        }

        private void RebuildStandingAndFixtureCaches()
        {
            if (Save == null) return;
            _standingMap = new Dictionary<string, ClubStanding>(Save.standings != null ? Save.standings.Count : 204);
            if (Save.standings != null)
            {
                for (int i = 0; i < Save.standings.Count; i++)
                {
                    ClubStanding st = Save.standings[i];
                    if (st != null && !string.IsNullOrEmpty(st.clubId))
                        _standingMap[st.clubId] = st;
                }
            }

            _fixturesByWeek = new Dictionary<int, List<FixtureData>>(52);
            if (Save.fixtures != null)
            {
                for (int i = 0; i < Save.fixtures.Count; i++)
                {
                    FixtureData f = Save.fixtures[i];
                    if (!_fixturesByWeek.TryGetValue(f.week, out List<FixtureData> list))
                    {
                        list = new List<FixtureData>(108);
                        _fixturesByWeek[f.week] = list;
                    }
                    list.Add(f);
                }
                _cachedFixtureCount = Save.fixtures.Count;
            }
        }

        private void RegisterAddedFixture(FixtureData f)
        {
            Save.fixtures.Add(f);
            if (_fixturesByWeek == null || _cachedFixtureCount + 1 != Save.fixtures.Count)
            {
                RebuildStandingAndFixtureCaches();
                return;
            }
            if (!_fixturesByWeek.TryGetValue(f.week, out List<FixtureData> list))
            {
                list = new List<FixtureData>(16);
                _fixturesByWeek[f.week] = list;
            }
            list.Add(f);
            _cachedFixtureCount = Save.fixtures.Count;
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
                saveVersion = 7,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3),
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Alex Pratama" : playerName.Trim(),
                nationality = string.IsNullOrWhiteSpace(nationality) ? "Indonesia" : nationality,
                position = position,
                archetype = archetype,
                originStory = originStory,
                age = startAge,
                seasonNumber = 1,
                currentWeek = 1,
                maxLeagueWeeks = 38,
                stamina = 100f,
                morale = 78f,
                coachTrust = originStory == OriginStory.GreatExpectations ? 54f : 48f,
                money = originStory == OriginStory.GreatExpectations ? 15000 : 5000,
                fans = originStory == OriginStory.GreatExpectations ? 1750 : 250,
                trainingSessionsLeftThisWeek = 2,
                awaitingTrialMatch = true,
                trialCompleted = false,
                appearance = customAppearance != null ? customAppearance.Clone() : new CharacterAppearance()
            };

            InitializeStartingStats(data.stats, position, archetype);
            ApplyOriginStoryModifiers(data, originStory);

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
                    leagueId = c.leagueId,
                    divisionTier = c.divisionTier,
                    rating = c.rating,
                    facilities = c.facilities
                });
            }
            data.RebuildStateLookup();

            Save = data;
            EnsureClubSquadsPopulated(true);
            GenerateOpeningClubOffers();

            OpeningClubOffer defOffer = Save.openingOffers.Count > 0 ? Save.openingOffers[0] : null;
            ClubConfig startClub = defOffer != null ? World.GetClub(defOffer.clubId) : World.clubs[World.clubs.Count - 1];
            data.contract = new ContractData
            {
                clubId = startClub.id,
                weeklySalary = defOffer != null ? defOffer.weeklySalary : 2800,
                goalBonus = defOffer != null ? defOffer.goalBonus : 500,
                weeksRemaining = 52,
                role = defOffer != null ? defOffer.promisedRole : SquadRole.Starter
            };

            InitializeSeasonWorld(Save);
            SyncUserInClubSquad();
            AutoEquipUnlockedPlayStyles();
            RefreshPlayerMarketValue();
            RefreshSponsorOffers();
            CheckNationalTeamCallUp();

            AddNews($"Global Scouting Trial Invitation ({Save.playerName}, Age {Save.age})",
                $"Step onto the pitch for the Global Scouting Trial Showcase! Scouts from all {World.leagues.Count} leagues ({World.clubs.Count} clubs) are watching your audition.");
            AddSocialPost("@GlobalScoutNetwork", "Scout Radar Live", "TRIAL DAY", "#38D9D9",
                $"LIVE AUDITION: {Save.age}-year-old {Save.nationality} {Save.position} {Save.playerName} (OVR {Save.GetOverall()}) enters the Global Scouting Trial Showcase! Impress the scouts to unlock better opening clubs or an European Academy Loan! #PitchLegend",
                _rng.Next(1200, 6800), "evt_scouting_trial");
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
            RefreshPlayerMarketValue();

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
        // CLUB, LEAGUE, MATCH PREPARATION & SMART MULTI-SIM
        // =====================================================================
        public ClubConfig GetUserClub()
        {
            if (Save == null) return null;
            return World.GetClub(Save.ActiveClubId);
        }

        public string GetUserLeagueId()
        {
            if (Save == null) return "lg_liga1";
            ClubConfig c = GetUserClub();
            return Save.GetClubLeagueId(Save.ActiveClubId, c != null ? c.leagueId : "lg_liga1");
        }

        public LeagueConfig GetUserLeague()
        {
            return World.GetLeague(GetUserLeagueId());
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

            // 1. Playable Scouting Trial Match before career kickoff
            if (!Save.manager.isActive && Save.awaitingTrialMatch)
            {
                return PrepareScoutingTrialMatch();
            }

            // 2. Summer International Tournament (World Cup / EURO / Asian Cup / Copa America / AFCON / Piala AFF / U23)
            if (!Save.manager.isActive && Save.worldCup != null && Save.worldCup.active && Save.currentWeek >= 44)
            {
                return PrepareSummerInternationalMatch();
            }

            FixtureData userFixture = FindUserFixtureForWeek(Save.currentWeek);
            if (userFixture == null) return null;

            // 3. Mid-season International Qualifier / Friendly fixture
            if (userFixture.competition == CompetitionType.InternationalQualifier)
            {
                return PrepareMidSeasonQualifierMatch(userFixture);
            }

            ClubConfig home = World.GetClub(userFixture.homeClubId);
            ClubConfig away = World.GetClub(userFixture.awayClubId);
            bool userIsHome = userFixture.homeClubId == Save.ActiveClubId;
            bool injured = !Save.manager.isActive && Save.injuryWeeksRemaining > 0 && !Mod.noInjuries;

            LeagueConfig uLg = GetUserLeague();
            string cupTitle = WorldConfig.GetContinentalCupTitle(userFixture.confederation);
            string compTitle;
            switch (userFixture.competition)
            {
                case CompetitionType.ContinentalQF:
                    compTitle = $"{cupTitle} • Quarter-Final"; break;
                case CompetitionType.ContinentalSemi:
                    compTitle = $"{cupTitle} • Semi-Final"; break;
                case CompetitionType.ContinentalFinal:
                    compTitle = $"{cupTitle} • GRAND FINAL"; break;
                case CompetitionType.ClubWorldCupSemi:
                    compTitle = "FIFA Club World Cup • Semi-Final"; break;
                case CompetitionType.ClubWorldCupFinal:
                    compTitle = "FIFA Club World Cup • WORLD FINAL"; break;
                case CompetitionType.NationalCupQF:
                    compTitle = $"{GetDomesticCupName()} • Quarter-Final"; break;
                case CompetitionType.NationalCupSF:
                    compTitle = $"{GetDomesticCupName()} • Semi-Final"; break;
                case CompetitionType.NationalCupFinal:
                    compTitle = $"{GetDomesticCupName()} • CUP FINAL"; break;
                default:
                    LeagueConfig fixLg = World.TryGetLeague(userFixture.leagueId) ?? uLg;
                    compTitle = $"{(fixLg != null ? fixLg.name : "League")} • Matchday {userFixture.week}";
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

        public SmartSimReport SimulateUntilNextStop(int maxWeeks)
        {
            SmartSimReport rep = new SmartSimReport { stopReason = "Target weeks simulated." };
            if (Save == null || Save.isRetired || Save.seasonEndedWaitingSummary)
            {
                rep.stopReason = "Season complete — review Season Gala Summary!";
                return rep;
            }
            if (Save.awaitingTrialMatch)
            {
                rep.stopReason = "Play your Global Scouting Trial Match first!";
                return rep;
            }
            if (Save.awaitingOpeningClubChoice)
            {
                rep.stopReason = "Select your Opening Club Contract first!";
                return rep;
            }

            int cap = Mathf.Clamp(maxWeeks, 1, 16);
            for (int step = 0; step < cap; step++)
            {
                if (Save.seasonEndedWaitingSummary || Save.isRetired)
                {
                    rep.stopReason = "Reached End-of-Season Awards Gala!";
                    break;
                }

                // Auto-stop BEFORE big matches or interactive events once at least 1 week was simulated (or immediately if popup/offer awaits)
                if (step > 0)
                {
                    if (Save.pendingPopupEvent != null && Save.pendingPopupEvent.active)
                    {
                        rep.stopReason = $"Story Event: {Save.pendingPopupEvent.headline}";
                        break;
                    }
                    if (Save.transferOffers != null && Save.transferOffers.Count > 0)
                    {
                        rep.stopReason = $"Transfer Bid Received ({Save.transferOffers[0].clubName})!";
                        break;
                    }
                    if (!Mod.noInjuries && Save.injuryWeeksRemaining > 0)
                    {
                        rep.stopReason = $"Injury Alert ({Save.injuryWeeksRemaining}w recovery needed).";
                        break;
                    }
                }

                MatchContext mc = PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    bool isBigMatch = mc.isWorldCupMatch || mc.isInternationalMatch || mc.isRivalryMatch ||
                                      (mc.fixture != null && mc.fixture.competition != CompetitionType.League);
                    if (isBigMatch && step > 0)
                    {
                        rep.stopReason = $"Upcoming Big Match: {mc.competitionTitle}";
                        break;
                    }

                    // Auto-recover stamina slightly via smart rotation if low during multi-sim
                    if (!Mod.unlimitedStamina && Save.stamina < 42f && Save.trainingSessionsLeftThisWeek > 0)
                        PerformTraining(TrainingType.RestRecovery);
                    else if (Save.trainingSessionsLeftThisWeek > 0 && !Save.manager.isActive && Save.injuryWeeksRemaining == 0)
                        PerformTraining(PickAutoTrainingDrill());

                    MatchSimulator sim = new MatchSimulator(mc, Save, Mod);
                    MatchOutcome outc = sim.FastSimRemaining();
                    CompleteMatchAndAdvanceWeek(outc);
                    rep.weeksSimulated++;
                    rep.keyLogs.Add($"W{outc.fixture?.week ?? Save.currentWeek}: {mc.HomeShort} {outc.homeGoals}-{outc.awayGoals} {mc.AwayShort}" +
                        (outc.userPlayed ? $" ({outc.userGoals}G {outc.userAssists}A, {outc.userRating:0.0})" : ""));
                }
                else
                {
                    if (!Save.manager.isActive && Save.trainingSessionsLeftThisWeek > 0)
                    {
                        PerformTraining(Save.stamina < 55f ? TrainingType.RestRecovery : PickAutoTrainingDrill());
                    }
                    AdvanceWeekWithoutMatch();
                    rep.weeksSimulated++;
                }
            }
            return rep;
        }

        private TrainingType PickAutoTrainingDrill()
        {
            switch (Save.position)
            {
                case PlayerPosition.ST: return TrainingType.Shooting;
                case PlayerPosition.LW:
                case PlayerPosition.RW: return _rng.Next(2) == 0 ? TrainingType.Pace : TrainingType.Dribbling;
                case PlayerPosition.CAM:
                case PlayerPosition.CM: return TrainingType.Passing;
                default: return TrainingType.Defending;
            }
        }

        public MatchOutcome CompleteMatchAndAdvanceWeek(MatchOutcome outcome)
        {
            if (Save == null || Save.isRetired) return outcome;

            // 1. Scouting Trial Match resolution (stays at Week 1 and opens Opening Club Offers!)
            if (outcome != null && outcome.isScoutingTrialMatch)
            {
                ResolveScoutingTrialOutcome(outcome);
                return outcome;
            }

            // 2. Summer International Tournament match resolution
            if (outcome != null && outcome.isWorldCupMatch && Save.worldCup != null && Save.worldCup.active)
            {
                ResolveSummerInternationalOutcome(outcome);
                return outcome;
            }

            // 3. Mid-season International Qualifier match resolution
            if (outcome != null && outcome.isInternationalMatch && outcome.fixture != null && outcome.fixture.competition == CompetitionType.InternationalQualifier)
            {
                ResolveMidSeasonQualifierOutcome(outcome);
                if (FindUserFixtureForWeek(Save.currentWeek) != null) return outcome;
            }
            else if (outcome != null && outcome.fixture != null)
            {
                ApplyFixtureResult(outcome.fixture, outcome.homeGoals, outcome.awayGoals,
                    outcome.userPlayed ? outcome.userGoals : 0,
                    outcome.userPlayed ? outcome.userAssists : 0);

                if (outcome.isManagerMatch) ApplyManagerMatchResult(outcome);
                else ApplyUserMatchRewards(outcome);

                if (outcome.fixture.competition == CompetitionType.NationalCupQF ||
                    outcome.fixture.competition == CompetitionType.NationalCupSF ||
                    outcome.fixture.competition == CompetitionType.NationalCupFinal)
                {
                    ResolveNationalCupMatch(outcome.fixture, outcome);
                }
            }

            // Double-header check (e.g. League + Domestic Cup or Qualifier in the same week)
            if (FindUserFixtureForWeek(Save.currentWeek) != null)
            {
                return outcome;
            }

            // Simulate all remaining fixtures across all 11 leagues / cups for this week in O(1) lookup time
            SimulateOtherFixturesForWeek(Save.currentWeek);

            if (Save.manager.isActive) ProcessManagerWeeklyUpkeep();
            else ProcessPlayerWeeklyUpkeep();

            if (Save.currentWeek <= 36 && Save.currentWeek % 4 == 0)
            {
                EvaluateMonthlyAward(Save.currentWeek);
            }

            AdvancePostLeagueOrNextWeek();
            return outcome;
        }

        private void AdvancePostLeagueOrNextWeek()
        {
            // Weeks 1..37 -> normal increment (+ inject mid-season FIFA Qualifier at W10 & W22!)
            if (Save.currentWeek < Save.maxLeagueWeeks)
            {
                Save.currentWeek++;
                if ((Save.currentWeek == 10 || Save.currentWeek == 22) && !Save.manager.isActive)
                {
                    TrySeedMidSeasonQualifier(Save.currentWeek);
                }
                return;
            }

            // End of Week 38 -> Continental Quarter-Finals (Week 39) -> Semis (Week 40) -> Finals (Week 41) -> Club World Cup (Weeks 42..43)
            if (Save.currentWeek == 38)
            {
                SetupAllContinentalChampionsCups();
                Save.currentWeek = 39;
                CascadePostSeasonClubKnockoutsIfUserIdle();
            }
            else if (Save.currentWeek == 39)
            {
                AdvanceAllContinentalQuarterFinalsToSemis();
                Save.currentWeek = 40;
                CascadePostSeasonClubKnockoutsIfUserIdle();
            }
            else if (Save.currentWeek == 40)
            {
                AdvanceAllContinentalSemisToFinals();
                Save.currentWeek = 41;
                CascadePostSeasonClubKnockoutsIfUserIdle();
            }
            else if (Save.currentWeek == 41)
            {
                CompleteAllContinentalFinalsAndSeedClubWorldCup();
                Save.currentWeek = 42;
                CascadePostSeasonClubKnockoutsIfUserIdle();
            }
            else if (Save.currentWeek == 42)
            {
                AdvanceClubWorldCupSemisToFinal();
                Save.currentWeek = 43;
                CascadePostSeasonClubKnockoutsIfUserIdle();
            }
            else if (Save.currentWeek == 43)
            {
                CompleteClubWorldCupFinal();
                TryStartSummerInternationalOrFinalizeSeason();
            }
            else
            {
                TryStartSummerInternationalOrFinalizeSeason();
            }
        }

        private void CascadePostSeasonClubKnockoutsIfUserIdle()
        {
            while (Save.currentWeek >= 39 && Save.currentWeek <= 43 && FindUserFixtureForWeek(Save.currentWeek) == null)
            {
                SimulateOtherFixturesForWeek(Save.currentWeek);
                if (Save.currentWeek == 39)
                {
                    AdvanceAllContinentalQuarterFinalsToSemis();
                    Save.currentWeek = 40;
                }
                else if (Save.currentWeek == 40)
                {
                    AdvanceAllContinentalSemisToFinals();
                    Save.currentWeek = 41;
                }
                else if (Save.currentWeek == 41)
                {
                    CompleteAllContinentalFinalsAndSeedClubWorldCup();
                    Save.currentWeek = 42;
                }
                else if (Save.currentWeek == 42)
                {
                    AdvanceClubWorldCupSemisToFinal();
                    Save.currentWeek = 43;
                }
                else if (Save.currentWeek == 43)
                {
                    CompleteClubWorldCupFinal();
                    TryStartSummerInternationalOrFinalizeSeason();
                    return;
                }
            }
        }

        public void AdvanceWeekWithoutMatch()
        {
            if (Save != null && Save.awaitingTrialMatch)
            {
                MatchContext tc = PrepareScoutingTrialMatch();
                MatchSimulator ts = new MatchSimulator(tc, Save, Mod);
                CompleteMatchAndAdvanceWeek(ts.FastSimRemaining());
                return;
            }
            CompleteMatchAndAdvanceWeek(null);
        }

        public int FastForwardRemainingOffWeeks()
        {
            if (Save == null || Save.isRetired || Save.seasonEndedWaitingSummary) return 0;
            int skipped = 0;
            int guard = 0;
            while (!Save.seasonEndedWaitingSummary && !Save.isRetired && guard < 12)
            {
                if (PrepareCurrentWeekMatch() != null) break;
                if (skipped > 0 && Save.pendingPopupEvent != null && Save.pendingPopupEvent.active) break;
                if (skipped > 0 && Save.transferOffers != null && Save.transferOffers.Count > 0) break;
                AdvanceWeekWithoutMatch();
                skipped++;
                guard++;
            }
            return skipped;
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
            RefreshPlayerMarketValue();
            SyncUserInClubSquad();
            EvaluateTargetClubProgress();
            CheckNationalTeamCallUp();
            CheckWeeklyTransfersAndEvents();
            TryTriggerDynamicStoryPopup();
            TryTriggerWeeklyDilemma();
            GenerateWeeklyWorldSocialPost();
            Save.currentMatchObjectives.Clear();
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

            int goalsConceded = outcome.fixture.homeClubId == Save.contract.clubId ? outcome.awayGoals : outcome.homeGoals;
            if (goalsConceded == 0) Save.currentSeasonStats.cleanSheets++;

            // Track Big-Game & Clutch metrics for Meritocratic Ballon d'Or!
            bool isKnockout = outcome.fixture.competition != CompetitionType.League;
            bool isFinal = outcome.fixture.competition == CompetitionType.ContinentalFinal ||
                           outcome.fixture.competition == CompetitionType.ClubWorldCupFinal ||
                           outcome.fixture.competition == CompetitionType.NationalCupFinal;
            if (isKnockout)
            {
                Save.currentSeasonStats.knockoutGoals += outcome.userGoals;
                Save.currentSeasonStats.knockoutAssists += outcome.userAssists;
            }
            if (isFinal && outcome.userMotm)
            {
                Save.currentSeasonStats.finalMotmCount++;
            }
            if (outcome.isRivalryMatch)
            {
                Save.currentSeasonStats.derbyContributions += outcome.userGoals + outcome.userAssists + (goalsConceded == 0 ? 1 : 0);
            }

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

            LeagueConfig uLg = GetUserLeague();
            float coeffFanScale = uLg != null ? uLg.leagueCoefficient * 1.4f : 1.5f;
            float fanMult = GetPersonalityFanMultiplier();
            long fanGain = Math.Max(0, (long)((outcome.userGoals * 240 + outcome.userAssists * 140 + (outcome.userMotm ? 480 : 55)) * coeffFanScale * fanMult));
            Save.fans += fanGain;

            float matchXp = Mathf.Max(14f, outcome.xpEarned) * GetTotalXpMultiplier();
            DistributeMatchXp(matchXp);

            if (outcome.maverickEarned > 0) AddPersonalityPoints(PersonalityType.Maverick, outcome.maverickEarned);
            if (outcome.virtuosoEarned > 0) AddPersonalityPoints(PersonalityType.Virtuoso, outcome.virtuosoEarned);
            if (outcome.heartbeatEarned > 0) AddPersonalityPoints(PersonalityType.Heartbeat, outcome.heartbeatEarned);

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

            RefreshPlayerMarketValue();
            SyncUserInClubSquad(outcome.userRating);
            EvaluateTargetClubProgress();
            GeneratePostMatchSocialBuzz(outcome);
            if (outcome.userGoals >= 2 || outcome.isRivalryMatch)
                TryTriggerDynamicStoryPopup(outcome);
        }

        private void EvaluateMonthlyAward(int week)
        {
            int monthNum = week / 4;
            LeagueConfig uLg = GetUserLeague();
            string lgShort = uLg != null ? uLg.shortName : $"Div {GetUserDivisionTier()}";
            if (Save.manager.isActive)
            {
                if (Save.manager.monthMatches >= 3 && Save.manager.monthWins >= 3)
                {
                    Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 8f, 0f, 100f);
                    AddAward(AwardCategory.ManagerAward, $"{lgShort} Manager of the Month (M{monthNum})",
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
                    int bonus = Mathf.RoundToInt((uLg != null ? uLg.leagueCoefficient * 5500f : 5000f) * Mod.salaryMultiplier);
                    Save.money += bonus;
                    Save.fans += 1400;
                    AddAward(AwardCategory.IndividualMonthly, $"{lgShort} Player of the Month (M{monthNum})",
                        $"Avg {Save.currentSeasonStats.MonthAverageRating:0.00} • {Save.currentSeasonStats.monthGoals}G {Save.currentSeasonStats.monthAssists}A (+${bonus:N0})",
                        "trophy_potm");
                }
                Save.currentSeasonStats.ResetMonth();
            }
        }

        // =====================================================================
        // SHARED PROGRESSION, TRANSFERS & SEASON INITIALIZATION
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

            if (Save.contract.weeksRemaining <= 10 && !Save.contractRenewalAvailable && (Save.loan == null || !Save.loan.isOnLoan))
            {
                Save.contractRenewalAvailable = true;
                LeagueConfig lg = GetUserLeague();
                int ovr = Save.GetOverall();
                float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
                int minS = lg != null ? lg.baseSalaryMin : 3000;
                int maxS = lg != null ? lg.baseSalaryMax : 80000;
                int targetSal = Mathf.RoundToInt(Mathf.Lerp(minS, maxS, ratio) * GetAgentSalaryMultiplier());
                Save.renewalSalaryOffer = Mathf.Max(Save.contract.weeklySalary + 500, targetSal);
                Save.renewalGoalBonusOffer = Mathf.Max(500, Save.renewalSalaryOffer / 5);
                AddNews("Contract Renewal Offer", $"{GetUserClub()?.name} offered ${Save.renewalSalaryOffer:N0}/wk for 2 more seasons.");
            }

            bool isJanuaryWindow = Save.currentWeek >= 16 && Save.currentWeek <= 20;
            bool isLateWindow = Save.currentWeek == 34 || Save.currentWeek == 37;
            bool modBoost = (Mod.easyTransferOffers || Save.agentTier >= 2) && (Save.currentWeek % 4 == 0);
            if ((isJanuaryWindow || isLateWindow || modBoost) && Save.transferOffers.Count < 4)
            {
                TryGenerateTransferOffer();
            }

            if (Save.currentWeek % 5 == 0) RefreshSponsorOffers();

            if (_rng.NextDouble() < 0.16)
            {
                int roll = _rng.Next(4);
                if (roll == 0)
                {
                    int sponsorBonus = Mathf.RoundToInt((1600 + (4 - GetUserDivisionTier()) * 2600) * Mod.salaryMultiplier);
                    Save.money += sponsorBonus;
                    Save.fans += 320;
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

        public void TryGenerateTransferOffer()
        {
            if (Save == null) return;
            int ovr = Save.GetOverall();
            int agentReach = Save.agentTier * 3;
            bool hotForm = Save.currentSeasonStats != null &&
                           (Save.currentSeasonStats.AverageRating >= 7.35f || (Save.currentSeasonStats.goals + Save.currentSeasonStats.assists) >= 8);
            int formReach = hotForm ? 4 : 0;

            List<ClubConfig> candidates = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == Save.contract.clubId) continue;
                if (Save.loan != null && Save.loan.isOnLoan && c.id == Save.loan.parentClubId) continue;
                if (!IsClubUnlockedBySteppingStoneGate(c)) continue;

                int cRating = Save.GetClubRating(c.id);
                bool attractive = Mod.easyTransferOffers
                    ? (cRating >= ovr - 6 && cRating <= ovr + 16 + agentReach)
                    : (cRating >= ovr - 4 && cRating <= ovr + 5 + agentReach + formReach);

                if (attractive && !HasOfferFrom(c.id))
                    candidates.Add(c);
            }

            if (candidates.Count == 0) return;

            ClubConfig chosen = candidates[_rng.Next(candidates.Count)];
            string lgId = Save.GetClubLeagueId(chosen.id, chosen.leagueId);
            LeagueConfig lg = World.GetLeague(lgId);
            int tier = Save.GetClubTier(chosen.id);
            int cRatingChosen = Save.GetClubRating(chosen.id);
            float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
            int minS = lg != null ? lg.baseSalaryMin : 3000;
            int maxS = lg != null ? lg.baseSalaryMax : 90000;
            int salary = Mathf.RoundToInt(Mathf.Lerp(minS, maxS, ratio) * GetAgentSalaryMultiplier() * (0.95f + (float)_rng.NextDouble() * 0.25f));
            salary = Mathf.Max(salary, minS);
            long fee = CalculatePlayerMarketValue();

            Save.transferOffers.Add(new TransferOffer
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8),
                clubId = chosen.id,
                clubName = chosen.name,
                leagueId = lgId,
                leagueName = lg != null ? lg.name : $"Division {tier}",
                divisionTier = tier,
                clubRating = cRatingChosen,
                weeklySalary = salary,
                goalBonus = Mathf.Max(500, salary / 5),
                contractWeeks = 52,
                transferFee = fee,
                promisedRole = ovr >= cRatingChosen - 1 ? SquadRole.Starter : SquadRole.Rotation,
                expiresWeek = Mathf.Min(Save.maxLeagueWeeks + 2, Save.currentWeek + 5)
            });

            AddNews($"Transfer Bid: {chosen.name} (${FormatNum(fee)})",
                $"{chosen.name} ({lg?.shortName}, OVR {cRatingChosen}) bid ${fee:N0} and offered ${salary:N0}/wk!");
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
            Save.loan = new LoanContractState();
            Save.coachTrust = 56f;
            Save.morale = Mathf.Clamp(Save.morale + 12f, 0f, 100f);
            Save.contractRenewalAvailable = false;
            Save.transferOffers.Clear();
            Save.currentMatchObjectives.Clear();

            RealignCupFixturesAfterMove(oldClubId, found.clubId);

            bool wasDreamClub = Save.targetClub != null && Save.targetClub.clubId == found.clubId;
            if (wasDreamClub)
            {
                Save.fans += 6000;
                Save.targetClub = new TargetClubPlan();
            }

            RefreshPlayerMarketValue();
            SyncUserInClubSquad();
            ClubConfig joinedClub = World.GetClub(found.clubId);
            LeagueConfig jLg = World.TryGetLeague(found.leagueId) ?? GetUserLeague();
            AddNews($"Transfer Completed: {found.clubName}",
                $"{Save.playerName} joined {found.clubName} ({jLg?.name}) for ${found.transferFee:N0} (${found.weeklySalary:N0}/wk)!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "HERE WE GO", joinedClub != null ? joinedClub.primaryColor : "#F59E0B",
                $"HERE WE GO! {Save.playerName} ({Save.position}, OVR {Save.GetOverall()}) signs for {found.clubName} in {jLg?.name} (Fee: ${FormatNum(found.transferFee)}, Wage: ${found.weeklySalary:N0}/wk)! #Transfers",
                _rng.Next(6500, 38000));
            return $"Joined {found.clubName}!";
        }

        private void RealignCupFixturesAfterMove(string oldClubId, string newClubId)
        {
            if (Save.nationalCup != null && Save.nationalCup.active && !Save.nationalCup.userEliminated)
            {
                LeagueConfig newLg = World.TryGetLeague(Save.GetClubLeagueId(newClubId));
                string newCountry = newLg != null ? newLg.country : "";
                for (int i = 0; i < Save.fixtures.Count; i++)
                {
                    FixtureData fx = Save.fixtures[i];
                    if (fx.played) continue;
                    bool isCup = fx.competition == CompetitionType.NationalCupQF || fx.competition == CompetitionType.NationalCupSF || fx.competition == CompetitionType.NationalCupFinal;
                    if (!isCup) continue;
                    if (fx.homeClubId == oldClubId)
                    {
                        fx.homeClubId = newClubId;
                        LeagueConfig oppLg = World.TryGetLeague(Save.GetClubLeagueId(fx.awayClubId));
                        if (fx.awayClubId == newClubId || (oppLg != null && oppLg.country != newCountry))
                            fx.awayClubId = PickDomesticCupOpponent(newClubId).id;
                    }
                    else if (fx.awayClubId == oldClubId)
                    {
                        fx.awayClubId = newClubId;
                        LeagueConfig oppLg = World.TryGetLeague(Save.GetClubLeagueId(fx.homeClubId));
                        if (fx.homeClubId == newClubId || (oppLg != null && oppLg.country != newCountry))
                            fx.homeClubId = PickDomesticCupOpponent(newClubId).id;
                    }
                }
            }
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
            Save.contract.weeksRemaining = 52;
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
            Save.awaitingTrialMatch = false;
            Save.awaitingOpeningClubChoice = false;
            if (Save.activeDilemma != null) Save.activeDilemma.active = false;
            if (Save.pendingPopupEvent != null) Save.pendingPopupEvent.active = false;
            Save.currentMatchObjectives.Clear();
            GenerateManagerJobOffers();
            AddNews("Legend Retires", $"{Save.playerName} retires at age {Save.age} with {Save.careerGoals} goals & {Save.careerTrophies} trophies. Coaching offers have arrived!");
            return "Retired! You can now transition into Manager Mode!";
        }

        // =====================================================================
        // PAIRED DOMESTIC PROMOTION & RELEGATION (EPL <-> CHAMP, LIGA 1 <-> LIGA 2)
        // =====================================================================
        private string ApplyPromotionAndRelegation()
        {
            string userNote = "";
            if (World.leagues == null || World.leagues.Count == 0) return userNote;

            // Pair 1: Premier League <-> EFL Championship (3 clubs)
            userNote = SwapPairedLeagues("lg_epl", "lg_championship", 3, userNote);
            // Pair 2: BRI Liga 1 <-> Pegadaian Liga 2 (3 clubs)
            userNote = SwapPairedLeagues("lg_liga1", "lg_liga2", 3, userNote);

            Save.RebuildStateLookup();
            return userNote;
        }

        private string SwapPairedLeagues(string topLeagueId, string lowerLeagueId, int count, string currentNote)
        {
            List<ClubStanding> topTbl = GetSortedStandingsByLeague(topLeagueId);
            List<ClubStanding> lowTbl = GetSortedStandingsByLeague(lowerLeagueId);
            if (topTbl.Count < count + 2 || lowTbl.Count < count + 2) return currentNote;

            LeagueConfig topLg = World.TryGetLeague(topLeagueId);
            LeagueConfig lowLg = World.TryGetLeague(lowerLeagueId);
            if (topLg == null || lowLg == null) return currentNote;

            string myClub = Save.ActiveClubId;
            for (int i = 0; i < count; i++)
            {
                string relegatedId = topTbl[topTbl.Count - 1 - i].clubId;
                string promotedId = lowTbl[i].clubId;

                SetClubLeagueAndTier(relegatedId, lowerLeagueId, lowLg.legacyTier, -1);
                SetClubLeagueAndTier(promotedId, topLeagueId, topLg.legacyTier, +2);

                if (relegatedId == myClub) currentNote = $"RELEGATED to {lowLg.name}.";
                else if (promotedId == myClub) currentNote = $"PROMOTED to {topLg.name}!";
            }
            return currentNote;
        }

        private void SetClubLeagueAndTier(string clubId, string newLeagueId, int legacyTier, int ratingDelta)
        {
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == clubId)
                {
                    Save.clubStates[i].leagueId = newLeagueId;
                    Save.clubStates[i].divisionTier = legacyTier;
                    Save.clubStates[i].rating = Mathf.Clamp(Save.clubStates[i].rating + ratingDelta, 52, 94);
                    return;
                }
            }
        }

        public void StartNextSeason()
        {
            if (Save == null || Save.isRetired) return;

            // If user was on loan and did not accept Loan-to-Buy during summary, return cleanly to parent club!
            if (Save.loan != null && Save.loan.isOnLoan)
            {
                ReturnToParentClubFromLoan();
            }

            Save.seasonEndedWaitingSummary = false;
            Save.pendingSeasonSummaryText = "";
            Save.seasonNumber++;
            Save.age++;
            Save.currentWeek = 1;
            Save.stamina = 100f;
            Save.trainingSessionsLeftThisWeek = GetWeeklyTrainingAllowance();
            Save.currentSeasonStats = new SeasonStats();
            Save.continentalCup = new CupBracketState();
            Save.continentalCups = new List<CupBracketState>();
            Save.clubWorldCup = new CupBracketState();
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
                Save.manager.clubBudget += (4 - GetUserDivisionTier()) * 1100000;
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
                    Save.contract.weeksRemaining = 38;
                    AddNews("Auto-Extended Contract", $"{GetUserClub()?.name} activated a 1-season extension.");
                }
                RefreshPlayerMarketValue();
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
            LeagueConfig uLg = GetUserLeague();
            AddNews($"Season {Save.seasonNumber} Kickoff",
                $"Age {Save.age} • {(Save.manager.isActive ? "Managing" : "Playing for")} {GetUserClub()?.name} in {uLg?.name ?? "League"}.");
        }

        private void InitializeSeasonWorld(CareerSaveData data)
        {
            data.standings.Clear();
            data.fixtures.Clear();
            data.topScorers.Clear();
            data.continentalCup = new CupBracketState();
            data.continentalCups = new List<CupBracketState>();
            data.clubWorldCup = new CupBracketState();
            data.maxLeagueWeeks = 38;

            if (World.leagues != null && World.leagues.Count > 0)
            {
                int maxRounds = 30;
                for (int l = 0; l < World.leagues.Count; l++)
                {
                    LeagueConfig lg = World.leagues[l];
                    List<ClubConfig> lgClubs = new List<ClubConfig>(20);
                    for (int i = 0; i < World.clubs.Count; i++)
                    {
                        ClubConfig c = World.clubs[i];
                        if (data.GetClubLeagueId(c.id, c.leagueId) == lg.id)
                        {
                            lgClubs.Add(c);
                            data.standings.Add(new ClubStanding
                            {
                                clubId = c.id,
                                clubName = c.name,
                                shortName = c.shortName,
                                leagueId = lg.id,
                                divisionTier = data.GetClubTier(c.id),
                                rating = data.GetClubRating(c.id)
                            });
                        }
                    }
                    int leagueRounds = Mathf.Max(2, (lgClubs.Count - 1) * 2);
                    if (leagueRounds > maxRounds) maxRounds = leagueRounds;
                    GenerateDoubleRoundRobinFixtures(data.fixtures, lgClubs, lg.id, lg.legacyTier);
                }
                data.maxLeagueWeeks = maxRounds;
            }
            else
            {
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
                                leagueId = $"div_{tier}",
                                divisionTier = tier,
                                rating = data.GetClubRating(c.id)
                            });
                        }
                    }
                    GenerateDoubleRoundRobinFixtures(data.fixtures, tierClubs, $"div_{tier}", tier);
                }
                data.maxLeagueWeeks = 18;
            }

            RebuildStandingAndFixtureCaches();
            SeedNationalCupQuarterFinal();
            if (!data.manager.isActive)
                FindOrCreateUserScorerEntry(data.GetClubTier(data.contract.clubId));
        }

        private void GenerateDoubleRoundRobinFixtures(List<FixtureData> fixtures, List<ClubConfig> clubs, string leagueId, int legacyTier)
        {
            int n = clubs.Count;
            if (n < 2) return;
            List<string> ids = new List<string>(n);
            for (int i = 0; i < n; i++) ids.Add(clubs[i].id);
            if (ids.Count % 2 == 1) ids.Add("BYE");
            int count = ids.Count;

            for (int i = count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                string tmp = ids[i]; ids[i] = ids[j]; ids[j] = tmp;
            }

            int rounds = count - 1;
            int half = count / 2;
            for (int r = 0; r < rounds; r++)
            {
                for (int m = 0; m < half; m++)
                {
                    string a = ids[m];
                    string b = ids[count - 1 - m];
                    if (a == "BYE" || b == "BYE") continue;
                    bool swap = (r + m) % 2 == 1;
                    fixtures.Add(new FixtureData { week = r + 1, leagueId = leagueId, divisionTier = legacyTier, competition = CompetitionType.League, homeClubId = swap ? b : a, awayClubId = swap ? a : b });
                    fixtures.Add(new FixtureData { week = r + 1 + rounds, leagueId = leagueId, divisionTier = legacyTier, competition = CompetitionType.League, homeClubId = swap ? a : b, awayClubId = swap ? b : a });
                }
                string last = ids[count - 1];
                for (int k = count - 1; k > 1; k--) ids[k] = ids[k - 1];
                ids[1] = last;
            }
        }

        private ScorerEntry FindOrCreateUserScorerEntry(int tier)
        {
            string lgId = GetUserLeagueId();
            for (int i = 0; i < Save.topScorers.Count; i++)
            {
                if (Save.topScorers[i].isUser)
                {
                    Save.topScorers[i].leagueId = lgId;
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
                leagueId = lgId,
                divisionTier = tier,
                isUser = true
            };
            Save.topScorers.Add(entry);
            return entry;
        }

        private FixtureData FindUserFixtureForWeek(int week)
        {
            if (_fixturesByWeek == null || _cachedFixtureCount != Save.fixtures.Count)
                RebuildStandingAndFixtureCaches();
            if (!_fixturesByWeek.TryGetValue(week, out List<FixtureData> weekList)) return null;

            string myClub = Save.ActiveClubId;
            for (int i = 0; i < weekList.Count; i++)
            {
                FixtureData f = weekList[i];
                if (f.played) continue;
                if (f.competition == CompetitionType.InternationalQualifier && f.homeClubId == "intl_user")
                    return f;
                if (f.homeClubId == myClub || f.awayClubId == myClub)
                    return f;
            }
            return null;
        }

        private void SimulateOtherFixturesForWeek(int week)
        {
            EnsureClubSquadsPopulated(false);
            if (_fixturesByWeek == null || _cachedFixtureCount != Save.fixtures.Count)
                RebuildStandingAndFixtureCaches();
            if (!_fixturesByWeek.TryGetValue(week, out List<FixtureData> weekList)) return;

            for (int i = 0; i < weekList.Count; i++)
            {
                FixtureData f = weekList[i];
                if (f.played || f.competition == CompetitionType.InternationalQualifier) continue;

                int hr = Save.GetClubRating(f.homeClubId) + 2;
                int ar = Save.GetClubRating(f.awayClubId);
                int diff = hr - ar;

                int hg = SampleGoals(1.32 + diff * 0.042);
                int ag = SampleGoals(1.12 - diff * 0.038);
                ApplyFixtureResult(f, hg, ag);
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

        private void ApplyFixtureResult(FixtureData f, int hg, int ag, int userGoalsScored = 0, int userAssistsMade = 0)
        {
            f.played = true;
            f.homeGoals = hg;
            f.awayGoals = ag;

            bool userIsHome = !Save.manager.isActive && f.homeClubId == Save.contract.clubId;
            bool userIsAway = !Save.manager.isActive && f.awayClubId == Save.contract.clubId;
            SimulateClubSquadStatsForMatch(f.homeClubId, hg, ag, userIsHome, userIsHome ? userGoalsScored : 0, userIsHome ? userAssistsMade : 0);
            SimulateClubSquadStatsForMatch(f.awayClubId, ag, hg, userIsAway, userIsAway ? userGoalsScored : 0, userIsAway ? userAssistsMade : 0);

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
        }

        private static void PushForm(List<string> form, string res)
        {
            form.Add(res);
            while (form.Count > 5) form.RemoveAt(0);
        }

        private ClubStanding FindStanding(string clubId)
        {
            if (Save == null || string.IsNullOrEmpty(clubId)) return null;
            if (_standingMap == null || _standingMap.Count != Save.standings.Count)
                RebuildStandingAndFixtureCaches();
            return _standingMap != null && _standingMap.TryGetValue(clubId, out ClubStanding st) ? st : null;
        }

        public List<ClubStanding> GetSortedStandingsByLeague(string leagueId)
        {
            List<ClubStanding> list = new List<ClubStanding>(20);
            if (Save == null) return list;
            for (int i = 0; i < Save.standings.Count; i++)
            {
                if (Save.standings[i].leagueId == leagueId) list.Add(Save.standings[i]);
            }
            SortStandingsList(list);
            return list;
        }

        public List<ClubStanding> GetSortedStandings(int tier)
        {
            List<ClubStanding> list = new List<ClubStanding>();
            if (Save == null) return list;
            for (int i = 0; i < Save.standings.Count; i++)
                if (Save.standings[i].divisionTier == tier) list.Add(Save.standings[i]);
            SortStandingsList(list);
            return list;
        }

        private static void SortStandingsList(List<ClubStanding> list)
        {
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
        }

        public int GetUserClubStandingRank()
        {
            List<ClubStanding> table = GetSortedStandingsByLeague(GetUserLeagueId());
            if (table.Count == 0) table = GetSortedStandings(GetUserDivisionTier());
            for (int i = 0; i < table.Count; i++)
                if (table[i].clubId == Save.ActiveClubId) return i + 1;
            return 1;
        }

        public List<ScorerEntry> GetSortedScorersByLeague(string leagueId)
        {
            List<LeaguePlayerStatRow> rows = GetLeagueTopScorers(leagueId, 30);
            List<ScorerEntry> list = new List<ScorerEntry>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                list.Add(new ScorerEntry
                {
                    playerName = rows[i].playerName,
                    clubId = rows[i].clubId,
                    clubShort = rows[i].clubShort,
                    leagueId = leagueId,
                    goals = rows[i].goals,
                    assists = rows[i].assists,
                    isUser = rows[i].isUser
                });
            }
            return list;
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
                    leagueId = rows[i].leagueId,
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
            if (Save.newsFeed.Count > 35) Save.newsFeed.RemoveRange(35, Save.newsFeed.Count - 35);
        }
    }
}
