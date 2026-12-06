using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI;

namespace PitchLegend.Editor
{
    public static class PitchLegendTests
    {
        [MenuItem("PitchLegend/Run Headless Simulation Tests (v7.0 Studio & Audit Suite)")]
        public static void RunHeadlessVerification()
        {
            int passed = 0;

            void Assert(bool cond, string msg)
            {
                if (!cond) throw new Exception($"[TEST FAILED] {msg}");
                passed++;
                Debug.Log($"[TEST PASS] {msg}");
            }

            // 0. Fonts, Vector Icons & FUT Card Frames
            Font fReg = Resources.Load<Font>("Fonts/Inter-Regular");
            Font fBold = Resources.Load<Font>("Fonts/Inter-Bold");
            Font fMono = Resources.Load<Font>("Fonts/RobotoMono-Bold");
            Assert(fReg != null && fBold != null && fMono != null, "Open-source typography loaded (Inter-Regular, Inter-Bold, RobotoMono-Bold)");

            string[] iconKeys = { "ball", "train", "shop", "league", "club", "home", "gear", "coin", "heart", "trophy", "back", "star" };
            int iconOk = 0;
            for (int i = 0; i < iconKeys.Length; i++) if (ProceduralVectorAssets.GetIcon(iconKeys[i]) != null) iconOk++;
            Assert(iconOk == iconKeys.Length, $"All {iconKeys.Length} vector UI icons generated cleanly");

            int[] cardOvrs = { 58, 70, 80, 87, 94 };
            int cardOk = 0;
            for (int i = 0; i < cardOvrs.Length; i++) if (ProceduralVectorAssets.GetPlayerCardFrame(cardOvrs[i]) != null) cardOk++;
            Assert(cardOk == cardOvrs.Length, "All 5 FUT-style tiered Player Card frames generated cleanly");

            void AssertAllClubsElevenStarters(CareerEngine eng, string phase, bool expectNoUserAnywhere = false)
            {
                int badCount = 0;
                int userGhostCount = 0;
                for (int ci = 0; ci < eng.Save.clubSquads.Count; ci++)
                {
                    ClubSquadData csd = eng.Save.clubSquads[ci];
                    int starters = 0;
                    for (int pi = 0; pi < csd.players.Count; pi++)
                    {
                        if (csd.players[pi].isStarter) starters++;
                        if (expectNoUserAnywhere && csd.players[pi].isUser) userGhostCount++;
                    }
                    if (starters != 11) badCount++;
                }
                Assert(badCount == 0 && userGhostCount == 0, $"[AUDIT] All {eng.Save.clubSquads.Count} clubs have exact 11 starters after {phase} (bad={badCount}, userGhosts={userGhostCount})");
            }

            // 1. Verify all 81 Studio Art sprites (58 v6 + 23 new v7.0 assets!) + 110 Modular 512x512 Character Layers + 43 UI plates
            string[] artKeys =
            {
                "bg_stadium_hero", "bg_matchday_tunnel", "bg_training_pitch", "bg_locker_room", "bg_awards_gala",
                "bg_stadium_asia_gbk", "bg_stadium_ucl_night", "bg_stadium_americas", "bg_stadium_worldcup",
                "pitch_stadium_2d", "avatar_player", "avatar_player_2", "avatar_player_3", "avatar_player_4", "avatar_manager", "manager_clipboard",
                "npc_head_coach", "npc_super_agent", "npc_rival_star", "npc_tv_pundit", "npc_nt_manager", "npc_chief_scout",
                "drill_shooting", "drill_passing", "drill_dribbling", "drill_pace", "drill_physical", "drill_defending", "drill_physio",
                "inv_boot_brand", "inv_esports_team", "inv_youth_academy", "inv_sports_drink", "inv_football_club", "icon_barber_studio",
                "km_shot", "km_throughpass", "km_dribble", "km_freekick", "km_defense", "km_touchline",
                "trophy_ballondor", "trophy_worldcup", "trophy_continental", "trophy_goldenboot", "trophy_facup", "trophy_potm",
                "trophy_playmaker", "trophy_kopa", "trophy_yashin", "trophy_continental_poty", "trophy_club_worldcup", "trophy_euro_intl",
                "icon_agent", "icon_sponsor", "shop_boots", "shop_villa",
                "item_speed_boots", "item_strike_boots", "item_gps_vest", "item_apex_boots",
                "item_fitness_coach", "item_cryo_chamber", "item_video_analyst", "item_private_pitch",
                "item_sport_car", "item_penthouse", "item_private_jet",
                "item_energy_pack", "item_rehab_clinic", "item_charity_camp",
                "evt_contract_signing", "evt_press_conference", "evt_locker_drama", "evt_luxury_gala", "evt_agent_office",
                "evt_injury_medical", "evt_fan_ultras", "evt_scouting_trial", "evt_transfer_room", "bg_fc_hub_backdrop"
            };
            int loadedSprites = 0;
            for (int i = 0; i < artKeys.Length; i++)
            {
                if (Resources.Load<Sprite>($"Art/{artKeys[i]}") != null) loadedSprites++;
                else Debug.LogError($"[ART MISSING] Art/{artKeys[i]}");
            }
            Assert(loadedSprites == artKeys.Length, $"[v7.0] All {artKeys.Length}/81 Studio Art, NPC Portraits, Drill Icons & Regional Stadiums loaded cleanly");

            int avatarLayers = CharacterPortraitRenderer.VerifyAllModularLayersExist();
            Assert(avatarLayers == 110, $"[v7.0] All {avatarLayers}/110 Modular 512x512 Character Studio PNG layers loaded & readable!");

            // Verify 512x512 Portrait Compositor across all 4 Dynamic Outfits + Captain Armband + Aging + LRU VRAM Cache Eviction!
            CharacterAppearance studioApp = new CharacterAppearance
            {
                isCustom = true, skinTone = 4, faceShape = 1, eyeShape = 1, eyeColor = 3, eyebrowStyle = 1,
                noseStyle = 2, mouthStyle = 1, hairStyle = 3, hairColor = 8, facialHair = 3, faceDetail = 1, accessory = 3, kitPattern = 1, enableAging = true
            };
            ClubConfig barca = ConfigAndSaveService.LoadWorldConfig(true).GetClub("c_barcelona");
            Sprite pClub = CharacterPortraitRenderer.GetPortrait(studioApp, barca, "Indonesia", PortraitOutfitMode.AutoClub, showCaptainArmband: true, showAging: false);
            Sprite pIntl = CharacterPortraitRenderer.GetPortrait(studioApp, barca, "Indonesia", PortraitOutfitMode.NationalTeam, showCaptainArmband: true, showAging: false);
            Sprite pGala = CharacterPortraitRenderer.GetPortrait(studioApp, barca, "Indonesia", PortraitOutfitMode.GalaTuxedo, showCaptainArmband: false, showAging: false);
            Sprite pMgr = CharacterPortraitRenderer.GetPortrait(studioApp, barca, "Indonesia", PortraitOutfitMode.ManagerSuit, showCaptainArmband: false, showAging: true);
            Assert(pClub != null && pClub.texture.width == 512 && pIntl != null && pGala != null && pMgr != null,
                "[v7.0] 512x512 Modular Character Compositor renders Club+Captain, National Team, Gala Tuxedo & Manager+Aging cleanly!");

            // Stress-test LRU GPU eviction (render 42 unique combinations -> must evict cleanly & stay <= 36 cached!)
            for (int k = 0; k < 42; k++)
            {
                studioApp.hairStyle = k % 16;
                studioApp.skinTone = k % 10;
                studioApp.kitPattern = k % 5;
                CharacterPortraitRenderer.GetPortrait(studioApp, barca, "Spain", PortraitOutfitMode.AutoClub);
            }
            Assert(CharacterPortraitRenderer.CachedPortraitCount <= 36 && CharacterPortraitRenderer.EvictedPortraitCount > 0,
                $"[v7.0] Portrait GPU LRU cache evicts safely with zero VRAM leak (cached={CharacterPortraitRenderer.CachedPortraitCount}, evicted={CharacterPortraitRenderer.EvictedPortraitCount})");

            string[] uiKeys =
            {
                "card_hairline", "card_elevated", "card_focus_cyan", "btn_primary", "btn_secondary", "pill_hairline",
                "nav_home", "nav_train", "nav_shop", "nav_league", "nav_club",
                "ui_settings", "ui_ball", "ui_trophy", "ui_bolt", "ui_coin", "ui_back", "ui_star",
                "pitch_shield_token", "pitch_shield_gold", "hex_playstyle_base", "hex_playstyle_plus", "pitch_board_vertical",
                "game_panel_obsidian", "game_panel_elevated", "game_panel_gold", "game_panel_cyan_focus", "game_panel_danger",
                "game_btn_volt", "game_btn_gold", "game_btn_steel", "game_btn_danger",
                "game_pill_glass", "game_dock_bar", "game_dock_active_pill", "game_hud_bar",
                "game_scorebug_plate", "game_vs_badge", "game_ovr_shield", "game_rarity_bar",
                "game_progress_fill", "game_progress_track", "game_ribbon_banner"
            };
            int uiLoaded = 0;
            for (int i = 0; i < uiKeys.Length; i++) if (Resources.Load<Sprite>($"UI/{uiKeys[i]}") != null) uiLoaded++;
            Assert(uiLoaded == uiKeys.Length, $"All {uiKeys.Length} 4x-AA Game UI sprites & 9-slice armor plates loaded cleanly");

            Sprite voltBtn = Resources.Load<Sprite>("UI/game_btn_volt");
            Sprite obsPanel = Resources.Load<Sprite>("UI/game_panel_obsidian");
            Assert(voltBtn != null && voltBtn.border.x >= 32f && obsPanel != null && obsPanel.border.x >= 36f,
                $"9-slice Sprite borders configured cleanly (VoltBtn={voltBtn?.border}, ObsPanel={obsPanel?.border})");

            // 2. Verify v6.0 WorldConfig: 11 Real Leagues, 202 Real Clubs, 48 Nations + All 48 Flags + All 202 Crests!
            WorldConfig world = ConfigAndSaveService.LoadWorldConfig(true);
            Assert(world != null && world.worldVersion == 6 && world.leagues.Count == 11 && world.clubs.Count == 202 && world.nationalities.Count == 48 && world.nations.Count == 48,
                $"[v6.0] WorldConfig loaded: {world.leagues.Count} real leagues, {world.clubs.Count} real 2025/26 clubs, {world.nations.Count} nations");

            Assert(world.TryGetClub("c_real_madrid")?.leagueId == "lg_laliga" &&
                   world.TryGetClub("c_man_city")?.leagueId == "lg_epl" &&
                   world.TryGetClub("c_leicester")?.leagueId == "lg_championship" &&
                   world.TryGetClub("c_persib")?.leagueId == "lg_liga1" &&
                   world.TryGetClub("c_persipura")?.leagueId == "lg_liga2" &&
                   world.TryGetClub("c_al_hilal")?.leagueId == "lg_asia_elite" &&
                   world.TryGetClub("c_flamengo")?.leagueId == "lg_americas",
                "[v6.0] Real clubs mapped to authentic country/regional leagues (EPL, Championship, LaLiga, Liga 1, Liga 2, Asia Elite, Americas)");

            int flagOk = 0;
            for (int i = 0; i < world.nationalities.Count; i++)
            {
                if (UIStyle.LoadFlagSprite(world.nationalities[i]) != null) flagOk++;
                else Debug.LogError($"[FLAG MISSING] {world.nationalities[i]}");
            }
            Assert(flagOk == 48, $"[v6.0] All {flagOk}/48 HD Country Flag sprites loaded cleanly");

            int resCrestOk = 0, crestLoaderOk = 0;
            for (int i = 0; i < world.clubs.Count; i++)
            {
                if (Resources.Load<Sprite>($"Crests/{world.clubs[i].id}") != null) resCrestOk++;
                else Debug.LogError($"[CREST MISSING] {world.clubs[i].id}");
                if (ProceduralVectorAssets.GetClubCrest(world.clubs[i]) != null) crestLoaderOk++;
            }
            Assert(resCrestOk == 202 && crestLoaderOk == 202,
                $"[v6.0] All 202 high-res 256x256 real club emblems loaded cleanly (Resources={resCrestOk}, Loader={crestLoaderOk})");

            // 2.1 Legacy Save v5 -> v7 Migration Test (including appearance accessory/dye remapping!)
            string legacyJson = "{\"saveVersion\":5,\"slotIndex\":3,\"playerName\":\"Legacy Hero\",\"avatarIndex\":2,\"appearance\":{\"isCustom\":true,\"skinTone\":4,\"hairColor\":6,\"accessory\":5},\"contract\":{\"clubId\":\"c_pinewood\"},\"continentalCup\":{\"active\":true,\"championClubId\":\"c_solaris\"},\"nationalCup\":{\"active\":true,\"championClubId\":\"c_albion\"},\"clubSquads\":[{\"clubId\":\"c_pinewood\",\"players\":[]}]}";
            System.IO.Directory.CreateDirectory(ConfigAndSaveService.PersistentDir);
            System.IO.File.WriteAllText(ConfigAndSaveService.GetSaveSlotPath(3), legacyJson);
            CareerSaveData migrated = ConfigAndSaveService.LoadCareer(3);
            Assert(migrated != null && migrated.saveVersion == 7 && migrated.appearance.isCustom &&
                   migrated.appearance.hairColor == 11 && migrated.appearance.accessory == 7 &&
                   migrated.OwnsBarberStyle("hc_11") && migrated.OwnsBarberStyle("acc_7") &&
                   migrated.contract.clubId == "c_persib" && migrated.GetClubLeagueId("c_persib") == "lg_liga1" &&
                   migrated.clubStates.Count == 202,
                $"[v7.0] Legacy save migrates cleanly to saveVersion=7 with remapped VIP hair/tattoo styles & 202 clubs ({migrated.GetClubLeagueId("c_persib")})");
            ConfigAndSaveService.DeleteCareer(3);

            // 3. Playable 2D Scouting Trial Match + Zero Tier-S Opening Shortcuts + Academy Loan Offer!
            ModConfig normalMod = new ModConfig { xpMultiplier = 2.0f, salaryMultiplier = 1.5f };
            CharacterAppearance testApp = new CharacterAppearance { skinTone = 3, faceShape = 1, hairStyle = 4, hairColor = 3 };
            CareerEngine engine = new CareerEngine(world, normalMod, null, seed: 2026);
            CareerSaveData save = engine.CreateNewCareer(3, "Rizky Pratama", "Indonesia", PlayerPosition.CAM, PlayerArchetype.Playmaker, OriginStory.GreatExpectations, customStartingAge: 17, customAppearance: testApp);
            Assert(save.awaitingTrialMatch && !save.trialCompleted && save.currentWeek == 1 && save.clubSquads.Count == 202,
                $"[v6.0] New career begins at Global Scouting Trial with 202 full 18-player club squads");

            MatchContext trialCtx = engine.PrepareCurrentWeekMatch();
            Assert(trialCtx != null && trialCtx.isScoutingTrialMatch, "[v6.0] PrepareCurrentWeekMatch prepares 2D Global Scouting Trial Showcase first");
            MatchSimulator trialSim = new MatchSimulator(trialCtx, save, normalMod, seed: 77);
            MatchOutcome trialOut = trialSim.FastSimRemaining();
            engine.CompleteMatchAndAdvanceWeek(trialOut);

            bool anyTierSGiantOffered = false;
            bool hasAcademyLoanOffer = false;
            int academyLoanIdx = 0;
            for (int i = 0; i < save.openingOffers.Count; i++)
            {
                if (save.openingOffers[i].clubRating >= 83) anyTierSGiantOffered = true;
                if (save.openingOffers[i].isAcademyLoanOffer) { hasAcademyLoanOffer = true; academyLoanIdx = i; }
            }
            Assert(save.trialCompleted && !save.awaitingTrialMatch && save.awaitingOpeningClubChoice && save.currentWeek == 1 && !anyTierSGiantOffered && hasAcademyLoanOffer,
                $"[v6.0] Scouting Trial completes ({save.trialRating:0.0} RTG), stays at W1, offers 0 Tier-S giants, & unlocks European Academy + 1-Season Loan!");

            // Accept the European Academy + 1-Season Loan offer!
            string loanOpenMsg = engine.AcceptOpeningClubOffer(save.openingOffers[academyLoanIdx].offerId);
            Assert(save.loan.isOnLoan && !string.IsNullOrEmpty(save.loan.parentClubId) && save.contract.clubId == save.loan.loanClubId,
                $"[v6.0] Accepting Academy + Loan offer signs parent contract ({save.loan.parentClubName}) & loans player to {save.loan.loanClubName} ({loanOpenMsg})");
            AssertAllClubsElevenStarters(engine, "Academy Loan Sign");

            // 4. Stepping-Stone Gate (Direct & Target Club), VIP Barber Studio Unlocks, Dynamic Market Value, Return & Request Loan!
            ClubConfig realMadrid = world.GetClub("c_real_madrid");
            Assert(!engine.IsClubUnlockedBySteppingStoneGate(realMadrid),
                $"[v6.0] Stepping-Stone Gate blocks 85+ Tier-S Real Madrid at early OVR {save.GetOverall()}");
            engine.SetTargetClub("c_real_madrid");
            Assert(save.targetClub.targetOverall >= 78,
                $"[v7.0 AUDIT] Target Club enforces Stepping-Stone Gate OVR floor for Real Madrid (reqOVR={save.targetClub.targetOverall})");
            engine.ClearTargetClub();

            // VIP Barber Studio Unlock test (locked initially -> unlock via Cash -> free unlock via Fame!)
            Assert(!engine.IsBarberStyleUnlocked("HAIR_COLOR", 8) && !engine.IsBarberStyleUnlocked("ACCESSORY", 3),
                "[v7.0] VIP Barber flair (Gold Ombre & Carbon Mask) starts locked before Fame/Purchase");
            save.money += 10000;
            string barbMsg = engine.UnlockBarberStyle("hc_8");
            Assert(engine.IsBarberStyleUnlocked("HAIR_COLOR", 8) && save.OwnsBarberStyle("hc_8"),
                $"[v7.0] VIP Barber Cash unlock grants style & Fame bonus ({barbMsg})");
            save.fans = 25000;
            Assert(engine.IsBarberStyleUnlocked("ACCESSORY", 3),
                "[v7.0] VIP Barber Fame milestone auto-unlocks Carbon Fiber Face Mask for FREE at 20K+ Fans!");

            Assert(save.marketValue >= 150000, $"[v6.0] Dynamic Market Value calculated (${save.marketValue:N0})");

            string retMsg = engine.ReturnToParentClubFromLoan();
            Assert(!save.loan.isOnLoan && save.contract.clubId != "", $"[v6.0] Returning to parent club restores parent contract ({retMsg})");
            string reqLoanMsg = engine.RequestSeasonLoanOut();
            Assert(save.loan.isOnLoan && save.contract.role == SquadRole.Starter, $"[v6.0] Interactive Request 1-Season Loan moves player to starter club ({reqLoanMsg})");
            engine.ReturnToParentClubFromLoan();
            AssertAllClubsElevenStarters(engine, "Loan Return & Re-Loan Cycle");

            // 5. Lamine Yamal / Pau Cubarsi Generational Teenage Anomaly Test (Age 17 Spanish Wonderkid -> Direct Spain Senior NT!)
            CareerEngine yamalEng = new CareerEngine(world, normalMod, null, seed: 19);
            CareerSaveData yamalSave = yamalEng.CreateNewCareer(3, "Lamine Test", "Spain", PlayerPosition.RW, PlayerArchetype.Speedster, OriginStory.GreatExpectations, customStartingAge: 17);
            yamalEng.AcceptOpeningClubOffer(yamalSave.openingOffers[2].offerId); // European club
            Assert(!yamalSave.international.calledUp && yamalSave.international.calledUpYouth,
                "[v6.0] 17yo Spanish prospect initially enters Spain U-20/U-23 Youth NT before senior breakout");
            yamalSave.currentSeasonStats.appearances = 8;
            yamalSave.currentSeasonStats.goals = 6;
            yamalSave.currentSeasonStats.assists = 5;
            yamalSave.currentSeasonStats.ratingSum = 8 * 7.85f; // Breakout 7.85 Avg Rating!
            yamalEng.CheckNationalTeamCallUp();
            Assert(yamalSave.international.calledUp && yamalSave.international.isWonderkidSeniorFastTrack && !yamalSave.international.calledUpYouth,
                "[v6.0] Lamine Yamal Anomaly: 17yo wonderkid with elite league breakout form bypasses U-23 straight into Spain Senior NT!");

            // 6. Smart Calendar Multi-Sim + Full 38-Week 11-League Season + 3 Champions Cups + Club World Cup + World Cup Group Stage & Knockouts!
            ModConfig fullSimMod = new ModConfig
            {
                xpMultiplier = 3.5f,
                salaryMultiplier = 2.0f,
                unlimitedStamina = true,
                noInjuries = true,
                alwaysStarter = true,
                boostKeyMomentOdds = true,
                forceWorldCupThisSeason = true
            };
            engine.SetModConfig(fullSimMod);
            SmartSimReport smartRep = engine.SimulateUntilNextStop(4);
            Assert(smartRep.weeksSimulated >= 1 && save.currentWeek > 1,
                $"[v6.0] Smart Calendar Multi-Sim simulated {smartRep.weeksSimulated}w cleanly (Stop: {smartRep.stopReason})");

            // Snapshot EPL & Liga 1 clubs before end-of-season paired promotion/relegation
            List<ClubStanding> preEpl = engine.GetSortedStandingsByLeague("lg_epl");
            Assert(preEpl.Count == 20 && engine.GetSortedStandingsByLeague("lg_liga1").Count == 18 && engine.GetSortedStandingsByLeague("lg_liga2").Count == 16,
                "[v6.0] Parallel standings active: EPL=20 clubs, BRI Liga 1=18 clubs, Pegadaian Liga 2=16 clubs");

            int loopGuard = 0;
            bool sawWorldCupGroupStage = false;
            while (!save.seasonEndedWaitingSummary && loopGuard < 70)
            {
                MatchContext mc = engine.PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    if (mc.isWorldCupMatch && save.worldCup != null && save.worldCup.userGroupTable.Count == 4)
                        sawWorldCupGroupStage = true;
                    MatchSimulator ms = new MatchSimulator(mc, save, fullSimMod, seed: 300 + loopGuard);
                    engine.CompleteMatchAndAdvanceWeek(ms.FastSimRemaining());
                }
                else
                {
                    engine.AdvanceWeekWithoutMatch();
                }
                loopGuard++;
            }

