using System.Collections.Generic;
using UnityEngine;

namespace PitchLegend.Data
{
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

        public bool isScoutingTrialMatch;
        public bool isWorldCupMatch;
        public bool isInternationalMatch;
        public bool isManagerMatch;
        public bool isRivalryMatch;
        public string rivalryLabel;
        public ManagerTactic managerTactic;
        public float gearOddsBonus;
        public float gearStaminaDiscount;
        public List<PlayStyleId> activeBasePlayStyles = new List<PlayStyleId>();
        public List<PlayStyleId> activePlusPlayStyles = new List<PlayStyleId>();
        public List<MatchObjective> matchObjectives = new List<MatchObjective>();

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
        public string playStyleTag; // e.g. "FINESSE+" or "INCISIVE"
        public PersonalityType personalityLean;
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
        public bool isScoutingTrialMatch;
        public bool isWorldCupMatch;
        public bool isInternationalMatch;
        public bool isManagerMatch;
        public bool isRivalryMatch;
        public int maverickEarned;
        public int virtuosoEarned;
        public int heartbeatEarned;
        public int objectivesCompletedCount;
        public string objectivesSummary;
        public string penaltySummary;
        public List<string> keyEvents = new List<string>();
    }
}
