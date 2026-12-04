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

        public CareerEngine(WorldConfig world, ModConfig mod, CareerSaveData save = null, int? seed = null)
        {
            World = world ?? ConfigAndSaveService.BuildFallbackWorldConfig();
            Mod = mod ?? new ModConfig();
            Mod.Clamp();
            Save = save;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public void SetModConfig(ModConfig mod)
        {
            Mod = mod ?? new ModConfig();
            Mod.Clamp();
            if (Save != null && Mod.unlimitedStamina)
            {
                Save.stamina = 100f;
            }
            if (Save != null && Mod.noInjuries && Save.injuryWeeksRemaining > 0)
            {
                Save.injuryWeeksRemaining = 0;
            }
        }

        public void SetWorldConfig(WorldConfig world)
        {
            if (world != null && world.clubs != null && world.clubs.Count >= 30)
            {
                World = world;
            }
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
                money = 3500,
                fans = 150,
                trainingSessionsLeftThisWeek = 2
            };

            InitializeStartingStats(data.stats, position, archetype);

            // Seed dynamic club states from WorldConfig
            data.clubStates.Clear();
            List<ClubConfig> div3Clubs = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                data.clubStates.Add(new ClubDivisionOverride
                {
                    clubId = c.id,
                    divisionTier = c.divisionTier,
                    rating = c.rating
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
                goalBonus = 450,
                weeksRemaining = 24,
                role = SquadRole.Rotation
            };

            Save = data;
            InitializeSeasonWorld(Save);
            AddNews($"Signed Youth Contract at {startClub.name}!",
                $"Age 16 wonderkid {Save.playerName} ({Save.position}) joins {startClub.name} in Division 3. Time to earn a starting spot!");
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

        public string PerformTraining(TrainingType type)
        {
            if (Save == null || Save.isRetired) return "Career is inactive.";
            if (Save.seasonEndedWaitingSummary) return "Review your season summary first.";
            if (Save.trainingSessionsLeftThisWeek <= 0) return "No training sessions left this week. Play your match or advance week.";

            if (type == TrainingType.RestRecovery)
            {
                Save.trainingSessionsLeftThisWeek--;
                float before = Save.stamina;
                Save.stamina = Mathf.Clamp(Save.stamina + 34f, 0f, 100f);
                Save.morale = Mathf.Clamp(Save.morale + 4f, 0f, 100f);
                string healMsg = "";
                if (Save.injuryWeeksRemaining > 0)
                {
                    Save.injuryWeeksRemaining = Mathf.Max(0, Save.injuryWeeksRemaining - 1);
                    healMsg = Save.injuryWeeksRemaining == 0 ? " Fully recovered from injury!" : $" Injury reduced to {Save.injuryWeeksRemaining}w.";
                }
                return $"Rest & Recovery: Stamina {Mathf.RoundToInt(before)}% -> {Mathf.RoundToInt(Save.stamina)}%.{healMsg}";
            }

            if (Save.injuryWeeksRemaining > 0 && !Mod.noInjuries)
            {
                return $"Injured ({Save.injuryWeeksRemaining}w left). Use Rest & Recovery to heal faster.";
            }

            float staminaCost = Mod.unlimitedStamina ? 0f : 18f;
            if (!Mod.unlimitedStamina && Save.stamina < 15f)
            {
                return "Stamina too low (<15%). Rest first or enable Unlimited Stamina in Mod Menu.";
            }

            Save.trainingSessionsLeftThisWeek--;
            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina - staminaCost, 0f, 100f);

            ClubConfig club = World.GetClub(Save.contract.clubId);
            int facilities = club != null ? club.facilities : 1;
            float facilityBonus = 1f + (facilities - 1) * 0.14f;
            float ageFactor = Save.age <= 21 ? 1.18f : (Save.age <= 28 ? 1.0f : 0.85f);
            float baseXp = 38f * facilityBonus * ageFactor * Mod.xpMultiplier;

            AttributeValue attr = Save.stats.GetByTraining(type);
            int levelUps = attr.AddXp(baseXp);
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + 1.8f, 0f, 100f);

            string injuryNote = "";
            if (!Mod.noInjuries && Save.stamina < 25f && _rng.NextDouble() < 0.14)
            {
                Save.injuryWeeksRemaining = _rng.Next(1, 3);
                injuryNote = $" Pulled a muscle! Out for {Save.injuryWeeksRemaining}w.";
                AddNews("Training Ground Knock", $"{Save.playerName} pushed hard on low stamina and picked up a {Save.injuryWeeksRemaining}-week injury.");
            }

            string lvlText = levelUps > 0 ? $" LEVEL UP! (+{levelUps} -> {attr.level})" : $" (+{Mathf.RoundToInt(baseXp)} XP)";
            return $"{type} Drill complete{lvlText}.{injuryNote}";
        }

        public ClubConfig GetUserClub()
        {
            if (Save == null) return null;
            return World.GetClub(Save.contract.clubId);
        }

        public int GetUserDivisionTier()
        {
            if (Save == null) return 3;
            return Save.GetClubTier(Save.contract.clubId);
        }

        public bool IsUserStarter()
        {
            if (Save == null) return false;
            if (Mod.alwaysStarter) return true;
            if (Save.injuryWeeksRemaining > 0 && !Mod.noInjuries) return false;
            int clubRating = Save.GetClubRating(Save.contract.clubId);
            int ovr = Save.GetOverall();
            return Save.coachTrust >= 58f || ovr >= clubRating - 2 || Save.contract.role >= SquadRole.Starter;
        }

        public MatchContext PrepareCurrentWeekMatch()
        {
            if (Save == null || Save.isRetired || Save.seasonEndedWaitingSummary) return null;

            FixtureData userFixture = FindUserFixtureForWeek(Save.currentWeek);
            if (userFixture == null) return null;

            ClubConfig home = World.GetClub(userFixture.homeClubId);
            ClubConfig away = World.GetClub(userFixture.awayClubId);
            bool userIsHome = userFixture.homeClubId == Save.contract.clubId;
            bool injured = Save.injuryWeeksRemaining > 0 && !Mod.noInjuries;

            string compTitle;
            if (userFixture.competition == CompetitionType.ContinentalSemi)
                compTitle = $"{World.continentalCupName} - Semi-Final";
            else if (userFixture.competition == CompetitionType.ContinentalFinal)
                compTitle = $"{World.continentalCupName} - FINAL";
            else
            {
                DivisionConfig div = World.GetDivision(userFixture.divisionTier);
                compTitle = $"{(div != null ? div.name : "League")} • Matchday {userFixture.week}";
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
                competitionTitle = compTitle
            };
        }

        public MatchOutcome CompleteMatchAndAdvanceWeek(MatchOutcome outcome)
        {
            if (Save == null || Save.isRetired) return outcome;

            if (outcome != null && outcome.fixture != null)
            {
                ApplyFixtureResult(outcome.fixture, outcome.homeGoals, outcome.awayGoals);
                ApplyUserMatchRewards(outcome);
            }

            // Simulate all remaining unplayed fixtures for this week
            SimulateOtherFixturesForWeek(Save.currentWeek);

            // Weekly economy & upkeep
            int paidSalary = Mathf.RoundToInt(Save.contract.weeklySalary * Mod.salaryMultiplier);
            Save.money += paidSalary;
            Save.contract.weeksRemaining = Mathf.Max(0, Save.contract.weeksRemaining - 1);

            if (Save.injuryWeeksRemaining > 0)
            {
                Save.injuryWeeksRemaining = Mod.noInjuries ? 0 : Mathf.Max(0, Save.injuryWeeksRemaining - 1);
            }

            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina + 24f, 0f, 100f);
            Save.trainingSessionsLeftThisWeek = 2;

            UpdateSquadRole();
            CheckWeeklyTransfersAndEvents();

            // Progress calendar
            if (Save.currentWeek == 18)
            {
                SetupContinentalCupFromDiv1();
                Save.currentWeek = 19;
                // If user's club did not qualify for Continental Cup, auto-sim Weeks 19 & 20 and end season!
                if (FindUserFixtureForWeek(19) == null)
                {
                    SimulateOtherFixturesForWeek(19);
                    SetupContinentalFinal();
                    SimulateOtherFixturesForWeek(20);
                    FinalizeSeason();
                }
            }
            else if (Save.currentWeek == 19)
            {
                SetupContinentalFinal();
                Save.currentWeek = 20;
                if (FindUserFixtureForWeek(20) == null)
                {
                    SimulateOtherFixturesForWeek(20);
                    FinalizeSeason();
                }
            }
            else if (Save.currentWeek >= 20)
            {
                FinalizeSeason();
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

        private void ApplyUserMatchRewards(MatchOutcome outcome)
        {
            if (!outcome.userPlayed) return;

            Save.currentSeasonStats.appearances++;
            Save.currentSeasonStats.goals += outcome.userGoals;
            Save.currentSeasonStats.assists += outcome.userAssists;
            Save.currentSeasonStats.ratingSum += outcome.userRating;
            if (outcome.userMotm) Save.currentSeasonStats.motmCount++;

            Save.careerAppearances++;
            Save.careerGoals += outcome.userGoals;
            Save.careerAssists += outcome.userAssists;
            if (outcome.userMotm) Save.careerMotm++;

            // Goal & assist bonuses
            int bonus = Mathf.RoundToInt((outcome.userGoals * Save.contract.goalBonus + outcome.userAssists * (Save.contract.goalBonus / 2)) * Mod.salaryMultiplier);
            Save.money += bonus;

            // Fans & trust
            float ratingDelta = outcome.userRating - 6.6f;
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + ratingDelta * 4.5f + (outcome.userMotm ? 5f : 0f), 0f, 100f);
            Save.morale = Mathf.Clamp(Save.morale + ratingDelta * 3.5f, 15f, 100f);

            int tierMult = 4 - GetUserDivisionTier();
            long fanGain = Math.Max(0, (long)((outcome.userGoals * 180 + outcome.userAssists * 100 + (outcome.userMotm ? 350 : 40)) * tierMult));
            Save.fans += fanGain;

            // Match XP distributed to player attributes
            float matchXp = Mathf.Max(14f, outcome.xpEarned) * Mod.xpMultiplier;
            DistributeMatchXp(matchXp);

            // Stamina & match injury
            if (!Mod.unlimitedStamina)
            {
                Save.stamina = Mathf.Clamp(Save.stamina - outcome.staminaSpent, 5f, 100f);
            }
            if (!Mod.noInjuries && outcome.userInjuredInMatch)
            {
                Save.injuryWeeksRemaining = Mathf.Max(Save.injuryWeeksRemaining, outcome.injuryWeeks);
                AddNews("Match Injury", $"{Save.playerName} picked up a knock during the match ({outcome.injuryWeeks}w out).");
            }

            // Update user's entry in Top Scorers table (league matches)
            if (outcome.fixture.competition == CompetitionType.League)
            {
                ScorerEntry userEntry = FindOrCreateUserScorerEntry(outcome.fixture.divisionTier);
                userEntry.goals += outcome.userGoals;
                userEntry.assists += outcome.userAssists;
            }
        }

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
                case PlayerPosition.CDM:
                case PlayerPosition.CB:
                case PlayerPosition.LB:
                case PlayerPosition.RB:
                case PlayerPosition.GK:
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
            if (ovr >= clubRating + 4 && Save.coachTrust >= 75f)
                Save.contract.role = SquadRole.Star;
            else if (IsUserStarter())
                Save.contract.role = SquadRole.Starter;
            else if (Save.coachTrust >= 35f)
                Save.contract.role = SquadRole.Rotation;
            else
                Save.contract.role = SquadRole.Youth;
        }

        private void CheckWeeklyTransfersAndEvents()
        {
            // Remove expired transfer offers
            for (int i = Save.transferOffers.Count - 1; i >= 0; i--)
            {
                if (Save.transferOffers[i].expiresWeek < Save.currentWeek)
                {
                    Save.transferOffers.RemoveAt(i);
                }
            }

            // Contract renewal availability
            if (Save.contract.weeksRemaining <= 10 && !Save.contractRenewalAvailable)
            {
                Save.contractRenewalAvailable = true;
                int tier = GetUserDivisionTier();
                DivisionConfig div = World.GetDivision(tier);
                int ovr = Save.GetOverall();
                float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
                int targetSal = Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, ratio));
                Save.renewalSalaryOffer = Mathf.Max(Save.contract.weeklySalary + 500, targetSal);
                Save.renewalGoalBonusOffer = Mathf.Max(500, Save.renewalSalaryOffer / 5);
                AddNews("Contract Renewal Offer", $"{GetUserClub()?.name} offered a new 2-season deal worth ${Save.renewalSalaryOffer:N0}/wk.");
            }

            // Generate Transfer Offers in transfer windows (Weeks 6, 12, 17) or more frequently with mod
            bool isWindow = Save.currentWeek == 6 || Save.currentWeek == 12 || Save.currentWeek == 17;
            bool modBoost = Mod.easyTransferOffers && (Save.currentWeek % 3 == 0);
            if ((isWindow || modBoost) && Save.transferOffers.Count < 3)
            {
                TryGenerateTransferOffer();
            }

            // Random weekly flavor event (~22% chance)
            if (_rng.NextDouble() < 0.22)
            {
                int roll = _rng.Next(4);
                if (roll == 0)
                {
                    int sponsorBonus = Mathf.RoundToInt((1200 + (4 - GetUserDivisionTier()) * 2500) * Mod.salaryMultiplier);
                    Save.money += sponsorBonus;
                    Save.fans += 250;
                    AddNews("Local Boot Sponsor", $"A sportswear brand paid you ${sponsorBonus:N0} for a promotional shoot!");
                }
                else if (roll == 1)
                {
                    Save.stats.passing.AddXp(25f * Mod.xpMultiplier);
                    Save.stats.dribbling.AddXp(25f * Mod.xpMultiplier);
                    AddNews("Veteran Mentor Session", "A club legend ran an extra tactical session with you (+XP Passing & Dribbling).");
                }
                else if (roll == 2)
                {
                    Save.morale = Mathf.Clamp(Save.morale + 7f, 0f, 100f);
                    Save.fans += 400;
                    AddNews("Viral Highlight Clip", $"Your match highlights trended online! +400 new fans.");
                }
                else
                {
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 5f, 0f, 100f);
                    AddNews("Manager Praise", "The head coach praised your work rate in the pre-match press conference.");
                }
            }
        }

        private void TryGenerateTransferOffer()
        {
            int ovr = Save.GetOverall();
            int currentTier = GetUserDivisionTier();
            List<ClubConfig> candidates = new List<ClubConfig>();

            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == Save.contract.clubId) continue;
                int cTier = Save.GetClubTier(c.id);
                int cRating = Save.GetClubRating(c.id);

                bool attractive = Mod.easyTransferOffers
                    ? (cTier <= currentTier && cRating <= ovr + 14)
                    : (cRating >= ovr - 6 && cRating <= ovr + 6 && cTier <= currentTier);

                if (attractive && !HasOfferFrom(c.id))
                {
                    candidates.Add(c);
                }
            }

            if (candidates.Count == 0) return;

            ClubConfig chosen = candidates[_rng.Next(candidates.Count)];
            int tier = Save.GetClubTier(chosen.id);
            DivisionConfig div = World.GetDivision(tier);
            int cRatingChosen = Save.GetClubRating(chosen.id);
            float ratio = Mathf.Clamp01((ovr - 50f) / 42f);
            int salary = Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, ratio) * (0.95f + (float)_rng.NextDouble() * 0.25f));
            salary = Mathf.Max(salary, div.baseSalaryMin);

            TransferOffer offer = new TransferOffer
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
            };

            Save.transferOffers.Add(offer);
            AddNews($"Transfer Bid: {chosen.name}", $"{chosen.name} (Div {tier}, OVR {cRatingChosen}) offered ${salary:N0}/wk!");
        }

        private bool HasOfferFrom(string clubId)
        {
            for (int i = 0; i < Save.transferOffers.Count; i++)
            {
                if (Save.transferOffers[i].clubId == clubId) return true;
            }
            return false;
        }

        public string AcceptTransferOffer(string offerId)
        {
            if (Save == null) return "No active career.";
            TransferOffer found = null;
            for (int i = 0; i < Save.transferOffers.Count; i++)
            {
                if (Save.transferOffers[i].id == offerId)
                {
                    found = Save.transferOffers[i];
                    break;
                }
            }
            if (found == null) return "Offer no longer available.";

            Save.contract.clubId = found.clubId;
            Save.contract.weeklySalary = found.weeklySalary;
            Save.contract.goalBonus = found.goalBonus;
            Save.contract.weeksRemaining = found.contractWeeks;
            Save.contract.role = found.promisedRole;
            Save.coachTrust = 55f;
            Save.morale = Mathf.Clamp(Save.morale + 12f, 0f, 100f);
            Save.contractRenewalAvailable = false;
            Save.transferOffers.Clear();

            AddNews($"Transfer Completed: {found.clubName}", $"{Save.playerName} signed a new contract with {found.clubName} (${found.weeklySalary:N0}/wk)!");
            return $"Joined {found.clubName}!";
        }

        public void DeclineTransferOffer(string offerId)
        {
            if (Save == null) return;
            for (int i = Save.transferOffers.Count - 1; i >= 0; i--)
            {
                if (Save.transferOffers[i].id == offerId)
                {
                    Save.transferOffers.RemoveAt(i);
                }
            }
        }

        public string AcceptContractRenewal()
        {
            if (Save == null || !Save.contractRenewalAvailable) return "No renewal offer pending.";
            Save.contract.weeklySalary = Save.renewalSalaryOffer;
            Save.contract.goalBonus = Save.renewalGoalBonusOffer;
            Save.contract.weeksRemaining = 36;
            Save.contractRenewalAvailable = false;
            Save.morale = Mathf.Clamp(Save.morale + 8f, 0f, 100f);
            AddNews("Contract Renewed", $"Signed a fresh 2-season extension at {GetUserClub()?.name} (${Save.contract.weeklySalary:N0}/wk).");
            return "Contract extended for 2 more seasons!";
        }

        public string RetireCareer()
        {
            if (Save == null) return "No active career.";
            Save.isRetired = true;
            Save.seasonEndedWaitingSummary = false;
            AddNews("Legend Retires", $"{Save.playerName} hangs up the boots at age {Save.age} with {Save.careerAppearances} apps, {Save.careerGoals} goals, {Save.careerAssists} assists, and {Save.careerTrophies} trophies.");
            return "Career retired. View your Hall of Fame legacy!";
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

            Save.fixtures.Add(new FixtureData
            {
                week = 19,
                divisionTier = 0,
                competition = CompetitionType.ContinentalSemi,
                homeClubId = div1[0].clubId,
                awayClubId = div1[3].clubId
            });
            Save.fixtures.Add(new FixtureData
            {
                week = 19,
                divisionTier = 0,
                competition = CompetitionType.ContinentalSemi,
                homeClubId = div1[1].clubId,
                awayClubId = div1[2].clubId
            });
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
                    if (s1 == null) s1 = f;
                    else s2 = f;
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

            Save.fixtures.Add(new FixtureData
            {
                week = 20,
                divisionTier = 0,
                competition = CompetitionType.ContinentalFinal,
                homeClubId = w1,
                awayClubId = w2
            });
        }

        private string DetermineKnockoutWinner(FixtureData f)
        {
            if (f.homeGoals > f.awayGoals) return f.homeClubId;
            if (f.awayGoals > f.homeGoals) return f.awayClubId;
            // Penalty shootout tie-breaker
            int hr = Save.GetClubRating(f.homeClubId);
            int ar = Save.GetClubRating(f.awayClubId);
            double homeProb = Mathf.Clamp(0.5f + (hr - ar) * 0.015f, 0.35f, 0.65f);
            return _rng.NextDouble() < homeProb ? f.homeClubId : f.awayClubId;
        }

        private void FinalizeSeason()
        {
            if (Save.seasonEndedWaitingSummary) return;

            // Record Continental Cup champion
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
            for (int i = 0; i < userDivStandings.Count; i++)
            {
                if (userDivStandings[i].clubId == Save.contract.clubId)
                {
                    userClubPos = i + 1;
                    break;
                }
            }

            List<string> highlights = new List<string>();
            DivisionConfig userDiv = World.GetDivision(userTier);

            // League Champion check
            if (userClubPos == 1)
            {
                Save.careerTrophies++;
                int prize = Mathf.RoundToInt((userDiv != null ? userDiv.championPrize : 50000) * Mod.salaryMultiplier);
                Save.money += prize;
                Save.fans += (4 - userTier) * 2500;
                string title = $"{(userDiv != null ? userDiv.shortName : "League")} Champion";
                Save.awards.Add(new AwardRecord { seasonNumber = Save.seasonNumber, title = title, detail = $"{GetUserClub()?.name} finished 1st!" });
                highlights.Add($"CHAMPION! Won {title} (+${prize:N0})");
            }

            // Continental Cup Champion check
            if (Save.continentalCup.finalPlayed && Save.continentalCup.championClubId == Save.contract.clubId)
            {
                Save.careerTrophies++;
                int cupPrize = Mathf.RoundToInt(350000 * Mod.salaryMultiplier);
                Save.money += cupPrize;
                Save.fans += 12000;
                Save.awards.Add(new AwardRecord { seasonNumber = Save.seasonNumber, title = World.continentalCupName, detail = $"Lifted the continental trophy with {GetUserClub()?.name}!" });
                highlights.Add($"CONTINENTAL CHAMPIONS! (+${cupPrize:N0})");
            }

            // Golden Boot check
            List<ScorerEntry> scorers = GetSortedScorers(userTier);
            if (scorers.Count > 0 && scorers[0].isUser && scorers[0].goals > 0)
            {
                Save.careerTrophies++;
                Save.awards.Add(new AwardRecord { seasonNumber = Save.seasonNumber, title = $"Div {userTier} Golden Boot", detail = $"{scorers[0].goals} goals in Season {Save.seasonNumber}" });
                highlights.Add($"Golden Boot Winner ({scorers[0].goals} goals)");
            }

            // League MVP check
            if (Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.65f)
            {
                Save.awards.Add(new AwardRecord { seasonNumber = Save.seasonNumber, title = $"Div {userTier} Player of the Season", detail = $"Avg Rating {Save.currentSeasonStats.AverageRating:0.00}" });
                highlights.Add($"Division {userTier} MVP (Avg {Save.currentSeasonStats.AverageRating:0.00})");
            }

            // World Player of the Year (Ballon d'Or equivalent)
            bool wonCup = Save.continentalCup.championClubId == Save.contract.clubId;
            if (userTier == 1 && Save.currentSeasonStats.appearances >= 12 &&
                (Save.currentSeasonStats.AverageRating >= 8.1f || (wonCup && Save.currentSeasonStats.AverageRating >= 7.7f)))
            {
                Save.careerTrophies++;
                Save.fans += 25000;
                Save.awards.Add(new AwardRecord { seasonNumber = Save.seasonNumber, title = "World Player of the Year", detail = $"Season {Save.seasonNumber} • {Save.currentSeasonStats.goals}G {Save.currentSeasonStats.assists}A" });
                highlights.Add("WORLD PLAYER OF THE YEAR!");
            }

            // Promotion / Relegation across pyramid
            string moveNote = ApplyPromotionAndRelegation();
            if (!string.IsNullOrEmpty(moveNote)) highlights.Add(moveNote);

            // Archive season record
            Save.seasonHistory.Add(new CareerSeasonRecord
            {
                seasonNumber = Save.seasonNumber,
                age = Save.age,
                clubName = GetUserClub()?.name ?? Save.contract.clubId,
                divisionTier = userTier,
                finalLeaguePosition = userClubPos,
                overallAtEnd = Save.GetOverall(),
                appearances = Save.currentSeasonStats.appearances,
                goals = Save.currentSeasonStats.goals,
                assists = Save.currentSeasonStats.assists,
                averageRating = Save.currentSeasonStats.AverageRating,
                highlights = highlights.Count > 0 ? string.Join(" | ", highlights) : $"Finished #{userClubPos} in Div {userTier}"
            });

            string cupChampName = !string.IsNullOrEmpty(Save.continentalCup.championClubId)
                ? World.GetClub(Save.continentalCup.championClubId)?.name
                : "N/A";

            Save.pendingSeasonSummaryText =
                $"SEASON {Save.seasonNumber} COMPLETE\n" +
                $"Club: {GetUserClub()?.name} (Finished #{userClubPos} in Div {userTier})\n" +
                $"Apps: {Save.currentSeasonStats.appearances}  |  Goals: {Save.currentSeasonStats.goals}  |  Assists: {Save.currentSeasonStats.assists}\n" +
                $"Average Rating: {Save.currentSeasonStats.AverageRating:0.00}  |  OVR: {Save.GetOverall()}\n" +
                $"{World.continentalCupName} Winner: {cupChampName}\n" +
                (highlights.Count > 0 ? "\nHighlights:\n• " + string.Join("\n• ", highlights) : "");

            Save.seasonEndedWaitingSummary = true;
            AddNews($"Season {Save.seasonNumber} Wrapped Up", Save.seasonHistory[Save.seasonHistory.Count - 1].highlights);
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

                string myClub = Save.contract.clubId;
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
                    // Slight rating adjustment on promotion/relegation
                    int delta = newTier == 1 ? 2 : (newTier == 3 ? -1 : 0);
                    Save.clubStates[i].rating = Mathf.Clamp(Save.clubStates[i].rating + delta, 50, 92);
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
            Save.trainingSessionsLeftThisWeek = 2;
            Save.currentSeasonStats = new SeasonStats();
            Save.continentalCup = new CupBracketState();

            if (Save.age >= 40)
            {
                RetireCareer();
                return;
            }

            // Gentle physical aging after age 33
            if (Save.age >= 34 && !Mod.unlimitedStamina)
            {
                Save.stats.pace.level = Mathf.Max(45, Save.stats.pace.level - 1);
                Save.stats.physical.level = Mathf.Max(45, Save.stats.physical.level - 1);
            }

            // Ensure contract never expires into soft-lock
            if (Save.contract.weeksRemaining <= 0)
            {
                Save.contract.weeksRemaining = 24;
                AddNews("Auto-Extended Contract", $"{GetUserClub()?.name} triggered a 1-season extension clause.");
            }

            InitializeSeasonWorld(Save);
            TryGenerateTransferOffer();
            AddNews($"Season {Save.seasonNumber} Kickoff", $"Age {Save.age} • Playing for {GetUserClub()?.name} in Division {GetUserDivisionTier()}.");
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

            // Ensure user is in top scorers list for their division
            FindOrCreateUserScorerEntry(data.GetClubTier(data.contract.clubId));
        }

        private void GenerateDoubleRoundRobinFixtures(List<FixtureData> fixtures, List<ClubConfig> clubs, int tier)
        {
            int n = clubs.Count;
            if (n < 2) return;

            List<string> ids = new List<string>(n);
            for (int i = 0; i < n; i++) ids.Add(clubs[i].id);

            // Shuffle order slightly per season
            for (int i = n - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                string tmp = ids[i];
                ids[i] = ids[j];
                ids[j] = tmp;
            }

            int rounds = n - 1; // 9 rounds first half, 9 second half = 18 weeks
            int half = n / 2;

            for (int r = 0; r < rounds; r++)
            {
                for (int m = 0; m < half; m++)
                {
                    string a = ids[m];
                    string b = ids[n - 1 - m];
                    bool swap = (r + m) % 2 == 1;

                    fixtures.Add(new FixtureData
                    {
                        week = r + 1,
                        divisionTier = tier,
                        competition = CompetitionType.League,
                        homeClubId = swap ? b : a,
                        awayClubId = swap ? a : b
                    });
                    fixtures.Add(new FixtureData
                    {
                        week = r + 1 + rounds,
                        divisionTier = tier,
                        competition = CompetitionType.League,
                        homeClubId = swap ? a : b,
                        awayClubId = swap ? b : a
                    });
                }

                // Rotate all except index 0
                string last = ids[n - 1];
                for (int k = n - 1; k > 1; k--) ids[k] = ids[k - 1];
                ids[1] = last;
            }
        }

        private void SeedNpcScorersForDivision(List<ScorerEntry> list, List<ClubConfig> clubs, int tier)
        {
            for (int i = 0; i < clubs.Count; i++)
            {
                string fullName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}";
                list.Add(new ScorerEntry
                {
                    playerName = fullName,
                    clubId = clubs[i].id,
                    clubShort = clubs[i].shortName,
                    divisionTier = tier,
                    goals = 0,
                    assists = 0,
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
            string myClub = Save.contract.clubId;
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == week && !f.played && (f.homeClubId == myClub || f.awayClubId == myClub))
                {
                    return f;
                }
            }
            return null;
        }

        private void SimulateOtherFixturesForWeek(int week)
        {
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week != week || f.played) continue;

                int hr = Save.GetClubRating(f.homeClubId) + 2; // Slight home advantage
                int ar = Save.GetClubRating(f.awayClubId);
                int diff = hr - ar;

                int hg = SampleGoals(1.35 + diff * 0.045);
                int ag = SampleGoals(1.15 - diff * 0.040);
                ApplyFixtureResult(f, hg, ag);

                // Credit NPC scorers in league matches
                if (f.competition == CompetitionType.League)
                {
                    CreditNpcGoals(f.homeClubId, hg);
                    CreditNpcGoals(f.awayClubId, ag);
                }
            }
        }

        private int SampleGoals(double lambda)
        {
            lambda = Math.Max(0.25, Math.Min(3.8, lambda));
            double L = Math.Exp(-lambda);
            int k = 0;
            double p = 1.0;
            do
            {
                k++;
                p *= _rng.NextDouble();
            } while (p > L && k < 8);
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
                    for (int g = 0; g < goals; g++)
                    {
                        if (_rng.NextDouble() < 0.45) starGoals++;
                    }
                    s.goals += starGoals;
                    if (_rng.NextDouble() < 0.35) s.assists += 1;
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

            home.played++;
            away.played++;
            home.goalsFor += hg;
            home.goalsAgainst += ag;
            away.goalsFor += ag;
            away.goalsAgainst += hg;

            if (hg > ag)
            {
                home.won++;
                home.points += 3;
                away.lost++;
            }
            else if (ag > hg)
            {
                away.won++;
                away.points += 3;
                home.lost++;
            }
            else
            {
                home.drawn++;
                away.drawn++;
                home.points += 1;
                away.points += 1;
            }
        }

        private ClubStanding FindStanding(string clubId)
        {
            for (int i = 0; i < Save.standings.Count; i++)
            {
                if (Save.standings[i].clubId == clubId) return Save.standings[i];
            }
            return null;
        }

        public List<ClubStanding> GetSortedStandings(int tier)
        {
            List<ClubStanding> list = new List<ClubStanding>();
            if (Save == null) return list;

            for (int i = 0; i < Save.standings.Count; i++)
            {
                if (Save.standings[i].divisionTier == tier) list.Add(Save.standings[i]);
            }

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
            {
                if (table[i].clubId == Save.contract.clubId) return i + 1;
            }
            return 1;
        }

        public List<ScorerEntry> GetSortedScorers(int tier)
        {
            List<ScorerEntry> list = new List<ScorerEntry>();
            if (Save == null) return list;
            for (int i = 0; i < Save.topScorers.Count; i++)
            {
                if (Save.topScorers[i].divisionTier == tier) list.Add(Save.topScorers[i]);
            }
            list.Sort((a, b) =>
            {
                int cmp = b.goals.CompareTo(a.goals);
                if (cmp != 0) return cmp;
                return b.assists.CompareTo(a.assists);
            });
            return list;
        }

        public void AddNews(string headline, string body)
        {
            if (Save == null) return;
            Save.newsFeed.Insert(0, new NewsItem
            {
                season = Save.seasonNumber,
                week = Save.currentWeek,
                headline = headline,
                body = body
            });
            if (Save.newsFeed.Count > 25)
            {
                Save.newsFeed.RemoveRange(25, Save.newsFeed.Count - 25);
            }
        }
    }
}