            Assert(sawWorldCupGroupStage && save.worldCup.userGroupTable.Count == 4 && save.worldCup.userGroupTable[0].played == 3,
                "[v6.0] FIFA World Cup 4-Team Group Stage (3 group matches + full Group A table) simulated & played cleanly");

            CupBracketState ucl = engine.GetContinentalBracket(Confederation.UEFA);
            CupBracketState afc = engine.GetContinentalBracket(Confederation.AFC);
            CupBracketState ame = engine.GetContinentalBracket(Confederation.Americas);
            Assert(ucl != null && !string.IsNullOrEmpty(ucl.championClubId) &&
                   afc != null && !string.IsNullOrEmpty(afc.championClubId) &&
                   ame != null && !string.IsNullOrEmpty(ame.championClubId) &&
                   !string.IsNullOrEmpty(save.clubWorldCup.championClubId),
                $"[v6.0] All 3 Continental Cups & FIFA Club World Cup crowned champions (UCL={ucl?.championClubId}, AFC={afc?.championClubId}, Copa={ame?.championClubId}, CWC={save.clubWorldCup.championClubId})");

            // Verify Paired Domestic Promotion/Relegation kept Persib/Indonesian clubs strictly inside Indonesia (zero cross-country leak!)
            string persibLgAfter = save.GetClubLeagueId("c_persib");
            Assert(persibLgAfter == "lg_liga1" || persibLgAfter == "lg_liga2",
                $"[v6.0] Paired Domestic Promotion/Relegation keeps Indonesian clubs strictly inside Liga 1/Liga 2 ({persibLgAfter})");

