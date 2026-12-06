#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {
        private static string GetCommandLineArgValue(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        private IEnumerator RunVisualAuditCoroutine(string outDir)
        {
            Directory.CreateDirectory(outDir);
            List<string> errors = new List<string>();
            List<string> checks = new List<string>();

            Application.LogCallback logHandler = (condition, stackTrace, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                {
                    errors.Add($"[{type}] {condition}\n{stackTrace}");
                }
            };
            Application.logMessageReceived += logHandler;

            // Start in crisp 9:16 portrait preview (540x960)
            Screen.SetResolution(540, 960, FullScreenMode.Windowed);
            yield return WaitSettle(6);

            // 1. Title & Save Slots Screen
            ShowTitleScreen();
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "01_title_slots.png"));
            checks.Add(VerifyVisibleBounds("01_title_slots", errors));

            // 2. Pro Character Creation Studio (Top)
            _selectedSlotForCreate = 99;
            _draftName = "Lamine Pratama";
            _draftNatIndex = Math.Max(0, _world.nationalities.IndexOf("Spain"));
            _draftPosIndex = (int)PlayerPosition.RW;
            _draftAge = 17;
            _draftAppearance = new CharacterAppearance();
            CharacterPortraitRenderer.ApplyPreset(_draftAppearance, 2);
            _avatarSubTab = AvatarSubTab.Face;
            _createScrollPos = 1f;
            ShowCreatePlayerScreen();
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "02_create_character_studio.png"));

            // 3. Create Player scrolled to Nationality Bar & Age (User Screenshot #1 check!)
            ScrollRect createSr = _screenContainer.Find("CreateScroll")?.GetComponent<ScrollRect>();
            if (createSr != null) createSr.verticalNormalizedPosition = 0.42f;
            yield return WaitSettle(3);
            yield return CaptureFramePng(Path.Combine(outDir, "03_create_identity_nationality.png"));

            // 4. 48-Country Flag Picker Modal
            ShowNationalityPickerModal(_ => CloseModal());
            yield return WaitSettle(3);
            yield return CaptureFramePng(Path.Combine(outDir, "04_nationality_modal.png"));
            CloseModal();

            // Build a rich in-memory career (without touching real player save slots!)
            CareerSaveData demoSave = _engine.CreateNewCareer(99, "Lamine Pratama", "Spain", PlayerPosition.RW, PlayerArchetype.Speedster, OriginStory.GreatExpectations, 18, _draftAppearance);
            MatchContext trialCtx = _engine.PrepareCurrentWeekMatch();
            if (trialCtx != null)
            {
                MatchSimulator tSim = new MatchSimulator(trialCtx, demoSave, _mod);
                MatchOutcome tOut = tSim.FastSimRemaining();
                _engine.CompleteMatchAndAdvanceWeek(tOut);
            }
            if (demoSave.openingOffers != null && demoSave.openingOffers.Count > 0)
            {
                _engine.AcceptOpeningClubOffer(demoSave.openingOffers[0].offerId);
            }
            // Play 4 weeks so standings, social feed, stats, and cash look realistic
            for (int w = 0; w < 4; w++)
            {
                MatchContext mc = _engine.PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    MatchSimulator ms = new MatchSimulator(mc, demoSave, _mod);
                    _engine.CompleteMatchAndAdvanceWeek(ms.FastSimRemaining());
                }
                else _engine.AdvanceWeekWithoutMatch();
            }
            demoSave.money = 88800;
            demoSave.fans = 18500;
            if (demoSave.pendingPopupEvent != null) demoSave.pendingPopupEvent.active = false;
            SyncSelectedLeagueToUserClub();
            _activeTab = CareerTab.Home;
            EnterCareerHub(suppressAutoModals: true);
            yield return WaitSettle(5);

            // 5. Home Lobby (Top HUD + Matchday Hero + Missions — User Screenshot #2 check!)
            yield return CaptureFramePng(Path.Combine(outDir, "05_home_lobby.png"));
            checks.Add(VerifyTopHudGeometry(errors));
            checks.Add(VerifyVisibleBounds("05_home_lobby", errors));

            // 6. Home Lobby Lower (Bento + Social Media Carousel)
            if (_tabScrolls.TryGetValue(CareerTab.Home, out ScrollRect homeSr) && homeSr != null)
                homeSr.verticalNormalizedPosition = 0.08f;
            yield return WaitSettle(3);
            yield return CaptureFramePng(Path.Combine(outDir, "06_home_lobby_lower.png"));
            if (homeSr != null) homeSr.verticalNormalizedPosition = 1f;

            // 7. Train Tab (Click actual Nav_Train button!)
            ClickBottomDockButton("Nav_Train", errors);
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "07_train_tab.png"));
            checks.Add(VerifyVisibleBounds("07_train_tab", errors));

            // 8. Shop / Office Tab (Lifestyle with VIP Barber Shortcut)
            _shopSubTab = ShopSubTab.Lifestyle;
            ClickBottomDockButton("Nav_Shop", errors);
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "08_shop_office_tab.png"));
            // Also smoke-test other Shop subtabs for zero exceptions
            foreach (ShopSubTab st in new[] { ShopSubTab.Gear, ShopSubTab.Invest, ShopSubTab.AgentSponsor })
            {
                _shopSubTab = st;
                RefreshCareerHub(suppressAutoModals: true);
                yield return WaitSettle(2);
            }

            // 9. LEAGUES Tab — Click actual Nav_League button! (Directly verifies User Bug #1!)
            _leagueSubTab = LeagueSubTab.Table;
            ClickBottomDockButton("Nav_League", errors);
            yield return WaitSettle(4);
            bool leagueSwitched = _activeTab == CareerTab.League && _tabContents.ContainsKey(CareerTab.League) && _tabContents[CareerTab.League].Find("TableCard") != null && _tabContents[CareerTab.League].Find("ScorersPreview") != null;
            checks.Add($"LEAGUE_CLICK_SWITCH={(leagueSwitched ? "PASS" : "FAIL")}");
            if (!leagueSwitched) errors.Add("[ASSERT] Clicking Nav_League did NOT switch cleanly to League Table + ScorersPreview!");
            yield return CaptureFramePng(Path.Combine(outDir, "09_league_table_tab.png"));
            checks.Add(VerifyVisibleBounds("09_league_table_tab", errors));

            // Exercise all League sub-tabs for zero exceptions
            foreach (LeagueSubTab lt in new[] { LeagueSubTab.Scorers, LeagueSubTab.Assists, LeagueSubTab.Gloves, LeagueSubTab.Ratings, LeagueSubTab.TeamStats })
            {
                _leagueSubTab = lt;
                RefreshCareerHub(suppressAutoModals: true);
                yield return WaitSettle(2);
            }

            // 10. LEAGUES Tab — Cups & International Hub
            _leagueRegionTab = 3;
            RefreshCareerHub(suppressAutoModals: true);
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "10_league_cups_tab.png"));
            _leagueRegionTab = GetRegionIndexForLeague(_selectedLeagueId);
            _leagueSubTab = LeagueSubTab.Table;

            // 11. CLUB / SQUAD Tab — Click actual Nav_Club button!
            _clubSubTab = ClubSubTab.PitchXI;
            ClickBottomDockButton("Nav_Club", errors);
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "11_club_pitch_tab.png"));
            checks.Add(VerifyVisibleBounds("11_club_pitch_tab", errors));

            // Capture Club Transfers & Mod Settings screens too so 100% of screens are visually audited!
            _clubSubTab = ClubSubTab.ContractTarget;
            RefreshCareerHub(suppressAutoModals: true);
            yield return WaitSettle(3);
            yield return CaptureFramePng(Path.Combine(outDir, "17_club_transfers_tab.png"));

            foreach (ClubSubTab ct in new[] { ClubSubTab.MySquad, ClubSubTab.Honors })
            {
                _clubSubTab = ct;
                RefreshCareerHub(suppressAutoModals: true);
                yield return WaitSettle(2);
            }
            SwitchCareerTab(CareerTab.Mod);
            yield return WaitSettle(3);
            yield return CaptureFramePng(Path.Combine(outDir, "18_mod_settings_tab.png"));

            // 18B. EXPLICIT DOUBLE-CLICK & TRIPLE-CLICK STRESS AUDIT (Regression-proofs user-reported disappearing UI bug!)
            // Click EVERY menu button twice (and Settings 3x + toggle twice), wait past end-of-frame Destroy(),
            // and ASSERT primary cards retain non-empty active children!
            int dcFails = 0;

            // Settings button x3 (currently on Mod -> click closes to Home -> click opens Mod -> toggle twice!)
            ClickTopHudButton("SettingsBtn", errors); // Mod -> Home
            yield return WaitSettle(3);
            ClickTopHudButton("SettingsBtn", errors); // Home -> Mod
            yield return WaitSettle(3);
            // Click a toggle button inside MultCard twice!
            Transform modContent = _tabContents[CareerTab.Mod];
            Button noInjBtn = modContent.Find("MultCard/Tog_No Injuries/State")?.GetComponent<Button>();
            if (noInjBtn != null) noInjBtn.onClick.Invoke();
            yield return WaitSettle(3);
            noInjBtn = modContent.Find("MultCard/Tog_No Injuries/State")?.GetComponent<Button>();
            if (noInjBtn != null) noInjBtn.onClick.Invoke();
            yield return WaitSettle(3);
            if (!AssertCardPopulated(modContent, "MultCard", 8, "Settings/Mod double-toggle", errors)) dcFails++;
            if (!AssertCardPopulated(modContent, "SandboxCard", 3, "Settings/Mod double-toggle", errors)) dcFails++;
            if (!AssertCardPopulated(modContent, "JsonCard", 3, "Settings/Mod double-toggle", errors)) dcFails++;

            // League tab x2 (first click opens League, second click re-taps League!)
            _leagueSubTab = LeagueSubTab.Table;
            ClickBottomDockButton("Nav_League", errors);
            yield return WaitSettle(3);
            ClickBottomDockButton("Nav_League", errors);
            yield return WaitSettle(3);
            if (!AssertCardPopulated(_tabContents[CareerTab.League], "TableCard", 8, "League double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.League], "ScorersPreview", 2, "League double-click", errors)) dcFails++;

            // Club/Squad tab x2
            _clubSubTab = ClubSubTab.PitchXI;
            ClickBottomDockButton("Nav_Club", errors);
            yield return WaitSettle(3);
            ClickBottomDockButton("Nav_Club", errors);
            yield return WaitSettle(3);
            if (!AssertCardPopulated(_tabContents[CareerTab.Club], "PitchClubHdr", 1, "Club double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.Club], "TacticalPitch433", 10, "Club double-click", errors)) dcFails++;

            // Train tab x2
            ClickBottomDockButton("Nav_Train", errors);
            yield return WaitSettle(3);
            ClickBottomDockButton("Nav_Train", errors);
            yield return WaitSettle(3);
            if (!AssertCardPopulated(_tabContents[CareerTab.Train], "TrainBanner", 1, "Train double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.Train], "TRow_0/Drill_Shooting", 3, "Train double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.Train], "RestCard", 1, "Train double-click", errors)) dcFails++;

            // Shop/Office tab x2
            _shopSubTab = ShopSubTab.Lifestyle;
            ClickBottomDockButton("Nav_Shop", errors);
            yield return WaitSettle(3);
            ClickBottomDockButton("Nav_Shop", errors);
            yield return WaitSettle(3);
            if (!AssertCardPopulated(_tabContents[CareerTab.Shop], "BarberShortcutCard", 1, "Shop double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.Shop], "ShopCats", 6, "Shop double-click", errors)) dcFails++;

            // Home/Lobby tab x2
            ClickBottomDockButton("Nav_Home", errors);
            yield return WaitSettle(3);
            ClickBottomDockButton("Nav_Home", errors);
            yield return WaitSettle(3);
            if (!AssertCardPopulated(_tabContents[CareerTab.Home], "BentoRow/LeftBento", 2, "Home double-click", errors)) dcFails++;
            if (!AssertCardPopulated(_tabContents[CareerTab.Home], "BentoRow/RightBento", 2, "Home double-click", errors)) dcFails++;

            // Also verify BottomDock NavRow still has exactly 5 clean buttons (no zombie duplicates!)
            Transform dockNavRow = _bottomDock != null ? _bottomDock.transform.Find("NavRow") : null;
            if (dockNavRow == null || dockNavRow.childCount != 5)
            {
                dcFails++;
                errors.Add($"[DOUBLE_CLICK] BottomDock NavRow childCount={dockNavRow?.childCount ?? -1} (expected 5)!");
            }
            checks.Add($"DOUBLE_CLICK_STRESS={(dcFails == 0 ? "PASS" : $"FAIL({dcFails})")}");

            // 12. VIP Barber & Pro Style Studio Modal
            _avatarSubTab = AvatarSubTab.HairBeard;
            ShowEditAppearanceModal();
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "12_barber_studio_modal.png"));
            CloseModal();

            // 13. Story Event Popup Modal (Player vs NPC Portrait)
            demoSave.pendingPopupEvent = new CareerStoryEvent
            {
                id = "pop_super_agent",
                active = true,
                categoryTag = "TRANSFER DRAMA",
                triggerContext = "TRIGGERED BY BREAKOUT LEAGUE FORM",
                artKey = "evt_agent_office",
                npcPortraitKey = "npc_super_agent",
                headline = "Super-Agent Wants to Represent You",
                narrative = "Europe's most powerful football agent spotted your electric form and arrived at the training ground with a blockbuster proposal.",
                optionLabels = new[] { "Demand VIP Global Branding", "Negotiate Performance Clauses", "Stay Loyal to Current Circle" },
                optionSubtitles = new[] { "+15 Maverick • +2,500 Fans", "+15 Virtuoso • +12% Wage Leverage", "+15 Heartbeat • +10 Coach Trust" },
                optionCosts = new[] { 0, 0, 0 }
            };
            ShowStoryEventPopupModal();
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "13_story_event_modal.png"));
            demoSave.pendingPopupEvent.active = false;
            CloseModal();

            // 14. World Gala Modal (Gala Tuxedo Portrait + Ballon d'Or Top 10)
            demoSave.lastBallonDorRanking = new List<BallonDorNominee>
            {
                new BallonDorNominee { playerName = "Lamine Pratama", clubName = _engine.GetUserClub()?.name ?? "Club", leagueShort = _engine.GetUserLeague()?.shortName ?? "LG", nationality = "Spain", position = PlayerPosition.RW, leagueCoefficient = 2.0f, goals = 28, assists = 19, avgRating = 8.35f, votePoints = 892, statsScore = 365, trophyScore = 340, clutchScore = 187, trophiesSummary = "UCL + League", isUser = true },
                new BallonDorNominee { playerName = "Kylian Mbappay", clubName = "Real Madrid", leagueShort = "LALIGA", nationality = "France", position = PlayerPosition.ST, leagueCoefficient = 2.0f, goals = 34, assists = 9, avgRating = 8.12f, votePoints = 824, statsScore = 370, trophyScore = 290, clutchScore = 164, trophiesSummary = "Copa", isUser = false },
                new BallonDorNominee { playerName = "Erling Haalund", clubName = "Man City", leagueShort = "EPL", nationality = "Norway", position = PlayerPosition.ST, leagueCoefficient = 2.0f, goals = 32, assists = 5, avgRating = 7.98f, votePoints = 780, statsScore = 355, trophyScore = 275, clutchScore = 150, trophiesSummary = "EPL", isUser = false }
            };
            _galaModalTab = 0;
            ShowWorldGalaLeaderboardModal();
            yield return WaitSettle(4);
            yield return CaptureFramePng(Path.Combine(outDir, "14_gala_ballondor_modal.png"));
            CloseModal();

            // 15. Live 2D Match Screen + Active Key Moment
            MatchContext liveCtx = _engine.PrepareCurrentWeekMatch();
            if (liveCtx != null)
            {
                StartLiveMatch(liveCtx);
                // Advance until first key moment appears (or 45')
                for (int step = 0; step < 300 && _matchSim != null && _matchSim.ActiveKeyMoment == null && !_matchSim.IsFinished; step++)
                {
                    _matchSim.Tick(0.15f, 4f);
                }
                UpdateLiveMatchUI();
                yield return WaitSettle(4);
                yield return CaptureFramePng(Path.Combine(outDir, "15_live_2d_match.png"));
                _matchSim = null;
            }

            // 16. Wide/Maximized Desktop Window Check (1280x720 -> must preserve centered 9:16 mobile frame!)
            EnterCareerHub(suppressAutoModals: true);
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            yield return WaitSettle(6);
            yield return CaptureFramePng(Path.Combine(outDir, "16_wide_window_1280x720.png"));
            checks.Add(VerifyWideViewportFraming(errors));

            Application.logMessageReceived -= logHandler;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"UI_AUDIT_ERRORS={errors.Count}");
            foreach (string c in checks) sb.AppendLine(c);
            if (errors.Count > 0)
            {
                sb.AppendLine("=== ERRORS ===");
                foreach (string e in errors) sb.AppendLine(e);
            }
            File.WriteAllText(Path.Combine(outDir, "audit_report.txt"), sb.ToString());
            Debug.Log("[PitchLegend VisualAudit] Completed with errors=" + errors.Count);
            Application.Quit(errors.Count > 0 ? 1 : 0);
        }

        private IEnumerator WaitSettle(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                Canvas.ForceUpdateCanvases();
                yield return null;
            }
        }

        private IEnumerator CaptureFramePng(string path)
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) yield break;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Destroy(tex);
        }

        private void ClickBottomDockButton(string navName, List<string> errors)
        {
            if (_bottomDock == null)
            {
                errors.Add($"[ASSERT] _bottomDock is null when trying to click {navName}");
                return;
            }
            Transform navTf = _bottomDock.transform.Find("NavRow/" + navName);
            Button btn = navTf != null ? navTf.GetComponent<Button>() : null;
            if (btn == null)
            {
                errors.Add($"[ASSERT] Could not find BottomDock button {navName}");
                return;
            }
            btn.onClick.Invoke();
        }

        private void ClickTopHudButton(string btnName, List<string> errors)
        {
            if (_topHud == null)
            {
                errors.Add($"[ASSERT] _topHud is null when trying to click {btnName}");
                return;
            }
            Transform tf = _topHud.transform.Find(btnName);
            Button btn = tf != null ? tf.GetComponent<Button>() : null;
            if (btn == null)
            {
                errors.Add($"[ASSERT] Could not find TopHud button {btnName}");
                return;
            }
            btn.onClick.Invoke();
        }

        private bool AssertCardPopulated(Transform root, string relativePath, int minChildren, string context, List<string> errors)
        {
            Transform target = root != null ? root.Find(relativePath) : null;
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                errors.Add($"[DOUBLE_CLICK:{context}] Missing or inactive card '{relativePath}' after repeated clicks!");
                return false;
            }
            int activeChildren = 0;
            for (int i = 0; i < target.childCount; i++)
            {
                if (target.GetChild(i).gameObject.activeSelf) activeChildren++;
            }
            if (activeChildren < minChildren)
            {
                errors.Add($"[DOUBLE_CLICK:{context}] Card '{relativePath}' went hollow/empty ({activeChildren} active children < {minChildren})!");
                return false;
            }
            return true;
        }

        private string VerifyTopHudGeometry(List<string> errors)
        {
            if (_topHud == null) { errors.Add("[ASSERT] _topHud is null"); return "TOPHUD_CHECK=FAIL"; }
            RectTransform av = _topHud.transform.Find("ProfileCluster/AvatarBtn") as RectTransform;
            RectTransform ovr = _topHud.transform.Find("ProfileCluster/HudOvrShield") as RectTransform;
            RectTransform cash = _topHud.transform.Find("CashPill") as RectTransform;
            if (av == null || ovr == null || cash == null)
            {
                errors.Add("[ASSERT] Missing TopHud child rects (AvatarBtn / HudOvrShield / CashPill)");
                return "TOPHUD_CHECK=FAIL";
            }

            Rect rAv = GetWorldRect(av);
            Rect rOvr = GetWorldRect(ovr);
            bool overlaps = rAv.Overlaps(rOvr);
            float cashH = cash.rect.height;
            float cashW = cash.rect.width;
            bool cashBloated = cashH > 54f;

            if (overlaps) errors.Add($"[OVERLAP] TopHud AvatarBtn {rAv} overlaps HudOvrShield {rOvr}!");
            if (cashBloated) errors.Add($"[BLOAT] TopHud CashPill height={cashH:0.0} (>54) width={cashW:0.0}!");
            return $"TOPHUD_CHECK={(overlaps || cashBloated ? "FAIL" : "PASS")} (AvatarOvrOverlap={overlaps}, CashSize={cashW:0}x{cashH:0}, AvSize={av.rect.width:0}x{av.rect.height:0}, OvrSize={ovr.rect.width:0}x{ovr.rect.height:0})";
        }

        private string VerifyWideViewportFraming(List<string> errors)
        {
            if (_safeRoot == null) return "WIDE_VIEWPORT=FAIL";
            float w = _safeRoot.rect.width;
            float h = _safeRoot.rect.height;
            float ratio = h > 0 ? w / h : 0f;
            bool ok = w <= 830f && ratio <= 0.60f;
            if (!ok) errors.Add($"[VIEWPORT] Wide window SafeRoot stretched to {w:0}x{h:0} (ratio {ratio:0.00})!");
            return $"WIDE_VIEWPORT={(ok ? "PASS" : "FAIL")} (SafeRoot={w:0}x{h:0}, ratio={ratio:0.000}, Screen={Screen.width}x{Screen.height})";
        }

        private string VerifyVisibleBounds(string tag, List<string> errors)
        {
            if (_safeRoot == null) return $"{tag}_BOUNDS=SKIP";
            Rect safeR = GetWorldRect(_safeRoot);
            Button[] buttons = _safeRoot.GetComponentsInChildren<Button>(false);
            int overflowCount = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                RectTransform brt = buttons[i].GetComponent<RectTransform>();
                if (brt == null || brt.rect.width <= 1f || brt.rect.height <= 1f) continue;
                Rect br = GetWorldRect(brt);
                if (br.xMin < safeR.xMin - 8f || br.xMax > safeR.xMax + 8f)
                {
                    overflowCount++;
                    if (overflowCount <= 3)
                        errors.Add($"[BOUNDS:{tag}] Button '{buttons[i].name}' overflows SafeRoot horizontally ({br.xMin:0}..{br.xMax:0} vs {safeR.xMin:0}..{safeR.xMax:0})");
                }
            }
            return $"{tag}_BOUNDS={(overflowCount == 0 ? "PASS" : $"WARN({overflowCount})")}";
        }

        private static Rect GetWorldRect(RectTransform rt)
        {
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }
    }
}
#endif
