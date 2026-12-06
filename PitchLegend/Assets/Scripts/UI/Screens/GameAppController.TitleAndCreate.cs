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
        private static readonly string[] SkinSwatchHex =
        {
            "#F6DEC9", "#ECC3A1", "#DCA67E", "#C78B5E",
            "#AD6F44", "#8C5431", "#673B21", "#452616"
        };

        private static readonly string[] HairSwatchHex =
        {
            "#151821", "#2B1D16", "#5C3824", "#D8A648",
            "#E2E8F0", "#DC2626", "#06B6D4", "#B45309"
        };

        // =====================================================================
        // 1. FC 26/27 TITLE & SAVE SLOTS SCREEN
        // =====================================================================
        private void ShowTitleScreen()
        {
            _screen = AppScreen.Title;
            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);

            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_stadium_hero", 0.58f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TitleScroll", _screenContainer, out RectTransform content, 20f, 26);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            sr.gameObject.AddComponent<PanelFadeIn>();

            RectTransform heroBlock = UIStyle.CreateRect("HeroBlock", content);
            VerticalLayoutGroup hbv = heroBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            hbv.padding = new RectOffset(8, 8, 24, 10);
            hbv.spacing = 8f;
            hbv.childControlWidth = true;
            hbv.childControlHeight = true;
            UIStyle.CreateEyebrow(heroBlock, "OFFLINE FOOTBALL CAREER GAME  •  FC HUB EDITION v4.1", UIStyle.AccentCyanFocus, TextAnchor.MiddleCenter);
            UIStyle.CreateText("Title", heroBlock, "PITCH LEGEND", 64, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateText("Sub", heroBlock, "Custom Pro Creator  •  Global Scouting Offers  •  World Cup & Ballon d'Or", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreateEyebrow(content, "SELECT CAREER SAVE SLOT", UIStyle.TextMuted);

            for (int slot = 1; slot <= 3; slot++)
            {
                int slotCapture = slot;
                CareerSaveData peek = ConfigAndSaveService.LoadCareer(slotCapture);
                SaveSlotSummary sum = ConfigAndSaveService.BuildSlotSummary(peek, slot, _world);
                UIStyle.CreateCard($"Slot_{slot}", content, out _, 22, 14f, UIStyle.SurfaceCardGlass);
                Transform card = content.Find($"Slot_{slot}");

                if (sum.exists && peek != null)
                {
                    RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 14f, false);
                    ClubConfig peekClub = _world.TryGetClub(peek.ActiveClubId);
                    Sprite avSprite = UIStyle.ResolvePlayerPortrait(peek, peekClub);
                    UIStyle.CreateSpriteThumbnail("Av", top, avSprite, 82f, UIStyle.AccentCyanFocus);

                    RectTransform metaCol = UIStyle.CreateRect("MetaCol", top);
                    metaCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup mv = metaCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    mv.spacing = 4f;
                    string tag = sum.isManagerMode ? "MANAGER" : (sum.isRetired ? "RETIRED" : sum.positionLabel);
                    UIStyle.CreateEyebrow(metaCol, $"SLOT {slot}  •  {tag}  •  AGE {sum.age}", sum.isManagerMode ? UIStyle.AccentPurple : UIStyle.AccentCyanFocus);

                    RectTransform nameFlagRow = UIStyle.CreateHorizontalRow("NFRow", metaCol, 8f, false);
                    if (peek != null) UIStyle.CreateFlagIcon("Flg", nameFlagRow, peek.nationality, 34f, 23f);
                    UIStyle.CreateText("Name", nameFlagRow, sum.playerName, 25, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

                    UIStyle.CreateText("Club", metaCol, $"{sum.clubName}  •  Season {sum.seasonNumber}, Week {sum.currentWeek}", 18, UIStyle.TextSecondary);

                    if (peekClub != null) UIStyle.CreateClubCrest("Cr", top, peekClub, 48f, peek != null ? peek.GetClubTier(peek.ActiveClubId) : 3);
                    UIStyle.CreateText("Ovr", top, sum.overall.ToString(), 38, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                    RectTransform btnRow = UIStyle.CreateHorizontalRow("Actions", card, 12f);
                    UIStyle.CreatePrimaryButton("ContinueBtn", btnRow, "CONTINUE CAREER", () =>
                    {
                        CareerSaveData loaded = ConfigAndSaveService.LoadCareer(slotCapture);
                        if (loaded != null)
                        {
                            _engine = new CareerEngine(_world, _mod, loaded);
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            _activeTab = CareerTab.Home;
                            _clubSubTab = ClubSubTab.PitchXI;
                            _socialCarouselIndex = 0;
                            EnterCareerHub();
                        }
                    }, 68f, iconKey: "ball");

                    Button delBtn = UIStyle.CreateDangerButton("DeleteBtn", btnRow, "DELETE", () =>
                    {
                        ConfigAndSaveService.DeleteCareer(slotCapture);
                        ShowToast($"Slot {slotCapture} deleted.");
                        ShowTitleScreen();
                    }, 68f);
                    delBtn.GetComponent<LayoutElement>().preferredWidth = 160f;
                    delBtn.GetComponent<LayoutElement>().flexibleWidth = 0f;
                }
                else
                {
                    RectTransform emptyRow = UIStyle.CreateHorizontalRow("ERow", card, 14f, false);
                    RectTransform eCol = UIStyle.CreateRect("ECol", emptyRow);
                    eCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup ev = eCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    ev.spacing = 4f;
                    UIStyle.CreateEyebrow(eCol, $"SLOT {slot}");
                    UIStyle.CreateText("EmptyTitle", eCol, "Empty Career Slot", 22, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);

                    Button newBtn = UIStyle.CreateSecondaryButton("NewBtn", emptyRow, "+ NEW CAREER", () =>
                    {
                        _selectedSlotForCreate = slotCapture;
                        _draftAgeManualOverride = false;
                        _draftOriginIndex = 0;
                        _draftAge = ConfigAndSaveService.GetOriginDefaultAge(OriginStory.CleanSlate);
                        if (_draftAppearance == null) _draftAppearance = new CharacterAppearance();
                        _draftAppearance.isCustom = true;
                        _createScrollPos = 1f;
                        ShowCreatePlayerScreen();
                    }, 62f);
                    newBtn.GetComponent<LayoutElement>().minWidth = 230f;
                    newBtn.GetComponent<LayoutElement>().preferredWidth = 230f;
                }
            }
        }

        // =====================================================================
        // 2. MODULAR CHARACTER CREATOR, 28-NATION FLAG PICKER & STARTING AGE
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
            CareerEngine previewEng = new CareerEngine(_world, _mod, null, seed: 1);
            CareerSaveData previewSave = previewEng.CreateNewCareer(_selectedSlotForCreate, _draftName, currentNat, previewPos, previewArch, previewOrigin, _draftAge, _draftAppearance);

            // Live FUT Card Preview (updates dynamically with Custom Portrait, Flag, Age & Origin!)
            PlayerCardWidget.Build(content, _draftName, currentNat, previewPos, previewSave.GetOverall(), previewSave.stats, null, 3, false, height: 345f, customAppearance: _draftAppearance);

            // 1. SIMS / FC / FM MODULAR CHARACTER STUDIO
            UIStyle.CreateCard("CharStudioCard", content, out _, 18, 10f, UIStyle.SurfaceCardGlass);
            Transform csCard = content.Find("CharStudioCard");
            RectTransform csHdr = UIStyle.CreateHorizontalRow("CSHdr", csCard, 10f, false);
            Text csTitle = UIStyle.CreateEyebrow(csHdr, "PRO CHARACTER CUSTOMIZATION STUDIO", UIStyle.AccentCyanFocus);
            csTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button rndBtn = UIStyle.CreateSecondaryButton("RndLook", csHdr, "Randomize Look", () =>
            {
                CharacterPortraitRenderer.Randomize(_draftAppearance);
                ShowCreatePlayerScreen();
            }, 44f);
            rndBtn.GetComponent<LayoutElement>().minWidth = 195f;
            rndBtn.GetComponent<LayoutElement>().preferredWidth = 195f;

            BuildCharacterCustomizerControls(csCard, _draftAppearance, ShowCreatePlayerScreen);

            // 2. IDENTITY, TAPPABLE 28-COUNTRY FLAG MODAL & STARTING AGE
            UIStyle.CreateCard("IdCard", content, out _, 20, 12f, UIStyle.SurfaceCardGlass);
            Transform idCard = content.Find("IdCard");
            UIStyle.CreateEyebrow(idCard, "PLAYER IDENTITY");
            InputField nameInput = UIStyle.CreateInputField("NameInput", idCard, "Enter player name...", _draftName, 70f);
            nameInput.onValueChanged.AddListener(v => _draftName = v);

            UIStyle.CreateDivider(idCard);
            UIStyle.CreateEyebrow(idCard, "NATIONALITY  •  TAP COUNTRY TO OPEN FLAG SELECTOR");
            RectTransform natRow = UIStyle.CreateHorizontalRow("NatRow", idCard, 10f, false);
            Button prevNat = UIStyle.CreateSecondaryButton("PrevNat", natRow, "<", () => { _draftNatIndex = (_draftNatIndex - 1 + nats.Count) % nats.Count; ShowCreatePlayerScreen(); }, 64f);
            prevNat.GetComponent<LayoutElement>().minWidth = 76f;
            prevNat.GetComponent<LayoutElement>().preferredWidth = 76f;

            // Tappable Center Country Flag Button -> Opens Full 28-Country Flag Grid Popup!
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

            UIStyle.CreateFlagIcon("CurFlag", natBtnBg.transform, currentNat, 52f, 35f);
            Text natLbl = UIStyle.CreateText("NatVal", natBtnBg.transform, $"{currentNat.ToUpperInvariant()}  ▾", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            natLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIStyle.CreateText("TapHint", natBtnBg.transform, "28 FLAGS", 13, UIStyle.AccentCyanFocus, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

            Button nextNat = UIStyle.CreateSecondaryButton("NextNat", natRow, ">", () => { _draftNatIndex = (_draftNatIndex + 1) % nats.Count; ShowCreatePlayerScreen(); }, 64f);
            nextNat.GetComponent<LayoutElement>().minWidth = 76f;
            nextNat.GetComponent<LayoutElement>().preferredWidth = 76f;

            // STARTING AGE (16..28) + ORIGIN STORY AUTO-SYNC!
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

            string agePerkNote = _draftAge <= 18
                ? "Youth Wonderkid Window: +18% Training XP growth until Age 21 & maximum career longevity."
                : $"Seasoned Pro Maturity: +({Mathf.Clamp((_draftAge - 17) / 2, 0, 4)}) extra Starting Stat Polish & stronger immediate European Club Offers!";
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

            // 4. LAUNCH SCOUTING SHOWCASE & GLOBAL CLUB OFFERS POPUP!
            UIStyle.CreatePrimaryButton("StartBtn", content, "ENTER SCOUTING SHOWCASE & VIEW CLUB OFFERS", () =>
            {
                CareerSaveData newSave = _engine.CreateNewCareer(
                    _selectedSlotForCreate,
                    _draftName,
                    currentNat,
                    previewPos,
                    previewArch,
                    previewOrigin,
                    _draftAge,
                    _draftAppearance);
                newSave.awaitingOpeningClubChoice = true;
                ConfigAndSaveService.SaveCareer(newSave);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                _activeTab = CareerTab.Home;
                _clubSubTab = ClubSubTab.PitchXI;
                _socialCarouselIndex = 0;
                EnterCareerHub();
            }, 82f, iconKey: "ball");

            UIStyle.CreateGhostButton("BackBtn", content, "Back to Save Slots", UIStyle.TextSecondary, ShowTitleScreen, 56f, iconKey: "back");

            Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = Mathf.Clamp01(_createScrollPos);
        }

        // Reusable Sims / FC / FM Character Customization Studio Controls
        private void BuildCharacterCustomizerControls(Transform parent, CharacterAppearance app, Action onChanged)
        {
            RectTransform subRow = UIStyle.CreateHorizontalRow("AvSubTabs", parent, 8f);
            AvatarSubTab[] tabs = { AvatarSubTab.FaceSkin, AvatarSubTab.HairBeard, AvatarSubTab.EyesFlair };
            string[] labels = { "FACE & SKIN", "HAIR & BEARD", "EYES & FLAIR" };
            for (int i = 0; i < tabs.Length; i++)
            {
                AvatarSubTab t = tabs[i];
                bool act = _avatarSubTab == t;
                UIStyle.CreateButton($"AST_{t}", subRow, labels[i],
                    act ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                    act ? UIStyle.AccentCyanFocus : UIStyle.TextMuted, 15,
                    () => { _avatarSubTab = t; onChanged?.Invoke(); }, 48f);
            }

            if (_avatarSubTab == AvatarSubTab.FaceSkin)
            {
                UIStyle.CreateEyebrow(parent, $"SKIN TONE  •  {CharacterPortraitRenderer.SkinToneNames[Mathf.Clamp(app.skinTone, 0, 7)]}");
                BuildColorSwatchBar(parent, "SkinSw", SkinSwatchHex, app.skinTone, idx => { app.skinTone = idx; onChanged?.Invoke(); });

                AddStepperSelector(parent, "FACE & JAWLINE", CharacterPortraitRenderer.FaceShapeNames, app.faceShape,
                    idx => { app.faceShape = idx; onChanged?.Invoke(); });
            }
            else if (_avatarSubTab == AvatarSubTab.HairBeard)
            {
                AddStepperSelector(parent, "HAIRSTYLE", CharacterPortraitRenderer.HairStyleNames, app.hairStyle,
                    idx => { app.hairStyle = idx; onChanged?.Invoke(); });

                UIStyle.CreateEyebrow(parent, $"HAIR COLOR  •  {CharacterPortraitRenderer.HairColorNames[Mathf.Clamp(app.hairColor, 0, 7)]}");
                BuildColorSwatchBar(parent, "HairSw", HairSwatchHex, app.hairColor, idx => { app.hairColor = idx; onChanged?.Invoke(); });

                AddStepperSelector(parent, "FACIAL HAIR", CharacterPortraitRenderer.FacialHairNames, app.facialHair,
                    idx => { app.facialHair = idx; onChanged?.Invoke(); });
            }
            else
            {
                AddStepperSelector(parent, "EYE COLOR", CharacterPortraitRenderer.EyeColorNames, app.eyeColor,
                    idx => { app.eyeColor = idx; onChanged?.Invoke(); });
                AddStepperSelector(parent, "EYEBROWS", CharacterPortraitRenderer.EyebrowNames, app.eyebrowStyle,
                    idx => { app.eyebrowStyle = idx; onChanged?.Invoke(); });
                AddStepperSelector(parent, "ON-PITCH ACCESSORY", CharacterPortraitRenderer.AccessoryNames, app.accessory,
                    idx => { app.accessory = idx; onChanged?.Invoke(); });
            }
        }

        private void BuildColorSwatchBar(Transform parent, string name, string[] hexes, int selectedIdx, Action<int> onPick)
        {
            RectTransform row = UIStyle.CreateHorizontalRow(name, parent, 10f);
            for (int i = 0; i < hexes.Length; i++)
            {
                int idx = i;
                bool sel = idx == selectedIdx;
                Image outer = UIStyle.CreatePanel($"Sw_{i}", row, sel ? UIStyle.AccentCyanFocus : UIStyle.BorderSubtle, true);
                LayoutElement le = outer.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 52f;
                le.preferredHeight = 52f;

                Image inner = UIStyle.CreatePanel("ColorFill", outer.transform, UIStyle.Hex(hexes[i]), true);
                UIStyle.StretchFill(inner.rectTransform, sel ? 4f : 2f, sel ? 4f : 2f, sel ? 4f : 2f, sel ? 4f : 2f);
                inner.raycastTarget = false;

                Button b = outer.gameObject.AddComponent<Button>();
                b.targetGraphic = outer;
                outer.gameObject.AddComponent<ButtonPunch>();
                b.onClick.AddListener(() => onPick?.Invoke(idx));
            }
        }

        private void AddStepperSelector(Transform parent, string title, string[] options, int currentIndex, Action<int> onSelect)
        {
            int n = options.Length;
            int clamped = ((currentIndex % n) + n) % n;
            RectTransform row = UIStyle.CreateHorizontalRow($"Step_{title}", parent, 10f, false);
            Text lbl = UIStyle.CreateEyebrow(row, title, UIStyle.TextSecondary);
            lbl.gameObject.AddComponent<LayoutElement>().minWidth = 170f;

            Button prev = UIStyle.CreateSecondaryButton("Prev", row, "<", () => onSelect((clamped - 1 + n) % n), 50f);
            prev.GetComponent<LayoutElement>().minWidth = 68f;
            prev.GetComponent<LayoutElement>().preferredWidth = 68f;

            Text val = UIStyle.CreateText("Val", row, options[clamped], 19, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            val.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button next = UIStyle.CreateSecondaryButton("Next", row, ">", () => onSelect((clamped + 1) % n), 50f);
            next.GetComponent<LayoutElement>().minWidth = 68f;
            next.GetComponent<LayoutElement>().preferredWidth = 68f;
        }
    }
}
