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
        [MenuItem("PitchLegend/Run Headless Simulation Tests (v2.0)")]
        public static void RunHeadlessVerification()
        {
            int passed = 0;

            void Assert(bool cond, string msg)
            {
                if (!cond) throw new Exception($"[TEST FAILED] {msg}");
                passed++;
                Debug.Log($"[TEST PASS] {msg}");
            }

            // 1. Verify all 10 custom art sprites are imported cleanly in Resources/Art
            string[] artKeys =
            {
                "bg_stadium_hero", "pitch_stadium_2d", "avatar_player", "manager_clipboard",
                "trophy_ballondor", "trophy_worldcup", "trophy_continental", "trophy_goldenboot",
                "shop_boots", "shop_villa"
            };
            int loadedSprites = 0;
            for (int i = 0; i < artKeys.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>($"Art/{artKeys[i]}");
                if (sp != null) loadedSprites++;
                else Debug.LogError($"[ART MISSING] Art/{artKeys[i]}");
            }
            Assert(loadedSprites == artKeys.Length, $"All {artKeys.Length} custom stylized football art Sprites loaded cleanly from Resources/Art");

            // 2. World & Mod Config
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
                boostKeyMomentOdds = true,
                freeShopItems = false,
                forceWorldCupThisSeason = true
            };
            ConfigAndSaveService.SaveModConfig(mod);
            ModConfig reloadedMod = ConfigAndSaveService.LoadModConfig();
            Assert(reloadedMod.forceWorldCupThisSeason && Mathf.Approximately(reloadedMod.xpMultiplier, 4.0f), "v2.0 ModConfig JSON save/load round-trip");

            // 3. New Career + Save/Reload + Economy/Shop/Agent/Sponsor Loop
            CareerEngine engine = new CareerEngine(world, reloadedMod, null, seed: 2026);
            CareerSaveData save = engine.CreateNewCareer(3, "Raka Saputra", "Indonesia", PlayerPosition.ST, PlayerArchetype.Finisher);
            Assert(save.age == 16 && engine.GetUserDivisionTier() == 3 && save.fixtures.Count >= 271, "New career initializes Div 3 league (270) + National FA Cup QF fixture");

            // Give test money to verify real money deductions & perks
            save.money = 600000;
            int paceBefore = save.stats.pace.level;
            string buyBoot = engine.BuyShopItem("gear_speed_boots");
            Assert(save.OwnsItem("gear_speed_boots") && save.money == 585000 && save.stats.pace.level == paceBefore + 2, $"Shop Gear purchase deducts $15k & grants +2 Pace ({buyBoot})");

            float spMultBefore = engine.GetSponsorPayoutMultiplier();
            engine.BuyShopItem("life_coupe");
            Assert(engine.GetSponsorPayoutMultiplier() > spMultBefore && save.fans >= 3250, "Shop Lifestyle purchase boosts Fans & Sponsor Payout multiplier");

            engine.BuyShopItem("coach_private_pitch");
            Assert(engine.GetWeeklyTrainingAllowance() == 3, "Private Training Ground unlocks 3rd weekly training session");

            string agentRes = engine.HireNextAgent();
            Assert(save.agentTier == 1, $"Hiring Tier 1 Football Agent works ({agentRes})");

            engine.RefreshSponsorOffers();
            string spRes = engine.SignSponsorDeal("sp_local");
            Assert(save.activeSponsor != null && save.activeSponsor.weeksRemaining == 12, $"Signing Sponsor Deal activates weekly pay & goal bonus ({spRes})");

            // Save & reload v2 state
            ConfigAndSaveService.SaveCareer(save);
            CareerSaveData loadedSave = ConfigAndSaveService.LoadCareer(3);
            Assert(loadedSave != null && loadedSave.OwnsItem("gear_speed_boots") && loadedSave.agentTier == 1, "v2.0 CareerSaveData JSON save/load preserves Shop items, Agent & Sponsor");

            // 4. Training & Live 2D Match + Key Moment
            engine = new CareerEngine(world, reloadedMod, loadedSave, seed: 2026);
            int shootBefore = engine.Save.stats.shooting.level;
            engine.PerformTraining(TrainingType.Shooting);
            Assert(engine.Save.stats.shooting.level > shootBefore, $"Training with 4x XP + Shop Coach levels up Shooting ({shootBefore} -> {engine.Save.stats.shooting.level})");

            MatchContext ctx = engine.PrepareCurrentWeekMatch();
            MatchSimulator sim = new MatchSimulator(ctx, engine.Save, reloadedMod, seed: 42);
            int guard = 0;
            while (sim.ActiveKeyMoment == null && !sim.IsFinished && guard < 200)
            {
                sim.Tick(0.25f, 2f);
                guard++;
            }
            Assert(sim.ActiveKeyMoment != null && sim.ActiveKeyMoment.options.Count == 3, "Live 2D MatchSimulator triggers interactive Key Moment");
            sim.ResolveKeyMoment(0);
            engine.CompleteMatchAndAdvanceWeek(sim.FastSimRemaining());

            // 5. Simulate full Season 1 including National FA Cup, Continental Cup, World Cup, Monthly POTM & Ballon d'Or Ceremony
            int stepGuard = 0;
            bool playedWorldCup = false;
            while (!engine.Save.seasonEndedWaitingSummary && stepGuard < 40)
            {
                MatchContext mc = engine.PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    if (mc.isWorldCupMatch) playedWorldCup = true;
                    MatchSimulator ms = new MatchSimulator(mc, engine.Save, reloadedMod, seed: 200 + stepGuard);
                    engine.CompleteMatchAndAdvanceWeek(ms.FastSimRemaining());
                }
                else
                {
                    engine.AdvanceWeekWithoutMatch();
                }
                stepGuard++;
            }
            Assert(playedWorldCup && engine.Save.international.caps >= 1, $"World Cup tournament triggered & played ({engine.Save.international.caps} caps, {engine.Save.international.goals}G)");
            Assert(engine.Save.seasonEndedWaitingSummary && engine.Save.lastBallonDorRanking.Count == 3, "Season 1 finishes with Ballon d'Or Top-3 Voting Ceremony");
            Assert(engine.Save.awards.Count >= 1, $"Realistic Club/Individual Awards awarded ({engine.Save.awards.Count} honors in Season 1)");

            // 6. Retire -> Manager Mode -> Tactics, Squad Training, Signing, Facilities, Club Ownership & Manager 2D Match
            engine.StartNextSeason();
            engine.RetireCareer();
            Assert(engine.Save.isRetired && engine.Save.manager.jobOffers.Count >= 1, $"Retirement generates {engine.Save.manager.jobOffers.Count} Manager Job Offers");

            string mgrClubId = engine.Save.manager.jobOffers[0].clubId;
            engine.StartManagerCareer(mgrClubId);
            Assert(engine.Save.manager.isActive && engine.Save.ActiveClubId == mgrClubId, "Transitioned into Manager Mode smoothly");

            engine.ManagerSetTactic(ManagerTactic.Gegenpress);
            engine.ManagerTrainSquad(ManagerTrainFocus.Attacking);
            Assert(engine.Save.manager.tactic == ManagerTactic.Gegenpress && engine.Save.manager.squadSessionsLeftThisWeek == 0, "Manager tactics & squad training execute cleanly");

            engine.Save.manager.clubBudget = 5000000;
            int teamRatingBefore = engine.Save.GetClubRating(mgrClubId);
            if (engine.Save.manager.transferMarket.Count > 0)
            {
                engine.ManagerSignPlayer(engine.Save.manager.transferMarket[0].id);
                Assert(engine.Save.GetClubRating(mgrClubId) > teamRatingBefore, "Manager signing player from transfer market boosts Club Rating");
            }

            engine.Save.money = 3000000;
            engine.BuyClubOwnership();
            Assert(engine.Save.manager.ownsClub, "Personal player wealth can buy majority Club Ownership!");

            MatchContext mgrCtx = engine.PrepareCurrentWeekMatch();
            Assert(mgrCtx != null && mgrCtx.isManagerMatch, "Manager Mode prepares live 2D touchline match");
            MatchSimulator mgrSim = new MatchSimulator(mgrCtx, engine.Save, reloadedMod, seed: 777);
            int mgGuard = 0;
            while (mgrSim.ActiveKeyMoment == null && !mgrSim.IsFinished && mgGuard < 200)
            {
                mgrSim.Tick(0.25f, 2f);
                mgGuard++;
            }
            Assert(mgrSim.ActiveKeyMoment != null && mgrSim.ActiveKeyMoment.momentType == MatchMomentType.ManagerTouchline, "Manager 2D Match triggers interactive Touchline Tactical Call");
            mgrSim.ResolveKeyMoment(0);
            engine.CompleteMatchAndAdvanceWeek(mgrSim.FastSimRemaining());
            Assert(engine.Save.manager.totalMatches == 1, "Manager match outcome updates managerial record cleanly");

            // Cleanup test slot 3 & restore default ModConfig
            ConfigAndSaveService.DeleteCareer(3);
            ConfigAndSaveService.SaveModConfig(new ModConfig());

            Debug.Log($"[PitchLegendTests] ALL {passed} v2.0 HEADLESS SIMULATION & ART ASSERTIONS PASSED!");
        }
    }
}
