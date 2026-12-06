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
        // v6.0 MODALS & INTERACTIVE CEREMONIES:
        // - 48-Nation Flag & Confederation Grid Picker
        // - Post-Trial Opening Club & Academy Loan Offers Modal
        // - Interactive 3-Tab World Gala (Ballon d'Or Top-10 Meritocracy, Golden Shoe, FIFPRO World XI)
        // - 11-League Dream Target Club Picker (202 Real Clubs)
        // - Live TransferRoom Counter-Negotiation & Story Cutscene Popups
        // =====================================================================

        private void ShowNationalityPickerModal(Action<int> onPickedIndex)
        {
            List<string> nats = _world.nationalities;
            RectTransform scrollContent = OpenScrollableModalCard($"SELECT COUNTRY / NATIONAL TEAM ({nats.Count} NATIONS)");
            UIStyle.CreateText("Sub", scrollContent, "Your chosen country determines your FIFA World Cup, EURO / Asian Cup / Copa America / AFCON / Piala AFF National Team & early scouting paths:", 15, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            for (int r = 0; r < nats.Count; r += 2)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"NatGrid_{r}", scrollContent, 10f, true);
                for (int c = 0; c < 2 && (r + c) < nats.Count; c++)
                {
                    int idx = r + c;
                    string nat = nats[idx];
                    NationConfig nc = _world.GetNation(nat);
                    bool selected = idx == _draftNatIndex;

                    Image btnBg = UIStyle.CreatePanel($"NP_{nat}", row, selected ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard, true);
                    Sprite sp = UIStyle.LoadUISprite(selected ? "card_focus_cyan" : "card_hairline");
                    if (sp != null) { btnBg.sprite = sp; btnBg.type = Image.Type.Sliced; btnBg.color = Color.white; }

                    LayoutElement le = btnBg.gameObject.AddComponent<LayoutElement>();
                    le.minWidth = 0f;
                    le.preferredWidth = 0f;
                    le.minHeight = 70f;
                    le.preferredHeight = 70f;
                    le.flexibleWidth = 1f;
                    le.flexibleHeight = 0f;

                    Button b = btnBg.gameObject.AddComponent<Button>();
                    b.targetGraphic = btnBg;
                    btnBg.gameObject.AddComponent<ButtonPunch>();
                    b.onClick.AddListener(() => onPickedIndex?.Invoke(idx));

                    HorizontalLayoutGroup hlg = btnBg.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(12, 12, 8, 8);
                    hlg.spacing = 10f;
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;

                    UIStyle.CreateFlagIcon("Flg", btnBg.transform, nat, 48f, 32f);
                    RectTransform col = UIStyle.CreateRect("Col", btnBg.transform);
                    col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                    cv.spacing = 1f;
                    UIStyle.CreateText("Nm", col, nat, 17, selected ? UIStyle.AccentCyanFocus : UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("Cf", col, $"{nc.confederation} • OVR {nc.rating}", 12, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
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
            RectTransform bRow = UIStyle.CreateHorizontalRow("BRow", banner, 12f, false);
            Sprite myPort = UIStyle.ResolvePlayerPortrait(s, null, forcedOutfit: PortraitOutfitMode.NationalTeam);
            UIStyle.CreateSpriteThumbnail("Av", bRow, myPort, 84f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("ScoutAv", bRow, "npc_chief_scout", 84f, UIStyle.AccentCyanFocus);
            RectTransform bCol = UIStyle.CreateRect("BCol", bRow);
            bCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup bv = bCol.gameObject.AddComponent<VerticalLayoutGroup>();
            bv.spacing = 4f;

            string trialBadge = s.trialCompleted ? $"TRIAL {s.trialRating:0.0} RTG ({s.trialGoals}G {s.trialAssists}A)  •  " : "";
            UIStyle.CreateEyebrow(bCol, $"{trialBadge}OVR {s.GetOverall()} {s.position}  •  AGE {s.age}", UIStyle.AccentGold);
            UIStyle.CreateText("BT", bCol, $"{s.playerName}'s Realistic Opening Contracts", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BD", bCol, "Zero unrealistic instant Tier-S shortcuts — earn your rise from Liga 2 / Liga 1 / Championship / Challengers, or sign an Academy + 1-Season Loan Deal!", 14, UIStyle.TextSecondary);

            for (int i = 0; i < s.openingOffers.Count; i++)
            {
                OpeningClubOffer off = s.openingOffers[i];
                string offerId = off.offerId;
                ClubConfig club = _world.GetClub(off.clubId);

                UIStyle.CreateRarityCard($"OpenOff_{i}", scrollContent, off.isAcademyLoanOffer ? UIStyle.AccentGold : UIStyle.AccentCyanFocus, out _, 18, 8f, isGoldPrestige: off.isAcademyLoanOffer);
                Transform oc = scrollContent.Find($"OpenOff_{i}");

                RectTransform top = UIStyle.CreateHorizontalRow("Top", oc, 14f, false);
                UIStyle.CreateClubCrest("Cr", top, club, 64f, off.divisionTier);

                RectTransform col = UIStyle.CreateRect("Col", top);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 3f;

                Color tierCol = off.isAcademyLoanOffer ? UIStyle.AccentGold : UIStyle.AccentCyanFocus;
                UIStyle.CreateEyebrow(col, $"{off.leagueName.ToUpperInvariant()}  •  TEAM OVR {off.clubRating}  •  FAC LV.{off.facilities}/5", tierCol);
                UIStyle.CreateText("CN", col, off.clubName, 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("Terms", col, $"Role: {off.promisedRole.ToString().ToUpperInvariant()}   •   Wage: ${off.weeklySalary:N0}/wk   •   Bonus: +${off.signingBonus:N0}", 15, UIStyle.AccentGold, useMono: true);

                UIStyle.CreateText("Pitch", oc, $"{off.pitchSummary}\nPosition Rival ({s.position}) OVR: {off.rivalOverall}", 15, UIStyle.TextSecondary);

                string btnLbl = off.isAcademyLoanOffer
                    ? $"SIGN {off.parentClubName} ACADEMY + LOAN (+${off.signingBonus:N0})"
                    : $"SIGN WITH {club?.shortName ?? off.clubName}  (+${off.signingBonus:N0})";

                UIStyle.CreatePrimaryButton($"Sign_{i}", oc, btnLbl, () =>
                {
                    UISoundFX.PlayCoin();
                    string msg = _engine.AcceptOpeningClubOffer(offerId);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    SyncSelectedLeagueToUserClub();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(msg, 3.2f);
                    RefreshCareerHub(animateTabFade: true);
                }, 68f, iconKey: "ball", addSheen: i == 0 || off.isAcademyLoanOffer);
            }
        }

        private void ShowStoryEventPopupModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.pendingPopupEvent == null || !s.pendingPopupEvent.active) return;
            CareerStoryEvent ev = s.pendingPopupEvent;

            RectTransform scrollContent = OpenScrollableModalCard($"UNEXPECTED CAREER EVENT  •  {ev.categoryTag}", 0.21f, 0.79f);

            if (!string.IsNullOrEmpty(ev.triggerContext))
            {
                UIStyle.CreatePillBadge("CtxBadge", scrollContent, ev.triggerContext, new Color(0.10f, 0.18f, 0.11f, 0.96f), UIStyle.AccentEmerald, 13, 0f, 32f, useMono: true);
            }

            Transform artBanner = UIStyle.CreateIllustratedCard("StoryArt", scrollContent, string.IsNullOrEmpty(ev.artKey) ? "evt_press_conference" : ev.artKey, out _, pad: 20, spacing: 10f, scrimAlpha: 0.45f);
            artBanner.gameObject.AddComponent<LayoutElement>().minHeight = 230f;

            RectTransform heroOverlay = UIStyle.CreateHorizontalRow("HRow", artBanner, 12f, false);
            PortraitOutfitMode evOutfit = ev.id == "pop_nt_boss"
                ? PortraitOutfitMode.NationalTeam
                : (ev.id == "pop_vip_gala" ? PortraitOutfitMode.GalaTuxedo : PortraitOutfitMode.AutoClub);
            Sprite pSp = UIStyle.ResolvePlayerPortrait(s, _engine.GetUserClub(), forcedOutfit: evOutfit);
            UIStyle.CreateSpriteThumbnail("Me", heroOverlay, pSp, 92f, UIStyle.AccentGold);
            if (!string.IsNullOrEmpty(ev.npcPortraitKey))
            {
                UIStyle.CreateArtThumbnail("Npc", heroOverlay, ev.npcPortraitKey, 92f, UIStyle.AccentCyanFocus);
            }
            else if (!string.IsNullOrEmpty(ev.targetClubId))
            {
                ClubConfig tClub = _world.GetClub(ev.targetClubId);
                if (tClub != null) UIStyle.CreateClubCrest("TCr", heroOverlay, tClub, 76f, s.GetClubTier(ev.targetClubId));
            }
            RectTransform tCol = UIStyle.CreateRect("TCol", heroOverlay);
            tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup tv = tCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4f;
            UIStyle.CreateText("Headline", tCol, ev.headline, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);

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
            UISoundFX.PlayConfirm();
            ConfigAndSaveService.SaveCareer(_engine.Save);
            CloseModal();
            ShowToast(res, 3.2f);
            RefreshCareerHub();
        }

        private void ShowDilemmaModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.activeDilemma == null || !s.activeDilemma.active) return;

            RectTransform sc = OpenScrollableModalCard($"MEDIA & DRESSING ROOM  •  {s.activeDilemma.source}", 0.22f, 0.78f);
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
            UIStyle.CreateEyebrow(col, $"TRANSFER FEE AGREED: ${FormatCompactNumber(offer.transferFee)}  •  {offer.leagueName}", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("OfferClub", col, $"{offer.clubName}  (OVR {offer.clubRating})", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BaseTerms", col, $"Tabled Wage: ${offer.weeklySalary:N0}/wk  •  Bonus: ${offer.goalBonus:N0}  •  Role: {offer.promisedRole}", 16, UIStyle.AccentGold, useMono: true);

            string tension = s.agentTier >= 2 ? "TENSION: LOW (Strong Agent Leverage)" : "TENSION: MODERATE (Hire Tier 2+ Agent for Safer Hardball)";
            UIStyle.CreatePillBadge("TensPill", banner, tension, new Color(0.10f, 0.18f, 0.11f, 0.94f), UIStyle.AccentEmerald, 13, 0f, 32f, useMono: true);

            UIStyle.CreatePrimaryButton("AcceptDirect", sc, $"ACCEPT TABLED OFFER (${offer.weeklySalary:N0}/wk)", () =>
            {
                string msg = _engine.AcceptTransferOffer(offer.id);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                SyncSelectedLeagueToUserClub();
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
            SyncSelectedLeagueToUserClub();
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
                $"Look at the season output and League Coefficient impact — Ballon d'Or voters have to pay attention.",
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

            RectTransform sc = OpenScrollableModalCard("VIP BARBER & PRO STYLE STUDIO");
            ClubConfig club = _engine.GetUserClub();

            RectTransform prevRow = UIStyle.CreateHorizontalRow("PrevRow", sc, 16f, false);
            bool effCapt = _studioCaptainPreview || _engine.IsPlayerCaptainForOutfit(_studioOutfitPreview);
            bool effAge = _studioAgingPreview || (s.age >= 32 && s.appearance.enableAging);
            Sprite sp = CharacterPortraitRenderer.GetPortrait(s.appearance, club, s.nationality, _studioOutfitPreview, effCapt, effAge);
            UIStyle.CreateCircularPortrait("BigPrev", prevRow, sp, 198f, UIStyle.AccentEmerald);

            RectTransform pCol = UIStyle.CreateRect("PCol", prevRow);
            pCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup pv = pCol.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.spacing = 6f;
            RectTransform hdrBadge = UIStyle.CreateHorizontalRow("BStudRow", pCol, 10f, false);
            UIStyle.CreateArtThumbnail("BarIc", hdrBadge, "icon_barber_studio", 46f, UIStyle.AccentGold);
            Text nmTxt = UIStyle.CreateText("Nm", hdrBadge, s.playerName.ToUpperInvariant(), 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            nmTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIStyle.CreateText("Sub", pCol, $"Cash: ${s.money:N0}  •  Fame: {FormatCompactNumber(s.fans)} Fans\nBasic styles are FREE anytime. Signature dyes, carbon mask & tattoos unlock via Cash or Fame!", 15, UIStyle.Hex("#CBD5E1"));
            UIStyle.CreateSecondaryButton("Rnd", pCol, "Randomize Unlocked Look", () =>
            {
                CharacterPortraitRenderer.Randomize(s.appearance, unlockedFreeOnly: true);
                ShowEditAppearanceModalInternal(preserveScroll: true);
            }, 44f);

            BuildStudioOutfitPreviewBar(sc, () => ShowEditAppearanceModalInternal(preserveScroll: true));
            BuildCharacterCustomizerControls(sc, s.appearance, () => ShowEditAppearanceModalInternal(preserveScroll: true), isInCareerBarber: true);

            // VIP Barber Vault Unlock Section
            List<BarberStyleItem> vipCatalog = _engine.GetBarberUnlockCatalog();
            int lockedRemaining = 0;
            for (int i = 0; i < vipCatalog.Count; i++)
                if (!_engine.IsBarberStyleUnlocked(vipCatalog[i].category, vipCatalog[i].optionIndex)) lockedRemaining++;

            if (lockedRemaining > 0)
            {
                UIStyle.CreateDivider(sc, 6f);
                UIStyle.CreateEyebrow(sc, $"VIP BARBER & INK VAULT ({lockedRemaining} SIGNATURE ITEMS LOCKED)", UIStyle.AccentGold);
                for (int i = 0; i < vipCatalog.Count; i++)
                {
                    BarberStyleItem item = vipCatalog[i];
                    if (_engine.IsBarberStyleUnlocked(item.category, item.optionIndex)) continue;
                    string sId = item.styleId;
                    int price = _mod.freeShopItems ? 0 : item.cost;
                    RectTransform vRow = UIStyle.CreateHorizontalRow($"Vip_{sId}", sc, 10f, false);
                    RectTransform vc = UIStyle.CreateRect("VC", vRow);
                    vc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup vlv = vc.gameObject.AddComponent<VerticalLayoutGroup>();
                    vlv.spacing = 2f;
                    UIStyle.CreateText("VN", vc, $"★ {item.displayName}", 17, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("VD", vc, $"{item.description} (Free at {FormatCompactNumber(item.freeAtFans)} Fans)", 14, UIStyle.Hex("#CBD5E1"));

                    Button uBtn = s.money >= price
                        ? UIStyle.CreatePrestigeButton("Unlock", vRow, price == 0 ? "FREE" : $"${FormatCompactNumber(price)}", () =>
                        {
                            UISoundFX.PlayCoin();
                            string msg = _engine.UnlockBarberStyle(sId);
                            if (item.category == "HAIR_COLOR") s.appearance.hairColor = item.optionIndex;
                            else if (item.category == "ACCESSORY") s.appearance.accessory = item.optionIndex;
                            ConfigAndSaveService.SaveCareer(s);
                            ShowToast(msg, 2.8f);
                            ShowEditAppearanceModalInternal(preserveScroll: true);
                        }, 50f)
                        : UIStyle.CreateSecondaryButton("NoCash", vRow, $"${FormatCompactNumber(price)}", () => ShowToast($"Need ${price:N0} or {item.freeAtFans:N0} Fans!"), 50f);
                    uBtn.GetComponent<LayoutElement>().minWidth = 136f;
                    uBtn.GetComponent<LayoutElement>().preferredWidth = 136f;
                }
            }

            UIStyle.CreatePrimaryButton("SaveLook", sc, "SAVE APPEARANCE", () =>
            {
                ConfigAndSaveService.SaveCareer(s);
                CloseModal();
                RefreshCareerHub();
                ShowToast("Pro look updated!");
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

            PortraitOutfitMode profOutfit = s.manager.isActive ? PortraitOutfitMode.ManagerSuit : (s.worldCup != null && s.worldCup.active ? PortraitOutfitMode.NationalTeam : PortraitOutfitMode.AutoClub);
            PlayerCardWidget.Build(card, s.playerName, s.nationality, s.position,
                s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall(),
                s.stats, _engine.GetUserClub(), _engine.GetUserDivisionTier(), s.manager.isActive, height: 344f, avatarArtKey: s.GetAvatarArtKey(),
                customAppearance: s.appearance, forcedOutfit: profOutfit,
                showCaptainArmband: _engine.IsPlayerCaptainForOutfit(profOutfit),
                showAging: s.age >= 32 && s.appearance != null && s.appearance.enableAging);

            RadarChartGraphic.BuildWidget(card, s.stats, height: 225f);

            UIStyle.CreateText("OwnInfo", card,
                $"Value: ${FormatCompactNumber(s.marketValue)}  •  Career: {s.careerAppearances} Apps • {s.careerGoals}G • {s.careerAssists}A • {s.awards.Count} Honors\n" +
                $"National Team ({s.nationality}): {s.international.caps} Senior Caps ({s.international.goals}G) • {s.international.youthCaps} U-23 Caps",
                16, UIStyle.TextSecondary, TextAnchor.MiddleCenter, useMono: true);
            UIStyle.CreatePrestigeButton("EditAppBtn", card, "OPEN VIP BARBER & STYLE STUDIO", ShowEditAppearanceModal, 60f);
            UIStyle.CreatePrimaryButton("CloseProf", card, "Close", CloseModal, 60f);
        }

        private void ShowPostMatchModal(MatchOutcome o)
        {
            if (o == null) return;
            string hdrTitle = o.isScoutingTrialMatch ? "GLOBAL SCOUTING TRIAL COMPLETE"
                : (o.isWorldCupMatch || o.isInternationalMatch ? "INTERNATIONAL FULL TIME" : "FULL TIME REPORT");
            RectTransform card = OpenScrollableModalCard(hdrTitle, 0.19f, 0.81f);
            Transform hero = UIStyle.CreateIllustratedCard("FTBanner", card, o.isScoutingTrialMatch ? "evt_scouting_trial" : "bg_matchday_tunnel", out _, pad: 22, spacing: 10f, scrimAlpha: 0.72f);

            string hName = o.fixture != null && !string.IsNullOrEmpty(o.fixture.homeDisplayName) ? o.fixture.homeDisplayName : _world.GetClub(o.fixture?.homeClubId)?.name;
            string aName = o.fixture != null && !string.IsNullOrEmpty(o.fixture.awayDisplayName) ? o.fixture.awayDisplayName : _world.GetClub(o.fixture?.awayClubId)?.name;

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
            }
            else UIStyle.CreateText("NoPlay", card, "You did not feature in this fixture.", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            string contLbl = (_engine.Save != null && _engine.Save.awaitingOpeningClubChoice) ? "VIEW SCOUTING CONTRACT OFFERS" : "CONTINUE";
            UIStyle.CreatePrimaryButton("OkBtn", card, contLbl, () =>
            {
                CloseModal();
                if (_engine.Save != null && _engine.Save.awaitingOpeningClubChoice)
                    ShowOpeningClubOffersModal();
                else if (_engine.Save != null && _engine.Save.pendingPopupEvent != null && _engine.Save.pendingPopupEvent.active)
                    ShowStoryEventPopupModal();
            }, 72f);
        }

        private void ShowRetireConfirmationModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null || s.manager.isActive) return;
            RectTransform sc = OpenScrollableModalCard("CONFIRM RETIREMENT", 0.30f, 0.70f);
            UIStyle.CreateText("Warn", sc,
                $"Are you sure you want to retire {s.playerName} (Age {s.age}, OVR {s.GetOverall()}) from playing?\n\nYou will immediately receive Head Coach job offers across global leagues to continue your legacy in Manager Mode.",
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
            string lgId = s.GetClubLeagueId(clubId, club.leagueId);
            LeagueConfig lg = _world.GetLeague(lgId);
            List<SquadMember> squad = _engine.GetClubSquad(clubId);

            RectTransform scrollContent = OpenScrollableModalCard("CLUB & TACTICAL SQUAD INSPECTOR");
            RectTransform hdr = UIStyle.CreateHorizontalRow("CHdr", scrollContent, 14f, false);
            UIStyle.CreateClubCrest("CCr", hdr, club, 72f, tier);
            RectTransform col = UIStyle.CreateRect("Col", hdr);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 4f;
            UIStyle.CreateEyebrow(col, $"{(lg != null ? lg.name.ToUpperInvariant() : "LEAGUE")}  •  OVR {rating}  •  FAC LV.{fac}/5", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("CN", col, club.name, 26, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            List<ClubStanding> standings = _engine.GetSortedStandingsByLeague(lgId);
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

            SquadFormationPitchWidget.Build(scrollContent, squad, s, club, "", null);
            UIStyle.CreateDivider(scrollContent);
            RenderSquadRosterInto(scrollContent, squad, "");
            UIStyle.CreateSecondaryButton("CloseSq", scrollContent, "Close", CloseModal, 60f);
        }

        private void ShowTargetClubPickerModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            if (string.IsNullOrEmpty(_targetPickerLeagueId)) _targetPickerLeagueId = "lg_epl";

            RectTransform scrollContent = OpenScrollableModalCard("CHOOSE DREAM TARGET CLUB (11 LEAGUES)");
            UIStyle.CreateText("Info", scrollContent, "Filter by league below and select your dream club. Your Agent will build 3 concrete milestones to force an official contract bid!", 15, UIStyle.TextSecondary);

            // League selector chips (rows of 4)
            for (int rs = 0; rs < _world.leagues.Count; rs += 4)
            {
                RectTransform lRow = UIStyle.CreateHorizontalRow($"TPLg_{rs}", scrollContent, 6f);
                int end = Mathf.Min(rs + 4, _world.leagues.Count);
                for (int i = rs; i < end; i++)
                {
                    LeagueConfig lc = _world.leagues[i];
                    string lid = lc.id;
                    bool sel = lid == _targetPickerLeagueId;
                    if (sel) UIStyle.CreatePrimaryButton($"TPL_{lid}", lRow, lc.shortName, () => { _targetPickerLeagueId = lid; ShowTargetClubPickerModal(); }, 46f);
                    else UIStyle.CreateSecondaryButton($"TPL_{lid}", lRow, lc.shortName, () => { _targetPickerLeagueId = lid; ShowTargetClubPickerModal(); }, 46f);
                }
            }

            LeagueConfig activeLg = _world.GetLeague(_targetPickerLeagueId);
            UIStyle.CreateDivider(scrollContent, 3f);
            UIStyle.CreateEyebrow(scrollContent, $"{activeLg?.name.ToUpperInvariant()}  •  COEFF x{(activeLg != null ? activeLg.leagueCoefficient : 1f):0.0}", UIStyle.AccentGold);

            for (int i = 0; i < _world.clubs.Count; i++)
            {
                ClubConfig c = _world.clubs[i];
                if (s.GetClubLeagueId(c.id, c.leagueId) != _targetPickerLeagueId || c.id == s.contract.clubId) continue;
                string cid = c.id;
                int rtg = s.GetClubRating(cid);
                bool unlocked = _engine.IsClubUnlockedBySteppingStoneGate(c);
                RectTransform r = UIStyle.CreateHorizontalRow($"TP_{cid}", scrollContent, 10f, false);
                UIStyle.CreateClubCrest("Cr", r, c, 44f, c.divisionTier);
                string gateTag = unlocked ? "" : (rtg >= 85 ? "  [GATE 78+]" : "  [GATE 71+]");
                Text nm = UIStyle.CreateText("N", r, $"{c.name}  (OVR {rtg}){gateTag}", 17, unlocked ? UIStyle.TextPrimary : UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
                nm.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                Button pick = UIStyle.CreateSecondaryButton("Pick", r, unlocked ? "TARGET" : "PLAN", () =>
                {
                    ShowToast(_engine.SetTargetClub(cid));
                    ConfigAndSaveService.SaveCareer(s);
                    CloseModal();
                    RefreshCareerHub();
                }, 48f);
                pick.GetComponent<LayoutElement>().minWidth = 128f;
                pick.GetComponent<LayoutElement>().preferredWidth = 128f;
            }

            UIStyle.CreateGhostButton("CancelPick", scrollContent, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        // =====================================================================
        // INTERACTIVE 3-TAB WORLD GALA & SEASON CEREMONY
        // =====================================================================
        private void ShowWorldGalaLeaderboardModal()
        {
            BuildGalaModalContents(isSeasonEndGate: false);
        }

        private void ShowSeasonSummaryModal()
        {
            BuildGalaModalContents(isSeasonEndGate: true);
        }

        private void BuildGalaModalContents(bool isSeasonEndGate)
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;

            bool isCompactGala = !isSeasonEndGate && s.lastBallonDorRanking != null && s.lastBallonDorRanking.Count <= 5;
            RectTransform card = OpenScrollableModalCard($"SEASON {s.seasonNumber} WORLD FOOTBALL AWARDS GALA", isCompactGala ? 0.22f : 0.045f, isCompactGala ? 0.78f : 0.955f);
            Transform banner = UIStyle.CreateIllustratedCard("GalaArt", card, "evt_luxury_gala", out _, pad: 20, spacing: 10f, scrimAlpha: 0.52f);
            UIStyle.CreateEyebrow(banner, "THÉÂTRE DU CHÂTELET  •  GLOBAL MERITOCRACY CEREMONY", UIStyle.AccentGold, TextAnchor.MiddleCenter);
            RectTransform icRow = UIStyle.CreateHorizontalRow("CerIcons", banner, 10f, false);
            Sprite galaMe = UIStyle.ResolvePlayerPortrait(s, _engine.GetUserClub(), forcedOutfit: PortraitOutfitMode.GalaTuxedo);
            UIStyle.CreateSpriteThumbnail("GalaMe", icRow, galaMe, 86f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T1", icRow, "trophy_ballondor", 70f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T2", icRow, "trophy_playmaker", 70f, UIStyle.AccentCyanFocus);
            UIStyle.CreateArtThumbnail("T3", icRow, "trophy_kopa", 70f, UIStyle.AccentCyanFocus);
            UIStyle.CreateArtThumbnail("T4", icRow, "trophy_yashin", 70f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T5", icRow, "trophy_club_worldcup", 70f, UIStyle.AccentGold);

            if (!s.manager.isActive && s.lastBallonDorRanking != null && s.lastBallonDorRanking.Count > 0)
            {
                RectTransform gTabs = UIStyle.CreateHorizontalRow("GalaTabs", card, 8f);
                string[] tabNames = { "BALLON D'OR TOP 10", "HONORS & SHOE", "FIFPRO WORLD XI" };
                for (int i = 0; i < tabNames.Length; i++)
                {
                    int tIdx = i;
                    bool act = _galaModalTab == tIdx;
                    if (act) UIStyle.CreatePrestigeButton($"GT_{tIdx}", gTabs, tabNames[i], () => { _galaModalTab = tIdx; BuildGalaModalContents(isSeasonEndGate); }, 52f);
                    else UIStyle.CreateSecondaryButton($"GT_{tIdx}", gTabs, tabNames[i], () => { _galaModalTab = tIdx; BuildGalaModalContents(isSeasonEndGate); }, 52f);
                }

                if (_galaModalTab == 0)
                {
                    UIStyle.CreateCard("BDTable", card, out _, 16, 6f);
                    Transform bt = card.Find("BDTable");
                    UIStyle.CreateEyebrow(bt, "BALLON D'OR VOTING  •  0% RAW OVR (40% STATS x COEFF + 40% TROPHIES + 20% CLUTCH)", UIStyle.AccentGold);
                    for (int i = 0; i < s.lastBallonDorRanking.Count; i++)
                    {
                        BallonDorNominee n = s.lastBallonDorRanking[i];
                        Color rowCol = n.isUser ? new Color(0.063f, 0.725f, 0.506f, 0.18f) : (i == 0 ? new Color(0.96f, 0.62f, 0.04f, 0.12f) : Color.clear);
                        Image rBg = UIStyle.CreatePanel($"BDR_{i}", bt, rowCol, n.isUser || i == 0);
                        VerticalLayoutGroup rv = rBg.gameObject.AddComponent<VerticalLayoutGroup>();
                        rv.padding = new RectOffset(10, 10, 8, 8);
                        rv.spacing = 2f;

                        RectTransform top = UIStyle.CreateHorizontalRow("T", rBg.transform, 8f, false);
                        UIStyle.CreateFlagIcon("Fl", top, n.nationality, 34f, 22f);
                        Text nm = UIStyle.CreateText("Nm", top, $"#{i + 1}  {n.playerName} ({n.position}, {n.clubName})", 17, n.isUser || i == 0 ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                        nm.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        UIStyle.CreateText("Pts", top, $"{n.votePoints} PTS", 18, UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                        UIStyle.CreateText("Sub", rBg.transform,
                            $"{n.leagueShort} (x{n.leagueCoefficient:0.0}) • {n.goals}G {n.assists}A {n.cleanSheets}CS • Avg {n.avgRating:0.00} • [{n.trophiesSummary}] • St:{n.statsScore} Tr:{n.trophyScore} Cl:{n.clutchScore}",
                            13, UIStyle.TextSecondary, useMono: true);
                    }
                }
                else if (_galaModalTab == 1)
                {
                    GalaAwardsDigest dg = s.lastGalaDigest ?? new GalaAwardsDigest();
                    UIStyle.CreateCard("MajWinners", card, out _, 18, 8f);
                    Transform mw = card.Find("MajWinners");
                    UIStyle.CreateEyebrow(mw, "WORLD & CONTINENTAL INDIVIDUAL WINNERS", UIStyle.AccentGold);
                    UIStyle.CreateText("W1", mw, $"Ballon d'Or:            {dg.ballonDorWinner}", 16, UIStyle.AccentGold, useMono: true);
                    UIStyle.CreateText("W2", mw, $"World Playmaker:        {dg.worldPlaymakerWinner}", 16, UIStyle.AccentCyanFocus, useMono: true);
                    UIStyle.CreateText("W3", mw, $"Kopa Trophy (U-21):     {dg.kopaWinner}", 16, UIStyle.TextPrimary, useMono: true);
                    UIStyle.CreateText("W4", mw, $"Yashin Trophy (GK):     {dg.yashinWinner}", 16, UIStyle.TextPrimary, useMono: true);
                    UIStyle.CreateText("W5", mw, $"Gerd Muller Trophy:     {dg.gerdMullerWinner}", 16, UIStyle.AccentEmerald, useMono: true);
                    UIStyle.CreateText("W6", mw, $"UEFA Player of Year:    {dg.uefaPotyWinner}", 16, UIStyle.TextSecondary, useMono: true);
                    UIStyle.CreateText("W7", mw, $"AFC Asian POTY:         {dg.afcPotyWinner}", 16, UIStyle.TextSecondary, useMono: true);
                    UIStyle.CreateText("W8", mw, $"Americas POTY:          {dg.americasPotyWinner}", 16, UIStyle.TextSecondary, useMono: true);

                    if (dg.goldenShoeTable != null && dg.goldenShoeTable.Count > 0)
                    {
                        UIStyle.CreateCard("ShoeCard", card, out _, 16, 6f);
                        Transform sh = card.Find("ShoeCard");
                        UIStyle.CreateEyebrow(sh, "WORLD GOLDEN SHOE LEADERBOARD (LEAGUE GOALS x COEFFICIENT)", UIStyle.AccentGold);
                        for (int i = 0; i < dg.goldenShoeTable.Count; i++)
                        {
                            GoldenShoeEntry gs = dg.goldenShoeTable[i];
                            UIStyle.CreateText($"GS_{i}", sh,
                                $"#{gs.rank}  {gs.playerName} ({gs.clubName}, {gs.leagueShort}) — {gs.goals}G x {gs.coefficient:0.0} = {gs.points:0.0} pts",
                                15, gs.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, gs.isUser ? FontStyle.Bold : FontStyle.Normal, useMono: true);
                        }
                    }
                }
                else
                {
                    GalaAwardsDigest dg = s.lastGalaDigest ?? new GalaAwardsDigest();
                    UIStyle.CreateCard("XICard", card, out _, 18, 8f);
                    Transform xc = card.Find("XICard");
                    UIStyle.CreateEyebrow(xc, "FIFPRO MEN'S WORLD XI (4-3-3 MERITOCRACY)", UIStyle.AccentGold);
                    if (dg.fifproWorldXi != null)
                    {
                        for (int i = 0; i < dg.fifproWorldXi.Count; i++)
                        {
                            WorldXiEntry wx = dg.fifproWorldXi[i];
                            RectTransform wr = UIStyle.CreateHorizontalRow($"WX_{i}", xc, 8f, false);
                            AddCell(wr, wx.slot.ToString(), 52f, UIStyle.AccentCyanFocus, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                            UIStyle.CreateFlagIcon("WF", wr, wx.nationality, 34f, 22f);
                            Text wn = UIStyle.CreateText("WN", wr, $"{wx.playerName}  ({wx.clubName})", 17, wx.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, wx.isUser ? FontStyle.Bold : FontStyle.Normal);
                            wn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                            UIStyle.CreateText("WS", wr, $"{Mathf.RoundToInt(wx.score)} pts", 15, UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
                        }
                    }
                }
            }

            if (isSeasonEndGate)
            {
                UIStyle.CreateCard("SumTextCard", card, out _, 18, 8f);
                Transform stc = card.Find("SumTextCard");
                UIStyle.CreateText("Body", stc, s.pendingSeasonSummaryText, 16, UIStyle.TextPrimary, TextAnchor.MiddleLeft);

                if (!s.manager.isActive && s.loan != null && s.loan.isOnLoan && s.loan.loanToBuyOffered)
                {
                    UIStyle.CreatePrestigeButton("GalaLoanBuy", card,
                        $"TRIGGER LOAN-TO-BUY AT {s.loan.loanClubName.ToUpperInvariant()} (${s.loan.loanToBuySalary:N0}/WK)", () =>
                        {
                            string lMsg = _engine.AcceptLoanToBuyPermanent();
                            _engine.StartNextSeason();
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            SyncSelectedLeagueToUserClub();
                            ConfigAndSaveService.SaveCareer(_engine.Save);
                            CloseModal();
                            ShowToast(lMsg, 3.5f);
                            RefreshCareerHub();
                        }, 70f);
                }

                UIStyle.CreatePrimaryButton("NextSeasonBtn", card, "BEGIN NEXT SEASON", () =>
                {
                    _engine.StartNextSeason();
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    SyncSelectedLeagueToUserClub();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    RefreshCareerHub();
                }, 74f);
            }
            else
            {
                UIStyle.CreatePrimaryButton("CloseGala", card, "CLOSE WORLD GALA", CloseModal, 64f);
            }
        }

        private RectTransform OpenScrollableModalCard(string title, float minY = 0.045f, float maxY = 0.955f)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0.01f, 0.02f, 0.05f, 0.88f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Image shell = UIStyle.CreatePanel("ModalShell", _modalLayer, UIStyle.SurfaceElevated, true);
            Sprite sp = UIStyle.LoadUISprite("game_panel_elevated") ?? UIStyle.LoadUISprite("card_elevated");
            if (sp != null) { shell.sprite = sp; shell.type = Image.Type.Sliced; shell.color = Color.white; }

            RectTransform rt = shell.rectTransform;
            rt.anchorMin = new Vector2(0.035f, minY);
            rt.anchorMax = new Vector2(0.965f, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            shell.gameObject.AddComponent<PanelFadeIn>();

            ScrollRect sr = UIStyle.CreateVerticalScrollView("ModalScroll", shell.transform, out RectTransform content, 14f, 22);
            VerticalLayoutGroup mVlg = content.GetComponent<VerticalLayoutGroup>();
            if (mVlg != null) mVlg.padding = new RectOffset(22, 22, 22, 44);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            UIStyle.CreateRibbonHeader(content, title, UIStyle.AccentGold);
            return content;
        }

        private void ShowRetiredModal()
        {
            CareerSaveData s = _engine.Save;
            RectTransform card = OpenScrollableModalCard("HALL OF FAME  •  CAREER LEGACY", 0.12f, 0.88f);
            Transform banner = UIStyle.CreateIllustratedCard("RetBanner", card, "evt_luxury_gala", out _, pad: 20, spacing: 12f, scrimAlpha: 0.62f);
            RectTransform r = UIStyle.CreateHorizontalRow("HR", banner, 14f, false);
            UIStyle.CreateArtThumbnail("A", r, "trophy_ballondor", 84f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("B", r, "trophy_worldcup", 84f, UIStyle.AccentGold);

            UIStyle.CreateText("Legacy", card,
                $"{s.playerName} ({s.position})  •  {s.nationality}\n" +
                $"Retired Age {s.age} ({s.seasonNumber} Seasons)  •  Final OVR {s.GetOverall()}\n" +
                $"{s.careerAppearances} Apps  •  {s.careerGoals} Goals  •  {s.careerAssists} Assists\n" +
                $"{s.international.caps} Int'l Caps  •  {s.international.worldCupTitles} World Cups  •  {s.international.continentalTitles} Continental Cups\n" +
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
                string lgLabel = !string.IsNullOrEmpty(job.leagueName) ? job.leagueName : $"Div {job.divisionTier}";
                UIStyle.CreateSecondaryButton($"Job_{cid}", card, $"{job.clubName}  ({lgLabel} • OVR {job.clubRating})\nTransfer Budget: ${job.transferBudget:N0}", () =>
                {
                    string res = _engine.StartManagerCareer(cid);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    SyncSelectedLeagueToUserClub();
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

            UIStyle.CreateRibbonHeader(card, title, UIStyle.AccentGold);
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
