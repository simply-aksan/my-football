using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public class MatchSimulator
    {
        public MatchContext Context { get; private set; }
        public CareerSaveData Save { get; private set; }
        public ModConfig Mod { get; private set; }

        public float CurrentMinute { get; private set; }
        public int HomeGoals { get; private set; }
        public int AwayGoals { get; private set; }
        public int UserGoals { get; private set; }
        public int UserAssists { get; private set; }
        public float UserRating { get; private set; } = 6.5f;
        public bool UserOnPitch { get; private set; }
        public bool IsFinished { get; private set; }

        public MatchKeyMoment ActiveKeyMoment { get; private set; }
        public string LastBannerText { get; private set; } = "";
        public float BannerTimer { get; private set; }
        public List<string> Commentary { get; } = new List<string>();

        // 2D Tactical Pitch Normalized Coordinates (x: 0..1 left-to-right, y: 0..1 bottom-to-top)
        public readonly Vector2[] HomePositions = new Vector2[11];
        public readonly Vector2[] AwayPositions = new Vector2[11];
        public Vector2 BallPosition { get; private set; } = new Vector2(0.5f, 0.5f);
        public bool PossessionIsHome { get; private set; } = true;
        public int UserDotIndex { get; private set; } = 9;

        private readonly Vector2[] _homeBase = new Vector2[11];
        private readonly Vector2[] _awayBase = new Vector2[11];
        private readonly Queue<int> _keyMomentMinutes = new Queue<int>();
        private readonly System.Random _rng;
        private int _lastProcessedMinute = 0;
        private Vector2 _ballTarget = new Vector2(0.5f, 0.5f);
        private float _aiPulseTimer = 0f;

        public MatchSimulator(MatchContext context, CareerSaveData save, ModConfig mod, int? seed = null)
        {
            Context = context;
            Save = save;
            Mod = mod ?? new ModConfig();
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

            UserDotIndex = MapPositionToSlotIndex(save.position);
            InitFormations();

            if (context.userInjured)
            {
                UserOnPitch = false;
                AddCommentary("0' - Watching from the stands while recovering from injury.");
            }
            else if (context.userIsStarter)
            {
                UserOnPitch = true;
                ScheduleMoments(new[] { 14, 34, 57, 78 });
                AddCommentary($"1' - KICKOFF! {save.playerName} starts for {(context.userIsHome ? context.homeClub.name : context.awayClub.name)}!");
            }
            else
            {
                UserOnPitch = false;
                ScheduleMoments(new[] { 68, 83 });
                AddCommentary($"1' - KICKOFF! {save.playerName} begins on the bench, waiting for a second-half call.");
            }
        }

        private void ScheduleMoments(int[] baseMins)
        {
            _keyMomentMinutes.Clear();
            for (int i = 0; i < baseMins.Length; i++)
            {
                int jitter = _rng.Next(-4, 5);
                _keyMomentMinutes.Enqueue(Mathf.Clamp(baseMins[i] + jitter, 6, 88));
            }
        }

        private int MapPositionToSlotIndex(PlayerPosition pos)
        {
            switch (pos)
            {
                case PlayerPosition.GK: return 0;
                case PlayerPosition.LB: return 1;
                case PlayerPosition.CB: return 2;
                case PlayerPosition.RB: return 4;
                case PlayerPosition.CDM: return 5;
                case PlayerPosition.CM: return 6;
                case PlayerPosition.CAM: return 7;
                case PlayerPosition.LW: return 8;
                case PlayerPosition.ST: return 9;
                case PlayerPosition.RW: return 10;
                default: return 9;
            }
        }

        private void InitFormations()
        {
            // 4-3-3 Home (attacking left -> right)
            _homeBase[0] = new Vector2(0.06f, 0.50f); // GK
            _homeBase[1] = new Vector2(0.22f, 0.84f); // LB
            _homeBase[2] = new Vector2(0.20f, 0.62f); // LCB
            _homeBase[3] = new Vector2(0.20f, 0.38f); // RCB
            _homeBase[4] = new Vector2(0.22f, 0.16f); // RB
            _homeBase[5] = new Vector2(0.36f, 0.50f); // CDM
            _homeBase[6] = new Vector2(0.44f, 0.72f); // LCM
            _homeBase[7] = new Vector2(0.46f, 0.28f); // RCM/CAM
            _homeBase[8] = new Vector2(0.66f, 0.80f); // LW
            _homeBase[9] = new Vector2(0.70f, 0.50f); // ST
            _homeBase[10] = new Vector2(0.66f, 0.20f); // RW

            for (int i = 0; i < 11; i++)
            {
                _awayBase[i] = new Vector2(1f - _homeBase[i].x, 1f - _homeBase[i].y);
                HomePositions[i] = _homeBase[i];
                AwayPositions[i] = _awayBase[i];
            }
            BallPosition = new Vector2(0.5f, 0.5f);
            _ballTarget = BallPosition;
        }

        public void Tick(float realDeltaSeconds, float speedMultiplier)
        {
            if (BannerTimer > 0f) BannerTimer = Mathf.Max(0f, BannerTimer - realDeltaSeconds);
            if (IsFinished || ActiveKeyMoment != null) return;

            // Advance match clock (~3.5 match minutes per real second at 1x -> ~25s full match + key moments)
            float matchDelta = realDeltaSeconds * 3.6f * Mathf.Clamp(speedMultiplier, 1f, 6f);
            CurrentMinute = Mathf.Min(90f, CurrentMinute + matchDelta);

            UpdatePitchVisuals(realDeltaSeconds * Mathf.Clamp(speedMultiplier, 1f, 4f));

            int wholeMinute = Mathf.FloorToInt(CurrentMinute);
            while (_lastProcessedMinute < wholeMinute && ActiveKeyMoment == null && !IsFinished)
            {
                _lastProcessedMinute++;
                ProcessMinute(_lastProcessedMinute);
            }

            if (CurrentMinute >= 90f && ActiveKeyMoment == null)
            {
                FinishMatch();
            }
        }

        private void UpdatePitchVisuals(float dt)
        {
            _aiPulseTimer -= dt;
            if (_aiPulseTimer <= 0f)
            {
                _aiPulseTimer = 0.65f;
                if (_rng.NextDouble() < 0.35) PossessionIsHome = !PossessionIsHome;
                float targetX = PossessionIsHome
                    ? Mathf.Clamp(BallPosition.x + (float)(_rng.NextDouble() * 0.26 - 0.06), 0.14f, 0.90f)
                    : Mathf.Clamp(BallPosition.x - (float)(_rng.NextDouble() * 0.26 - 0.06), 0.10f, 0.86f);
                float targetY = Mathf.Clamp(0.15f + (float)_rng.NextDouble() * 0.70f, 0.10f, 0.90f);
                _ballTarget = new Vector2(targetX, targetY);
            }

            BallPosition = Vector2.Lerp(BallPosition, _ballTarget, Mathf.Clamp01(dt * 3.4f));

            float shiftX = (BallPosition.x - 0.5f) * 0.34f;
            float shiftY = (BallPosition.y - 0.5f) * 0.16f;

            for (int i = 0; i < 11; i++)
            {
                float hScale = i == 0 ? 0.12f : 1f;
                Vector2 hGoal = new Vector2(
                    Mathf.Clamp(_homeBase[i].x + shiftX * hScale + (PossessionIsHome ? 0.04f * hScale : -0.04f * hScale), 0.04f, 0.94f),
                    Mathf.Clamp(_homeBase[i].y + shiftY * hScale, 0.06f, 0.94f));
                HomePositions[i] = Vector2.Lerp(HomePositions[i], hGoal, Mathf.Clamp01(dt * 2.5f));

                Vector2 aGoal = new Vector2(
                    Mathf.Clamp(_awayBase[i].x + shiftX * hScale + (PossessionIsHome ? 0.04f * hScale : -0.04f * hScale), 0.06f, 0.96f),
                    Mathf.Clamp(_awayBase[i].y + shiftY * hScale, 0.06f, 0.94f));
                AwayPositions[i] = Vector2.Lerp(AwayPositions[i], aGoal, Mathf.Clamp01(dt * 2.5f));
            }
        }

        private void ProcessMinute(int min)
        {
            // Sub on at 60' if on bench
            if (min == 60 && !UserOnPitch && !Context.userInjured)
            {
                UserOnPitch = true;
                AddCommentary($"60' - SUBSTITUTION! {Save.playerName} jogs onto the pitch to cheers from the crowd!");
                TriggerBanner("SUBBED ON!");
            }

            // Key moment trigger
            if (UserOnPitch && _keyMomentMinutes.Count > 0 && min >= _keyMomentMinutes.Peek())
            {
                _keyMomentMinutes.Dequeue();
                ActiveKeyMoment = BuildKeyMoment(min);
                // Place ball near user's player for dramatic visual framing
                Vector2 userPos = Context.userIsHome ? HomePositions[UserDotIndex] : AwayPositions[UserDotIndex];
                BallPosition = userPos;
                _ballTarget = userPos;
                PossessionIsHome = Context.userIsHome;
                return;
            }

            // Background team goal probability per minute
            int diff = (Context.homeRating + 2) - Context.awayRating;
            double homeChance = Mathf.Clamp(0.0105f + diff * 0.00045f, 0.003f, 0.024f);
            double awayChance = Mathf.Clamp(0.0090f - diff * 0.00040f, 0.003f, 0.021f);

            double roll = _rng.NextDouble();
            if (roll < homeChance)
            {
                HomeGoals++;
                BallPosition = new Vector2(0.97f, 0.50f);
                _ballTarget = BallPosition;
                AddCommentary($"{min}' - GOAL! {Context.homeClub.shortName} strike to make it {HomeGoals}-{AwayGoals}!");
                TriggerBanner($"{Context.homeClub.shortName} GOAL!");
            }
            else if (roll < homeChance + awayChance)
            {
                AwayGoals++;
                BallPosition = new Vector2(0.03f, 0.50f);
                _ballTarget = BallPosition;
                AddCommentary($"{min}' - GOAL! {Context.awayClub.shortName} find the net ({HomeGoals}-{AwayGoals})!");
                TriggerBanner($"{Context.awayClub.shortName} GOAL!");
            }
        }

        private MatchKeyMoment BuildKeyMoment(int minute)
        {
            PlayerStats st = Save.stats;
            int oppRating = Context.userIsHome ? Context.awayRating : Context.homeRating;
            float staminaFactor = Mod.unlimitedStamina ? 1f : Mathf.Lerp(0.84f, 1.04f, Save.stamina / 100f);
            float modBonus = Mod.boostKeyMomentOdds ? 0.18f : 0f;

            bool isDefensivePos = Save.position == PlayerPosition.CB || Save.position == PlayerPosition.LB ||
                                  Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM ||
                                  Save.position == PlayerPosition.GK;

            MatchMomentType type;
            double r = _rng.NextDouble();
            if (isDefensivePos && r < 0.55) type = MatchMomentType.DefensiveDuel;
            else if (r < 0.42) type = MatchMomentType.ShotOnGoal;
            else if (r < 0.68) type = MatchMomentType.ThroughPass;
            else if (r < 0.88) type = MatchMomentType.DribbleRun;
            else type = MatchMomentType.FreeKick;

            MatchKeyMoment m = new MatchKeyMoment { minute = minute, momentType = type };

            float CalcOdds(float statVal, float baseProb, float difficultyOffset)
            {
                float delta = (statVal - oppRating) * 0.011f;
                return Mathf.Clamp((baseProb + delta + difficultyOffset) * staminaFactor + modBonus, 0.18f, 0.94f);
            }

            switch (type)
            {
                case MatchMomentType.ShotOnGoal:
                    m.headline = $"{minute}' • CHANCE IN THE BOX!";
                    m.narrative = "Space opens up 14 yards out with the keeper narrowing the angle. What's your move?";
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Power Drive",
                        description = "Blast it near post (Shooting)",
                        successChance = CalcOdds(st.shooting.level, 0.52f, 0f),
                        isShot = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Finesse Curl",
                        description = "Place into far corner (Shooting + Dribbling)",
                        successChance = CalcOdds((st.shooting.level + st.dribbling.level) * 0.5f, 0.56f, 0f),
                        isShot = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Square Pass",
                        description = "Cut back for teammate tap-in (Passing)",
                        successChance = CalcOdds(st.passing.level, 0.64f, 0.02f),
                        isAssistPlay = true
                    });
                    break;

                case MatchMomentType.ThroughPass:
                    m.headline = $"{minute}' • COUNTER-ATTACK BREAK!";
                    m.narrative = "Your winger is sprinting behind the backline while the defender steps toward you.";
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Killer Through Ball",
                        description = "Split the defense for an assist (Passing)",
                        successChance = CalcOdds(st.passing.level, 0.58f, 0f),
                        isAssistPlay = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Cut Inside & Shoot",
                        description = "Go solo from the edge of the box (Dribbling + Shooting)",
                        successChance = CalcOdds((st.dribbling.level + st.shooting.level) * 0.5f, 0.46f, -0.02f),
                        isShot = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Burst Past Marker",
                        description = "Use pace to win a dangerous attack (Pace)",
                        successChance = CalcOdds(st.pace.level, 0.66f, 0.04f),
                        isAssistPlay = true
                    });
                    break;

                case MatchMomentType.DribbleRun:
                    m.headline = $"{minute}' • 1v1 ON THE WING!";
                    m.narrative = "You isolate the fullback near the penalty area. The crowd rises to its feet!";
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Skill Feint & Shoot",
                        description = "Beat the defender and strike (Dribbling + Shooting)",
                        successChance = CalcOdds((st.dribbling.level * 0.6f + st.shooting.level * 0.4f), 0.50f, 0f),
                        isShot = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Whipped Cross",
                        description = "Curve into the six-yard box (Passing)",
                        successChance = CalcOdds(st.passing.level, 0.60f, 0f),
                        isAssistPlay = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Sprint to Byline",
                        description = "Outpace your marker & draw a chance (Pace)",
                        successChance = CalcOdds(st.pace.level, 0.65f, 0.02f),
                        isAssistPlay = true
                    });
                    break;

                case MatchMomentType.FreeKick:
                    m.headline = $"{minute}' • DIRECT FREE KICK!";
                    m.narrative = "22 yards out, dead center. You step up over the ball.";
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Top-Corner Curl",
                        description = "Bend it over the wall (Shooting)",
                        successChance = CalcOdds(st.shooting.level, 0.44f, 0f),
                        isShot = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Lofted Delivery",
                        description = "Float to the back post for a header (Passing)",
                        successChance = CalcOdds(st.passing.level, 0.58f, 0f),
                        isAssistPlay = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Low Driven Strike",
                        description = "Power under the jumping wall (Shooting + Physical)",
                        successChance = CalcOdds((st.shooting.level + st.physical.level) * 0.5f, 0.48f, 0f),
                        isShot = true
                    });
                    break;

                case MatchMomentType.DefensiveDuel:
                    m.headline = $"{minute}' • CRUCIAL DEFENSIVE DUEL!";
                    m.narrative = "The opposition striker bears down on goal! One stop could save the match.";
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Timed Slide Tackle",
                        description = "Win the ball cleanly (Defending)",
                        successChance = CalcOdds(st.defending.level, 0.64f, 0.03f),
                        isDefense = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Shoulder-to-Shoulder",
                        description = "Use strength to muscled them off (Physical)",
                        successChance = CalcOdds(st.physical.level, 0.62f, 0.02f),
                        isDefense = true
                    });
                    m.options.Add(new MatchChoiceOption
                    {
                        label = "Intercept & Counter",
                        description = "Read the pass and launch an attack (Defending + Passing)",
                        successChance = CalcOdds((st.defending.level + st.passing.level) * 0.5f, 0.56f, 0f),
                        isDefense = true,
                        isAssistPlay = true
                    });
                    break;
            }

            return m;
        }

        public string ResolveKeyMoment(int optionIndex)
        {
            if (ActiveKeyMoment == null) return "";
            int idx = Mathf.Clamp(optionIndex, 0, ActiveKeyMoment.options.Count - 1);
            MatchChoiceOption opt = ActiveKeyMoment.options[idx];
            int min = ActiveKeyMoment.minute;
            bool success = _rng.NextDouble() < opt.successChance;
            string msg;

            if (opt.isDefense)
            {
                if (success)
                {
                    UserRating = Mathf.Clamp(UserRating + 0.75f, 5.0f, 10.0f);
                    if (opt.isAssistPlay && _rng.NextDouble() < 0.45)
                    {
                        UserAssists++;
                        IncrementUserTeamScore();
                        msg = $"{min}' - BRILLIANT INTERCEPTION! {Save.playerName} sparks a counter and sets up a GOAL! ({HomeGoals}-{AwayGoals})";
                        TriggerBanner("COUNTER ASSIST!");
                    }
                    else
                    {
                        msg = $"{min}' - MASSIVE STOP! {Save.playerName} shuts down the attack cleanly!";
                        TriggerBanner("CLUTCH STOP!");
                    }
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.35f, 5.0f, 10.0f);
                    if (_rng.NextDouble() < 0.45)
                    {
                        IncrementOpponentScore();
                        msg = $"{min}' - Beaten in the duel and the opponents punish it! ({HomeGoals}-{AwayGoals})";
                        TriggerBanner("CONCEDED!");
                    }
                    else
                    {
                        msg = $"{min}' - Close call! {opt.label} missed, but the keeper bails the team out.";
                        TriggerBanner("KEEPER SAVES!");
                    }
                }
            }
            else if (opt.isShot)
            {
                if (success)
                {
                    UserGoals++;
                    IncrementUserTeamScore();
                    UserRating = Mathf.Clamp(UserRating + 1.05f, 5.0f, 10.0f);
                    BallPosition = Context.userIsHome ? new Vector2(0.97f, 0.5f) : new Vector2(0.03f, 0.5f);
                    _ballTarget = BallPosition;
                    msg = $"{min}' - GOAL!! {Save.playerName} buries the {opt.label}! ({HomeGoals}-{AwayGoals})";
                    TriggerBanner("GOAL!!");
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.15f, 5.0f, 10.0f);
                    msg = $"{min}' - Saved! {Save.playerName}'s {opt.label} is tipped wide by the keeper.";
                    TriggerBanner("SAVED!");
                }
            }
            else
            {
                if (success)
                {
                    UserAssists++;
                    IncrementUserTeamScore();
                    UserRating = Mathf.Clamp(UserRating + 0.85f, 5.0f, 10.0f);
                    BallPosition = Context.userIsHome ? new Vector2(0.95f, 0.5f) : new Vector2(0.05f, 0.5f);
                    _ballTarget = BallPosition;
                    msg = $"{min}' - ASSIST!! {Save.playerName}'s {opt.label} puts it on a plate for a GOAL! ({HomeGoals}-{AwayGoals})";
                    TriggerBanner("ASSIST!!");
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.1f, 5.0f, 10.0f);
                    msg = $"{min}' - Intercepted! The defense reads {Save.playerName}'s {opt.label}.";
                    TriggerBanner("INTERCEPTED");
                }
            }

            AddCommentary(msg);
            ActiveKeyMoment = null;
            if (CurrentMinute >= 90f) FinishMatch();
            return msg;
        }

        public MatchOutcome FastSimRemaining()
        {
            while (!IsFinished)
            {
                if (ActiveKeyMoment != null)
                {
                    int bestIdx = 0;
                    float bestOdds = -1f;
                    for (int i = 0; i < ActiveKeyMoment.options.Count; i++)
                    {
                        if (ActiveKeyMoment.options[i].successChance > bestOdds)
                        {
                            bestOdds = ActiveKeyMoment.options[i].successChance;
                            bestIdx = i;
                        }
                    }
                    ResolveKeyMoment(bestIdx);
                }
                else
                {
                    Tick(1.0f, 6f);
                }
            }
            return BuildOutcome();
        }

        private void IncrementUserTeamScore()
        {
            if (Context.userIsHome) HomeGoals++;
            else AwayGoals++;
        }

        private void IncrementOpponentScore()
        {
            if (Context.userIsHome) AwayGoals++;
            else HomeGoals++;
        }

        private void FinishMatch()
        {
            if (IsFinished) return;
            IsFinished = true;
            CurrentMinute = 90f;

            // Bonus rating for winning the match
            bool userWon = (Context.userIsHome && HomeGoals > AwayGoals) || (!Context.userIsHome && AwayGoals > HomeGoals);
            if (UserOnPitch)
            {
                if (userWon) UserRating = Mathf.Clamp(UserRating + 0.35f, 5.0f, 10.0f);
                UserRating = Mathf.Round(UserRating * 10f) / 10f;
            }

            AddCommentary($"90' - FULL TIME! {Context.homeClub.shortName} {HomeGoals} - {AwayGoals} {Context.awayClub.shortName}");
            TriggerBanner("FULL TIME");
        }

        public MatchOutcome BuildOutcome()
        {
            bool userPlayed = UserOnPitch && !Context.userInjured;
            bool userWon = (Context.userIsHome && HomeGoals > AwayGoals) || (!Context.userIsHome && AwayGoals > HomeGoals);
            bool motm = userPlayed && UserRating >= 8.0f && (userWon || UserGoals >= 2 || UserRating >= 8.6f);

            float staminaCost = !userPlayed ? 0f : (Context.userIsStarter ? 24f : 12f);
            bool injuredInMatch = userPlayed && !Mod.noInjuries && Save.stamina < 30f && _rng.NextDouble() < 0.12;
            int injWeeks = injuredInMatch ? _rng.Next(1, 4) : 0;

            float xp = !userPlayed ? 0f : (22f + (UserRating - 6.0f) * 14f + UserGoals * 12f + UserAssists * 9f + (motm ? 16f : 0f));

            MatchOutcome outcome = new MatchOutcome
            {
                fixture = Context.fixture,
                homeGoals = HomeGoals,
                awayGoals = AwayGoals,
                userPlayed = userPlayed,
                userGoals = UserGoals,
                userAssists = UserAssists,
                userRating = userPlayed ? UserRating : 0f,
                userMotm = motm,
                staminaSpent = staminaCost,
                xpEarned = Mathf.Max(15f, xp),
                userInjuredInMatch = injuredInMatch,
                injuryWeeks = injWeeks
            };
            outcome.keyEvents.AddRange(Commentary);
            return outcome;
        }

        private void AddCommentary(string line)
        {
            Commentary.Insert(0, line);
            if (Commentary.Count > 24) Commentary.RemoveAt(Commentary.Count - 1);
        }

        private void TriggerBanner(string text)
        {
            LastBannerText = text;
            BannerTimer = 1.6f;
        }
    }
}
