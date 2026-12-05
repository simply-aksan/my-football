using System;
using System.Collections.Generic;
using UnityEngine;

namespace PitchLegend.Data
{
    public enum PlayerPosition
    {
        ST = 0,
        LW = 1,
        RW = 2,
        CAM = 3,
        CM = 4,
        CDM = 5,
        CB = 6,
        LB = 7,
        RB = 8,
        GK = 9
    }

    public enum PlayerArchetype
    {
        AllRounder = 0,
        Finisher = 1,
        Playmaker = 2,
        Speedster = 3,
        Wall = 4
    }

    public enum TrainingType
    {
        Shooting = 0,
        Passing = 1,
        Dribbling = 2,
        Pace = 3,
        Physical = 4,
        Defending = 5,
        RestRecovery = 6
    }

    public enum SquadRole
    {
        Youth = 0,
        Rotation = 1,
        Starter = 2,
        Star = 3
    }

    public enum MatchMomentType
    {
        ShotOnGoal = 0,
        ThroughPass = 1,
        DribbleRun = 2,
        FreeKick = 3,
        DefensiveDuel = 4,
        ManagerTouchline = 5
    }

    public enum CompetitionType
    {
        League = 0,
        ContinentalSemi = 1,
        ContinentalFinal = 2,
        NationalCupQF = 3,
        NationalCupSF = 4,
        NationalCupFinal = 5,
        WorldCupQF = 6,
        WorldCupSF = 7,
        WorldCupFinal = 8
    }

    public enum ShopCategory
    {
        Gear = 0,
        Coaching = 1,
        Lifestyle = 2,
        Medical = 3
    }

    public enum AwardCategory
    {
        ClubTrophy = 0,
        IndividualMonthly = 1,
        IndividualSeason = 2,
        WorldHonor = 3,
        ManagerAward = 4
    }

    public enum ManagerTactic
    {
        Balanced = 0,
        Gegenpress = 1,
        FastCounter = 2,
        LowBlock = 3
    }

    public enum ManagerTrainFocus
    {
        Attacking = 0,
        Defensive = 1,
        Fitness = 2,
        YouthAcademy = 3
    }

    [Serializable]
    public class ModConfig
    {
        public float xpMultiplier = 1.0f;
        public float salaryMultiplier = 1.0f;
        public bool unlimitedStamina = false;
        public bool noInjuries = false;
        public bool alwaysStarter = false;
        public bool easyTransferOffers = false;
        public bool boostKeyMomentOdds = false;
        public bool freeShopItems = false;
        public bool forceWorldCupThisSeason = false;
        public int fastSimSpeed = 1;

        public ModConfig Clone()
        {
            return new ModConfig
            {
                xpMultiplier = xpMultiplier,
                salaryMultiplier = salaryMultiplier,
                unlimitedStamina = unlimitedStamina,
                noInjuries = noInjuries,
                alwaysStarter = alwaysStarter,
                easyTransferOffers = easyTransferOffers,
                boostKeyMomentOdds = boostKeyMomentOdds,
                freeShopItems = freeShopItems,
                forceWorldCupThisSeason = forceWorldCupThisSeason,
                fastSimSpeed = fastSimSpeed
            };
        }

        public void Clamp()
        {
            xpMultiplier = Mathf.Clamp(xpMultiplier, 0.5f, 10f);
            salaryMultiplier = Mathf.Clamp(salaryMultiplier, 0.5f, 10f);
            fastSimSpeed = Mathf.Clamp(fastSimSpeed, 1, 4);
        }
    }

    [Serializable]
    public class DivisionConfig
    {
        public int tier;
        public string id;
        public string name;
        public string shortName;
        public int promoteCount;
        public int relegateCount;
        public int continentalSpots;
        public int baseSalaryMin;
        public int baseSalaryMax;
        public int championPrize;
    }

    [Serializable]
    public class ClubConfig
    {
        public string id;
        public string name;
        public string shortName;
        public int divisionTier;
        public int rating;
        public int facilities;
        public string primaryColor;
        public string secondaryColor;
    }

    [Serializable]
    public class ShopItemConfig
    {
        public string id;
        public string name;
        public string description;
        public ShopCategory category;
        public int cost;
        public bool isConsumable;
        public string iconKey;

        public int shootingBonus;
        public int passingBonus;
        public int dribblingBonus;
        public int paceBonus;
        public int physicalBonus;
        public int defendingBonus;

