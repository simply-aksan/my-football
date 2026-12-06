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
        public int SpectacularGoals { get; private set; }
        public float UserRating { get; private set; } = 6.5f;
        public bool UserOnPitch { get; private set; }
        public bool IsFinished { get; private set; }
        public int MaverickEarned { get; private set; }
        public int VirtuosoEarned { get; private set; }
        public int HeartbeatEarned { get; private set; }

        public MatchKeyMoment ActiveKeyMoment { get; private set; }
        public string LastBannerText { get; private set; } = "";
        public float BannerTimer { get; private set; }
        public float GoalFlashTimer { get; private set; }
        public List<string> Commentary { get; } = new List<string>();

        // 2D Tactical Pitch Coordinates (0..1)
        public readonly Vector2[] HomePositions = new Vector2[11];
        public readonly Vector2[] AwayPositions = new Vector2[11];
        public Vector2 BallPosition { get; private set; } = new Vector2(0.5f, 0.5f);
        public Vector2 PrevBallPosition { get; private set; } = new Vector2(0.5f, 0.5f);
        public bool PossessionIsHome { get; private set; } = true;
        public int UserDotIndex { get; private set; } = 9;

        private readonly Vector2[] _homeBase = new Vector2[11];
        private readonly Vector2[] _awayBase = new Vector2[11];
        private readonly Queue<int> _keyMomentMinutes = new Queue<int>();
        private readonly System.Random _rng;
        private int _lastProcessedMinute = 0;
        private Vector2 _ballTarget = new Vector2(0.5f, 0.5f);
        private float _aiPulseTimer = 0f;
        private float _managerAttackMod = 0f;
        private float _managerDefenseMod = 0f;

        public MatchSimulator(MatchContext context, CareerSaveData save, ModConfig mod, int? seed = null)
        {
            Context = context;
            Save = save;
            Mod = mod ?? new ModConfig();
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

            UserDotIndex = MapPositionToSlotIndex(save.position);
            InitFormations();

            if (context.isManagerMatch)
            {
                UserOnPitch = false;
                ApplyManagerBaseTactic(context.managerTactic);
                ScheduleMoments(new[] { 24, 56, 78 });
                AddCommentary($"1' - KICKOFF! Manager {save.playerName} directs {(context.userIsHome ? context.HomeName : context.AwayName)} ({context.managerTactic})!");
            }
            else if (context.userInjured)
            {
                UserOnPitch = false;
                AddCommentary("0' - Watching from the stands while recovering from injury.");
            }
            else if (context.userIsStarter)
            {
                UserOnPitch = true;
                ScheduleMoments(context.isScoutingTrialMatch ? new[] { 14, 35, 58, 79 } : new[] { 18, 49, 77 });
                AddCommentary($"1' - KICKOFF! {save.playerName} starts for {(context.userIsHome ? context.HomeName : context.AwayName)}!");
            }
            else
            {
                UserOnPitch = false;
                ScheduleMoments(new[] { 68, 83 });
                AddCommentary($"1' - KICKOFF! {save.playerName} begins on the bench.");
            }
        }

        private void ApplyManagerBaseTactic(ManagerTactic tactic)
        {
            switch (tactic)
            {
                case ManagerTactic.Gegenpress: _managerAttackMod = 0.0045f; _managerDefenseMod = -0.0020f; break;
                case ManagerTactic.FastCounter: _managerAttackMod = 0.0025f; _managerDefenseMod = 0.0010f; break;
                case ManagerTactic.LowBlock: _managerAttackMod = -0.0020f; _managerDefenseMod = 0.0045f; break;
                default: _managerAttackMod = 0.0015f; _managerDefenseMod = 0.0015f; break;
            }
        }

        private void ScheduleMoments(int[] baseMins)
        {
            _keyMomentMinutes.Clear();
            int prev = 0;
            for (int i = 0; i < baseMins.Length; i++)
            {
                int jitter = _rng.Next(-3, 4);
                int m = Mathf.Clamp(baseMins[i] + jitter, Mathf.Max(7, prev + 4), 87);
                _keyMomentMinutes.Enqueue(m);
                prev = m;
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
            _homeBase[0] = new Vector2(0.06f, 0.50f);
            _homeBase[1] = new Vector2(0.22f, 0.84f);
            _homeBase[2] = new Vector2(0.20f, 0.62f);
            _homeBase[3] = new Vector2(0.20f, 0.38f);
            _homeBase[4] = new Vector2(0.22f, 0.16f);
            _homeBase[5] = new Vector2(0.36f, 0.50f);
            _homeBase[6] = new Vector2(0.44f, 0.72f);
            _homeBase[7] = new Vector2(0.46f, 0.28f);
            _homeBase[8] = new Vector2(0.66f, 0.80f);
            _homeBase[9] = new Vector2(0.70f, 0.50f);
            _homeBase[10] = new Vector2(0.66f, 0.20f);

            for (int i = 0; i < 11; i++)
            {
                _awayBase[i] = new Vector2(1f - _homeBase[i].x, 1f - _homeBase[i].y);
                HomePositions[i] = _homeBase[i];
                AwayPositions[i] = _awayBase[i];
            }
            BallPosition = new Vector2(0.5f, 0.5f);
            PrevBallPosition = BallPosition;
            _ballTarget = BallPosition;
        }

        public void Tick(float realDeltaSeconds, float speedMultiplier)
        {
            if (BannerTimer > 0f) BannerTimer = Mathf.Max(0f, BannerTimer - realDeltaSeconds);
            if (GoalFlashTimer > 0f) GoalFlashTimer = Mathf.Max(0f, GoalFlashTimer - realDeltaSeconds);
            if (IsFinished || ActiveKeyMoment != null) return;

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
            PrevBallPosition = Vector2.Lerp(PrevBallPosition, BallPosition, Mathf.Clamp01(dt * 8f));

            _aiPulseTimer -= dt;
            if (_aiPulseTimer <= 0f)
            {
                _aiPulseTimer = 0.60f;
                if (_rng.NextDouble() < 0.35) PossessionIsHome = !PossessionIsHome;
                float targetX = PossessionIsHome
                    ? Mathf.Clamp(BallPosition.x + (float)(_rng.NextDouble() * 0.26 - 0.06), 0.14f, 0.90f)
                    : Mathf.Clamp(BallPosition.x - (float)(_rng.NextDouble() * 0.26 - 0.06), 0.10f, 0.86f);
                float targetY = Mathf.Clamp(0.15f + (float)_rng.NextDouble() * 0.70f, 0.10f, 0.90f);
                _ballTarget = new Vector2(targetX, targetY);
            }

            BallPosition = Vector2.Lerp(BallPosition, _ballTarget, Mathf.Clamp01(dt * 3.6f));

            float shiftX = (BallPosition.x - 0.5f) * 0.34f;
            float shiftY = (BallPosition.y - 0.5f) * 0.16f;

            for (int i = 0; i < 11; i++)
            {
                float hScale = i == 0 ? 0.12f : 1f;
                Vector2 hGoal = new Vector2(
                    Mathf.Clamp(_homeBase[i].x + shiftX * hScale + (PossessionIsHome ? 0.04f * hScale : -0.04f * hScale), 0.04f, 0.94f),
                    Mathf.Clamp(_homeBase[i].y + shiftY * hScale, 0.06f, 0.94f));
                HomePositions[i] = Vector2.Lerp(HomePositions[i], hGoal, Mathf.Clamp01(dt * 2.6f));

                Vector2 aGoal = new Vector2(
                    Mathf.Clamp(_awayBase[i].x + shiftX * hScale + (PossessionIsHome ? 0.04f * hScale : -0.04f * hScale), 0.06f, 0.96f),
                    Mathf.Clamp(_awayBase[i].y + shiftY * hScale, 0.06f, 0.94f));
                AwayPositions[i] = Vector2.Lerp(AwayPositions[i], aGoal, Mathf.Clamp01(dt * 2.6f));
            }
        }

        private void ProcessMinute(int min)
        {
            if (!Context.isManagerMatch && min == 60 && !UserOnPitch && !Context.userInjured)
            {
                UserOnPitch = true;
                AddCommentary($"60' - SUBSTITUTION! {Save.playerName} enters the pitch!");
                TriggerBanner("SUBBED ON!");
            }

            if ((Context.isManagerMatch || UserOnPitch) && _keyMomentMinutes.Count > 0 && min >= _keyMomentMinutes.Peek())
            {
                _keyMomentMinutes.Dequeue();
                ActiveKeyMoment = Context.isManagerMatch ? BuildManagerMoment(min) : BuildPlayerKeyMoment(min);
                if (!Context.isManagerMatch)
                {
                    Vector2 userPos = Context.userIsHome ? HomePositions[UserDotIndex] : AwayPositions[UserDotIndex];
                    BallPosition = userPos;
                    _ballTarget = userPos;
                    PossessionIsHome = Context.userIsHome;
                }
                return;
            }

            int diff = (Context.homeRating + 2) - Context.awayRating;
            double homeChance = Mathf.Clamp(0.0105f + diff * 0.00045f, 0.003f, 0.024f);
            double awayChance = Mathf.Clamp(0.0090f - diff * 0.00040f, 0.003f, 0.021f);

            if (Context.isManagerMatch)
            {
                if (Context.userIsHome)
                {
                    homeChance = Math.Max(0.003, homeChance + _managerAttackMod);
                    awayChance = Math.Max(0.002, awayChance - _managerDefenseMod);
                }
                else
                {
                    awayChance = Math.Max(0.003, awayChance + _managerAttackMod);
                    homeChance = Math.Max(0.002, homeChance - _managerDefenseMod);
                }
            }

            double roll = _rng.NextDouble();
            if (roll < homeChance)
            {
                HomeGoals++;
                BallPosition = new Vector2(0.97f, 0.50f);
                _ballTarget = BallPosition;
                GoalFlashTimer = 0.85f;
                AddCommentary($"{min}' - GOAL! {Context.HomeShort} score ({HomeGoals}-{AwayGoals})!");
                TriggerBanner($"{Context.HomeShort} GOAL!");
            }
            else if (roll < homeChance + awayChance)
            {
                AwayGoals++;
                BallPosition = new Vector2(0.03f, 0.50f);
                _ballTarget = BallPosition;
                GoalFlashTimer = 0.85f;
                AddCommentary($"{min}' - GOAL! {Context.AwayShort} find the net ({HomeGoals}-{AwayGoals})!");
                TriggerBanner($"{Context.AwayShort} GOAL!");
            }
        }

        private MatchKeyMoment BuildManagerMoment(int minute)
        {
            float modBoost = Mod.boostKeyMomentOdds ? 0.16f : 0f;
            int myG = Context.userIsHome ? HomeGoals : AwayGoals;
            int oppG = Context.userIsHome ? AwayGoals : HomeGoals;

            MatchKeyMoment m = new MatchKeyMoment
            {
                minute = minute,
                momentType = MatchMomentType.ManagerTouchline,
                headline = $"{minute}' • TOUCHLINE TACTICAL CALL!",
                narrative = myG < oppG
                    ? $"Trailing {myG}-{oppG}! Your players look to the bench for tactical orders."
                    : (myG > oppG ? $"Leading {myG}-{oppG}! Decide how to control the tempo." : $"Deadlocked {myG}-{oppG}! One smart call could swing the match.")
            };

            m.options.Add(new MatchChoiceOption
            {
                label = "Overload Attack",
                description = "Push fullbacks high for an immediate scoring chance",
                successChance = Mathf.Clamp(0.56f + modBoost, 0.25f, 0.90f),
                isShot = true,
                tacticalShift = 1
            });
            m.options.Add(new MatchChoiceOption
            {
                label = "Impact Super-Sub",
                description = "Unleash fresh winger to spark a breakthrough",
                successChance = Mathf.Clamp(0.64f + modBoost, 0.30f, 0.92f),
                isAssistPlay = true,
                tacticalShift = 2
            });
            m.options.Add(new MatchChoiceOption
            {
                label = "Compact Mid-Block",
                description = "Lock down spaces & frustrate opposition attacks",
                successChance = Mathf.Clamp(0.72f + modBoost, 0.35f, 0.94f),
                isDefense = true,
                tacticalShift = -1
            });
            return m;
        }

        private MatchKeyMoment BuildPlayerKeyMoment(int minute)
        {
            PlayerStats st = Save.stats;
            int oppRating = Context.userIsHome ? Context.awayRating : Context.homeRating;
            float staminaFactor = Mod.unlimitedStamina ? 1f : Mathf.Lerp(0.84f, 1.04f, Save.stamina / 100f);
            float bonusOdds = (Mod.boostKeyMomentOdds ? 0.18f : 0f) + Context.gearOddsBonus;

            bool isDefensivePos = Save.position == PlayerPosition.CB || Save.position == PlayerPosition.LB ||
                                  Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM ||
                                  Save.position == PlayerPosition.GK;

            // Dominant Maverick grants subtle finishing confidence
            float maverickBonus = (Save.personality != null && Save.personality.GetDominant() == PersonalityType.Maverick)
                ? Save.personality.GetDominantLevel() * 0.02f
                : 0f;

            bool isBigMoment = Context.isRivalryMatch || Context.isWorldCupMatch || minute >= 70 ||
                               (Context.fixture != null && Context.fixture.competition != CompetitionType.League);

            float GetPsBonus(PlayStyleId ps, float baseAdd, float plusAdd, out string tag)
            {
                tag = "";
                if (Context.activePlusPlayStyles != null && Context.activePlusPlayStyles.Contains(ps))
                {
                    tag = GetPlayStyleShortTag(ps, true);
                    return plusAdd;
                }
                if (Context.activeBasePlayStyles != null && Context.activeBasePlayStyles.Contains(ps))
                {
                    tag = GetPlayStyleShortTag(ps, false);
                    return baseAdd;
                }
                return 0f;
            }

            string clutchTag = "";
            float clutchBonus = isBigMoment ? GetPsBonus(PlayStyleId.BigGameClutch, 0.08f, 0.15f, out clutchTag) : 0f;

            MatchMomentType type;
            double r = _rng.NextDouble();
            if (Save.position == PlayerPosition.GK)
            {
                type = r < 0.78 ? MatchMomentType.DefensiveDuel : MatchMomentType.ThroughPass;
            }
            else if (isDefensivePos)
            {
                if (r < 0.50) type = MatchMomentType.DefensiveDuel;
                else if (r < 0.64) type = MatchMomentType.ShotOnGoal;
                else if (r < 0.82) type = MatchMomentType.ThroughPass;
                else if (r < 0.94) type = MatchMomentType.DribbleRun;
                else type = MatchMomentType.FreeKick;
            }
            else
            {
                if (r < 0.42) type = MatchMomentType.ShotOnGoal;
                else if (r < 0.68) type = MatchMomentType.ThroughPass;
                else if (r < 0.88) type = MatchMomentType.DribbleRun;
                else type = MatchMomentType.FreeKick;
            }

            MatchKeyMoment m = new MatchKeyMoment { minute = minute, momentType = type };

            float CalcOdds(float statVal, float baseProb, float offset, float psBonus)
            {
                float delta = (statVal - oppRating) * 0.011f;
                return Mathf.Clamp((baseProb + delta + offset) * staminaFactor + bonusOdds + psBonus + clutchBonus, 0.18f, 0.96f);
            }

            string CombineTag(string psTag)
            {
                if (!string.IsNullOrEmpty(psTag) && !string.IsNullOrEmpty(clutchTag)) return $"{psTag} • {clutchTag}";
                return !string.IsNullOrEmpty(psTag) ? psTag : clutchTag;
            }

            string TagSuffix(string tag) => string.IsNullOrEmpty(tag) ? "" : $" [{tag}]";

            switch (type)
            {
                case MatchMomentType.ShotOnGoal:
                {
                    float finB = GetPsBonus(PlayStyleId.FinesseShot, 0.07f, 0.14f, out string finTag);
                    float pasB = GetPsBonus(PlayStyleId.IncisivePass, 0.06f, 0.12f, out string pasTag);
                    string tFin = CombineTag(finTag);
                    string tPas = CombineTag(pasTag);
                    m.headline = $"{minute}' • CHANCE IN THE BOX!";
                    m.narrative = "Space opens up 14 yards out with the keeper narrowing the angle. What's your move?";
                    m.options.Add(new MatchChoiceOption { label = "Power Drive", description = $"Blast near post (Shooting){TagSuffix(clutchTag)}", successChance = CalcOdds(st.shooting.level, 0.52f, maverickBonus, 0f), isShot = true, playStyleTag = clutchTag, personalityLean = PersonalityType.Maverick });
                    m.options.Add(new MatchChoiceOption { label = "Finesse Top-Bin", description = $"Curled wonder-strike (Shooting + Dribbling){TagSuffix(tFin)}", successChance = CalcOdds((st.shooting.level + st.dribbling.level) * 0.5f, 0.50f, -0.02f + maverickBonus, finB), isShot = true, isSpectacular = true, playStyleTag = tFin, personalityLean = PersonalityType.Maverick });
                    m.options.Add(new MatchChoiceOption { label = "Square Cut-Back", description = $"Set up teammate tap-in (Passing){TagSuffix(tPas)}", successChance = CalcOdds(st.passing.level, 0.64f, 0.02f, pasB), isAssistPlay = true, playStyleTag = tPas, personalityLean = PersonalityType.Heartbeat });
                    break;
                }

                case MatchMomentType.ThroughPass:
                {
                    float pasB = GetPsBonus(PlayStyleId.IncisivePass, 0.07f, 0.14f, out string pasTag);
                    float finB = GetPsBonus(PlayStyleId.FinesseShot, 0.06f, 0.12f, out string finTag);
                    float spdB = GetPsBonus(PlayStyleId.QuickStep, 0.07f, 0.14f, out string spdTag);
                    string tPas = CombineTag(pasTag);
                    string tFin = CombineTag(finTag);
                    string tSpd = CombineTag(spdTag);
                    m.headline = $"{minute}' • COUNTER-ATTACK BREAK!";
                    m.narrative = "Your winger sprints behind the backline while a defender closes you down.";
                    m.options.Add(new MatchChoiceOption { label = "Killer Through Ball", description = $"Split the defense for an assist (Passing){TagSuffix(tPas)}", successChance = CalcOdds(st.passing.level, 0.58f, 0f, pasB), isAssistPlay = true, playStyleTag = tPas, personalityLean = PersonalityType.Virtuoso });
                    m.options.Add(new MatchChoiceOption { label = "Cut Inside & Rifle", description = $"Solo strike from 20 yards (Dribbling + Shooting){TagSuffix(tFin)}", successChance = CalcOdds((st.dribbling.level + st.shooting.level) * 0.5f, 0.46f, -0.02f + maverickBonus, finB), isShot = true, isSpectacular = true, playStyleTag = tFin, personalityLean = PersonalityType.Maverick });
                    m.options.Add(new MatchChoiceOption { label = "Turbo Burst", description = $"Outpace marker to create chance (Pace){TagSuffix(tSpd)}", successChance = CalcOdds(st.pace.level, 0.66f, 0.04f, spdB), isAssistPlay = true, playStyleTag = tSpd, personalityLean = PersonalityType.Virtuoso });
                    break;
                }

                case MatchMomentType.DribbleRun:
                {
                    float spdB = GetPsBonus(PlayStyleId.QuickStep, 0.07f, 0.14f, out string spdTag);
                    float pasB = GetPsBonus(PlayStyleId.IncisivePass, 0.06f, 0.12f, out string pasTag);
                    string tSpd = CombineTag(spdTag);
                    string tPas = CombineTag(pasTag);
                    m.headline = $"{minute}' • 1v1 ON THE WING!";
                    m.narrative = "You isolate the fullback near the penalty area. The stadium roars!";
                    m.options.Add(new MatchChoiceOption { label = "Skill Feint & Shoot", description = $"Beat defender & finish (Dribbling + Shooting){TagSuffix(tSpd)}", successChance = CalcOdds(st.dribbling.level * 0.6f + st.shooting.level * 0.4f, 0.50f, maverickBonus, spdB), isShot = true, playStyleTag = tSpd, personalityLean = PersonalityType.Maverick });
                    m.options.Add(new MatchChoiceOption { label = "Whipped Cross", description = $"Curve into six-yard box (Passing){TagSuffix(tPas)}", successChance = CalcOdds(st.passing.level, 0.60f, 0f, pasB), isAssistPlay = true, playStyleTag = tPas, personalityLean = PersonalityType.Virtuoso });
                    m.options.Add(new MatchChoiceOption { label = "Sprint to Byline", description = $"Burn marker for tap-in assist (Pace){TagSuffix(tSpd)}", successChance = CalcOdds(st.pace.level, 0.65f, 0.02f, spdB), isAssistPlay = true, playStyleTag = tSpd, personalityLean = PersonalityType.Heartbeat });
                    break;
                }

                case MatchMomentType.FreeKick:
                {
                    float fkB = GetPsBonus(PlayStyleId.DeadBall, 0.09f, 0.16f, out string fkTag);
                    string tFk = CombineTag(fkTag);
                    m.headline = $"{minute}' • DIRECT FREE KICK!";
                    m.narrative = "22 yards out, dead center. The wall jumps as you step up.";
                    m.options.Add(new MatchChoiceOption { label = "Top-Corner Curl", description = $"Puskas-worthy free kick (Shooting){TagSuffix(tFk)}", successChance = CalcOdds(st.shooting.level, 0.45f, maverickBonus, fkB), isShot = true, isSpectacular = true, playStyleTag = tFk, personalityLean = PersonalityType.Maverick });
                    m.options.Add(new MatchChoiceOption { label = "Lofted Delivery", description = $"Float to back post header (Passing){TagSuffix(tFk)}", successChance = CalcOdds(st.passing.level, 0.58f, 0f, fkB * 0.85f), isAssistPlay = true, playStyleTag = tFk, personalityLean = PersonalityType.Virtuoso });
                    m.options.Add(new MatchChoiceOption { label = "Knuckleball Strike", description = $"Dipping power shot (Shooting + Physical){TagSuffix(tFk)}", successChance = CalcOdds((st.shooting.level + st.physical.level) * 0.5f, 0.48f, maverickBonus, fkB), isShot = true, isSpectacular = true, playStyleTag = tFk, personalityLean = PersonalityType.Maverick });
                    break;
                }

                case MatchMomentType.DefensiveDuel:
                {
                    float defB = GetPsBonus(PlayStyleId.SlideTackle, 0.08f, 0.15f, out string defTag);
                    string tDef = CombineTag(defTag);
                    bool isGk = Save.position == PlayerPosition.GK;
                    m.headline = isGk ? $"{minute}' • 1v1 GOALKEEPER SAVE!" : $"{minute}' • CRUCIAL DEFENSIVE DUEL!";
                    m.narrative = isGk
                        ? "The opposition striker breaks through one-on-one in the box! Make the decisive stop!"
                        : "The opposition striker bears down on goal! One stop could save the match.";
                    m.options.Add(new MatchChoiceOption { label = isGk ? "Reflex Diving Save" : "Timed Slide Tackle", description = isGk ? $"Full-stretch tip around the post (Defending){TagSuffix(tDef)}" : $"Win the ball cleanly (Defending){TagSuffix(tDef)}", successChance = CalcOdds(st.defending.level, 0.64f, 0.03f, defB), isDefense = true, playStyleTag = tDef, personalityLean = PersonalityType.Heartbeat });
                    m.options.Add(new MatchChoiceOption { label = isGk ? "Rush & Smother Ball" : "Shoulder Charge", description = isGk ? $"Narrow the angle & block shot (Physical){TagSuffix(clutchTag)}" : $"Muscle striker off the ball (Physical){TagSuffix(clutchTag)}", successChance = CalcOdds(st.physical.level, 0.62f, 0.02f, 0f), isDefense = true, playStyleTag = clutchTag, personalityLean = PersonalityType.Heartbeat });
                    m.options.Add(new MatchChoiceOption { label = isGk ? "Catch & Long Counter Throw" : "Intercept & Counter", description = isGk ? $"Claim ball & launch instant break (Defending + Passing){TagSuffix(tDef)}" : $"Read pass & spark counter (Defending + Passing){TagSuffix(tDef)}", successChance = CalcOdds((st.defending.level + st.passing.level) * 0.5f, 0.56f, 0f, defB), isDefense = true, isAssistPlay = true, playStyleTag = tDef, personalityLean = PersonalityType.Virtuoso });
                    break;
                }
            }
            return m;
        }

        private static string GetPlayStyleShortTag(PlayStyleId id, bool isPlus)
        {
            string s;
            switch (id)
            {
                case PlayStyleId.FinesseShot: s = "FINESSE"; break;
                case PlayStyleId.DeadBall: s = "DEAD-BALL"; break;
                case PlayStyleId.IncisivePass: s = "INCISIVE"; break;
                case PlayStyleId.QuickStep: s = "QUICK STEP"; break;
                case PlayStyleId.SlideTackle: s = "ANTICIPATE"; break;
                default: s = "CLUTCH"; break;
            }
            return isPlus ? s + "+" : s;
        }

        public string ResolveKeyMoment(int optionIndex)
        {
            if (ActiveKeyMoment == null) return "";
            int idx = Mathf.Clamp(optionIndex, 0, ActiveKeyMoment.options.Count - 1);
            MatchChoiceOption opt = ActiveKeyMoment.options[idx];
            int min = ActiveKeyMoment.minute;
            bool success = _rng.NextDouble() < opt.successChance;
            string msg;

            if (Context.isManagerMatch)
            {
                if (opt.tacticalShift == 1) _managerAttackMod += 0.0045f;
                else if (opt.tacticalShift == -1) _managerDefenseMod += 0.0045f;
                else if (opt.tacticalShift == 2) { _managerAttackMod += 0.003f; _managerDefenseMod += 0.002f; }

                if (success && (opt.isShot || opt.isAssistPlay))
                {
                    IncrementUserTeamScore();
                    GoalFlashTimer = 0.9f;
                    msg = $"{min}' - TACTICAL MASTERCLASS! {opt.label} pays off with an immediate GOAL! ({HomeGoals}-{AwayGoals})";
                    TriggerBanner("TACTICAL GOAL!!");
                }
                else if (success && opt.isDefense)
                {
                    msg = $"{min}' - SOLID SHAPE! {opt.label} neutralizes the opponent's attack completely.";
                    TriggerBanner("LOCKED DOWN!");
                }
                else
                {
                    msg = $"{min}' - {opt.label} applied — the players fight hard to execute the tactical switch.";
                    TriggerBanner("TACTICS UPDATED");
                }

                AddCommentary(msg);
                ActiveKeyMoment = null;
                if (CurrentMinute >= 90f) FinishMatch();
                return msg;
            }

            // Track Personality points based on player's tactical decision
            int pPts = success ? 12 : 4;
            if (opt.personalityLean == PersonalityType.Maverick) MaverickEarned += pPts;
            else if (opt.personalityLean == PersonalityType.Virtuoso) VirtuosoEarned += pPts;
            else HeartbeatEarned += pPts;

            string psCallout = !string.IsNullOrEmpty(opt.playStyleTag) ? $" [{opt.playStyleTag}]" : "";

            if (opt.isDefense)
            {
                if (success)
                {
                    UserRating = Mathf.Clamp(UserRating + 0.75f, 5.0f, 10.0f);
                    if (opt.isAssistPlay && _rng.NextDouble() < 0.45)
                    {
                        UserAssists++;
                        IncrementUserTeamScore();
                        GoalFlashTimer = 0.9f;
                        msg = $"{min}' - BRILLIANT INTERCEPTION!{psCallout} {Save.playerName} launches a counter for a GOAL! ({HomeGoals}-{AwayGoals})";
                        TriggerBanner("COUNTER ASSIST!");
                    }
                    else
                    {
                        msg = $"{min}' - MASSIVE STOP!{psCallout} {Save.playerName} shuts down the attack cleanly!";
                        TriggerBanner("CLUTCH STOP!");
                    }
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.35f, 5.0f, 10.0f);
                    if (_rng.NextDouble() < 0.42)
                    {
                        IncrementOpponentScore();
                        GoalFlashTimer = 0.8f;
                        msg = $"{min}' - Beaten in the duel and the opponents score! ({HomeGoals}-{AwayGoals})";
                        TriggerBanner("CONCEDED!");
                    }
                    else
                    {
                        msg = $"{min}' - Close call! Keeper bails out the defense.";
                        TriggerBanner("KEEPER SAVES!");
                    }
                }
            }
            else if (opt.isShot)
            {
                if (success)
                {
                    UserGoals++;
                    if (opt.isSpectacular) SpectacularGoals++;
                    IncrementUserTeamScore();
                    UserRating = Mathf.Clamp(UserRating + (opt.isSpectacular ? 1.15f : 1.0f), 5.0f, 10.0f);
                    BallPosition = Context.userIsHome ? new Vector2(0.97f, 0.5f) : new Vector2(0.03f, 0.5f);
                    _ballTarget = BallPosition;
                    GoalFlashTimer = 1.0f;
                    msg = opt.isSpectacular
                        ? $"{min}' - WORLDIE!!{psCallout} {Save.playerName} unleashes an unstoppable {opt.label}! ({HomeGoals}-{AwayGoals})"
                        : $"{min}' - GOAL!!{psCallout} {Save.playerName} buries the {opt.label}! ({HomeGoals}-{AwayGoals})";
                    TriggerBanner(opt.isSpectacular ? "WONDER GOAL!!" : "GOAL!!");
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.15f, 5.0f, 10.0f);
                    msg = $"{min}' - Saved! {Save.playerName}'s {opt.label} is tipped wide.";
                    TriggerBanner("SAVED!");
                }
            }
            else
            {
                if (success)
                {
                    int myTeamRtg = Context.userIsHome ? Context.homeRating : Context.awayRating;
                    float finishProb = Mathf.Clamp(0.38f + (myTeamRtg - 65) * 0.0065f, 0.32f, 0.56f);
                    if (_rng.NextDouble() < finishProb)
                    {
                        UserAssists++;
                        IncrementUserTeamScore();
                        UserRating = Mathf.Clamp(UserRating + 0.85f, 5.0f, 10.0f);
                        BallPosition = Context.userIsHome ? new Vector2(0.95f, 0.5f) : new Vector2(0.05f, 0.5f);
                        _ballTarget = BallPosition;
                        GoalFlashTimer = 0.9f;
                        msg = $"{min}' - ASSIST!!{psCallout} {Save.playerName}'s {opt.label} creates a clinical GOAL! ({HomeGoals}-{AwayGoals})";
                        TriggerBanner("ASSIST!!");
                    }
                    else
                    {
                        UserRating = Mathf.Clamp(UserRating + 0.42f, 5.0f, 10.0f);
                        BallPosition = Context.userIsHome ? new Vector2(0.91f, 0.46f) : new Vector2(0.09f, 0.54f);
                        _ballTarget = BallPosition;
                        msg = $"{min}' - KEY PASS!{psCallout} {Save.playerName}'s {opt.label} carves open the defense, but the striker's shot is parried!";
                        TriggerBanner("KEY PASS!");
                    }
                }
                else
                {
                    UserRating = Mathf.Clamp(UserRating - 0.1f, 5.0f, 10.0f);
                    msg = $"{min}' - Intercepted! Defense reads {Save.playerName}'s {opt.label}.";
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
                    float bestScore = -1f;
                    bool isFwd = Save != null && (Save.position == PlayerPosition.ST || Save.position == PlayerPosition.LW || Save.position == PlayerPosition.RW);
                    bool isMid = Save != null && (Save.position == PlayerPosition.CAM || Save.position == PlayerPosition.CM);
                    for (int i = 0; i < ActiveKeyMoment.options.Count; i++)
                    {
                        MatchChoiceOption opt = ActiveKeyMoment.options[i];
                        float roleBias = (isFwd && opt.isShot) ? 0.24f : ((isMid && opt.isAssistPlay) ? 0.06f : 0f);
                        float jitter = (float)(_rng.NextDouble() * 0.14);
                        float score = opt.successChance + roleBias + jitter;
                        if (score > bestScore)
                        {
                            bestScore = score;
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

            bool userWon = (Context.userIsHome && HomeGoals > AwayGoals) || (!Context.userIsHome && AwayGoals > HomeGoals);
            if (UserOnPitch)
            {
                if (userWon) UserRating = Mathf.Clamp(UserRating + 0.35f, 5.0f, 10.0f);
                UserRating = Mathf.Round(UserRating * 10f) / 10f;
            }

            AddCommentary($"90' - FULL TIME! {Context.HomeShort} {HomeGoals} - {AwayGoals} {Context.AwayShort}");
            TriggerBanner("FULL TIME");
        }

        public MatchOutcome BuildOutcome()
        {
            bool userPlayed = !Context.isManagerMatch && UserOnPitch && !Context.userInjured;
            bool userWon = (Context.userIsHome && HomeGoals > AwayGoals) || (!Context.userIsHome && AwayGoals > HomeGoals);
            bool motm = userPlayed && UserRating >= 8.0f && (userWon || UserGoals >= 2 || UserRating >= 8.6f);

            float staminaCost = !userPlayed ? 0f : (Context.userIsStarter ? 24f : 12f);
            bool injuredInMatch = userPlayed && !Mod.noInjuries && Save.stamina < 30f && _rng.NextDouble() < 0.11;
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
                spectacularGoals = SpectacularGoals,
                userRating = userPlayed ? UserRating : 0f,
                userMotm = motm,
                staminaSpent = staminaCost,
                xpEarned = userPlayed ? Mathf.Max(15f, xp) : 0f,
                userInjuredInMatch = injuredInMatch,
                injuryWeeks = injWeeks,
                isScoutingTrialMatch = Context.isScoutingTrialMatch,
                isWorldCupMatch = Context.isWorldCupMatch,
                isInternationalMatch = Context.isInternationalMatch,
                isManagerMatch = Context.isManagerMatch,
                isRivalryMatch = Context.isRivalryMatch,
                maverickEarned = MaverickEarned,
                virtuosoEarned = VirtuosoEarned,
                heartbeatEarned = HeartbeatEarned + (userWon && userPlayed ? 8 : 0)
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
