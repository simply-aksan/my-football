using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {
        // =====================================================================
        // FC 26 / FC 27 GAME POPUPS & MODALS:
        // - 28-Country Flag Grid Picker
        // - Opening Scouting Showcase & Multi-League Club Offers
        // - Dynamic Illustrated Story Event Popups (Money/Fame/Skill/Trust)
        // - FC 27 TransferRoom Live Negotiation
        // - FC 26 Social Media Comments Thread
        // - Mid-Career Character Appearance Studio
        // =====================================================================

        private void ShowNationalityPickerModal(Action<int> onPickedIndex)
        {
            List<string> nats = _world.nationalities;
            RectTransform scrollContent = OpenScrollableModalCard("SELECT COUNTRY / NATIONAL TEAM (28 NATIONS)");
            UIStyle.CreateText("Sub", scrollContent, "Your chosen country determines your World Cup National Team & regional scouting links:", 16, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            for (int r = 0; r < nats.Count; r += 2)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"NatGrid_{r}", scrollContent, 10f, true);
                for (int c = 0; c < 2 && (r + c) < nats.Count; c++)
                {
                    int idx = r + c;
                    string nat = nats[idx];
                    bool selected = idx == _draftNatIndex;

                    Image btnBg = UIStyle.CreatePanel($"NP_{nat}", row, selected ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard, true);
                    Sprite sp = UIStyle.LoadUISprite(selected ? "card_focus_cyan" : "card_hairline");
                    if (sp != null) { btnBg.sprite = sp; btnBg.type = Image.Type.Sliced; btnBg.color = Color.white; }

                    LayoutElement le = btnBg.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 68f;
                    le.preferredHeight = 68f;
                    le.flexibleWidth = 1f;

                    Button b = btnBg.gameObject.AddComponent<Button>();
                    b.targetGraphic = btnBg;
                    btnBg.gameObject.AddComponent<ButtonPunch>();
                    b.onClick.AddListener(() => onPickedIndex?.Invoke(idx));

                    HorizontalLayoutGroup hlg = btnBg.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(14, 14, 10, 10);
                    hlg.spacing = 12f;
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;

                    UIStyle.CreateFlagIcon("Flg", btnBg.transform, nat, 52f, 35f);
                    Text t = UIStyle.CreateText("Nm", btnBg.transform, nat, 19, selected ? UIStyle.AccentCyanFocus : UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                }
            }

            UIStyle.CreateGhostButton("CloseNat", scrollContent, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        private void ShowOpeningClubOffersModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            if (s.openingOffers == null || s.openingOffers.Count == 0)
                _engine.GenerateOpeningClubOffers();

            RectTransform scrollContent = OpenScrollableModalCard("SCOUTING SHOWCASE  •  CHOOSE STARTING CLUB");

            Transform banner = UIStyle.CreateIllustratedCard("TrialBanner", scrollContent, "evt_scouting_trial", out _, pad: 18, spacing: 8f, scrimAlpha: 0.65f);
            RectTransform bRow = UIStyle.CreateHorizontalRow("BRow", banner, 14f, false);
            Sprite myPort = UIStyle.ResolvePlayerPortrait(s, null);
            UIStyle.CreateSpriteThumbnail("Av", bRow, myPort, 84f, UIStyle.AccentGold);
            RectTransform bCol = UIStyle.CreateRect("BCol", bRow);
            bCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup bv = bCol.gameObject.AddComponent<VerticalLayoutGroup>();
            bv.spacing = 4f;
            UIStyle.CreateEyebrow(bCol, $"OVR {s.GetOverall()} {s.position}  •  AGE {s.age}  •  {ConfigAndSaveService.GetOriginStoryTitle(s.originStory).ToUpperInvariant()}", UIStyle.AccentGold);
            UIStyle.CreateText("BT", bCol, $"{s.playerName}'s Contract Offers", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BD", bCol, "Scouts from Asia & Europe watched your trial! Start as an immediate Starter or test yourself at a European giant:", 15, UIStyle.TextSecondary);

            for (int i = 0; i < s.openingOffers.Count; i++)
            {
                OpeningClubOffer off = s.openingOffers[i];
                string offerId = off.offerId;
                ClubConfig club = _world.GetClub(off.clubId);

                UIStyle.CreateCard($"OpenOff_{i}", scrollContent, out _, 18, 8f, i == 0 ? (Color?)null : null, elevated: true);
                Transform oc = scrollContent.Find($"OpenOff_{i}");

                RectTransform top = UIStyle.CreateHorizontalRow("Top", oc, 14f, false);
                UIStyle.CreateClubCrest("Cr", top, club, 64f, off.divisionTier);

                RectTransform col = UIStyle.CreateRect("Col", top);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 3f;

                Color tierCol = off.divisionTier == 1 ? UIStyle.AccentGold : (off.divisionTier == 2 ? UIStyle.AccentCyanFocus : UIStyle.AccentEmerald);
                UIStyle.CreateEyebrow(col, $"{off.leagueName.ToUpperInvariant()}  •  TEAM OVR {off.clubRating}  •  FAC LV.{off.facilities}/5", tierCol);
                UIStyle.CreateText("CN", col, off.clubName, 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("Terms", col, $"Role: {off.promisedRole.ToString().ToUpperInvariant()}   •   Wage: ${off.weeklySalary:N0}/wk   •   Sign Bonus: +${off.signingBonus:N0}", 16, UIStyle.AccentGold, useMono: true);

                UIStyle.CreateText("Pitch", oc, $"{off.pitchSummary}\nPosition Rival ({s.position}) OVR: {off.rivalOverall}", 15, UIStyle.TextSecondary);

                UIStyle.CreatePrimaryButton($"Sign_{i}", oc, $"SIGN WITH {club?.shortName ?? off.clubName}  (+${off.signingBonus:N0})", () =>
                {
                    string msg = _engine.AcceptOpeningClubOffer(offerId);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(msg, 3.2f);
                    RefreshCareerHub(animateTabFade: true);
                }, 62f, iconKey: "ball");
            }
        }

        private void ShowStoryEventPopupModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.pendingPopupEvent == null || !s.pendingPopupEvent.active) return;
            CareerStoryEvent ev = s.pendingPopupEvent;

            RectTransform scrollContent = OpenScrollableModalCard($"UNEXPECTED CAREER EVENT  •  {ev.categoryTag}");

            // Context Trigger Pill (shows how Money + Fame + Skill shaped this event!)
            if (!string.IsNullOrEmpty(ev.triggerContext))
            {
                UIStyle.CreatePillBadge("CtxBadge", scrollContent, ev.triggerContext, new Color(0.06f, 0.22f, 0.26f, 0.92f), UIStyle.AccentCyanFocus, 13, 0f, 32f, useMono: true);
            }

            // Dramatic 16:9 Cutscene Artwork
            Transform artBanner = UIStyle.CreateIllustratedCard("StoryArt", scrollContent, string.IsNullOrEmpty(ev.artKey) ? "evt_press_conference" : ev.artKey, out _, pad: 20, spacing: 10f, scrimAlpha: 0.45f);
            artBanner.gameObject.AddComponent<LayoutElement>().minHeight = 230f;

            RectTransform heroOverlay = UIStyle.CreateHorizontalRow("HRow", artBanner, 14f, false);
            Sprite pSp = UIStyle.ResolvePlayerPortrait(s, _engine.GetUserClub());
            UIStyle.CreateSpriteThumbnail("Me", heroOverlay, pSp, 80f, UIStyle.AccentGold);
            if (!string.IsNullOrEmpty(ev.targetClubId))
            {
                ClubConfig tClub = _world.GetClub(ev.targetClubId);
                if (tClub != null) UIStyle.CreateClubCrest("TCr", heroOverlay, tClub, 72f, s.GetClubTier(ev.targetClubId));
            }
            RectTransform tCol = UIStyle.CreateRect("TCol", heroOverlay);
            tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup tv = tCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4f;
            UIStyle.CreateText("Headline", tCol, ev.headline, 25, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);

            UIStyle.CreateCard("NarrativeBox", scrollContent, out _, 18, 8f);
            Transform nb = scrollContent.Find("NarrativeBox");
            UIStyle.CreateText("Narr", nb, ev.narrative, 18, UIStyle.TextPrimary);

            UIStyle.CreateEyebrow(scrollContent, "CHOOSE YOUR RESPONSE", UIStyle.AccentGold);
            string[] pArchetypes = { "MAVERICK", "VIRTUOSO", "HEARTBEAT" };
            for (int i = 0; i < 3; i++)
            {
                int choiceIdx = i;
                string lbl = ev.optionLabels != null && i < ev.optionLabels.Length ? ev.optionLabels[i] : "Choose";
                string sub = ev.optionSubtitles != null && i < ev.optionSubtitles.Length ? ev.optionSubtitles[i] : "";
                int cost = (!_mod.freeShopItems && ev.optionCosts != null && i < ev.optionCosts.Length) ? ev.optionCosts[i] : 0;
                bool canAfford = cost <= 0 || s.money >= cost;
                string fullTxt = canAfford
                    ? $"[{pArchetypes[i]}]  {lbl}\n{sub}"
                    : $"[{pArchetypes[i]}]  {lbl}  [NEED ${cost:N0}]\n{sub}";

                Button optBtn = (i == 0 && canAfford)
                    ? UIStyle.CreatePrimaryButton($"EvOpt_{i}", scrollContent, fullTxt, () => FinishStoryChoice(choiceIdx), 80f)
                    : UIStyle.CreateSecondaryButton($"EvOpt_{i}", scrollContent, fullTxt, () => FinishStoryChoice(choiceIdx), 80f);
                optBtn.interactable = canAfford;
            }
        }

        private void FinishStoryChoice(int idx)
        {
            string res = _engine.ResolveStoryPopupEvent(idx);
            if (_engine.Save != null && _engine.Save.pendingPopupEvent != null && _engine.Save.pendingPopupEvent.active)
            {
                ShowToast(res, 2.8f);
                return;
            }
            ConfigAndSaveService.SaveCareer(_engine.Save);
            CloseModal();
            ShowToast(res, 3.2f);
            RefreshCareerHub();
        }

        private void ShowDilemmaModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.activeDilemma == null || !s.activeDilemma.active) return;

            RectTransform sc = OpenScrollableModalCard($"MEDIA & DRESSING ROOM  •  {s.activeDilemma.source}");
            Transform hero = UIStyle.CreateIllustratedCard("DilArt", sc, "evt_press_conference", out _, pad: 20, spacing: 8f, scrimAlpha: 0.62f);
            UIStyle.CreateText("DH", hero, s.activeDilemma.headline, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateText("DP", hero, s.activeDilemma.prompt, 18, UIStyle.TextSecondary);

            string[] pTags = { "MAVERICK", "VIRTUOSO", "HEARTBEAT" };
            for (int i = 0; i < 3; i++)
            {
                int choiceIdx = i;
                string lbl = s.activeDilemma.optionLabels[i];
                string eff = s.activeDilemma.optionEffects[i];
                UIStyle.CreateSecondaryButton($"DOpt_{i}", sc, $"[{pTags[i]}]  {lbl}\n{eff}", () =>
                {
                    string res = _engine.ResolveDilemma(choiceIdx);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(res, 3.0f);
                    RefreshCareerHub();
                }, 78f);
            }
            UIStyle.CreateGhostButton("Later", sc, "Decide Later", UIStyle.TextMuted, CloseModal, 52f);
        }

        private void ShowMatchObjectivesModal(MatchContext ctx)
        {
            if (ctx == null || ctx.matchObjectives == null) return;
            Transform card = OpenModalCard(ctx.isRivalryMatch ? $"DERBY OBJECTIVES  •  {ctx.rivalryLabel}" : "MATCHDAY OBJECTIVES", "bg_matchday_tunnel");
            for (int i = 0; i < ctx.matchObjectives.Count; i++)
            {
                MatchObjective mo = ctx.matchObjectives[i];
                UIStyle.CreateText($"MO_{i}", card, $"• {mo.description}\n   Reward: +${mo.rewardMoney:N0}  •  +{mo.rewardXp} XP  •  +{mo.rewardPersonality}", 18, UIStyle.TextPrimary);
            }
            UIStyle.CreatePrimaryButton("PlayNow", card, "PLAY 2D MATCH NOW", () => { CloseModal(); StartLiveMatch(ctx); }, 70f, iconKey: "ball");
            UIStyle.CreateSecondaryButton("CloseObj", card, "Back to Central", CloseModal, 58f);
        }

        private void ShowTransferRoomNegotiationModal(TransferOffer offer)
        {
            CareerSaveData s = _engine.Save;
            if (s == null || offer == null) return;
            ClubConfig club = _world.GetClub(offer.clubId);

            RectTransform sc = OpenScrollableModalCard("FC TRANSFER ROOM  •  LIVE CONTRACT NEGOTIATION");
            Transform banner = UIStyle.CreateIllustratedCard("TRBanner", sc, "evt_transfer_room", out _, pad: 20, spacing: 10f, scrimAlpha: 0.62f);

            RectTransform top = UIStyle.CreateHorizontalRow("Top", banner, 14f, false);
            UIStyle.CreateClubCrest("Cr", top, club, 70f, offer.divisionTier);
            RectTransform col = UIStyle.CreateRect("Col", top);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 4f;
            UIStyle.CreateEyebrow(col, $"ON CALL WITH {offer.clubName.ToUpperInvariant()}  •  ENHANCED BY TRANSFERROOM", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("OfferClub", col, $"{offer.clubName}  (OVR {offer.clubRating})", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BaseTerms", col, $"Tabled Wage: ${offer.weeklySalary:N0}/wk  •  Bonus: ${offer.goalBonus:N0}  •  Role: {offer.promisedRole}", 16, UIStyle.AccentGold, useMono: true);

            string tension = s.agentTier >= 2 ? "TENSION: LOW (Strong Agent Leverage)" : "TENSION: MODERATE (Hire Tier 2+ Agent for Safer Hardball)";
            UIStyle.CreatePillBadge("TensPill", banner, tension, new Color(0.06f, 0.22f, 0.26f, 0.9f), UIStyle.AccentCyanFocus, 13, 0f, 32f, useMono: true);

            UIStyle.CreatePrimaryButton("AcceptDirect", sc, $"ACCEPT TABLED OFFER (${offer.weeklySalary:N0}/wk)", () =>
            {
                string msg = _engine.AcceptTransferOffer(offer.id);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                ShowToast(msg, 3.0f);
                RefreshCareerHub();
            }, 68f);

            UIStyle.CreateEyebrow(sc, "COUNTER-OFFER STRATEGIES", UIStyle.AccentGold);

            int wSafe = Mathf.RoundToInt(offer.weeklySalary * 1.12f);
            UIStyle.CreateSecondaryButton("Neg0", sc, $"SAFE COUNTER: ${wSafe:N0}/wk + $8,000 Signing Fee\n~90%+ Acceptance Chance", () => RunNeg(offer.id, 0), 72f);

            int wMid = Mathf.RoundToInt(offer.weeklySalary * 1.25f);
            UIStyle.CreateSecondaryButton("Neg1", sc, $"ASSERTIVE COUNTER: ${wMid:N0}/wk + $16,000 Signing Fee\n~70%+ Acceptance Chance", () => RunNeg(offer.id, 1), 72f);

            int wHard = Mathf.RoundToInt(offer.weeklySalary * 1.42f);
            UIStyle.CreatePrestigeButton("Neg2", sc, $"HARDBALL DEMAND: ${wHard:N0}/wk + $30,000 Signing Fee\nHigh Reward — Risk of Club Walking Away!", () => RunNeg(offer.id, 2), 74f);

            UIStyle.CreateGhostButton("CancelTR", sc, "Leave Negotiation Table", UIStyle.TextSecondary, CloseModal, 54f);
        }

        private void RunNeg(string offerId, int style)
        {
            string res = _engine.NegotiateTransferRoomOffer(offerId, style);
            _leagueFilterTier = _engine.GetUserDivisionTier();
            ConfigAndSaveService.SaveCareer(_engine.Save);
            CloseModal();
            ShowToast(res, 3.2f);
            RefreshCareerHub();
        }

        private void ShowSocialCommentsModal(SocialPost post)
        {
            if (post == null) return;
            CareerSaveData s = _engine.Save;
            RectTransform sc = OpenScrollableModalCard($"SOCIAL THREAD  •  {post.handle}");
            UIStyle.CreateCard("OrigPost", sc, out _, 18, 8f, elevated: true);
            Transform op = sc.Find("OrigPost");
            UIStyle.CreateEyebrow(op, $"{post.authorName}  ({post.handle})", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("B", op, post.body, 18, UIStyle.TextPrimary);
            UIStyle.CreateText("M", op, $"♡ {FormatCompactNumber(post.likes)} Likes   •   #{post.tag}", 15, UIStyle.AccentGold, useMono: true);

            UIStyle.CreateEyebrow(sc, "TOP FAN & PUNDIT REPLIES", UIStyle.TextMuted);
            string pName = s != null ? s.playerName : "this kid";
            string cShort = _engine.GetUserClub()?.shortName ?? "FC";
            string[] handles = { "@UltraCurva99", "@TacticsGuru", $"@{cShort}_Xtra", "@WonderkidScout" };
            string[] replies =
            {
                $"Generational aura! {pName} moves different when the lights are brightest. #{cShort}",
                $"Look at the numbers and Dynamic OVR progression — European giants are definitely watching closely.",
                $"Give {pName} a lifetime contract right now before Fabrizio drops a Here We Go!!",
                $"Mentality monster. Keep stacking training drills and trophies!"
            };
            for (int i = 0; i < handles.Length; i++)
            {
                UIStyle.CreateAccentTimelineCard($"Rep_{i}", sc, i == 0 ? UIStyle.AccentEmerald : UIStyle.AccentCyanFocus, $"♡ {(420 - i * 83)}", handles[i], replies[i]);
            }
            UIStyle.CreateSecondaryButton("CloseSoc", sc, "Close Comments", CloseModal, 58f);
        }

        private void ShowEditAppearanceModal()
        {
            ShowEditAppearanceModalInternal(preserveScroll: false);
        }

        private void ShowEditAppearanceModalInternal(bool preserveScroll)
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            if (s.appearance == null) s.appearance = new CharacterAppearance();
            s.appearance.isCustom = true;

            if (preserveScroll && _modalLayer != null)
            {
                ScrollRect prevSr = _modalLayer.GetComponentInChildren<ScrollRect>();
                if (prevSr != null) _editAppScrollPos = prevSr.verticalNormalizedPosition;
            }
            else
            {
                _editAppScrollPos = 1f;
            }

            RectTransform sc = OpenScrollableModalCard("LOCKER ROOM  •  CUSTOMIZE PRO APPEARANCE");
            ClubConfig club = _engine.GetUserClub();

            RectTransform prevRow = UIStyle.CreateHorizontalRow("PrevRow", sc, 16f, false);
            Sprite sp = CharacterPortraitRenderer.GetPortrait(s.appearance, club, s.nationality, s.manager.isActive);
            UIStyle.CreateSpriteThumbnail("BigPrev", prevRow, sp, 160f, UIStyle.AccentCyanFocus);

            RectTransform pCol = UIStyle.CreateRect("PCol", prevRow);
            pCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup pv = pCol.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.spacing = 8f;
            UIStyle.CreateText("Nm", pCol, s.playerName, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("Sub", pCol, "Update your hairstyle, beard, goggles, headband, or hair dye anytime:", 16, UIStyle.TextSecondary);
            UIStyle.CreateSecondaryButton("Rnd", pCol, "Randomize Style", () =>
            {
                CharacterPortraitRenderer.Randomize(s.appearance);
                ShowEditAppearanceModalInternal(preserveScroll: true);
            }, 48f);

            BuildCharacterCustomizerControls(sc, s.appearance, () => ShowEditAppearanceModalInternal(preserveScroll: true));

            UIStyle.CreatePrimaryButton("SaveLook", sc, "SAVE APPEARANCE", () =>
            {
                ConfigAndSaveService.SaveCareer(s);
                CloseModal();
                RefreshCareerHub();
                ShowToast("Appearance updated!");
            }, 66f);

            ScrollRect curSr = _modalLayer != null ? _modalLayer.GetComponentInChildren<ScrollRect>() : null;
            if (curSr != null)
            {
                Canvas.ForceUpdateCanvases();
                curSr.verticalNormalizedPosition = Mathf.Clamp01(_editAppScrollPos);
            }
        }

        private void ShowPlayerProfileModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            RectTransform card = OpenScrollableModalCard(s.manager.isActive ? "MANAGER PROFILE" : "PLAYER PROFILE");

            PlayerCardWidget.Build(card, s.playerName, s.nationality, s.position,
                s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall(),
                s.stats, _engine.GetUserClub(), _engine.GetUserDivisionTier(), s.manager.isActive, height: 340f, avatarArtKey: s.GetAvatarArtKey(), customAppearance: s.appearance);

            RadarChartGraphic.BuildWidget(card, s.stats, height: 225f);

            UIStyle.CreateText("OwnInfo", card, $"Career: {s.careerAppearances} Apps • {s.careerGoals}G • {s.careerAssists}A • {s.awards.Count} Honors • Agent Tier {s.agentTier}", 17, UIStyle.TextSecondary, TextAnchor.MiddleCenter, useMono: true);
            UIStyle.CreateSecondaryButton("EditAppBtn", card, "Customize Character Look", ShowEditAppearanceModal, 56f);
            UIStyle.CreatePrimaryButton("CloseProf", card, "Close", CloseModal, 60f);
        }

        private void ShowPostMatchModal(MatchOutcome o)
        {
            if (o == null) return;
            RectTransform card = OpenScrollableModalCard(o.isWorldCupMatch ? "WORLD CUP FULL TIME" : "FULL TIME REPORT");
            Transform hero = UIStyle.CreateIllustratedCard("FTBanner", card, "bg_matchday_tunnel", out _, pad: 22, spacing: 10f, scrimAlpha: 0.72f);

            string hName = !string.IsNullOrEmpty(o.fixture.homeDisplayName) ? o.fixture.homeDisplayName : _world.GetClub(o.fixture.homeClubId)?.name;
            string aName = !string.IsNullOrEmpty(o.fixture.awayDisplayName) ? o.fixture.awayDisplayName : _world.GetClub(o.fixture.awayClubId)?.name;

            UIStyle.CreateText("Score", hero, $"{o.homeGoals}  —  {o.awayGoals}", 56, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
            UIStyle.CreateText("Teams", hero, $"{hName}  vs  {aName}", 20, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (!string.IsNullOrEmpty(o.penaltySummary))
            {
                UIStyle.CreateText("Pens", hero, o.penaltySummary, 18, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            }

            if (o.isManagerMatch) UIStyle.CreateText("MRes", card, "Squad morale, club budget & board confidence updated.", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            else if (o.userPlayed)
            {
                string motm = o.userMotm ? "   ★ MAN OF THE MATCH" : "";
                int totalXp = Mathf.RoundToInt(Mathf.Max(14f, o.xpEarned) * _engine.GetTotalXpMultiplier());
                UIStyle.CreateText("Stats", card, $"Rating {o.userRating:0.0}{motm}\n{o.userGoals} Goals   •   {o.userAssists} Assists   •   +{totalXp} XP", 20, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                if (!string.IsNullOrEmpty(o.objectivesSummary))
                {
                    UIStyle.CreateDivider(card);
                    UIStyle.CreateEyebrow(card, $"MATCH OBJECTIVES ({o.objectivesCompletedCount}/3)", o.objectivesCompletedCount == 3 ? UIStyle.AccentEmerald : UIStyle.AccentGold, TextAnchor.MiddleCenter);
                    UIStyle.CreateText("ObjSum", card, o.objectivesSummary, 16, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
                }
                if (o.maverickEarned > 0 || o.virtuosoEarned > 0 || o.heartbeatEarned > 0)
                {
                    UIStyle.CreateText("PersEarn", card, $"Personality: +{o.maverickEarned} Maverick  •  +{o.virtuosoEarned} Virtuoso  •  +{o.heartbeatEarned} Heartbeat", 15, UIStyle.AccentSky, TextAnchor.MiddleCenter, useMono: true);
                }
            }
            else UIStyle.CreateText("NoPlay", card, "You did not feature in this fixture.", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreatePrimaryButton("OkBtn", card, "CONTINUE", () =>
            {
                CloseModal();
                if (_engine.Save != null && _engine.Save.pendingPopupEvent != null && _engine.Save.pendingPopupEvent.active)
                    ShowStoryEventPopupModal();
            }, 72f);
        }

        private void ShowRetireConfirmationModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.manager.isActive) return;
            RectTransform sc = OpenScrollableModalCard("CONFIRM RETIREMENT");
            UIStyle.CreateText("Warn", sc,
                $"Are you sure you want to retire {s.playerName} (Age {s.age}, OVR {s.GetOverall()}) from playing?\n\nYou will immediately receive Head Coach job offers to continue your legacy in Manager Mode.",
                19, UIStyle.TextPrimary, TextAnchor.MiddleCenter);
            UIStyle.CreateDangerButton("ConfirmRetire", sc, "YES, RETIRE & BECOME MANAGER", () =>
            {
                _engine.RetireCareer();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                RefreshCareerHub();
            }, 68f);
            UIStyle.CreateSecondaryButton("CancelRetire", sc, "Keep Playing Career", CloseModal, 60f);
        }

        private void ShowClubSquadModal(string clubId)
        {
            CareerSaveData s = _engine.Save;
            ClubConfig club = _world.GetClub(clubId);
            if (s == null || club == null) return;

            int tier = s.GetClubTier(clubId);
            int rating = s.GetClubRating(clubId);
            int fac = s.GetClubFacilities(clubId, club.facilities);
            DivisionConfig div = _world.GetDivision(tier);
            List<SquadMember> squad = _engine.GetClubSquad(clubId);

            RectTransform scrollContent = OpenScrollableModalCard("CLUB & TACTICAL SQUAD INSPECTOR");
            RectTransform hdr = UIStyle.CreateHorizontalRow("CHdr", scrollContent, 14f, false);
            UIStyle.CreateClubCrest("CCr", hdr, club, 72f, tier);
            RectTransform col = UIStyle.CreateRect("Col", hdr);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 4f;
            UIStyle.CreateEyebrow(col, $"{(div != null ? div.name.ToUpperInvariant() : "LEAGUE")}  •  OVR {rating}  •  FAC LV.{fac}/5", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("CN", col, club.name, 26, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            List<ClubStanding> standings = _engine.GetSortedStandings(tier);
            for (int i = 0; i < standings.Count; i++)
            {
                if (standings[i].clubId == clubId)
                {
                    ClubStanding st = standings[i];
                    string formStr = (st.recentForm != null && st.recentForm.Count > 0) ? string.Join(" ", st.recentForm) : "—";
                    UIStyle.CreateText("CRec", col, $"Rank #{i + 1}  •  {st.won}W-{st.drawn}D-{st.lost}L ({st.points} pts)  •  Form: {formStr}", 16, UIStyle.TextSecondary, useMono: true);
                    break;
                }
            }

            if (!s.manager.isActive && clubId != s.contract.clubId)
            {
                bool alreadyTarget = s.targetClub != null && s.targetClub.clubId == clubId;
                UIStyle.CreatePrestigeButton("SetTgtBtn", scrollContent,
                    alreadyTarget ? "CURRENT DREAM TARGET CLUB ★" : $"SET {club.shortName} AS DREAM TARGET CLUB", () =>
                    {
                        ShowToast(_engine.SetTargetClub(clubId));
                        ConfigAndSaveService.SaveCareer(s);
                        CloseModal();
                        RefreshCareerHub();
                    }, 58f);
            }

            // Visual 4-3-3 Squad Formation Pitch right inside ANY inspected club!
            SquadFormationPitchWidget.Build(scrollContent, squad, s, club, "", null);

            UIStyle.CreateDivider(scrollContent);
            RenderSquadRosterInto(scrollContent, squad, "");
            UIStyle.CreateSecondaryButton("CloseSq", scrollContent, "Close", CloseModal, 60f);
        }

        private void ShowTargetClubPickerModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            RectTransform scrollContent = OpenScrollableModalCard("CHOOSE DREAM TARGET CLUB");
            UIStyle.CreateText("Info", scrollContent, "Select your dream destination across any division. Your Agent will assign 3 concrete milestones to unlock a guaranteed bid!", 17, UIStyle.TextSecondary);

            for (int tier = 1; tier <= 3; tier++)
            {
                DivisionConfig div = _world.GetDivision(tier);
                UIStyle.CreateDivider(scrollContent, 4f);
                UIStyle.CreateEyebrow(scrollContent, div != null ? div.name.ToUpperInvariant() : $"DIVISION {tier}", tier == 1 ? UIStyle.AccentGold : UIStyle.AccentEmerald);

                for (int i = 0; i < _world.clubs.Count; i++)
                {
                    ClubConfig c = _world.clubs[i];
                    if (s.GetClubTier(c.id) != tier || c.id == s.contract.clubId) continue;
                    string cid = c.id;
                    int rtg = s.GetClubRating(cid);
                    RectTransform r = UIStyle.CreateHorizontalRow($"TP_{cid}", scrollContent, 10f, false);
                    UIStyle.CreateClubCrest("Cr", r, c, 44f, tier);
                    Text nm = UIStyle.CreateText("N", r, $"{c.name}  (OVR {rtg})", 19, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    nm.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    Button pick = UIStyle.CreateSecondaryButton("Pick", r, "TARGET", () =>
                    {
                        ShowToast(_engine.SetTargetClub(cid));
                        ConfigAndSaveService.SaveCareer(s);
                        CloseModal();
                        RefreshCareerHub();
                    }, 48f);
                    pick.GetComponent<LayoutElement>().minWidth = 128f;
                    pick.GetComponent<LayoutElement>().preferredWidth = 128f;
                }
            }
            UIStyle.CreateGhostButton("CancelPick", scrollContent, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        private RectTransform OpenScrollableModalCard(string title)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.86f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Image shell = UIStyle.CreatePanel("ModalShell", _modalLayer, UIStyle.SurfaceElevated, true);
            Sprite sp = UIStyle.LoadUISprite("card_elevated");
            if (sp != null) { shell.sprite = sp; shell.type = Image.Type.Sliced; shell.color = Color.white; }

            RectTransform rt = shell.rectTransform;
            rt.anchorMin = new Vector2(0.04f, 0.05f);
            rt.anchorMax = new Vector2(0.96f, 0.95f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            shell.gameObject.AddComponent<PanelFadeIn>();

            ScrollRect sr = UIStyle.CreateVerticalScrollView("ModalScroll", shell.transform, out RectTransform content, 12f, 20);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            UIStyle.CreateEyebrow(content, title, UIStyle.AccentGold, TextAnchor.MiddleCenter);
            return content;
        }

        private void ShowSeasonSummaryModal()
        {
            RectTransform card = OpenScrollableModalCard($"SEASON {_engine.Save.seasonNumber} AWARDS CEREMONY");
            Transform banner = UIStyle.CreateIllustratedCard("GalaArt", card, "bg_awards_gala", out _, pad: 18, spacing: 10f, scrimAlpha: 0.58f);
            RectTransform icRow = UIStyle.CreateHorizontalRow("CerIcons", banner, 14f, false);
            UIStyle.CreateArtThumbnail("T1", icRow, "trophy_ballondor", 76f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T2", icRow, "trophy_continental", 76f, UIStyle.BorderHairline);
            UIStyle.CreateArtThumbnail("T3", icRow, "trophy_goldenboot", 76f, UIStyle.AccentGold);

            UIStyle.CreateText("Body", card, _engine.Save.pendingSeasonSummaryText, 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            UIStyle.CreatePrimaryButton("NextSeasonBtn", card, "BEGIN NEXT SEASON", () =>
            {
                _engine.StartNextSeason();
                _leagueFilterTier = _engine.GetUserDivisionTier();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                RefreshCareerHub();
            }, 72f);
        }

        private void ShowRetiredModal()
        {
            CareerSaveData s = _engine.Save;
            RectTransform card = OpenScrollableModalCard("HALL OF FAME  •  CAREER LEGACY");
            Transform banner = UIStyle.CreateIllustratedCard("RetBanner", card, "bg_awards_gala", out _, pad: 20, spacing: 12f, scrimAlpha: 0.65f);
            RectTransform r = UIStyle.CreateHorizontalRow("HR", banner, 14f, false);
            UIStyle.CreateArtThumbnail("A", r, "trophy_ballondor", 84f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("B", r, "trophy_worldcup", 84f, UIStyle.AccentGold);

            UIStyle.CreateText("Legacy", card,
                $"{s.playerName} ({s.position})  •  {s.nationality}\n" +
                $"Retired Age {s.age} ({s.seasonNumber} Seasons)  •  Final OVR {s.GetOverall()}\n" +
                $"{s.careerAppearances} Apps  •  {s.careerGoals} Goals  •  {s.careerAssists} Assists\n" +
                $"{s.international.caps} Int'l Caps  •  {s.international.worldCupTitles} World Cups\n" +
                $"{s.awards.Count} Honors  •  Net Worth ${s.money:N0}",
                20, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            UIStyle.CreatePrimaryButton("GoMgr", card, "TRANSITION TO MANAGER CAREER", ShowManagerJobModal, 74f);
            UIStyle.CreateSecondaryButton("BackTitle", card, "Return to Save Slots", ShowTitleScreen, 64f);
        }

        private void ShowManagerJobModal()
        {
            RectTransform card = OpenScrollableModalCard("MANAGERIAL OFFERS");
            List<ManagerJobOffer> offers = _engine.Save.manager.jobOffers;
            if (offers == null || offers.Count == 0) offers = _engine.GenerateManagerJobOffers();

            UIStyle.CreateText("Intro", card, "Select a club to take over as Head Coach:", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            for (int i = 0; i < offers.Count; i++)
            {
                ManagerJobOffer job = offers[i];
                string cid = job.clubId;
                UIStyle.CreateSecondaryButton($"Job_{cid}", card, $"{job.clubName}  (Div {job.divisionTier} • OVR {job.clubRating})\nTransfer Budget: ${job.transferBudget:N0}", () =>
                {
                    string res = _engine.StartManagerCareer(cid);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    _activeTab = CareerTab.Home;
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(res);
                    RefreshCareerHub();
                }, 80f);
            }
            UIStyle.CreateGhostButton("CancelMgr", card, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        private Transform OpenModalCard(string title, string bgArtKey = null)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.84f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Transform card;
            if (!string.IsNullOrEmpty(bgArtKey))
            {
                card = UIStyle.CreateIllustratedCard("ModalCard", _modalLayer, bgArtKey, out _, pad: 24, spacing: 14f, scrimAlpha: 0.78f);
            }
            else
            {
                Image cardImg = UIStyle.CreateCard("ModalCard", _modalLayer, out _, 24, 14f, elevated: true);
                card = cardImg.transform;
            }

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.08f);
            rt.anchorMax = new Vector2(0.95f, 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            card.gameObject.AddComponent<PanelFadeIn>();

            UIStyle.CreateEyebrow(card, title, UIStyle.AccentGold, TextAnchor.MiddleCenter);
            return card;
        }

        private void CloseModal()
        {
            if (_modalLayer == null) return;
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(false);
        }
    }
}