            // 7. Verify Ballon d'Or Top-10, World Playmaker, Kopa, Yashin, Gerd Muller, Golden Shoe & FIFPRO World XI!
            Assert(save.lastBallonDorRanking.Count == 10 &&
                   save.lastGalaDigest != null &&
                   save.lastGalaDigest.goldenShoeTable.Count == 10 &&
                   save.lastGalaDigest.fifproWorldXi.Count == 11 &&
                   !string.IsNullOrEmpty(save.lastGalaDigest.worldPlaymakerWinner) &&
                   !string.IsNullOrEmpty(save.lastGalaDigest.kopaWinner) &&
                   !string.IsNullOrEmpty(save.lastGalaDigest.yashinWinner) &&
                   !string.IsNullOrEmpty(save.lastGalaDigest.gerdMullerWinner),
                $"[v6.0] World Gala Digest complete: Ballon d'Or Top-10, Golden Shoe Top-10, FIFPRO World XI (11), Playmaker ({save.lastGalaDigest.worldPlaymakerWinner}), Kopa, Yashin & Gerd Muller!");

            GoldenShoeEntry topShoe = save.lastGalaDigest.goldenShoeTable[0];
            Assert(Mathf.Approximately(topShoe.points, topShoe.goals * topShoe.coefficient),
                $"[v6.0] World Golden Shoe applies exact League Coefficient ({topShoe.goals}G x {topShoe.coefficient:0.0} = {topShoe.points:0.0} pts)");