        public float xpBonusPct;
        public float staminaDrainReductionPct;
        public float weeklyStaminaBonus;
        public float keyMomentOddsBonus;
        public int extraTrainingSessions;
        public float sponsorPayoutPct;

        public int fanGrant;
        public float moraleGrant;
        public float coachTrustGrant;
        public float instantStamina;
        public bool clearsInjury;
    }

    [Serializable]
    public class WorldConfig
    {
        public string worldName;
        public string continentalCupName;
        public string nationalCupName = "National FA Cup";
        public List<string> nationalities = new List<string>();
        public List<DivisionConfig> divisions = new List<DivisionConfig>();
        public List<ClubConfig> clubs = new List<ClubConfig>();

        public DivisionConfig GetDivision(int tier)
        {
            for (int i = 0; i < divisions.Count; i++)
            {
                if (divisions[i].tier == tier) return divisions[i];
            }
            return divisions.Count > 0 ? divisions[0] : null;
        }

        public ClubConfig GetClub(string clubId)
        {
            for (int i = 0; i < clubs.Count; i++)
            {
                if (clubs[i].id == clubId) return clubs[i];
            }
            return clubs.Count > 0 ? clubs[0] : null;
        }
    }

    [Serializable]
    public class AttributeValue
    {
        public int level = 50;
        public float xp = 0f;

        public AttributeValue() { }
        public AttributeValue(int initialLevel)
        {
            level = Mathf.Clamp(initialLevel, 1, 99);
            xp = 0f;
        }

        public int AddXp(float amount)
        {
            if (level >= 99)
            {
                xp = 0f;
                return 0;
            }
            int levelsGained = 0;
            xp += Mathf.Max(0f, amount);
            while (xp >= XpNeededForNextLevel() && level < 99)
            {
                xp -= XpNeededForNextLevel();
                level++;
                levelsGained++;
            }
            if (level >= 99) xp = 0f;
            return levelsGained;
        }

        public float XpNeededForNextLevel()
        {
            return 80f + Mathf.Max(0, level - 45) * 4.5f;
        }

        public float NormalizedProgress()
        {
            if (level >= 99) return 1f;
            return Mathf.Clamp01(xp / XpNeededForNextLevel());
        }
    }

    [Serializable]
    public class PlayerStats
    {
        public AttributeValue shooting = new AttributeValue(50);
        public AttributeValue passing = new AttributeValue(50);
        public AttributeValue dribbling = new AttributeValue(50);
        public AttributeValue pace = new AttributeValue(50);
        public AttributeValue physical = new AttributeValue(50);
        public AttributeValue defending = new AttributeValue(50);

        public AttributeValue GetByTraining(TrainingType type)
        {
            switch (type)
            {
                case TrainingType.Shooting: return shooting;
                case TrainingType.Passing: return passing;
                case TrainingType.Dribbling: return dribbling;
                case TrainingType.Pace: return pace;
                case TrainingType.Physical: return physical;
                case TrainingType.Defending: return defending;
                default: return physical;
            }
        }

        public int CalculateOverall(PlayerPosition pos)
        {
            float s = shooting.level;
            float p = passing.level;
            float d = dribbling.level;
            float sp = pace.level;
            float ph = physical.level;
            float df = defending.level;

            float ovr;
            switch (pos)
            {
                case PlayerPosition.ST:
                    ovr = s * 0.34f + sp * 0.20f + d * 0.18f + ph * 0.16f + p * 0.10f + df * 0.02f;
                    break;
                case PlayerPosition.LW:
                case PlayerPosition.RW:
                    ovr = sp * 0.26f + d * 0.26f + s * 0.22f + p * 0.16f + ph * 0.07f + df * 0.03f;
                    break;
                case PlayerPosition.CAM:
                    ovr = p * 0.28f + d * 0.26f + s * 0.22f + sp * 0.12f + ph * 0.07f + df * 0.05f;
                    break;
                case PlayerPosition.CM:
                    ovr = p * 0.28f + d * 0.18f + ph * 0.16f + df * 0.16f + sp * 0.12f + s * 0.10f;
                    break;
                case PlayerPosition.CDM:
                    ovr = df * 0.30f + p * 0.24f + ph * 0.22f + d * 0.10f + sp * 0.09f + s * 0.05f;
                    break;
                case PlayerPosition.CB:
                    ovr = df * 0.40f + ph * 0.30f + p * 0.12f + sp * 0.11f + d * 0.05f + s * 0.02f;
                    break;
                case PlayerPosition.LB:
                case PlayerPosition.RB:
                    ovr = df * 0.28f + sp * 0.24f + ph * 0.18f + p * 0.16f + d * 0.10f + s * 0.04f;
                    break;
                case PlayerPosition.GK:
                    ovr = df * 0.44f + ph * 0.26f + p * 0.14f + sp * 0.10f + d * 0.04f + s * 0.02f;
                    break;
                default:
                    ovr = (s + p + d + sp + ph + df) / 6f;
                    break;
            }
            return Mathf.Clamp(Mathf.RoundToInt(ovr), 1, 99);
        }
    }

