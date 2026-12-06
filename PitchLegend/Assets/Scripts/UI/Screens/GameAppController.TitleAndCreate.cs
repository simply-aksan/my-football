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
        // 1. v7.0 TITLE & SAVE SLOTS SCREEN
        // =====================================================================
        private void ShowTitleScreen()
        {
            _screen = AppScreen.Title;
            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);

            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_stadium_hero", 0.44f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TitleScroll", _screenContainer, out RectTransform content, 18f, 22);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            sr.gameObject.AddComponent<PanelFadeIn>();

            RectTransform heroBlock = UIStyle.CreateRect("HeroBlock", content);
            VerticalLayoutGroup hbv = heroBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            hbv.padding = new RectOffset(8, 8, 22, 10);
            hbv.spacing = 8f;
            hbv.childControlWidth = true;
            hbv.childControlHeight = true;
            UIStyle.CreateRibbonHeader(heroBlock, "REAL WORLD FOOTBALL UNIVERSE  •  v8.0", UIStyle.AccentEmerald);
            UIStyle.CreateText("Title", heroBlock, "PITCH LEGEND", 70, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateText("Sub", heroBlock, "11 LEAGUES  •  202 CLUBS  •  48 NATIONS  •  MERITOCRATIC BALLON D'OR", 15, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

            UIStyle.CreateBroadcastSectionHeader(content, "SELECT CAREER PROFILE", UIStyle.AccentCyanFocus);

            for (int slot = 1; slot <= 3; slot++)
            {
                int slotCapture = slot;
                CareerSaveData peek = ConfigAndSaveService.LoadCareer(slotCapture);
                SaveSlotSummary sum = ConfigAndSaveService.BuildSlotSummary(peek, slot, _world);
                UIStyle.CreateCard($"Slot_{slot}", content, out _, 20, 14f, elevated: sum.exists);
                Transform card = content.Find($"Slot_{slot}");

                if (sum.exists && peek != null)
                {
                    RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 14f, false);
                    ClubConfig peekClub = _world.TryGetClub(peek.ActiveClubId);
                    Sprite avSprite = UIStyle.ResolvePlayerPortrait(peek, peekClub);
                    UIStyle.CreateCircularPortrait("Av", top, avSprite, 88f, sum.isManagerMode ? UIStyle.AccentPurple : UIStyle.AccentEmerald);

                    RectTransform metaCol = UIStyle.CreateRect("MetaCol", top);
                    metaCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup mv = metaCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    mv.spacing = 4f;
                    string tag = sum.isManagerMode ? "HEAD COACH" : (sum.isRetired ? "LEGEND RETIRED" : sum.positionLabel);
                    UIStyle.CreateEyebrow(metaCol, $"SLOT {slot}  •  {tag}  •  AGE {sum.age}", sum.isManagerMode ? UIStyle.AccentPurple : UIStyle.AccentCyanFocus);

                    RectTransform nameFlagRow = UIStyle.CreateHorizontalRow("NFRow", metaCol, 8f, false);
                    nameFlagRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                    UIStyle.CreateFlagIcon("Flg", nameFlagRow, peek.nationality, 36f, 24f);
                    Text pNameTxt = UIStyle.CreateText("Name", nameFlagRow, sum.playerName.ToUpperInvariant(), 25, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true, outline: true);
                    UIStyle.EnsureLayoutElement(pNameTxt).flexibleWidth = 1f;

                    RectTransform clubLine = UIStyle.CreateHorizontalRow("CLine", metaCol, 8f, false);
                    clubLine.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                    if (peekClub != null) UIStyle.CreateClubCrest("Cr", clubLine, peekClub, 32f, peek.GetClubTier(peek.ActiveClubId));
                    Text cTxt = UIStyle.CreateText("Club", clubLine, $"{sum.clubName}  •  S{sum.seasonNumber} WK {sum.currentWeek}", 18, UIStyle.Hex("#CBD5E1"), TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.EnsureLayoutElement(cTxt).flexibleWidth = 1f;

                    UIStyle.CreateOvrShield("SlotOvr", top, sum.overall, sum.isManagerMode ? "MGR" : sum.positionLabel, 70f, 82f);

                    RectTransform btnRow = UIStyle.CreateHorizontalRow("Actions", card, 12f, false);
                    Button playCarBtn = UIStyle.CreatePrimaryButton("ContinueBtn", btnRow, "PLAY CAREER", () =>
                    {
                        UISoundFX.PlayConfirm();
                        CareerSaveData loaded = ConfigAndSaveService.LoadCareer(slotCapture);
                        if (loaded != null)
                        {
                            _engine = new CareerEngine(_world, _mod, loaded);
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            SyncSelectedLeagueToUserClub();
                            _activeTab = CareerTab.Home;
                            _clubSubTab = ClubSubTab.PitchXI;
                            _socialCarouselIndex = 0;
                            EnterCareerHub();
                        }
                    }, 74f, iconKey: "ball", addSheen: true);
                    UIStyle.EnsureLayoutElement(playCarBtn).flexibleWidth = 1f;

                    Button delBtn = UIStyle.CreateDangerButton("DeleteBtn", btnRow, "DELETE", () =>
                    {
                        ConfigAndSaveService.DeleteCareer(slotCapture);
                        ShowToast($"Slot {slotCapture} deleted.");
                        ShowTitleScreen();
                    }, 74f);
                    LayoutElement delLe = UIStyle.EnsureLayoutElement(delBtn);
                    delLe.minWidth = 186f;
                    delLe.preferredWidth = 186f;
                    delLe.flexibleWidth = 0f;
                }
                else
                {
                    RectTransform emptyRow = UIStyle.CreateHorizontalRow("ERow", card, 14f, false);
                    RectTransform eCol = UIStyle.CreateRect("ECol", emptyRow);
                    eCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup ev = eCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    ev.spacing = 4f;
                    UIStyle.CreateEyebrow(eCol, $"CAREER SLOT {slot}", UIStyle.AccentGold);
                    UIStyle.CreateText("EmptyTitle", eCol, "START NEW FOOTBALL LEGACY", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);

                    Button newBtn = UIStyle.CreatePrestigeButton("NewBtn", emptyRow, "+ NEW PRO", () =>
                    {
                        UISoundFX.PlayConfirm();
                        _selectedSlotForCreate = slotCapture;
                        _draftAgeManualOverride = false;
                        _draftOriginIndex = 0;
                        _draftAge = ConfigAndSaveService.GetOriginDefaultAge(OriginStory.CleanSlate);
                        if (_draftAppearance == null) _draftAppearance = new CharacterAppearance();
                        _draftAppearance.isCustom = true;
                        _createScrollPos = 1f;
                        ShowCreatePlayerScreen();
                    }, 66f);
                    newBtn.GetComponent<LayoutElement>().minWidth = 220f;
                    newBtn.GetComponent<LayoutElement>().preferredWidth = 220f;
                }
            }
        }

        // =====================================================================
        // 2. MODULAR CHARACTER CREATOR, 48-NATION FLAG PICKER & STARTING AGE
        // =====================================================================
        private void ShowCreatePlayerScreen()
        {
            if (_screen == AppScreen.CreatePlayer && _screenContainer != null)
            {
                Transform prevScrollTf = _screenContainer.Find("CreateScroll");
                if (prevScrollTf != null)
                {
                    ScrollRect prevSr = prevScrollTf.GetComponent<ScrollRect>();
                    if (prevSr != null) _createScrollPos = prevSr.verticalNormalizedPosition;
                }
            }
            _screen = AppScreen.CreatePlayer;
            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);
            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_locker_room", 0.74f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("CreateScroll", _screenContainer, out RectTransform content, 16f, 22);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            Array positions = Enum.GetValues(typeof(PlayerPosition));
            Array archs = Enum.GetValues(typeof(PlayerArchetype));
            Array origins = Enum.GetValues(typeof(OriginStory));
            List<string> nats = _world.nationalities != null && _world.nationalities.Count > 0
                ? _world.nationalities
                : new List<string> { "Indonesia", "England", "Spain", "Brazil" };

            _draftNatIndex = Mathf.Clamp(_draftNatIndex, 0, nats.Count - 1);
            _draftOriginIndex = Mathf.Clamp(_draftOriginIndex, 0, origins.Length - 1);
            if (_draftAppearance == null) _draftAppearance = new CharacterAppearance();
            _draftAppearance.isCustom = true;

            PlayerPosition previewPos = (PlayerPosition)positions.GetValue(_draftPosIndex);
            PlayerArchetype previewArch = (PlayerArchetype)archs.GetValue(_draftArchIndex);
            OriginStory previewOrigin = (OriginStory)origins.GetValue(_draftOriginIndex);

            if (!_draftAgeManualOverride)
                _draftAge = ConfigAndSaveService.GetOriginDefaultAge(previewOrigin);
            _draftAge = Mathf.Clamp(_draftAge, 16, 28);

            string currentNat = nats[_draftNatIndex];
            PlayerStats previewStats = new PlayerStats();
            int baseSh = 50, basePa = 50, baseDr = 50, basePc = 52, basePh = 48, baseDf = 46;
            switch (previewPos)
            {
                case PlayerPosition.ST: baseSh += 7; basePc += 4; baseDr += 3; baseDf -= 8; break;
                case PlayerPosition.LW:
                case PlayerPosition.RW: basePc += 8; baseDr += 7; baseSh += 3; baseDf -= 7; break;
                case PlayerPosition.CAM: basePa += 7; baseDr += 6; baseSh += 4; baseDf -= 5; break;
                case PlayerPosition.CM: basePa += 6; basePh += 4; baseDr += 3; baseDf += 3; break;
                case PlayerPosition.CDM: baseDf += 7; basePh += 6; basePa += 4; baseSh -= 5; break;
                case PlayerPosition.CB: baseDf += 9; basePh += 8; baseSh -= 9; baseDr -= 6; break;
                case PlayerPosition.LB:
                case PlayerPosition.RB: basePc += 6; baseDf += 6; basePh += 4; baseSh -= 5; break;
                case PlayerPosition.GK: baseDf += 10; basePh += 7; basePa += 2; baseSh -= 12; baseDr -= 8; break;
            }
            switch (previewArch)
            {
                case PlayerArchetype.Finisher: baseSh += 6; basePc += 2; break;
                case PlayerArchetype.Playmaker: basePa += 6; baseDr += 4; break;
                case PlayerArchetype.Speedster: basePc += 7; baseDr += 4; break;
                case PlayerArchetype.Wall: baseDf += 6; basePh += 6; break;
                case PlayerArchetype.AllRounder: baseSh += 2; basePa += 2; baseDr += 2; basePc += 2; basePh += 2; baseDf += 2; break;
            }
            if (previewOrigin == OriginStory.GreatExpectations) { baseSh += 3; basePa += 3; baseDr += 3; basePc += 3; basePh += 3; baseDf += 3; }
            else if (previewOrigin == OriginStory.ClimbToTheTop) { baseSh -= 2; basePa -= 2; baseDr -= 2; basePc -= 2; basePh -= 2; baseDf -= 2; }
            else if (previewOrigin == OriginStory.ReturnToGlory) { basePa += 4; basePh += 4; baseDf += 4; }
            int agePol = Mathf.Clamp((_draftAge - 17) / 2, 0, 4);
            basePa += agePol; basePh += agePol;
            if (previewPos == PlayerPosition.CB || previewPos == PlayerPosition.LB || previewPos == PlayerPosition.RB || previewPos == PlayerPosition.CDM || previewPos == PlayerPosition.GK) baseDf += agePol;
            else baseSh += agePol;

            previewStats.shooting = new AttributeValue(baseSh);
            previewStats.passing = new AttributeValue(basePa);
            previewStats.dribbling = new AttributeValue(baseDr);
            previewStats.pace = new AttributeValue(basePc);
            previewStats.physical = new AttributeValue(basePh);
            previewStats.defending = new AttributeValue(baseDf);

            UIStyle.CreateRibbonHeader(content, "PRO FOOTBALL CHARACTER CREATION STUDIO", UIStyle.AccentCyanFocus);
            Transform cardStage = UIStyle.CreateIllustratedCard("ProStage", content, "bg_locker_room", out _, pad: 14, spacing: 8f, scrimAlpha: 0.48f);
            PlayerCardWidget.Build(cardStage, _draftName, currentNat, previewPos, previewStats.CalculateOverall(previewPos), previewStats, null, 3,
                _studioOutfitPreview == PortraitOutfitMode.ManagerSuit, height: 356f, customAppearance: _draftAppearance,
                forcedOutfit: _studioOutfitPreview, showCaptainArmband: _studioCaptainPreview, showAging: _studioAgingPreview);

            // Live Outfit / Captain / Aging Preview Bar right below card!
            BuildStudioOutfitPreviewBar(cardStage, ShowCreatePlayerScreen);

            // 1. MODULAR 512x512 PRO CHARACTER STUDIO (13 CATEGORIES + VISUAL GRIDS + 6 PRESETS!)
            UIStyle.CreateCard("CharStudioCard", content, out _, 22, 12f, UIStyle.SurfaceCardGlass);
            Transform csCard = content.Find("CharStudioCard");
            RectTransform csHdr = UIStyle.CreateHorizontalRow("CSHdr", csCard, 10f, false);
            Text csTitle = UIStyle.CreateEyebrow(csHdr, "PRO CHARACTER STUDIO (13 CATEGORIES)", UIStyle.AccentCyanFocus);
            csTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button rndBtn = UIStyle.CreateSecondaryButton("RndLook", csHdr, "RANDOMIZE", () =>
            {
                CharacterPortraitRenderer.Randomize(_draftAppearance, unlockedFreeOnly: true);
                ShowCreatePlayerScreen();
            }, 48f);
            LayoutElement rndLe = UIStyle.EnsureLayoutElement(rndBtn);
            rndLe.minWidth = 172f;
            rndLe.preferredWidth = 172f;
            rndLe.flexibleWidth = 0f;

            // 6 Instant Archetype Preset Chips (2 rows of 3)
            UIStyle.CreateEyebrow(csCard, "INSTANT PRO LOOK PRESETS", UIStyle.TextSecondary);
            for (int pr = 0; pr < CharacterPortraitRenderer.PresetNames.Length; pr += 3)
            {
                RectTransform pRow = UIStyle.CreateHorizontalRow($"PresetRow_{pr}", csCard, 8f);
                for (int k = pr; k < Mathf.Min(pr + 3, CharacterPortraitRenderer.PresetNames.Length); k++)
                {
                    int pIdx = k;
                    Button pBtn = UIStyle.CreateButton($"Pre_{pIdx}", pRow, CharacterPortraitRenderer.PresetNames[pIdx],
                        UIStyle.SurfaceElevated, UIStyle.AccentGold, 15,
                        () => { CharacterPortraitRenderer.ApplyPreset(_draftAppearance, pIdx); ShowCreatePlayerScreen(); }, 44f);
                    LayoutElement ple = UIStyle.EnsureLayoutElement(pBtn);
                    ple.minWidth = 0f; ple.preferredWidth = 0f; ple.flexibleWidth = 1f;
                }
            }

            BuildCharacterCustomizerControls(csCard, _draftAppearance, ShowCreatePlayerScreen, isInCareerBarber: false);

            // 2. IDENTITY, TAPPABLE 48-COUNTRY FLAG MODAL & STARTING AGE
            UIStyle.CreateCard("IdCard", content, out _, 20, 12f, UIStyle.SurfaceCardGlass);
            Transform idCard = content.Find("IdCard");
            UIStyle.CreateEyebrow(idCard, "PLAYER IDENTITY");
            InputField nameInput = UIStyle.CreateInputField("NameInput", idCard, "Enter player name...", _draftName, 70f);
            nameInput.onValueChanged.AddListener(v => _draftName = v);

            UIStyle.CreateDivider(idCard);
            UIStyle.CreateEyebrow(idCard, "NATIONALITY  •  TAP COUNTRY TO OPEN 48-NATION FLAG SELECTOR");
            RectTransform natRow = UIStyle.CreateHorizontalRow("NatRow", idCard, 10f, false);
            Button prevNat = UIStyle.CreateSecondaryButton("PrevNat", natRow, "<", () => { _draftNatIndex = (_draftNatIndex - 1 + nats.Count) % nats.Count; ShowCreatePlayerScreen(); }, 64f);
            prevNat.GetComponent<LayoutElement>().minWidth = 76f;
            prevNat.GetComponent<LayoutElement>().preferredWidth = 76f;

            Image natBtnBg = UIStyle.CreatePanel("NatPickerBtn", natRow, UIStyle.SurfaceElevated, true);
            Sprite focusSp = UIStyle.LoadUISprite("card_focus_cyan");
            if (focusSp != null) { natBtnBg.sprite = focusSp; natBtnBg.type = Image.Type.Sliced; natBtnBg.color = Color.white; }
            LayoutElement nble = natBtnBg.gameObject.AddComponent<LayoutElement>();
            nble.flexibleWidth = 1f;
            nble.minHeight = 64f;
            nble.preferredHeight = 64f;
            Button natCenterBtn = natBtnBg.gameObject.AddComponent<Button>();
            natCenterBtn.targetGraphic = natBtnBg;
            natBtnBg.gameObject.AddComponent<ButtonPunch>();
            natCenterBtn.onClick.AddListener(() => ShowNationalityPickerModal(pickedIdx =>
            {
                _draftNatIndex = pickedIdx;
                CloseModal();
                ShowCreatePlayerScreen();
            }));

            HorizontalLayoutGroup nhlg = natBtnBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            nhlg.padding = new RectOffset(16, 16, 8, 8);
            nhlg.spacing = 12f;
            nhlg.childAlignment = TextAnchor.MiddleCenter;
            nhlg.childControlWidth = true;
            nhlg.childControlHeight = true;
            nhlg.childForceExpandWidth = false;
            nhlg.childForceExpandHeight = false;

            UIStyle.CreateFlagIcon("CurFlag", natBtnBg.transform, currentNat, 50f, 34f);
            Text natLbl = UIStyle.CreateText("NatVal", natBtnBg.transform, $"{currentNat.ToUpperInvariant()}  ▾", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            natLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text tapHint = UIStyle.CreateText("TapHint", natBtnBg.transform, $"{nats.Count} FLAGS", 13, UIStyle.AccentCyanFocus, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            LayoutElement thLe = tapHint.gameObject.AddComponent<LayoutElement>();
            thLe.minWidth = 84f;
            thLe.preferredWidth = 84f;
            thLe.flexibleWidth = 0f;

            Button nextNat = UIStyle.CreateSecondaryButton("NextNat", natRow, ">", () => { _draftNatIndex = (_draftNatIndex + 1) % nats.Count; ShowCreatePlayerScreen(); }, 64f);
            nextNat.GetComponent<LayoutElement>().minWidth = 76f;
            nextNat.GetComponent<LayoutElement>().preferredWidth = 76f;

            // STARTING AGE
            UIStyle.CreateDivider(idCard);
            int originRecAge = ConfigAndSaveService.GetOriginDefaultAge(previewOrigin);
            string ageSyncTag = !_draftAgeManualOverride
                ? $"SYNCED TO ORIGIN ({originRecAge}Y)"
                : $"CUSTOM AGE (ORIGIN DEFAULT: {originRecAge}Y)";
            UIStyle.CreateEyebrow(idCard, $"STARTING AGE  •  {_draftAge} YEARS OLD  •  {ageSyncTag}", UIStyle.AccentGold);

            RectTransform ageRow = UIStyle.CreateHorizontalRow("AgeRow", idCard, 10f, false);
            Button ageMinus = UIStyle.CreateSecondaryButton("AgeDec", ageRow, "-1 YR", () =>
            {
                _draftAge = Mathf.Clamp(_draftAge - 1, 16, 28);
                _draftAgeManualOverride = true;
                ShowCreatePlayerScreen();
            }, 56f);
            ageMinus.GetComponent<LayoutElement>().minWidth = 110f;

            Text ageDisp = UIStyle.CreateText("AgeVal", ageRow, $"AGE {_draftAge}", 28, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            ageDisp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button agePlus = UIStyle.CreateSecondaryButton("AgeInc", ageRow, "+1 YR", () =>
            {
                _draftAge = Mathf.Clamp(_draftAge + 1, 16, 28);
                _draftAgeManualOverride = true;
                ShowCreatePlayerScreen();
            }, 56f);
            agePlus.GetComponent<LayoutElement>().minWidth = 110f;

            RectTransform agePresets = UIStyle.CreateHorizontalRow("AgePresets", idCard, 8f);
            int[] quickAges = { 16, 18, 21, 24 };
            for (int i = 0; i < quickAges.Length; i++)
            {
                int qa = quickAges[i];
                bool activeAge = _draftAge == qa && _draftAgeManualOverride;
                UIStyle.CreateButton($"QA_{qa}", agePresets, $"{qa} yrs",
                    activeAge ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated,
                    activeAge ? Color.white : UIStyle.TextSecondary, 15,
                    () => { _draftAge = qa; _draftAgeManualOverride = true; ShowCreatePlayerScreen(); }, 46f);
            }
            UIStyle.CreateButton("QA_Auto", agePresets, "Sync Origin",
                !_draftAgeManualOverride ? UIStyle.AccentGold : UIStyle.SurfaceElevated,
                !_draftAgeManualOverride ? UIStyle.BgCanvas : UIStyle.TextSecondary, 15,
                () => { _draftAgeManualOverride = false; _draftAge = originRecAge; ShowCreatePlayerScreen(); }, 46f);

            string agePerkNote = _draftAge <= 19
                ? "Wonderkid Window (Ages 16-19): +18% Training XP, Kopa Trophy eligibility & Lamine Yamal Senior NT Fast-Track potential!"
                : $"Seasoned Pro Maturity: +({agePol}) Starting Stat Polish & immediate stepping-stone readiness.";
            UIStyle.CreateText("AgeNote", idCard, agePerkNote, 15, UIStyle.TextSecondary);

            // 3. POSITION, ARCHETYPE & ORIGIN STORY CARD
            UIStyle.CreateCard("RoleCard", content, out _, 20, 12f, UIStyle.SurfaceCardGlass);
            Transform roleCard = content.Find("RoleCard");
            UIStyle.CreateEyebrow(roleCard, $"POSITION  •  {previewPos}");
            RectTransform posRow1 = UIStyle.CreateHorizontalRow("PosRow1", roleCard, 8f);
            RectTransform posRow2 = UIStyle.CreateHorizontalRow("PosRow2", roleCard, 8f);
            for (int i = 0; i < positions.Length; i++)
            {
                int idx = i;
                PlayerPosition p = (PlayerPosition)positions.GetValue(i);
                bool sel = idx == _draftPosIndex;
                if (sel) UIStyle.CreatePrimaryButton($"Pos_{p}", i < 5 ? posRow1 : posRow2, p.ToString(), () => { _draftPosIndex = idx; ShowCreatePlayerScreen(); }, 54f);
                else UIStyle.CreateSecondaryButton($"Pos_{p}", i < 5 ? posRow1 : posRow2, p.ToString(), () => { _draftPosIndex = idx; ShowCreatePlayerScreen(); }, 54f);
            }

            UIStyle.CreateDivider(roleCard);
            UIStyle.CreateEyebrow(roleCard, $"PLAYER ARCHETYPE  •  {previewArch}");
            RectTransform archRow = UIStyle.CreateHorizontalRow("ArchRow", roleCard, 8f);
            for (int i = 0; i < archs.Length; i++)
            {
                int idx = i;
                PlayerArchetype a = (PlayerArchetype)archs.GetValue(i);
                bool sel = idx == _draftArchIndex;
                UIStyle.CreateButton($"Arch_{a}", archRow, a.ToString(),
                    sel ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated,
                    sel ? Color.white : UIStyle.TextSecondary, 16,
                    () => { _draftArchIndex = idx; ShowCreatePlayerScreen(); }, 54f);
            }

            UIStyle.CreateDivider(roleCard);
            UIStyle.CreateEyebrow(roleCard, $"ORIGIN STORY  •  {ConfigAndSaveService.GetOriginStoryTitle(previewOrigin).ToUpperInvariant()}", UIStyle.AccentGold);
            RectTransform origRow1 = UIStyle.CreateHorizontalRow("OrigRow1", roleCard, 8f);
            RectTransform origRow2 = UIStyle.CreateHorizontalRow("OrigRow2", roleCard, 8f);
            for (int i = 0; i < origins.Length; i++)
            {
                int idx = i;
                OriginStory os = (OriginStory)origins.GetValue(i);
                bool sel = idx == _draftOriginIndex;
                UIStyle.CreateButton($"Orig_{os}", i < 2 ? origRow1 : origRow2, ConfigAndSaveService.GetOriginStoryTitle(os),
                    sel ? UIStyle.AccentGold : UIStyle.SurfaceElevated, sel ? UIStyle.BgCanvas : UIStyle.TextSecondary, 16,
                    () =>
                    {
                        _draftOriginIndex = idx;
                        if (!_draftAgeManualOverride) _draftAge = ConfigAndSaveService.GetOriginDefaultAge(os);
                        ShowCreatePlayerScreen();
                    }, 54f);
            }
            UIStyle.CreateText("OrigDesc", roleCard, ConfigAndSaveService.GetOriginStoryDesc(previewOrigin), 16, UIStyle.TextSecondary);

            // 4. LAUNCH PLAYABLE 2D GLOBAL SCOUTING TRIAL SHOWCASE!
            UIStyle.CreatePrimaryButton("StartBtn", content, "ENTER GLOBAL SCOUTING TRIAL SHOWCASE", () =>
            {
                UISoundFX.PlayConfirm();
                CareerSaveData newSave = _engine.CreateNewCareer(
                    _selectedSlotForCreate,
                    _draftName,
                    currentNat,
                    previewPos,
                    previewArch,
                    previewOrigin,
                    _draftAge,
                    _draftAppearance);
                ConfigAndSaveService.SaveCareer(newSave);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                SyncSelectedLeagueToUserClub();
                _activeTab = CareerTab.Home;
                _clubSubTab = ClubSubTab.PitchXI;
                _socialCarouselIndex = 0;
                EnterCareerHub();
            }, 88f, iconKey: "ball", addSheen: true);

            UIStyle.CreateGhostButton("BackBtn", content, "Back to Save Slots", UIStyle.TextSecondary, ShowTitleScreen, 56f, iconKey: "back");

            Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = Mathf.Clamp01(_createScrollPos);
        }

        private void BuildStudioOutfitPreviewBar(Transform parent, Action onChanged)
        {
            Color chipOffBg = UIStyle.SurfaceElevated;
            Color chipOffTxt = UIStyle.TextSecondary;

            RectTransform oRow = UIStyle.CreateHorizontalRow("OutfitPrevRow", parent, 8f);
            PortraitOutfitMode[] modes = { PortraitOutfitMode.AutoClub, PortraitOutfitMode.NationalTeam, PortraitOutfitMode.GalaTuxedo, PortraitOutfitMode.ManagerSuit };
            string[] mNames = { "CLUB KIT", "TIMNAS", "GALA TUX", "MANAGER" };
            for (int i = 0; i < modes.Length; i++)
            {
                PortraitOutfitMode md = modes[i];
                bool sel = _studioOutfitPreview == md;
                Button b = UIStyle.CreateButton($"OM_{md}", oRow, mNames[i],
                    sel ? UIStyle.AccentEmerald : chipOffBg,
                    sel ? UIStyle.InkDark : chipOffTxt, 14,
                    () => { _studioOutfitPreview = md; onChanged?.Invoke(); }, 42f);
                LayoutElement ble = UIStyle.EnsureLayoutElement(b);
                ble.minWidth = 0f; ble.preferredWidth = 0f; ble.flexibleWidth = 1f;
            }

            RectTransform tRow = UIStyle.CreateHorizontalRow("OutfitToggleRow", parent, 8f);
            Button cBtn = UIStyle.CreateButton("PrevCapt", tRow, _studioCaptainPreview ? "CAPTAIN ARMBAND: ON ★" : "CAPTAIN ARMBAND: OFF",
                _studioCaptainPreview ? UIStyle.AccentGold : chipOffBg,
                _studioCaptainPreview ? UIStyle.InkDark : chipOffTxt, 14,
                () => { _studioCaptainPreview = !_studioCaptainPreview; onChanged?.Invoke(); }, 40f);
            LayoutElement cle = UIStyle.EnsureLayoutElement(cBtn);
            cle.minWidth = 0f; cle.preferredWidth = 0f; cle.flexibleWidth = 1f;

            Button aBtn = UIStyle.CreateButton("PrevAge", tRow, _studioAgingPreview ? "VETERAN 35Y PREVIEW: ON" : "VETERAN 35Y PREVIEW: OFF",
                _studioAgingPreview ? UIStyle.AccentPurple : chipOffBg,
                _studioAgingPreview ? UIStyle.InkDark : chipOffTxt, 14,
                () => { _studioAgingPreview = !_studioAgingPreview; onChanged?.Invoke(); }, 40f);
            LayoutElement ale = UIStyle.EnsureLayoutElement(aBtn);
            ale.minWidth = 0f; ale.preferredWidth = 0f; ale.flexibleWidth = 1f;
        }

        private void BuildCharacterCustomizerControls(Transform parent, CharacterAppearance app, Action onChanged, bool isInCareerBarber)
        {
            RectTransform subRow = UIStyle.CreateHorizontalRow("AvSubTabs", parent, 6f);
            AvatarSubTab[] tabs = { AvatarSubTab.Face, AvatarSubTab.EyesNose, AvatarSubTab.HairBeard, AvatarSubTab.FlairInk, AvatarSubTab.KitAge };
            string[] labels = { "FACE", "EYES/NOSE", "HAIR/BEARD", "FLAIR/INK", "KIT/AGE" };
            for (int i = 0; i < tabs.Length; i++)
            {
                AvatarSubTab t = tabs[i];
                bool act = _avatarSubTab == t;
                Button b = UIStyle.CreateButton($"AST_{t}", subRow, labels[i],
                    act ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated,
                    act ? UIStyle.InkDark : UIStyle.TextSecondary, 14,
                    () => { _avatarSubTab = t; onChanged?.Invoke(); }, 48f);
                LayoutElement ble = UIStyle.EnsureLayoutElement(b);
                ble.minWidth = 0f; ble.preferredWidth = 0f; ble.flexibleWidth = 1f;
            }

            if (_avatarSubTab == AvatarSubTab.Face)
            {
                int skIdx = Mathf.Clamp(app.skinTone, 0, CharacterPortraitRenderer.SkinToneNames.Length - 1);
                UIStyle.CreateEyebrow(parent, $"SKIN TONE (10)  •  {CharacterPortraitRenderer.SkinToneNames[skIdx]}");
                BuildColorSwatchGrid(parent, "SkinSw", CharacterPortraitRenderer.SkinHexes, app.skinTone, 5, idx => { app.skinTone = idx; onChanged?.Invoke(); });

                BuildChipSelectorGrid(parent, "FACE & JAWLINE (6)", CharacterPortraitRenderer.FaceShapeNames, app.faceShape, 3,
                    idx => { app.faceShape = idx; onChanged?.Invoke(); });

                BuildChipSelectorGrid(parent, "EXPRESSION & MOUTH (6)", CharacterPortraitRenderer.MouthStyleNames, app.mouthStyle, 3,
                    idx => { app.mouthStyle = idx; onChanged?.Invoke(); });
            }
            else if (_avatarSubTab == AvatarSubTab.EyesNose)
            {
                BuildChipSelectorGrid(parent, "EYE SHAPE (6)", CharacterPortraitRenderer.EyeShapeNames, app.eyeShape, 3,
                    idx => { app.eyeShape = idx; onChanged?.Invoke(); });

                int ecIdx = Mathf.Clamp(app.eyeColor, 0, CharacterPortraitRenderer.EyeColorNames.Length - 1);
                UIStyle.CreateEyebrow(parent, $"EYE COLOR (8)  •  {CharacterPortraitRenderer.EyeColorNames[ecIdx]}");
                BuildColorSwatchGrid(parent, "EyeSw", CharacterPortraitRenderer.EyeHexes, app.eyeColor, 8, idx => { app.eyeColor = idx; onChanged?.Invoke(); });

                BuildChipSelectorGrid(parent, "EYEBROWS & SLITS (6)", CharacterPortraitRenderer.EyebrowNames, app.eyebrowStyle, 3,
                    idx => { app.eyebrowStyle = idx; onChanged?.Invoke(); });

                BuildChipSelectorGrid(parent, "NOSE STRUCTURE (5)", CharacterPortraitRenderer.NoseStyleNames, app.noseStyle, 3,
                    idx => { app.noseStyle = idx; onChanged?.Invoke(); });
            }
            else if (_avatarSubTab == AvatarSubTab.HairBeard)
            {
                BuildChipSelectorGrid(parent, "MODERN HAIRSTYLES (16)", CharacterPortraitRenderer.HairStyleNames, app.hairStyle, 3,
                    idx => { app.hairStyle = idx; onChanged?.Invoke(); }, compactFont: 14);

                int hcIdx = Mathf.Clamp(app.hairColor, 0, CharacterPortraitRenderer.HairColorNames.Length - 1);
                UIStyle.CreateEyebrow(parent, $"HAIR COLOR (12 • INCL. VIP OMBRE & DYES)  •  {CharacterPortraitRenderer.HairColorNames[hcIdx]}");
                BuildColorSwatchGrid(parent, "HairSw", CharacterPortraitRenderer.HairSwatchPreviewHexes, app.hairColor, 6, idx =>
                {
                    if (isInCareerBarber && !_engine.IsBarberStyleUnlocked("HAIR_COLOR", idx))
                    {
                        BarberStyleItem lk = _engine.FindBarberLock("HAIR_COLOR", idx);
                        ShowToast($"VIP Barber Style: {lk?.displayName} — unlock below for ${lk?.cost:N0} or free at {lk?.freeAtFans:N0} Fans!", 2.8f);
                        return;
                    }
                    if (!isInCareerBarber && idx >= 8)
                    {
                        ShowToast("VIP Barber Dye unlocks in Career Barber Studio (by Fame or Cash)!", 2.4f);
                        return;
                    }
                    app.hairColor = idx;
                    onChanged?.Invoke();
                }, lockChecker: idx => isInCareerBarber ? !_engine.IsBarberStyleUnlocked("HAIR_COLOR", idx) : idx >= 8);

                BuildChipSelectorGrid(parent, "FACIAL HAIR & BEARDS (8)", CharacterPortraitRenderer.FacialHairNames, app.facialHair, 4,
                    idx => { app.facialHair = idx; onChanged?.Invoke(); }, compactFont: 12);
            }
            else if (_avatarSubTab == AvatarSubTab.FlairInk)
            {
                BuildChipSelectorGrid(parent, "FACE DETAILS & SCARS (7)", CharacterPortraitRenderer.FaceDetailNames, app.faceDetail, 3,
                    idx => { app.faceDetail = idx; onChanged?.Invoke(); });

                BuildChipSelectorGrid(parent, "ACCESSORIES, MASK & TATTOOS (9)", CharacterPortraitRenderer.AccessoryNames, app.accessory, 3, idx =>
                {
                    bool isVip = idx == 3 || idx >= 5;
                    if (isInCareerBarber && !_engine.IsBarberStyleUnlocked("ACCESSORY", idx))
                    {
                        BarberStyleItem lk = _engine.FindBarberLock("ACCESSORY", idx);
                        ShowToast($"VIP Flair: {lk?.displayName} — unlock in Barber Vault below (${lk?.cost:N0} or {lk?.freeAtFans:N0} Fans)!", 2.8f);
                        return;
                    }
                    if (!isInCareerBarber && isVip)
                    {
                        ShowToast("VIP Carbon Mask, Studs & Tattoos unlock during your career in VIP Barber Studio!", 2.5f);
                        return;
                    }
                    app.accessory = idx;
                    onChanged?.Invoke();
                }, lockChecker: idx => isInCareerBarber ? !_engine.IsBarberStyleUnlocked("ACCESSORY", idx) : (idx == 3 || idx >= 5));
            }
            else
            {
                BuildChipSelectorGrid(parent, "JERSEY PATTERN STYLE (5)", CharacterPortraitRenderer.KitPatternNames, app.kitPattern, 3,
                    idx => { app.kitPattern = idx; onChanged?.Invoke(); });

                UIStyle.CreateDivider(parent, 4f);
                UIStyle.CreateEyebrow(parent, "DYNAMIC CAREER AGING (AGE 32+)", UIStyle.AccentGold);
                UIStyle.CreateButton("AgeToggleBtn", parent,
                    app.enableAging ? "SUBTLE VETERAN AGING AT AGE 32+: ENABLED ✓" : "SUBTLE VETERAN AGING AT AGE 32+: DISABLED",
                    app.enableAging ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                    app.enableAging ? UIStyle.AccentEmerald : UIStyle.TextMuted, 15,
                    () => { app.enableAging = !app.enableAging; onChanged?.Invoke(); }, 50f);
            }
        }

        private void BuildColorSwatchGrid(Transform parent, string name, string[] hexes, int selectedIdx, int perRow, Action<int> onPick, Func<int, bool> lockChecker = null)
        {
            for (int r = 0; r < hexes.Length; r += perRow)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"{name}_{r}", parent, 8f);
                int end = Mathf.Min(r + perRow, hexes.Length);
                for (int i = r; i < end; i++)
                {
                    int idx = i;
                    bool sel = idx == selectedIdx;
                    bool locked = lockChecker != null && lockChecker(idx);
                    Image outer = UIStyle.CreatePanel($"Sw_{i}", row, sel ? UIStyle.AccentCyanFocus : (locked ? UIStyle.AccentGold : UIStyle.BorderSubtle), true);
                    LayoutElement le = outer.gameObject.AddComponent<LayoutElement>();
                    le.minWidth = 0f;
                    le.preferredWidth = 0f;
                    le.flexibleWidth = 1f;
                    le.minHeight = 46f;
                    le.preferredHeight = 46f;

                    Image inner = UIStyle.CreatePanel("ColorFill", outer.transform, UIStyle.Hex(hexes[i]), true);
                    UIStyle.StretchFill(inner.rectTransform, sel ? 4f : 2f, sel ? 4f : 2f, sel ? 4f : 2f, sel ? 4f : 2f);
                    inner.raycastTarget = false;

                    if (locked)
                    {
                        Text vipTag = UIStyle.CreateText("Vip", outer.transform, "VIP", 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);
                        UIStyle.StretchFill(vipTag.rectTransform);
                    }
                    else if (sel)
                    {
                        Text chk = UIStyle.CreateText("Chk", outer.transform, "✓", 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true, outline: true);
                        UIStyle.StretchFill(chk.rectTransform);
                    }

                    Button b = outer.gameObject.AddComponent<Button>();
                    b.targetGraphic = outer;
                    outer.gameObject.AddComponent<ButtonPunch>();
                    b.onClick.AddListener(() => onPick?.Invoke(idx));
                }
            }
        }

        private void BuildChipSelectorGrid(Transform parent, string title, string[] options, int currentIndex, int perRow, Action<int> onSelect, int compactFont = 13, Func<int, bool> lockChecker = null)
        {
            int clamped = Mathf.Clamp(currentIndex, 0, options.Length - 1);
            UIStyle.CreateEyebrow(parent, $"{title}  •  {options[clamped]}", UIStyle.TextSecondary);
            for (int r = 0; r < options.Length; r += perRow)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"Grid_{title}_{r}", parent, 6f);
                int end = Mathf.Min(r + perRow, options.Length);
                for (int i = r; i < end; i++)
                {
                    int idx = i;
                    bool sel = idx == clamped;
                    bool locked = lockChecker != null && lockChecker(idx);
                    string lbl = locked ? $"★ {options[idx]}" : options[idx];
                    Color bgCol = sel ? UIStyle.AccentCyanFocus : (locked ? UIStyle.PrestigeSurface : UIStyle.SurfaceElevated);
                    Color txtCol = sel ? UIStyle.BgCanvas : (locked ? UIStyle.AccentGold : UIStyle.TextPrimary);
                    Button chipBtn = UIStyle.CreateButton($"Chip_{idx}", row, lbl, bgCol, txtCol, compactFont, () => onSelect?.Invoke(idx), 46f);
                    LayoutElement cle = UIStyle.EnsureLayoutElement(chipBtn);
                    cle.minWidth = 0f;
                    cle.preferredWidth = 0f;
                    cle.flexibleWidth = 1f;
                }
                for (int padCol = end - r; padCol < perRow; padCol++)
                {
                    RectTransform sp = UIStyle.CreateRect($"Pad_{padCol}", row);
                    LayoutElement sle = sp.gameObject.AddComponent<LayoutElement>();
                    sle.minWidth = 0f;
                    sle.preferredWidth = 0f;
                    sle.flexibleWidth = 1f;
                    sle.minHeight = 46f;
                }
            }
        }
    }
}