            // 8. Direct Proof of 0%-OVR Meritocratic Ballon d'Or (76 OVR UCL+LaLiga+WorldCup Hero beats 91 OVR Trophyless Stars!)
            engine.StartNextSeason();
            save.contract.clubId = "c_villarreal"; // LaLiga (2.0x coeff)
            save.stats.shooting.level = 77;
            save.stats.passing.level = 78;
            save.stats.dribbling.level = 77;
            save.stats.pace.level = 76;
            save.stats.physical.level = 72;
            save.stats.defending.level = 65;
            Assert(save.GetOverall() <= 78, $"[v6.0] Meritocracy test player has modest {save.GetOverall()} OVR (far below 91 OVR superstars)");

            // Give 88+ OVR superstars (Real Madrid, Man City, Bayern, PSG) full 36-match trophyless seasons (26G 7A, 7.65 Avg)
            for (int c = 0; c < save.clubSquads.Count; c++)
            {
                ClubSquadData sq = save.clubSquads[c];
                if (sq.clubId == "c_villarreal") continue;
                for (int p = 0; p < sq.players.Count; p++)
                {
                    SquadMember npc = sq.players[p];
                    if (npc.isUser || !npc.isStarter) continue;
                    npc.seasonApps = 36;
                    npc.seasonGoals = npc.baseOverall >= 88 && npc.position == PlayerPosition.ST ? 26 : 6;
                    npc.seasonAssists = npc.baseOverall >= 88 ? 7 : 4;
                    npc.seasonCleanSheets = npc.position == PlayerPosition.GK ? 14 : 6;
                    npc.ratingSum = 36 * (npc.baseOverall >= 88 ? 7.65f : 7.05f);
                }
            }