    [Serializable]
    public class ContractData
    {
        public string clubId;
        public int weeklySalary;
        public int goalBonus;
        public int weeksRemaining;
        public SquadRole role;
    }

    [Serializable]
    public class SponsorDeal
    {
        public string id;
        public string brandName;
        public string tierLabel;
        public int weeklyPay;
        public int goalBonus;
        public int weeksRemaining;
        public long minFansRequired;
    }

    [Serializable]
    public class ClubStanding
    {
        public string clubId;
        public string clubName;
        public string shortName;
        public int divisionTier;
        public int rating;
        public int played;
        public int won;
        public int drawn;
        public int lost;
        public int goalsFor;
        public int goalsAgainst;
        public int points;

        public int GoalDifference => goalsFor - goalsAgainst;
    }

    [Serializable]
    public class FixtureData
    {
        public int week;
        public int divisionTier;
        public CompetitionType competition;
        public string homeClubId;
        public string awayClubId;
        public string homeDisplayName;
        public string awayDisplayName;
        public bool played;
        public int homeGoals;
        public int awayGoals;
    }

    [Serializable]
    public class ScorerEntry
    {
        public string playerName;
        public string clubId;
        public string clubShort;
        public int divisionTier;
        public int goals;
        public int assists;
        public bool isUser;
    }

    [Serializable]
    public class TransferOffer
    {
        public string id;
        public string clubId;
        public string clubName;
        public int divisionTier;
        public int clubRating;
        public int weeklySalary;
        public int goalBonus;
        public int contractWeeks;
        public SquadRole promisedRole;
        public int expiresWeek;
    }

    [Serializable]
    public class SeasonStats
    {
        public int appearances;
        public int goals;
        public int assists;
        public int motmCount;
        public int cleanSheets;
        public int spectacularGoals;
        public float ratingSum;

        // Monthly rolling trackers for POTM
        public int monthApps;
        public int monthGoals;
        public int monthAssists;
        public float monthRatingSum;

        public float AverageRating => appearances > 0 ? ratingSum / appearances : 0f;
        public float MonthAverageRating => monthApps > 0 ? monthRatingSum / monthApps : 0f;

        public void ResetMonth()
        {
            monthApps = 0;
            monthGoals = 0;
            monthAssists = 0;
            monthRatingSum = 0f;
        }
    }

    [Serializable]
    public class InternationalStats
    {
        public bool calledUp;
        public int caps;
        public int goals;
        public int assists;
        public int worldCupTitles;
        public int worldCupGoalsThisTournament;
        public int worldCupAssistsThisTournament;
        public float worldCupRatingSum;
        public int worldCupAppsThisTournament;
    }

    [Serializable]
    public class WorldCupState
    {
        public bool active;
        public int stage; // 0=none, 1=QF, 2=SF, 3=Final, 4=Complete
        public string userNation;
        public string currentOpponentNation;
        public int currentOpponentRating;
        public string championNation;
        public List<string> logLines = new List<string>();
    }

    [Serializable]
    public class NationalCupState
    {
        public bool active;
        public int userRoundReached; // 0=out, 1=QF, 2=SF, 3=Final, 4=Champion
        public string championClubId;
        public string runnerUpClubId;
    }

    [Serializable]
    public class BallonDorNominee
    {
        public string playerName;
        public string clubName;
        public int votePoints;
        public string summary;
        public bool isUser;
    }

    [Serializable]
    public class CareerSeasonRecord
    {
        public int seasonNumber;
        public int age;
        public string clubName;
        public int divisionTier;
        public int finalLeaguePosition;
        public int overallAtEnd;
        public int appearances;
        public int goals;
        public int assists;
        public float averageRating;
        public bool isManagerSeason;
        public string highlights;
    }

    [Serializable]
    public class AwardRecord
    {
        public int seasonNumber;
        public int week;
        public AwardCategory category;
        public string title;
        public string detail;
        public string iconKey;
    }

