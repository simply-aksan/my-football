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

    public enum OriginStory
    {
        CleanSlate = 0,
        GreatExpectations = 1,
        ClimbToTheTop = 2,
        ReturnToGlory = 3
    }

    public enum PersonalityType
    {
        Maverick = 0,
        Virtuoso = 1,
        Heartbeat = 2
    }

    public enum PlayStyleId
    {
        FinesseShot = 0,
        DeadBall = 1,
        IncisivePass = 2,
        QuickStep = 3,
        SlideTackle = 4,
        BigGameClutch = 5
    }

    public enum PlayStyleRank
    {
        Locked = 0,
        Base = 1,
        Plus = 2
    }

    public enum MatchObjectiveType
    {
        MinRating = 0,
        GoalOrAssist = 1,
        WinMatch = 2,
        ScoreGoal = 3,
        CleanSheet = 4,
        BeatRival = 5
    }

}