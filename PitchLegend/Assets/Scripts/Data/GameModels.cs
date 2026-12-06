using System;
using System.Collections.Generic;
using UnityEngine;

namespace PitchLegend.Data
{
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
        public int cleanSheets;
        public List<string> recentForm = new List<string>(); // up to last 5: "W", "D", "L"

        public int GoalDifference => goalsFor - goalsAgainst;
    }

    [Serializable]
    public class SquadMember
    {
        public string id;
        public string name;
        public string nationality;
        public int age;
        public PlayerPosition position;
        public int baseOverall;
        public int formDelta; // -3..+4 dynamic live form delta
        public bool isStarter;
        public bool isUser;
        public int shirtNumber;

        public int seasonApps;
        public int seasonGoals;
        public int seasonAssists;
        public int seasonCleanSheets;
        public float ratingSum;

        public int DynamicOverall => Mathf.Clamp(baseOverall + formDelta, 45, 99);
        public float AverageRating => seasonApps > 0 ? ratingSum / seasonApps : 0f;
    }

    [Serializable]
    public class ClubSquadData
    {
        public string clubId;
        public List<SquadMember> players = new List<SquadMember>();
    }

    [Serializable]
    public class PersonalityProfile
    {
        public int maverick = 20;
        public int virtuoso = 20;
        public int heartbeat = 20;

        public int TotalPoints => Mathf.Max(1, maverick + virtuoso + heartbeat);

        public PersonalityType GetDominant()
        {
            if (maverick >= virtuoso && maverick >= heartbeat) return PersonalityType.Maverick;
            if (virtuoso >= maverick && virtuoso >= heartbeat) return PersonalityType.Virtuoso;
            return PersonalityType.Heartbeat;
        }

        public int GetPoints(PersonalityType type)
        {
            switch (type)
            {
                case PersonalityType.Maverick: return maverick;
                case PersonalityType.Virtuoso: return virtuoso;
                default: return heartbeat;
            }
        }

        public int GetDominantLevel()
        {
            int top = GetPoints(GetDominant());
            if (top >= 260) return 3;
            if (top >= 120) return 2;
            return 1;
        }
    }

    [Serializable]
    public class PlayStyleDefinition
    {
        public PlayStyleId id;
        public string name;
        public string plusName;
        public string shortCode;
        public string description;
        public PersonalityType personality;
        public TrainingType requiredStat;
        public int baseStatThreshold;
        public int plusStatThreshold;
        public int basePersonalityReq;
        public int plusPersonalityReq;
    }

    [Serializable]
    public class TargetClubPlan
    {
        public string clubId;
        public string clubName;
        public int divisionTier;
        public int targetOverall;
        public int targetContributions; // Goals + Assists (or Clean Sheets for GK/DEF)
        public bool usesCleanSheets;
        public float targetAvgRating;
        public bool completed;
        public bool offerSent;
    }

    [Serializable]
    public class MatchObjective
    {
        public string id;
        public string description;
        public MatchObjectiveType objectiveType;
        public float targetValue;
        public bool completed;
        public int rewardXp;
        public int rewardMoney;
        public float rewardTrust;
        public PersonalityType rewardPersonality;
        public bool isRivalry;
    }


    [Serializable]
    public class CareerDilemma
    {
        public string id;
        public string source; // PRESS / LOCKER ROOM / AGENT / FANS
        public string headline;
        public string prompt;
        public string[] optionLabels = new string[3];
        public string[] optionEffects = new string[3];
        public bool active;
    }

    [Serializable]
    public class CharacterAppearance
    {
        public bool isCustom = true;
        public int skinTone = 2;      // 0..7 realistic skin tones
        public int faceShape = 0;     // 0..3 jaw/face shapes
        public int hairStyle = 0;     // 0..9 football hairstyles
        public int hairColor = 0;     // 0..7 hair colors/dyes
        public int eyeColor = 0;      // 0..4 iris colors
        public int eyebrowStyle = 0;  // 0..3 brow styles (incl. slit)
        public int facialHair = 0;    // 0..5 clean, stubble, goatee, beard, mustache
        public int accessory = 0;     // 0..5 none, headband, club band, goggles, studs, tattoo

        public CharacterAppearance Clone()
        {
            return new CharacterAppearance
            {
                isCustom = isCustom,
                skinTone = skinTone,
                faceShape = faceShape,
                hairStyle = hairStyle,
                hairColor = hairColor,
                eyeColor = eyeColor,
                eyebrowStyle = eyebrowStyle,
                facialHair = facialHair,
                accessory = accessory
            };
        }

        public string GetCacheKey(string primaryHex, string secondaryHex, bool isManager)
        {
            return $"{skinTone}_{faceShape}_{hairStyle}_{hairColor}_{eyeColor}_{eyebrowStyle}_{facialHair}_{accessory}_{primaryHex}_{secondaryHex}_{(isManager ? 1 : 0)}";
        }
    }

    [Serializable]
    public class OpeningClubOffer
    {
        public string offerId;
        public string clubId;
        public string clubName;
        public int divisionTier;
        public string leagueName;
        public int clubRating;
        public int facilities;
        public SquadRole promisedRole;
        public int weeklySalary;
        public int goalBonus;
        public int signingBonus;
        public int rivalOverall;
        public string pitchSummary;
    }

    [Serializable]
    public class CareerStoryEvent
    {
        public string id;
        public string categoryTag;     // e.g. "LOCKER ROOM DRAMA", "VIP FAME EVENT", "TRANSFER ROOM CALL"
        public string triggerContext;  // e.g. "FAME 14.2K • WEALTH $120K • OVR 74"
        public string artKey;          // e.g. "evt_press_conference"
        public string headline;
        public string narrative;
        public string[] optionLabels = new string[3];
        public string[] optionSubtitles = new string[3];
        public int[] optionCosts = new int[3];
        public string targetClubId;    // optional club ID for secret poaching / transfer drama
        public bool active;
    }

    [Serializable]
    public class SocialPost
    {
        public int season;
        public int week;
        public string handle;
        public string authorName;
        public string tag;
        public string accentHex;
        public string artKey;
        public string body;
        public int likes;
        public int commentsCount;
    }

    public class LeaguePlayerStatRow
    {
        public string playerName;
        public string clubId;
        public string clubShort;
        public PlayerPosition position;
        public int overall;
        public int apps;
        public int goals;
        public int assists;
        public int cleanSheets;
        public float averageRating;
        public bool isUser;
    }

    public class LeagueTeamAnalytics
    {
        public string bestAttackClub;
        public int bestAttackGoals;
        public string bestDefenseClub;
        public int bestDefenseConceded;
        public string topFormClub;
        public string topFormString;
        public float avgGoalsPerMatch;
        public int totalGoals;
        public int totalCleanSheets;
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
        public bool userEliminated;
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
        public int saveVersion = 4;
        public int slotIndex = 1;
        public string lastSavedUtc;

        // Player identity & state
        public string playerName = "Alex Pratama";
        public string nationality = "Indonesia";
        public int avatarIndex = 0; // 0..3 selectable portraits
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

        // v3.1 Modern FC-Inspired Career Systems, Full Squads & Social Hub
        public OriginStory originStory = OriginStory.CleanSlate;
        public PersonalityProfile personality = new PersonalityProfile();
        public List<int> equippedPlayStyles = new List<int>(); // up to 3 PlayStyleId ints
        public TargetClubPlan targetClub = new TargetClubPlan();
        public List<MatchObjective> currentMatchObjectives = new List<MatchObjective>();
        public List<string> ownedInvestmentIds = new List<string>();
        public CareerDilemma activeDilemma = new CareerDilemma();
        public List<SocialPost> socialFeed = new List<SocialPost>();
        public List<ClubSquadData> clubSquads = new List<ClubSquadData>();
        public int rivalryMatchesWon = 0;

        // v4.0 Modular Character Appearance, Opening Club Offers & Dynamic Drama Popups
        public CharacterAppearance appearance = new CharacterAppearance();
        public List<OpeningClubOffer> openingOffers = new List<OpeningClubOffer>();
        public bool awaitingOpeningClubChoice = false;
        public CareerStoryEvent pendingPopupEvent = new CareerStoryEvent();
        public List<string> seenStoryEventIds = new List<string>();

        public bool OwnsInvestment(string invId)
        {
            return ownedInvestmentIds != null && ownedInvestmentIds.Contains(invId);
        }

        public bool HasEquippedPlayStyle(PlayStyleId ps)
        {
            return equippedPlayStyles != null && equippedPlayStyles.Contains((int)ps);
        }

        public string GetAvatarArtKey()
        {
            if (manager != null && manager.isActive) return "avatar_manager";
            switch (Mathf.Clamp(avatarIndex, 0, 3))
            {
                case 1: return "avatar_player_2";
                case 2: return "avatar_player_3";
                case 3: return "avatar_player_4";
                default: return "avatar_player";
            }
        }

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

}