using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.Editor
{
    public static class PitchLegendTests
    {
        [MenuItem("PitchLegend/Run Headless Simulation Tests")]
        public static void RunHeadlessVerification()
        {
            int passed = 0;

            void Assert(bool cond, string msg)
            {
                if (!cond) throw new Exception($"[TEST FAILED] {msg}");
                passed++;
                Debug.Log($"[TEST PASS] {msg}");
            }

            // 1. World & Mod Config load
            WorldConfig world = ConfigAndSaveService.LoadWorldConfig(true);
            Assert(world != null && world.clubs.Count == 30 && world.divisions.Count == 3, "WorldConfig loads 30 clubs across 3 divisions");

            ModConfig mod = new ModConfig
            {
                xpMultiplier = 4.0f,
                salaryMultiplier = 3.0f,
                unlimitedStamina = true,
                noInjuries = true,
                alwaysStarter = true,
                easyTransferOffers = true,
                boostKeyMomentOdds = true
            };
            ConfigAndSaveService.SaveModConfig(mod);
            ModConfig reloadedMod = ConfigAndSaveService.LoadModConfig();
            Assert(Mathf.Approximately(reloadedMod.xpMultiplier, 4.0f) && reloadedMod.unlimitedStamina, "ModConfig JSON save/load round-trip");

            // 2. Career creation + save/reload slot round-trip
            CareerEngine engine = new CareerEngine(world, reloadedMod, null, seed: 2026);
            CareerSaveData save = engine.CreateNewCareer(3, "Raka Saputra", "Indonesia", PlayerPosition.ST, PlayerArchetype.Finisher);
            Assert(save.age == 16 && engine.GetUserDivisionTier() == 3 && save.fixtures.Count == 270, "New career initializes age 16 in Div 3 with 270 league fixtures (3 divs x 90)");

            ConfigAndSaveService.SaveCareer(save);
            CareerSaveData loadedSave = ConfigAndSaveService.LoadCareer(3);
            Assert(loadedSave != null && loadedSave.playerName == "Raka Saputra" && loadedSave.GetOverall() == save.GetOverall(), "CareerSaveData JSON save/load round-trip");

            // 3. Training with ModConfig (Unlimited stamina + 4x XP)
            engine = new CareerEngine(world, reloadedMod, loadedSave, seed: 2026);
            int shootBefore = engine.Save.stats.shooting.level;
            engine.PerformTraining(TrainingType.Shooting);
            engine.PerformTraining(TrainingType.Shooting);
            Assert(engine.Save.trainingSessionsLeftThisWeek == 0 && engine.Save.stamina >= 99.9f, "Training consumes weekly sessions while Unlimited Stamina preserves 100% stamina");
            Assert(engine.Save.stats.shooting.level > shootBefore, $"4x XP training levels up Shooting ({shootBefore} -> {engine.Save.stats.shooting.level})");

            // 4. Live Match Simulator + Interactive Key Moment + FastSim
            MatchContext ctx = engine.PrepareCurrentWeekMatch();
            Assert(ctx != null && ctx.userIsStarter, "Week 1 match context prepared with AlwaysStarter mod");
            MatchSimulator sim = new MatchSimulator(ctx, engine.Save, reloadedMod, seed: 42);
            int guard = 0;
            while (sim.ActiveKeyMoment == null && !sim.IsFinished && guard < 200)
            {
                sim.Tick(0.25f, 2f);
                guard++;
            }
            Assert(sim.ActiveKeyMoment != null && sim.ActiveKeyMoment.options.Count == 3, "Live 2D MatchSimulator triggers interactive 3-choice Key Moment");
            sim.ResolveKeyMoment(0);
            MatchOutcome m1Outcome = sim.FastSimRemaining();
            Assert(sim.IsFinished && m1Outcome.userPlayed && m1Outcome.userRating >= 5.0f, $"Match finishes cleanly ({m1Outcome.homeGoals}-{m1Outcome.awayGoals}, rating {m1Outcome.userRating:0.0})");
            engine.CompleteMatchAndAdvanceWeek(m1Outcome);
            Assert(engine.Save.currentWeek == 2 && engine.Save.currentSeasonStats.appearances == 1, "Match resolution updates appearances and advances to Week 2");

            // 5. Simulate remainder of Season 1 through Season End + Promotion/Relegation
            int weekGuard = 0;
            while (!engine.Save.seasonEndedWaitingSummary && weekGuard < 25)
            {
                if (engine.Save.trainingSessionsLeftThisWeek > 0)
                    engine.PerformTraining(TrainingType.Shooting);

                MatchContext mc = engine.PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    MatchSimulator ms = new MatchSimulator(mc, engine.Save, reloadedMod, seed: 100 + weekGuard);
                    engine.CompleteMatchAndAdvanceWeek(ms.FastSimRemaining());
                }
                else
                {
                    engine.AdvanceWeekWithoutMatch();
                }
                weekGuard++;
            }
            Assert(engine.Save.seasonEndedWaitingSummary && engine.Save.seasonHistory.Count == 1, "Full Season 1 completes with Continental Cup, promotion/relegation, and history archive");
            Assert(engine.Save.continentalCup.finalPlayed && !string.IsNullOrEmpty(engine.Save.continentalCup.championClubId), "Continental Champions Cup crowns a champion");

            // Verify 10 clubs per division remain balanced after promotion/relegation
            int c1 = 0, c2 = 0, c3 = 0;
            for (int i = 0; i < engine.Save.clubStates.Count; i++)
            {
                if (engine.Save.clubStates[i].divisionTier == 1) c1++;
                else if (engine.Save.clubStates[i].divisionTier == 2) c2++;
                else if (engine.Save.clubStates[i].divisionTier == 3) c3++;
            }
            Assert(c1 == 10 && c2 == 10 && c3 == 10, $"Pyramid stays balanced (10/10/10) after promotion/relegation ({c1}/{c2}/{c3})");

            // 6. Start Season 2 + Transfer + Retirement
            engine.StartNextSeason();
            Assert(engine.Save.seasonNumber == 2 && engine.Save.age == 17 && engine.Save.currentWeek == 1, "Season 2 rollover increments season & age cleanly");

            if (engine.Save.transferOffers.Count > 0)
            {
                string targetClub = engine.Save.transferOffers[0].clubId;
                engine.AcceptTransferOffer(engine.Save.transferOffers[0].id);
                Assert(engine.Save.contract.clubId == targetClub, "Transfer offer acceptance updates player club contract");
            }

            engine.RetireCareer();
            Assert(engine.Save.isRetired, "Voluntary retirement marks career retired cleanly");

            // Cleanup test slot 3 & restore default mod config
            ConfigAndSaveService.DeleteCareer(3);
            ConfigAndSaveService.SaveModConfig(new ModConfig());

            Debug.Log($"[PitchLegendTests] ALL {passed} HEADLESS SIMULATION ASSERTIONS PASSED!");
        }
    }
}