    [Serializable]
    public class NewsItem
    {
        public int season;
        public int week;
        public string headline;
        public string body;
    }

    [Serializable]
    public class CupBracketState
    {
        public bool active;
        public string semi1HomeId;
        public string semi1AwayId;
        public int semi1HomeGoals;
        public int semi1AwayGoals;
        public bool semi1Played;
        public string semi1WinnerId;

        public string semi2HomeId;
        public string semi2AwayId;
        public int semi2HomeGoals;
        public int semi2AwayGoals;
        public bool semi2Played;
        public string semi2WinnerId;

        public string finalHomeId;
        public string finalAwayId;
        public int finalHomeGoals;
        public int finalAwayGoals;
        public bool finalPlayed;
        public string championClubId;
    }

    [Serializable]
    public class ClubDivisionOverride
    {
        public string clubId;
        public int divisionTier;
        public int rating;
        public int facilities;
    }

    [Serializable]
    public class ManagerTransferTarget
    {
        public string id;
        public string playerName;
        public PlayerPosition position;
        public int age;
        public int rating;
        public int fee;
        public int squadRatingBoost;
    }

    [Serializable]
    public class ManagerJobOffer
    {
        public string clubId;
        public string clubName;
        public int divisionTier;
        public int clubRating;
        public int transferBudget;
    }

    [Serializable]
    public class ManagerState
    {
        public bool isActive;
        public string clubId;
        public long clubBudget;
        public float squadMorale = 75f;
        public float boardConfidence = 68f;
        public bool ownsClub = false;
        public ManagerTactic tactic = ManagerTactic.Balanced;
        public ManagerTrainFocus trainingFocus = ManagerTrainFocus.Attacking;
        public int squadSessionsLeftThisWeek = 1;

        public int totalMatches;
        public int totalWins;
        public int totalDraws;
        public int totalLosses;
        public int managerTrophies;
        public int seasonWins;
        public int seasonDraws;
        public int seasonLosses;
        public int monthWins;
        public int monthMatches;

        public List<ManagerTransferTarget> transferMarket = new List<ManagerTransferTarget>();
        public List<ManagerJobOffer> jobOffers = new List<ManagerJobOffer>();
    }

    [Serializable]
    public class CareerSaveData
    {
        public int saveVersion = 2;
        public int slotIndex = 1;
        public string lastSavedUtc;

        // Player identity & state
        public string playerName = "Alex Pratama";
        public string nationality = "Indonesia";
        public PlayerPosition position = PlayerPosition.ST;
        public PlayerArchetype archetype = PlayerArchetype.Finisher;
        public int age = 16;
        public int seasonNumber = 1;
        public int currentWeek = 1; // 1..18 league (+FA Cup weeks 5,11,16), 19-20 Continental Cup, 21-23 World Cup
        public bool seasonEndedWaitingSummary = false;
        public string pendingSeasonSummaryText = "";
        public bool isRetired = false;

        public float stamina = 100f;
        public float morale = 75f;
        public float coachTrust = 45f;
        public long money = 5000;
        public long fans = 120;
        public int injuryWeeksRemaining = 0;
        public int trainingSessionsLeftThisWeek = 2;

        // v2.0 Economy, Lifestyle, Agent & Sponsors
        public List<string> ownedShopItemIds = new List<string>();
        public int agentTier = 0; // 0..3
        public SponsorDeal activeSponsor = new SponsorDeal();
        public List<SponsorDeal> sponsorOffers = new List<SponsorDeal>();

        public PlayerStats stats = new PlayerStats();
        public ContractData contract = new ContractData();
        public SeasonStats currentSeasonStats = new SeasonStats();
        public InternationalStats international = new InternationalStats();
        public WorldCupState worldCup = new WorldCupState();
        public NationalCupState nationalCup = new NationalCupState();
        public List<BallonDorNominee> lastBallonDorRanking = new List<BallonDorNominee>();
        public ManagerState manager = new ManagerState();

        // Career totals
        public int careerAppearances = 0;
        public int careerGoals = 0;
        public int careerAssists = 0;
        public int careerMotm = 0;
        public int careerTrophies = 0;
        public int potmCount = 0;

        // World dynamic state
        public List<ClubDivisionOverride> clubStates = new List<ClubDivisionOverride>();
        public List<ClubStanding> standings = new List<ClubStanding>();
        public List<FixtureData> fixtures = new List<FixtureData>();
        public List<ScorerEntry> topScorers = new List<ScorerEntry>();
        public CupBracketState continentalCup = new CupBracketState();

