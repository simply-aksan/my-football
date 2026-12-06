using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI.Views;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {        // =====================================================================
        // 1. EDITORIAL TITLE & SAVE SLOTS SCREEN
        // =====================================================================
        private void ShowTitleScreen()
        {
            _screen = AppScreen.Title;
            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);

            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_stadium_hero", 0.62f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TitleScroll", _screenContainer, out RectTransform content, 20f, 28);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            sr.gameObject.AddComponent<PanelFadeIn>();

            // Clean Editorial Hero Title Block (zero clutter)
            RectTransform heroBlock = UIStyle.CreateRect("HeroBlock", content);
            VerticalLayoutGroup hbv = heroBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            hbv.padding = new RectOffset(8, 8, 28, 12);
            hbv.spacing = 8f;
            hbv.childControlWidth = true;
            hbv.childControlHeight = true;
            UIStyle.CreateEyebrow(heroBlock, "OFFLINE FOOTBALL CAREER SIMULATOR  •  EDITION v3.1", UIStyle.AccentEmerald, TextAnchor.MiddleCenter);
            UIStyle.CreateText("Title", heroBlock, "PITCH LEGEND", 64, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateText("Sub", heroBlock, "Rise from Youth Prospect to World Cup & Ballon d'Or Icon", 20, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreateEyebrow(content, "CAREER SAVE SLOTS", UIStyle.TextMuted);

            for (int slot = 1; slot <= 3; slot++)
            {
                int slotCapture = slot;
                SaveSlotSummary sum = ConfigAndSaveService.GetSlotSummary(slot, _world);
                UIStyle.CreateCard($"Slot_{slot}", content, out _, 22, 14f, UIStyle.SurfaceCardGlass);
                Transform card = content.Find($"Slot_{slot}");

                if (sum.exists)
                {
                    RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 14f, false);
                    CareerSaveData peek = ConfigAndSaveService.LoadCareer(slotCapture);
                    string avKey = peek != null ? peek.GetAvatarArtKey() : "avatar_player";
                    UIStyle.CreateArtThumbnail("Av", top, avKey, 76f, UIStyle.BorderHairline);

                    RectTransform metaCol = UIStyle.CreateRect("MetaCol", top);
                    metaCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup mv = metaCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    mv.spacing = 4f;
                    string tag = sum.isManagerMode ? "MANAGER" : (sum.isRetired ? "RETIRED" : sum.positionLabel);
                    UIStyle.CreateEyebrow(metaCol, $"SLOT {slot}  •  {tag}  •  AGE {sum.age}", sum.isManagerMode ? UIStyle.AccentPurple : UIStyle.TextMuted);
                    UIStyle.CreateText("Name", metaCol, sum.playerName, 26, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("Club", metaCol, $"{sum.clubName}  •  Season {sum.seasonNumber}, Week {sum.currentWeek}", 18, UIStyle.TextSecondary);

                    UIStyle.CreateText("Ovr", top, sum.overall.ToString(), 40, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                    RectTransform btnRow = UIStyle.CreateHorizontalRow("Actions", card, 12f);
                    UIStyle.CreatePrimaryButton("ContinueBtn", btnRow, "CONTINUE CAREER", () =>
                    {
                        CareerSaveData loaded = ConfigAndSaveService.LoadCareer(slotCapture);
                        if (loaded != null)
                        {
                            _engine = new CareerEngine(_world, _mod, loaded);
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            _activeTab = CareerTab.Home;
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
                        ShowCreatePlayerScreen();
                    }, 62f);
                    newBtn.GetComponent<LayoutElement>().minWidth = 230f;
                    newBtn.GetComponent<LayoutElement>().preferredWidth = 230f;
                }
            }
        }

        // =====================================================================
        // 2. CREATE PLAYER SCREEN (LIVE FUT CARD + 4 SELECTABLE PORTRAITS)
        // =====================================================================
        private void ShowCreatePlayerScreen()
        {
            _screen = AppScreen.CreatePlayer;
            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);
            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_locker_room", 0.76f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("CreateScroll", _screenContainer, out RectTransform content, 18f, 24);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            Array positions = Enum.GetValues(typeof(PlayerPosition));
            Array archs = Enum.GetValues(typeof(PlayerArchetype));
            Array origins = Enum.GetValues(typeof(OriginStory));
            List<string> nats = _world.nationalities != null && _world.nationalities.Count > 0
                ? _world.nationalities
                : new List<string> { "Indonesia", "England", "Spain", "Brazil" };
            _draftNatIndex = Mathf.Clamp(_draftNatIndex, 0, nats.Count - 1);
            _draftAvatarIndex = Mathf.Clamp(_draftAvatarIndex, 0, AvatarKeys.Length - 1);
            _draftOriginIndex = Mathf.Clamp(_draftOriginIndex, 0, origins.Length - 1);

            PlayerPosition previewPos = (PlayerPosition)positions.GetValue(_draftPosIndex);
            PlayerArchetype previewArch = (PlayerArchetype)archs.GetValue(_draftArchIndex);
            OriginStory previewOrigin = (OriginStory)origins.GetValue(_draftOriginIndex);

            CareerEngine previewEng = new CareerEngine(_world, _mod, null, seed: 1);
            CareerSaveData previewSave = previewEng.CreateNewCareer(_selectedSlotForCreate, _draftName, nats[_draftNatIndex], previewPos, previewArch, previewOrigin);
            previewSave.avatarIndex = _draftAvatarIndex;

            PlayerCardWidget.Build(content, _draftName, nats[_draftNatIndex], previewPos, previewSave.GetOverall(), previewSave.stats, null, 3, false, height: 350f, avatarArtKey: AvatarKeys[_draftAvatarIndex]);

            // Portrait Appearance Picker (4 distinct stylized players!)
            UIStyle.CreateCard("AvCard", content, out _, 20, 12f, UIStyle.SurfaceCardGlass);
            Transform avCard = content.Find("AvCard");
            UIStyle.CreateEyebrow(avCard, "CHOOSE PLAYER APPEARANCE");
            RectTransform avRow = UIStyle.CreateHorizontalRow("AvRow", avCard, 16f);
            for (int i = 0; i < AvatarKeys.Length; i++)
            {
                int idx = i;
                bool selected = idx == _draftAvatarIndex;
                Image thumb = UIStyle.CreateArtThumbnail($"AvPick_{i}", avRow, AvatarKeys[i], 132f, selected ? UIStyle.AccentEmerald : UIStyle.BorderSubtle);
                Button b = thumb.gameObject.AddComponent<Button>();
                b.targetGraphic = thumb;
                thumb.gameObject.AddComponent<ButtonPunch>();
                b.onClick.AddListener(() => { _draftAvatarIndex = idx; ShowCreatePlayerScreen(); });
            }

            // Identity & Nationality Card
            UIStyle.CreateCard("IdCard", content, out _, 20, 12f, UIStyle.SurfaceCardGlass);
            Transform idCard = content.Find("IdCard");
            UIStyle.CreateEyebrow(idCard, "PLAYER IDENTITY");
            InputField nameInput = UIStyle.CreateInputField("NameInput", idCard, "Enter player name...", _draftName, 74f);
            nameInput.onValueChanged.AddListener(v => _draftName = v);

            UIStyle.CreateDivider(idCard);
            UIStyle.CreateEyebrow(idCard, "NATIONALITY (WORLD CUP ELIGIBILITY)");
            RectTransform natRow = UIStyle.CreateHorizontalRow("NatRow", idCard, 12f);
            UIStyle.CreateSecondaryButton("PrevNat", natRow, "<", () => { _draftNatIndex = (_draftNatIndex - 1 + nats.Count) % nats.Count; ShowCreatePlayerScreen(); }, 60f).GetComponent<LayoutElement>().preferredWidth = 90f;
            UIStyle.CreateText("NatVal", natRow, nats[_draftNatIndex], 24, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateSecondaryButton("NextNat", natRow, ">", () => { _draftNatIndex = (_draftNatIndex + 1) % nats.Count; ShowCreatePlayerScreen(); }, 60f).GetComponent<LayoutElement>().preferredWidth = 90f;

            // Position & Archetype Card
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
                Button pb = sel
                    ? UIStyle.CreatePrimaryButton($"Pos_{p}", i < 5 ? posRow1 : posRow2, p.ToString(), () => { _draftPosIndex = idx; ShowCreatePlayerScreen(); }, 58f)
                    : UIStyle.CreateSecondaryButton($"Pos_{p}", i < 5 ? posRow1 : posRow2, p.ToString(), () => { _draftPosIndex = idx; ShowCreatePlayerScreen(); }, 58f);
            }

            UIStyle.CreateDivider(roleCard);
            UIStyle.CreateEyebrow(roleCard, $"PLAYING STYLE  •  {previewArch}");
            RectTransform archRow = UIStyle.CreateHorizontalRow("ArchRow", roleCard, 8f);
            for (int i = 0; i < archs.Length; i++)
            {
                int idx = i;
                PlayerArchetype a = (PlayerArchetype)archs.GetValue(i);
                bool sel = idx == _draftArchIndex;
                Button ab = sel
                    ? UIStyle.CreateButton($"Arch_{a}", archRow, a.ToString(), UIStyle.AccentEmerald, Color.white, 17, () => { _draftArchIndex = idx; ShowCreatePlayerScreen(); }, 58f)
                    : UIStyle.CreateButton($"Arch_{a}", archRow, a.ToString(), UIStyle.SurfaceElevated, UIStyle.TextSecondary, 17, () => { _draftArchIndex = idx; ShowCreatePlayerScreen(); }, 58f);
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
                    sel ? UIStyle.AccentGold : UIStyle.SurfaceElevated, sel ? UIStyle.BgCanvas : UIStyle.TextSecondary, 17,
                    () => { _draftOriginIndex = idx; ShowCreatePlayerScreen(); }, 56f);
            }
            UIStyle.CreateText("OrigDesc", roleCard, ConfigAndSaveService.GetOriginStoryDesc(previewOrigin), 17, UIStyle.TextSecondary);

            // Single unmistakable Primary Emerald CTA + subtle Secondary Back
            UIStyle.CreatePrimaryButton("StartBtn", content, "SIGN YOUTH CONTRACT & BEGIN", () =>
            {
                CareerSaveData newSave = _engine.CreateNewCareer(_selectedSlotForCreate, _draftName, nats[_draftNatIndex], previewPos, previewArch, previewOrigin);
                newSave.avatarIndex = _draftAvatarIndex;
                ConfigAndSaveService.SaveCareer(newSave);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                _activeTab = CareerTab.Home;
                _clubSubTab = ClubSubTab.MySquad;
                EnterCareerHub();
            }, 82f, iconKey: "ball");

            UIStyle.CreateGhostButton("BackBtn", content, "Back to Save Slots", UIStyle.TextSecondary, ShowTitleScreen, 58f, iconKey: "back");
        }

    }
}