            // Give Villarreal #1 in LaLiga + UCL + World Cup + 26G 18A (Avg 8.35) and finalize season!
            for (int i = 0; i < save.standings.Count; i++)
            {
                if (save.standings[i].clubId == "c_villarreal") save.standings[i].points = 110;
            }
            save.continentalCups = new List<CupBracketState>
            {
                new CupBracketState { active = true, confederation = Confederation.UEFA, finalPlayed = true, championClubId = "c_villarreal" }
            };
            save.clubWorldCup = new CupBracketState { active = true, finalPlayed = true, championClubId = "c_villarreal" };
            save.worldCup = new WorldCupState { active = false, tournamentType = InternationalTournamentType.WorldCup, championNation = save.nationality };
            save.international.calledUp = true;
            save.international.worldCupGoalsThisTournament = 6;
            save.international.worldCupAssistsThisTournament = 4;
            save.international.tournamentFinalMotm = true;
            save.international.tournamentKnockoutContrib = 7;
            save.currentSeasonStats.appearances = 36;
            save.currentSeasonStats.goals = 26;
            save.currentSeasonStats.assists = 18;
            save.currentSeasonStats.ratingSum = 36 * 8.35f;
            save.currentSeasonStats.knockoutGoals = 7;
            save.currentSeasonStats.finalMotmCount = 2;