        // Offers, history, feed
        public List<TransferOffer> transferOffers = new List<TransferOffer>();
        public bool contractRenewalAvailable = false;
        public int renewalSalaryOffer = 0;
        public int renewalGoalBonusOffer = 0;
        public List<CareerSeasonRecord> seasonHistory = new List<CareerSeasonRecord>();
        public List<AwardRecord> awards = new List<AwardRecord>();
        public List<NewsItem> newsFeed = new List<NewsItem>();

        public int GetOverall()
        {
            return stats.CalculateOverall(position);
        }

        public bool OwnsItem(string itemId)
        {
            return ownedShopItemIds != null && ownedShopItemIds.Contains(itemId);
        }

        public string ActiveClubId => manager != null && manager.isActive ? manager.clubId : contract.clubId;

        public int GetClubTier(string clubId)
        {
            for (int i = 0; i < clubStates.Count; i++)
            {
                if (clubStates[i].clubId == clubId) return clubStates[i].divisionTier;
            }
            return 3;
        }

        public int GetClubRating(string clubId)
        {
            for (int i = 0; i < clubStates.Count; i++)
            {
                if (clubStates[i].clubId == clubId) return clubStates[i].rating;
            }
            return 60;
        }

        public int GetClubFacilities(string clubId, int fallback = 1)
        {
            for (int i = 0; i < clubStates.Count; i++)
            {
                if (clubStates[i].clubId == clubId)
                    return clubStates[i].facilities > 0 ? clubStates[i].facilities : fallback;
            }
            return fallback;
        }
    }

    [Serializable]
    public class SaveSlotSummary
    {
        public int slotIndex;
        public bool exists;
        public string playerName;
        public string positionLabel;
        public string clubName;
        public int overall;
        public int age;
        public int seasonNumber;
        public int currentWeek;
        public bool isRetired;
        public bool isManagerMode;
    }

    public class MatchContext
    {
        public FixtureData fixture;
        public ClubConfig homeClub;
        public ClubConfig awayClub;
        public string homeNameOverride;
        public string awayNameOverride;
        public string homeShortOverride;
        public string awayShortOverride;
        public Color homeColorOverride;
        public Color awayColorOverride;
        public bool hasCustomColors;

        public int homeRating;
        public int awayRating;
        public bool userIsHome;
        public bool userIsStarter;
        public bool userInjured;
        public int userOverall;
        public string competitionTitle;

        public bool isWorldCupMatch;
        public bool isManagerMatch;
        public ManagerTactic managerTactic;
        public float gearOddsBonus;
        public float gearStaminaDiscount;

        public string HomeName => !string.IsNullOrEmpty(homeNameOverride) ? homeNameOverride : (homeClub != null ? homeClub.name : "Home");
        public string AwayName => !string.IsNullOrEmpty(awayNameOverride) ? awayNameOverride : (awayClub != null ? awayClub.name : "Away");
        public string HomeShort => !string.IsNullOrEmpty(homeShortOverride) ? homeShortOverride : (homeClub != null ? homeClub.shortName : "HOM");
        public string AwayShort => !string.IsNullOrEmpty(awayShortOverride) ? awayShortOverride : (awayClub != null ? awayClub.shortName : "AWY");
    }

    public class MatchChoiceOption
    {
        public string label;
        public string description;
        public float successChance; // 0..1
        public bool isShot;
        public bool isAssistPlay;
        public bool isDefense;
        public bool isSpectacular;
        public int tacticalShift; // Manager mode: +1 attack, -1 defend, 2 super-sub
    }

    public class MatchKeyMoment
    {
        public int minute;
        public MatchMomentType momentType;
        public string headline;
        public string narrative;
        public List<MatchChoiceOption> options = new List<MatchChoiceOption>();
    }

    public class MatchOutcome
    {
        public FixtureData fixture;
        public int homeGoals;
        public int awayGoals;
        public bool userPlayed;
        public int userGoals;
        public int userAssists;
        public int spectacularGoals;
        public float userRating;
        public bool userMotm;
        public float staminaSpent;
        public float xpEarned;
        public bool userInjuredInMatch;
        public int injuryWeeks;
        public bool isWorldCupMatch;
        public bool isManagerMatch;
        public List<string> keyEvents = new List<string>();
    }
}