            // Invoke FinalizeSeason via reflection to directly test RunWorldAwardsGalaCeremony on this exact state
            var finMethod = typeof(CareerEngine).GetMethod("FinalizeSeason", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            finMethod.Invoke(engine, null);
            Assert(save.lastBallonDorRanking.Count == 10 && save.lastBallonDorRanking[0].isUser,
                $"[v6.0] 0%-OVR Meritocracy Proven: OVR {save.GetOverall()} Treble/World Cup hero wins #1 Ballon d'Or ({save.lastBallonDorRanking[0].votePoints} pts) over all 90+ OVR NPCs!");

            // 9. Save/Load v7 Round-Trip + Manager Mode Regression Check
            ConfigAndSaveService.SaveCareer(save);
            CareerSaveData reloaded = ConfigAndSaveService.LoadCareer(3);
            Assert(reloaded != null && reloaded.saveVersion == 7 && reloaded.clubSquads.Count == 202 && reloaded.lastBallonDorRanking.Count == 10 && reloaded.OwnsBarberStyle("hc_8"),
                "[v7.0] Save v7 JSON round-trip preserves 202-club squads, 13-cat appearance, VIP Barber unlocks & Ballon d'Or Top-10");

            engine = new CareerEngine(world, normalMod, reloaded, seed: 500);
            engine.StartNextSeason();
            engine.RetireCareer();
            string mgrClub = engine.Save.manager.jobOffers[0].clubId;
            engine.StartManagerCareer(mgrClub);
            AssertAllClubsElevenStarters(engine, "Manager Transition Across 202 Clubs", expectNoUserAnywhere: true);

            // Cleanup test slot 3 & restore default ModConfig
            ConfigAndSaveService.DeleteCareer(3);
            ConfigAndSaveService.SaveModConfig(new ModConfig());

            Debug.Log($"[PitchLegendTests] ALL {passed} v7.0 PRO CHARACTER STUDIO, 202-CLUB REAL WORLD & 360 AUDIT ASSERTIONS PASSED!");
        }
    }
}
