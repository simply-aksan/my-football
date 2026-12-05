using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI
{
    public class GameAppController : MonoBehaviour
    {
        private enum AppScreen { Title, CreatePlayer, CareerHub, LiveMatch }
        private enum CareerTab { Home, Train, Shop, League, Club, Mod }
        private enum ShopSubTab { Gear, Coaching, Lifestyle, Medical, AgentSponsor }

        private WorldConfig _world;
        private ModConfig _mod;
        private CareerEngine _engine;

        private AppScreen _screen = AppScreen.Title;
        private CareerTab _activeTab = CareerTab.Home;
        private ShopSubTab _shopSubTab = ShopSubTab.Gear;
        private int _selectedSlotForCreate = 1;
        private int _leagueFilterTier = 3;
        private string _toastMessage = "";
        private float _toastTimer = 0f;

        // Create Player draft state
        private string _draftName = "Alex Pratama";
        private int _draftPosIndex = 0;
        private int _draftNatIndex = 0;
        private int _draftArchIndex = 1;

        // Live match state
        private MatchSimulator _matchSim;
        private float _matchSpeed = 1f;
        private bool _matchResultModalOpen = false;

        // Core Canvas & UI containers
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _screenContainer;
        private RectTransform _modalLayer;
        private Image _toastBg;
        private Text _toastText;

        // Live Match UI refs
        private TacticalPitchView _pitchView;
        private Text _matchScoreText;
        private Text _matchMinuteText;
        private Text _matchUserStatText;
        private Text _matchCommentaryText;
        private RectTransform _keyMomentBox;
        private Button _matchContinueBtn;
        private MatchKeyMoment _renderedKeyMoment;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            _world = ConfigAndSaveService.LoadWorldConfig();
            _mod = ConfigAndSaveService.LoadModConfig();
            _engine = new CareerEngine(_world, _mod);

            BuildRootCanvas();
            ShowTitleScreen();
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBg != null) _toastBg.gameObject.SetActive(false);
            }

            if (_screen == AppScreen.LiveMatch && _matchSim != null && !_matchResultModalOpen)
            {
                _matchSim.Tick(Time.unscaledDeltaTime, _matchSpeed);
                UpdateLiveMatchUI();
            }
        }

        private void BuildRootCanvas()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }

            GameObject canvasGo = new GameObject("MainCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image bg = UIStyle.CreatePanel("BgFull", canvasGo.transform, UIStyle.BgCanvas, false);
            UIStyle.StretchFill(bg.rectTransform);

            _safeRoot = UIStyle.CreateRect("SafeRoot", canvasGo.transform);
            ApplySafeArea(_safeRoot);

            _screenContainer = UIStyle.CreateRect("ScreenContainer", _safeRoot);
            UIStyle.StretchFill(_screenContainer);

            _modalLayer = UIStyle.CreateRect("ModalLayer", _safeRoot);
            UIStyle.StretchFill(_modalLayer);
            _modalLayer.gameObject.SetActive(false);

            _toastBg = UIStyle.CreatePanel("Toast", _safeRoot, new Color(0.05f, 0.10f, 0.19f, 0.96f), true);
            _toastBg.rectTransform.anchorMin = new Vector2(0.05f, 0.105f);
            _toastBg.rectTransform.anchorMax = new Vector2(0.95f, 0.158f);
            _toastBg.rectTransform.offsetMin = Vector2.zero;
            _toastBg.rectTransform.offsetMax = Vector2.zero;
            _toastText = UIStyle.CreateText("ToastText", _toastBg.transform, "", 24, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.StretchFill(_toastText.rectTransform, 18f, 6f, 18f, 6f);
            _toastBg.gameObject.SetActive(false);
        }

        private void ApplySafeArea(RectTransform rt)
        {
            Rect safe = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0 && safe.width > 0 && safe.height > 0)
            {
                rt.anchorMin = new Vector2(safe.x / Screen.width, safe.y / Screen.height);
                rt.anchorMax = new Vector2((safe.x + safe.width) / Screen.width, (safe.y + safe.height) / Screen.height);
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
            }
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void ClearContainer(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        private void ShowToast(string msg, float seconds = 2.4f)
        {
            if (string.IsNullOrEmpty(msg)) return;
            _toastMessage = msg;
            _toastTimer = seconds;
            if (_toastText != null) _toastText.text = _toastMessage;
            if (_toastBg != null) _toastBg.gameObject.SetActive(true);
        }

        // =====================================================================
        // 1. TITLE & SAVE SLOTS SCREEN
        // =====================================================================
        private void ShowTitleScreen()
        {
            _screen = AppScreen.Title;
            CloseModal();
            ClearContainer(_screenContainer);

            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_stadium_hero", 0.56f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TitleScroll", _screenContainer, out RectTransform content, 18f, 28);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            UIStyle.CreateCard("HeroCard", content, out _, 26, 10f, UIStyle.SurfaceCardGlass);
            Transform hero = content.Find("HeroCard");
            UIStyle.CreateText("Badge", hero, "v2.1  •  100% OFFLINE  •  ZERO ADS  •  MODDABLE", 20, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Title", hero, "PITCH LEGEND", 62, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Subtitle", hero, "Player Career • World Cup • Manager Mode", 25, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);

            RectTransform iconStrip = UIStyle.CreateHorizontalRow("IconStrip", hero, 14f, false);
            UIStyle.CreateArtThumbnail("Ic1", iconStrip, "avatar_player", 98f, UIStyle.AccentEmerald);
            UIStyle.CreateArtThumbnail("Ic2", iconStrip, "trophy_ballondor", 98f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("Ic3", iconStrip, "trophy_worldcup", 98f, UIStyle.AccentSky);
            UIStyle.CreateArtThumbnail("Ic4", iconStrip, "manager_clipboard", 98f, UIStyle.AccentPurple);

            UIStyle.CreateText("SlotsHeader", content, "CAREER SAVE SLOTS", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int slot = 1; slot <= 3; slot++)
            {
                int slotCapture = slot;
                SaveSlotSummary sum = ConfigAndSaveService.GetSlotSummary(slot, _world);
                UIStyle.CreateCard($"Slot_{slot}", content, out _, 20, 10f, UIStyle.SurfaceCardGlass);
                Transform card = content.Find($"Slot_{slot}");

                if (sum.exists)
                {
                    string tag = sum.isManagerMode ? " [MGR]" : (sum.isRetired ? " [RETIRED]" : "");
                    UIStyle.CreateText("Name", card, $"Slot {slot}: {sum.playerName} ({sum.positionLabel}){tag}", 29, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("Meta", card, $"{sum.clubName}  •  OVR {sum.overall}  •  Age {sum.age}  •  S{sum.seasonNumber} W{sum.currentWeek}", 22, UIStyle.TextSecondary);

                    RectTransform btnRow = UIStyle.CreateHorizontalRow("Actions", card, 12f);
                    UIStyle.CreateButton("ContinueBtn", btnRow, "PLAY CAREER", UIStyle.AccentEmerald, Color.white, 25, () =>
                    {
                        CareerSaveData loaded = ConfigAndSaveService.LoadCareer(slotCapture);
                        if (loaded != null)
                        {
                            _engine = new CareerEngine(_world, _mod, loaded);
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            _activeTab = CareerTab.Home;
                            ShowCareerHub();
                        }
                    }, 72f);

                    Button delBtn = UIStyle.CreateButton("DeleteBtn", btnRow, "DELETE", UIStyle.AccentDanger, Color.white, 22, () =>
                    {
                        ConfigAndSaveService.DeleteCareer(slotCapture);
                        ShowToast($"Slot {slotCapture} deleted.");
                        ShowTitleScreen();
                    }, 72f);
                    delBtn.GetComponent<LayoutElement>().preferredWidth = 180f;
                    delBtn.GetComponent<LayoutElement>().flexibleWidth = 0f;
                }
                else
                {
                    UIStyle.CreateText("EmptyTitle", card, $"Slot {slot}: Empty Slot", 26, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateButton("NewBtn", card, "+ NEW CAREER", UIStyle.AccentSky, UIStyle.BgCanvas, 25, () =>
                    {
                        _selectedSlotForCreate = slotCapture;
                        ShowCreatePlayerScreen();
                    }, 72f);
                }
            }
        }

        // =====================================================================
        // 2. CREATE PLAYER SCREEN
        // =====================================================================
        private void ShowCreatePlayerScreen()
        {
            _screen = AppScreen.CreatePlayer;
            CloseModal();
            ClearContainer(_screenContainer);
            UIStyle.CreateHeroBackdrop(_screenContainer, "bg_stadium_hero", 0.74f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("CreateScroll", _screenContainer, out RectTransform content, 16f, 26);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            RectTransform hdrRow = UIStyle.CreateHorizontalRow("HdrRow", content, 16f, false);
            UIStyle.CreateArtThumbnail("Avatar", hdrRow, "avatar_player", 112f, UIStyle.AccentEmerald);
            RectTransform hdrCol = UIStyle.CreateRect("HdrCol", hdrRow);
            hdrCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup hv = hdrCol.gameObject.AddComponent<VerticalLayoutGroup>();
            hv.spacing = 4f;
            UIStyle.CreateText("Header", hdrCol, $"NEW PLAYER (SLOT {_selectedSlotForCreate})", 33, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("Sub", hdrCol, "Age 16 wonderkid • Climb from Div 3 to Ballon d'Or & World Cup!", 21, UIStyle.TextSecondary);

            UIStyle.CreateCard("NameCard", content, out _, 18, 8f, UIStyle.SurfaceCardGlass);
            Transform nameCard = content.Find("NameCard");
            UIStyle.CreateText("Label", nameCard, "PLAYER NAME", 21, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            InputField nameInput = UIStyle.CreateInputField("NameInput", nameCard, "Enter player name...", _draftName, 80f);
            nameInput.onValueChanged.AddListener(v => _draftName = v);

            Array positions = Enum.GetValues(typeof(PlayerPosition));
            UIStyle.CreateCard("PosCard", content, out _, 18, 10f, UIStyle.SurfaceCardGlass);
            Transform posCard = content.Find("PosCard");
            UIStyle.CreateText("Label", posCard, $"POSITION: {(PlayerPosition)positions.GetValue(_draftPosIndex)}", 23, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);

            RectTransform posRow1 = UIStyle.CreateHorizontalRow("PosRow1", posCard, 8f);
            RectTransform posRow2 = UIStyle.CreateHorizontalRow("PosRow2", posCard, 8f);
            for (int i = 0; i < positions.Length; i++)
            {
                int idx = i;
                PlayerPosition p = (PlayerPosition)positions.GetValue(i);
                Color c = idx == _draftPosIndex ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"Pos_{p}", i < 5 ? posRow1 : posRow2, p.ToString(), c, Color.white, 23, () => { _draftPosIndex = idx; ShowCreatePlayerScreen(); }, 66f);
            }

            Array archs = Enum.GetValues(typeof(PlayerArchetype));
            UIStyle.CreateCard("ArchCard", content, out _, 18, 10f, UIStyle.SurfaceCardGlass);
            Transform archCard = content.Find("ArchCard");
            UIStyle.CreateText("Label", archCard, $"STYLE: {(PlayerArchetype)archs.GetValue(_draftArchIndex)}", 23, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform archRow = UIStyle.CreateHorizontalRow("ArchRow", archCard, 8f);
            for (int i = 0; i < archs.Length; i++)
            {
                int idx = i;
                PlayerArchetype a = (PlayerArchetype)archs.GetValue(i);
                Color c = idx == _draftArchIndex ? UIStyle.AccentPurple : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"Arch_{a}", archRow, a.ToString(), c, Color.white, 19, () => { _draftArchIndex = idx; ShowCreatePlayerScreen(); }, 66f);
            }

            List<string> nats = _world.nationalities != null && _world.nationalities.Count > 0
                ? _world.nationalities
                : new List<string> { "Indonesia", "England", "Spain", "Brazil" };
            _draftNatIndex = Mathf.Clamp(_draftNatIndex, 0, nats.Count - 1);

            UIStyle.CreateCard("NatCard", content, out _, 18, 8f, UIStyle.SurfaceCardGlass);
            Transform natCard = content.Find("NatCard");
            UIStyle.CreateText("Label", natCard, "NATIONALITY (WORLD CUP)", 21, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform natRow = UIStyle.CreateHorizontalRow("NatRow", natCard, 12f);
            UIStyle.CreateButton("PrevNat", natRow, "<", UIStyle.SurfaceElevated, Color.white, 28, () => { _draftNatIndex = (_draftNatIndex - 1 + nats.Count) % nats.Count; ShowCreatePlayerScreen(); }, 68f).GetComponent<LayoutElement>().preferredWidth = 104f;
            UIStyle.CreateText("NatVal", natRow, nats[_draftNatIndex], 29, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateButton("NextNat", natRow, ">", UIStyle.SurfaceElevated, Color.white, 28, () => { _draftNatIndex = (_draftNatIndex + 1) % nats.Count; ShowCreatePlayerScreen(); }, 68f).GetComponent<LayoutElement>().preferredWidth = 104f;

            UIStyle.CreateButton("StartBtn", content, "SIGN YOUTH CONTRACT & PLAY", UIStyle.AccentEmerald, Color.white, 27, () =>
            {
                PlayerPosition chosenPos = (PlayerPosition)positions.GetValue(_draftPosIndex);
                PlayerArchetype chosenArch = (PlayerArchetype)archs.GetValue(_draftArchIndex);
                CareerSaveData newSave = _engine.CreateNewCareer(_selectedSlotForCreate, _draftName, nats[_draftNatIndex], chosenPos, chosenArch);
                ConfigAndSaveService.SaveCareer(newSave);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                _activeTab = CareerTab.Home;
                ShowCareerHub();
            }, 86f);

            UIStyle.CreateButton("BackBtn", content, "BACK TO SLOTS", UIStyle.SurfaceElevated, UIStyle.TextSecondary, 23, ShowTitleScreen, 66f);
        }

        // =====================================================================
        // 3. COMPACT FOOTBALL-SIM CAREER HUB (STATUS BAR + TIMELINE + CENTER-FAB DOCK)
        // =====================================================================
        private void ShowCareerHub()
        {
            _screen = AppScreen.CareerHub;
            ClearContainer(_screenContainer);

            CareerSaveData s = _engine.Save;
            if (s == null) { ShowTitleScreen(); return; }

            RectTransform hubRoot = UIStyle.CreateRect("HubRoot", _screenContainer);
            UIStyle.StretchFill(hubRoot);

            BuildCompactTopStatusBar(hubRoot, s);

            // Middle content area between compact top bar (256px) and bottom action dock (152px)
            RectTransform bodyArea = UIStyle.CreateRect("BodyArea", hubRoot);
            bodyArea.anchorMin = new Vector2(0f, 0f);
            bodyArea.anchorMax = new Vector2(1f, 1f);
            bodyArea.offsetMin = new Vector2(0f, 152f);
            bodyArea.offsetMax = new Vector2(0f, -258f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TabScroll", bodyArea, out RectTransform content, 14f, 18);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            // Sub-screen navigation bar when not on HOME timeline
            if (_activeTab != CareerTab.Home)
            {
                BuildSubScreenBar(content, s);
            }

            if (s.manager.isActive)
            {
                switch (_activeTab)
                {
                    case CareerTab.Home: BuildTimelineHome(content, s); break;
                    case CareerTab.Train: BuildManagerTacticsTab(content, s); break;
                    case CareerTab.Shop: BuildManagerMarketTab(content, s); break;
                    case CareerTab.League: BuildLeagueTab(content, s); break;
                    case CareerTab.Club: BuildClubTab(content, s); break;
                    case CareerTab.Mod: BuildModTab(content, s); break;
                }
            }
            else
            {
                switch (_activeTab)
                {
                    case CareerTab.Home: BuildTimelineHome(content, s); break;
                    case CareerTab.Train: BuildCompactTrainTab(content, s); break;
                    case CareerTab.Shop: BuildShopTab(content, s); break;
                    case CareerTab.League: BuildLeagueTab(content, s); break;
                    case CareerTab.Club: BuildClubTab(content, s); break;
                    case CareerTab.Mod: BuildModTab(content, s); break;
                }
            }

            BuildBottomActionDock(hubRoot, s);

            if (s.seasonEndedWaitingSummary) ShowSeasonSummaryModal();
            else if (s.isRetired) ShowRetiredModal();
        }

        private void BuildCompactTopStatusBar(Transform parent, CareerSaveData s)
        {
            Image hudBg = UIStyle.CreatePanel("TopStatus", parent, UIStyle.SurfaceCard, false);
            hudBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            hudBg.rectTransform.anchoredPosition = Vector2.zero;
            hudBg.rectTransform.sizeDelta = new Vector2(0f, 254f);

            // Thin emerald/purple bottom accent hairline
            Image line = UIStyle.CreatePanel("HudLine", hudBg.transform, s.manager.isActive ? UIStyle.AccentPurple : UIStyle.AccentEmerald, false);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 4f);

            VerticalLayoutGroup vlg = hudBg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 12, 12);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // BAND 1: Club + Season/Week Pill + MODS/HOME quick buttons
            ClubConfig club = _engine.GetUserClub();
            int tier = _engine.GetUserDivisionTier();
            int rank = _engine.GetUserClubStandingRank();
            string wkStr = s.currentWeek <= 18 ? $"S{s.seasonNumber} • WK {s.currentWeek}/18"
                : (s.currentWeek <= 20 ? $"S{s.seasonNumber} • CONT. CUP" : $"S{s.seasonNumber} • WORLD CUP!");

            RectTransform band1 = UIStyle.CreateHorizontalRow("Band1", hudBg.transform, 10f, false);
            Text clubTxt = UIStyle.CreateText("ClubLbl", band1, $"{club?.name ?? "Club"}  (D{tier} #{rank})", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            clubTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UIStyle.CreatePillBadge("DatePill", band1, wkStr, UIStyle.SurfaceElevated, s.currentWeek >= 21 ? UIStyle.AccentGold : UIStyle.AccentSky, 19, 210f, 48f);

            Button modBtn = UIStyle.CreateButton("ModsBtn", band1, _activeTab == CareerTab.Mod ? "HOME" : "MODS",
                _activeTab == CareerTab.Mod ? UIStyle.AccentEmerald : UIStyle.AccentGold,
                _activeTab == CareerTab.Mod ? Color.white : UIStyle.BgCanvas, 19, () =>
            {
                _activeTab = _activeTab == CareerTab.Mod ? CareerTab.Home : CareerTab.Mod;
                ShowCareerHub();
            }, 48f);
            modBtn.GetComponent<LayoutElement>().minWidth = 122f;
            modBtn.GetComponent<LayoutElement>().preferredWidth = 122f;

            // BAND 2: Tappable Portrait + Name/Bars + Cash/Fans Stack
            RectTransform band2 = UIStyle.CreateHorizontalRow("Band2", hudBg.transform, 14f, false);

            // Portrait + OVR Pill
            RectTransform portCol = UIStyle.CreateRect("PortCol", band2);
            LayoutElement pLe = portCol.gameObject.AddComponent<LayoutElement>();
            pLe.minWidth = 124f;
            pLe.preferredWidth = 124f;
            VerticalLayoutGroup pv = portCol.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.spacing = 4f;
            pv.childAlignment = TextAnchor.MiddleCenter;
            pv.childControlWidth = true;
            pv.childControlHeight = true;

            Image thumb = UIStyle.CreateArtThumbnail("AvatarBtn", portCol, s.manager.isActive ? "manager_clipboard" : "avatar_player", 118f, s.manager.isActive ? UIStyle.AccentPurple : UIStyle.AccentEmerald);
            Button avatarBtn = thumb.gameObject.AddComponent<Button>();
            avatarBtn.targetGraphic = thumb;
            avatarBtn.onClick.AddListener(ShowPlayerProfileModal);

            int ovrVal = s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall();
            UIStyle.CreatePillBadge("OvrMini", portCol, s.manager.isActive ? $"TEAM {ovrVal}" : $"OVR {ovrVal}", s.manager.isActive ? UIStyle.AccentPurple : UIStyle.AccentGold, s.manager.isActive ? Color.white : UIStyle.BgCanvas, 18, 118f, 34f);

            // Middle: Name + HP Bar + Trust/Morale Bar
            RectTransform midCol = UIStyle.CreateRect("MidCol", band2);
            midCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup mv = midCol.gameObject.AddComponent<VerticalLayoutGroup>();
            mv.spacing = 8f;
            mv.childControlWidth = true;
            mv.childControlHeight = true;

            string roleStr = s.manager.isActive ? "MANAGER" : s.position.ToString();
            UIStyle.CreateText("PName", midCol, $"{s.playerName}  •  {roleStr}  •  {s.age}y", 27, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (s.manager.isActive)
            {
                AddCompactHudBar(midCol, "BOARD", $"{Mathf.RoundToInt(s.manager.boardConfidence)}%", s.manager.boardConfidence / 100f, UIStyle.AccentSky);
                AddCompactHudBar(midCol, "SQUAD", $"{Mathf.RoundToInt(s.manager.squadMorale)}%", s.manager.squadMorale / 100f, UIStyle.AccentEmerald);
            }
            else
            {
                float stamNorm = _mod.unlimitedStamina ? 1f : s.stamina / 100f;
                string stamTxt = _mod.unlimitedStamina ? "∞" : $"{Mathf.RoundToInt(s.stamina)}%";
                Color stamCol = (!_mod.unlimitedStamina && s.stamina < 30f) ? UIStyle.AccentDanger : UIStyle.AccentEmerald;
                AddCompactHudBar(midCol, "HP", stamTxt, stamNorm, stamCol);
                AddCompactHudBar(midCol, "TRUST", $"{Mathf.RoundToInt(s.coachTrust)}%", s.coachTrust / 100f, UIStyle.AccentSky);
            }

            // Right: Stacked Cash & Fans/Budget Pills
            RectTransform rightCol = UIStyle.CreateRect("RightCol", band2);
            LayoutElement rLe = rightCol.gameObject.AddComponent<LayoutElement>();
            rLe.minWidth = 228f;
            rLe.preferredWidth = 228f;
            VerticalLayoutGroup rv = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.spacing = 8f;
            rv.childControlWidth = true;
            rv.childControlHeight = true;

            if (s.manager.isActive)
            {
                UIStyle.CreatePillBadge("ClubBud", rightCol, $"CLUB ${FormatCompactNumber(s.manager.clubBudget)}", UIStyle.SurfaceInset, UIStyle.AccentEmerald, 20, 224f, 52f);
                UIStyle.CreatePillBadge("PersCash", rightCol, $"OWN ${FormatCompactNumber(s.money)}", UIStyle.SurfaceInset, UIStyle.AccentGold, 20, 224f, 52f);
            }
            else
            {
                UIStyle.CreatePillBadge("CashPill", rightCol, $"${s.money:N0}", UIStyle.SurfaceInset, UIStyle.AccentGold, 21, 224f, 52f);
                UIStyle.CreatePillBadge("FansPill", rightCol, $"FANS {FormatCompactNumber(s.fans)}", UIStyle.SurfaceInset, UIStyle.AccentSky, 20, 224f, 52f);
            }
        }

        private void AddCompactHudBar(Transform parent, string label, string valText, float norm, Color barCol)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Bar_{label}", parent, 8f, false);
            Text l = UIStyle.CreateText("L", row, label, 18, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
            l.gameObject.AddComponent<LayoutElement>().minWidth = 72f;
            Image bar = UIStyle.CreateProgressBar("B", row, norm, barCol, 18f);
            bar.transform.parent.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text v = UIStyle.CreateText("V", row, valText, 19, barCol, TextAnchor.MiddleRight, FontStyle.Bold);
            v.gameObject.AddComponent<LayoutElement>().minWidth = 60f;
        }

        private void BuildSubScreenBar(Transform content, CareerSaveData s)
        {
            RectTransform row = UIStyle.CreateHorizontalRow("SubNavBar", content, 12f, false);
            Button backBtn = UIStyle.CreateButton("BackHome", row, "< TIMELINE", UIStyle.SurfaceElevated, UIStyle.AccentSky, 21, () =>
            {
                _activeTab = CareerTab.Home;
                ShowCareerHub();
            }, 58f);
            backBtn.GetComponent<LayoutElement>().minWidth = 195f;
            backBtn.GetComponent<LayoutElement>().preferredWidth = 195f;

            string title = _activeTab.ToString().ToUpperInvariant();
            if (s.manager.isActive && _activeTab == CareerTab.Train) title = "MANAGER TACTICS";
            else if (s.manager.isActive && _activeTab == CareerTab.Shop) title = "TRANSFER MARKET";
            else if (_activeTab == CareerTab.Train) title = "TRAINING CENTER";
            else if (_activeTab == CareerTab.Shop) title = "SHOP & SPONSORS";
            else if (_activeTab == CareerTab.League) title = "LEAGUES & CUPS";
            else if (_activeTab == CareerTab.Club) title = "CLUB & HONORS";
            else if (_activeTab == CareerTab.Mod) title = "MODS & SANDBOX";

            Text t = UIStyle.CreateText("SubTitle", row, title, 26, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold);
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        // Classic Footy-Star-Inspired Bottom Action Dock with Elevated Center Match/Next Button!
        private void BuildBottomActionDock(Transform parent, CareerSaveData s)
        {
            Image dockBg = UIStyle.CreatePanel("BottomDock", parent, UIStyle.SurfaceCard, false);
            dockBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            dockBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            dockBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            dockBg.rectTransform.anchoredPosition = Vector2.zero;
            dockBg.rectTransform.sizeDelta = new Vector2(0f, 148f);

            Image topBorder = UIStyle.CreatePanel("DockLine", dockBg.transform, UIStyle.BorderSubtle, false);
            topBorder.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBorder.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBorder.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBorder.rectTransform.sizeDelta = new Vector2(0f, 3f);

            HorizontalLayoutGroup hlg = dockBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 16, 16);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            bool isMgr = s.manager.isActive;
            int trainLeft = isMgr ? s.manager.squadSessionsLeftThisWeek : s.trainingSessionsLeftThisWeek;
            string trainLbl = isMgr
                ? (trainLeft > 0 ? $"TACTIC\n({trainLeft})" : "TACTIC")
                : (trainLeft > 0 ? $"TRAIN\n({trainLeft})" : "TRAIN");
            string shopLbl = isMgr ? "MARKET" : "SHOP";
            string clubLbl = (!isMgr && (s.transferOffers.Count > 0 || s.contractRenewalAvailable)) ? "CLUB (!)" : "CLUB";

            // Slot 1: TRAIN / TACTIC
            AddDockButton(dockBg.transform, trainLbl, _activeTab == CareerTab.Train, isMgr ? UIStyle.AccentPurple : UIStyle.AccentSky, () =>
            {
                _activeTab = _activeTab == CareerTab.Train ? CareerTab.Home : CareerTab.Train;
                ShowCareerHub();
            });

            // Slot 2: SHOP / MARKET
            AddDockButton(dockBg.transform, shopLbl, _activeTab == CareerTab.Shop, UIStyle.AccentGold, () =>
            {
                _activeTab = _activeTab == CareerTab.Shop ? CareerTab.Home : CareerTab.Shop;
                ShowCareerHub();
            });

            // Slot 3 (CENTER HERO BUTTON): PLAY MATCH / WORLD CUP / NEXT WEEK!
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();
            string centerLabel = "NEXT\nWEEK";
            Color centerBg = UIStyle.AccentEmerald;
            Color centerText = Color.white;
            if (nextMatch != null)
            {
                if (nextMatch.isWorldCupMatch) { centerLabel = "WORLD\nCUP!"; centerBg = UIStyle.AccentGold; centerText = UIStyle.BgCanvas; }
                else if (nextMatch.fixture.competition != CompetitionType.League) { centerLabel = "PLAY\nCUP!"; centerBg = UIStyle.AccentSky; centerText = UIStyle.BgCanvas; }
                else { centerLabel = isMgr ? "PLAY\nMATCH" : "MATCH\nDAY"; centerBg = UIStyle.AccentEmerald; centerText = Color.white; }
            }

            Button centerBtn = UIStyle.CreateButton("CenterAction", dockBg.transform, centerLabel, centerBg, centerText, 23, () =>
            {
                if (nextMatch != null)
                {
                    StartLiveMatch(nextMatch);
                }
                else
                {
                    _engine.AdvanceWeekWithoutMatch();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    _activeTab = CareerTab.Home;
                    ShowCareerHub();
                }
            }, 116f);
            LayoutElement cLe = centerBtn.GetComponent<LayoutElement>();
            cLe.minWidth = 224f;
            cLe.preferredWidth = 224f;

            // Slot 4: LEAGUE
            AddDockButton(dockBg.transform, "LEAGUE", _activeTab == CareerTab.League, UIStyle.AccentSky, () =>
            {
                _activeTab = _activeTab == CareerTab.League ? CareerTab.Home : CareerTab.League;
                ShowCareerHub();
            });

            // Slot 5: CLUB
            AddDockButton(dockBg.transform, clubLbl, _activeTab == CareerTab.Club, UIStyle.AccentPurple, () =>
            {
                _activeTab = _activeTab == CareerTab.Club ? CareerTab.Home : CareerTab.Club;
                ShowCareerHub();
            });
        }

        private void AddDockButton(Transform parent, string label, bool active, Color activeCol, UnityEngine.Events.UnityAction onClick)
        {
            Color bg = active ? activeCol : UIStyle.SurfaceElevated;
            Color tc = active ? (activeCol == UIStyle.AccentGold || activeCol == UIStyle.AccentSky ? UIStyle.BgCanvas : Color.white) : UIStyle.TextPrimary;
            UIStyle.CreateButton($"Dock_{label}", parent, label, bg, tc, 20, onClick, 96f);
        }

        // =====================================================================
        // HOME: LIVE FOOTBALL CAREER TIMELINE + MATCHDAY STRIP
        // =====================================================================
        private void BuildTimelineHome(Transform content, CareerSaveData s)
        {
            // 1. Compact Next Fixture Strip
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();
            if (nextMatch != null)
            {
                Color stripBg = nextMatch.isWorldCupMatch ? UIStyle.Hex("#1E3125") : UIStyle.SurfaceElevated;
                UIStyle.CreateCard("FixtureStrip", content, out _, 16, 8f, stripBg);
                Transform fs = content.Find("FixtureStrip");

                RectTransform row = UIStyle.CreateHorizontalRow("Row", fs, 12f, false);
                if (nextMatch.isWorldCupMatch) UIStyle.CreateArtThumbnail("WCIc", row, "trophy_worldcup", 74f, UIStyle.AccentGold);

                RectTransform infoCol = UIStyle.CreateRect("Info", row);
                infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup iv = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                iv.spacing = 4f;
                UIStyle.CreateText("Comp", infoCol, nextMatch.competitionTitle.ToUpperInvariant(), 18, nextMatch.isWorldCupMatch ? UIStyle.AccentGold : UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("Vs", infoCol, $"{nextMatch.HomeName}  vs  {nextMatch.AwayName}", 25, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                string statusStr = nextMatch.isManagerMatch
                    ? $"Tactic: {s.manager.tactic} • Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"
                    : (nextMatch.userInjured ? $"INJURED ({s.injuryWeeksRemaining}w) • Heal in SHOP" : (nextMatch.userIsStarter ? $"Starting XI • OVR {nextMatch.homeRating} vs {nextMatch.awayRating}" : $"Bench Sub • OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"));
                UIStyle.CreateText("St", infoCol, statusStr, 19, nextMatch.userInjured ? UIStyle.AccentDanger : UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);

                Button fastBtn = UIStyle.CreateButton("FastSimBtn", row, "FAST\nSIM", UIStyle.SurfaceCard, UIStyle.AccentGold, 20, () =>
                {
                    MatchSimulator sim = new MatchSimulator(nextMatch, s, _mod);
                    MatchOutcome outcome = sim.FastSimRemaining();
                    _engine.CompleteMatchAndAdvanceWeek(outcome);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowCareerHub();
                    if (!_engine.Save.seasonEndedWaitingSummary) ShowPostMatchModal(outcome);
                }, 86f);
                fastBtn.GetComponent<LayoutElement>().minWidth = 136f;
                fastBtn.GetComponent<LayoutElement>().preferredWidth = 136f;
            }

            // 2. Single-Row Compact Season Summary Chips
            RectTransform statRow = UIStyle.CreateHorizontalRow("QuickStats", content, 10f);
            if (s.manager.isActive)
            {
                AddStatChip(statRow, "WINS", s.manager.seasonWins.ToString(), UIStyle.AccentEmerald);
                AddStatChip(statRow, "DRAWS", s.manager.seasonDraws.ToString(), UIStyle.AccentGold);
                AddStatChip(statRow, "LOSS", s.manager.seasonLosses.ToString(), UIStyle.AccentDanger);
                AddStatChip(statRow, "CUPS", s.manager.managerTrophies.ToString(), UIStyle.AccentPurple);
            }
            else
            {
                AddStatChip(statRow, "APPS", s.currentSeasonStats.appearances.ToString(), UIStyle.TextPrimary);
                AddStatChip(statRow, "GOALS", s.currentSeasonStats.goals.ToString(), UIStyle.AccentEmerald);
                AddStatChip(statRow, "ASSISTS", s.currentSeasonStats.assists.ToString(), UIStyle.AccentSky);
                AddStatChip(statRow, "AVG", s.currentSeasonStats.appearances > 0 ? s.currentSeasonStats.AverageRating.ToString("0.00") : "-", UIStyle.AccentGold);
            }

            // 3. Inline Actionable Event Cards (Transfers / Renewal / Injury / Free Training)
            if (!s.manager.isActive && (s.transferOffers.Count > 0 || s.contractRenewalAvailable))
            {
                UIStyle.CreateCard("UrgentCard", content, out _, 16, 8f, UIStyle.Hex("#251D3A"));
                Transform uc = content.Find("UrgentCard");
                if (s.transferOffers.Count > 0)
                    UIStyle.CreateText("T", uc, $"TRANSFER BID! {s.transferOffers.Count} club(s) want to sign you!", 22, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (s.contractRenewalAvailable)
                    UIStyle.CreateText("R", uc, $"CONTRACT RENEWAL: ${s.renewalSalaryOffer:N0}/wk offer ready!", 22, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateButton("OpenOffer", uc, "VIEW IN CLUB ->", UIStyle.AccentPurple, Color.white, 21, () => { _activeTab = CareerTab.Club; ShowCareerHub(); }, 58f);
            }

            if (!s.manager.isActive && s.injuryWeeksRemaining > 0 && !_mod.noInjuries)
            {
                UIStyle.CreateCard("InjCard", content, out _, 16, 8f, UIStyle.Hex("#33171B"));
                Transform ic = content.Find("InjCard");
                UIStyle.CreateText("IT", ic, $"INJURED ({s.injuryWeeksRemaining}w out) — Use Rest or Sports Surgery in SHOP!", 22, UIStyle.AccentDanger, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateButton("GoMed", ic, "OPEN MEDICAL SHOP ->", UIStyle.AccentDanger, Color.white, 21, () =>
                {
                    _shopSubTab = ShopSubTab.Medical;
                    _activeTab = CareerTab.Shop;
                    ShowCareerHub();
                }, 58f);
            }

            // 4. Live Career Journal / Timeline Feed
            UIStyle.CreateText("FeedHdr", content, "CAREER TIMELINE & NEWS", 22, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            int maxItems = Mathf.Min(12, s.newsFeed.Count);
            for (int i = 0; i < maxItems; i++)
            {
                NewsItem item = s.newsFeed[i];
                Color stripe = UIStyle.AccentSky;
                string up = item.headline.ToUpperInvariant();
                if (up.Contains("WORLD CUP") || up.Contains("BALLON") || up.Contains("TRANSFER") || up.Contains("AWARD")) stripe = UIStyle.AccentGold;
                else if (up.Contains("SIGNED") || up.Contains("CONTRACT") || up.Contains("PURCHASED") || up.Contains("MANAGER")) stripe = UIStyle.AccentEmerald;
                else if (up.Contains("INJURY") || up.Contains("KNOCK") || up.Contains("EXPIRED")) stripe = UIStyle.AccentDanger;

                UIStyle.CreateAccentTimelineCard($"TL_{i}", content, stripe, $"S{item.season} W{item.week}", item.headline, item.body);
            }
        }

        private void AddStatChip(Transform row, string label, string value, Color valueColor)
        {
            UIStyle.CreateCard($"Chip_{label}", row, out _, 10, 2f, UIStyle.SurfaceCard);
            Transform chip = row.Find($"Chip_{label}");
            UIStyle.CreateText("Val", chip, value, 26, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Lbl", chip, label, 16, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // =====================================================================
        // COMPACT 2x3 TRAINING GRID (ALL 6 STATS VISIBLE ON ONE SCREEN!)
        // =====================================================================
        private void BuildCompactTrainTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int fac = s.GetClubFacilities(s.contract.clubId, club != null ? club.facilities : 1);
            int maxSlots = _engine.GetWeeklyTrainingAllowance();

            UIStyle.CreateCard("TrainHdr", content, out _, 16, 6f, UIStyle.SurfaceElevated);
            Transform hdr = content.Find("TrainHdr");
            UIStyle.CreateText("T", hdr, $"SESSIONS LEFT: {s.trainingSessionsLeftThisWeek} / {maxSlots}  •  XP MULT: {_mod.xpMultiplier * _engine.GetShopXpMultiplier():0.00}x", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("S", hdr, $"Club Facilities Lv.{fac}/5  •  Cost: {(_mod.unlimitedStamina ? "0 HP (MOD)" : $"{Mathf.RoundToInt(18f * (1f - _engine.GetShopStaminaDrainDiscount() * 0.5f))} HP")}", 20, UIStyle.TextSecondary);

            TrainingType[] drills = { TrainingType.Shooting, TrainingType.Passing, TrainingType.Dribbling, TrainingType.Pace, TrainingType.Physical, TrainingType.Defending };
            for (int rowIdx = 0; rowIdx < 3; rowIdx++)
            {
                RectTransform gridRow = UIStyle.CreateHorizontalRow($"TRow_{rowIdx}", content, 12f);
                for (int colIdx = 0; colIdx < 2; colIdx++)
                {
                    TrainingType drill = drills[rowIdx * 2 + colIdx];
                    AttributeValue attr = s.stats.GetByTraining(drill);

                    UIStyle.CreateCard($"Drill_{drill}", gridRow, out _, 14, 8f);
                    Transform card = gridRow.Find($"Drill_{drill}");

                    RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 6f, false);
                    Text nameT = UIStyle.CreateText("N", top, drill.ToString().ToUpperInvariant(), 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    nameT.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    Text lvT = UIStyle.CreateText("L", top, attr.level.ToString(), 30, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold);
                    lvT.gameObject.AddComponent<LayoutElement>().minWidth = 56f;

                    UIStyle.CreateProgressBar("Bar", card, attr.NormalizedProgress(), UIStyle.AccentSky, 14f);

                    Button trainBtn = UIStyle.CreateButton("Btn", card, "TRAIN", s.trainingSessionsLeftThisWeek > 0 ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated, Color.white, 22, () =>
                    {
                        string res = _engine.PerformTraining(drill);
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowToast(res);
                        ShowCareerHub();
                    }, 58f);
                    trainBtn.interactable = s.trainingSessionsLeftThisWeek > 0;
                }
            }

            UIStyle.CreateCard("RestCard", content, out _, 16, 8f, UIStyle.Hex("#132A2E"));
            Transform rCard = content.Find("RestCard");
            RectTransform restRow = UIStyle.CreateHorizontalRow("RRow", rCard, 12f, false);
            Text restTxt = UIStyle.CreateText("RD", restRow, "REST & PHYSIO RECOVERY\n+34% HP, +5 Morale, -1w injury", 20, UIStyle.TextPrimary);
            restTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button restBtn = UIStyle.CreateButton("RestBtn", restRow, "REST", UIStyle.AccentEmeraldDark, Color.white, 23, () =>
            {
                string res = _engine.PerformTraining(TrainingType.RestRecovery);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowToast(res);
                ShowCareerHub();
            }, 68f);
            restBtn.GetComponent<LayoutElement>().minWidth = 180f;
            restBtn.interactable = s.trainingSessionsLeftThisWeek > 0;
        }

        // =====================================================================
        // SHOP, LIFESTYLE, PRIVATE COACHES, AGENT & SPONSORS TAB
        // =====================================================================
        private void BuildShopTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("ShopHdr", content, out _, 16, 6f, UIStyle.SurfaceElevated);
            Transform hdr = content.Find("ShopHdr");
            UIStyle.CreateText("B", hdr, $"Balance: ${s.money:N0}  •  Fans: {FormatCompactNumber(s.fans)}  •  Sponsor Mult: x{_engine.GetSponsorPayoutMultiplier():0.00}", 22, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);

            RectTransform subRow = UIStyle.CreateHorizontalRow("ShopCats", content, 8f);
            ShopSubTab[] subs = { ShopSubTab.Gear, ShopSubTab.Coaching, ShopSubTab.Lifestyle, ShopSubTab.Medical, ShopSubTab.AgentSponsor };
            string[] subNames = { "GEAR", "COACH", "LIFE", "MED", "AGENT" };
            for (int i = 0; i < subs.Length; i++)
            {
                ShopSubTab st = subs[i];
                Color c = st == _shopSubTab ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"Sub_{st}", subRow, subNames[i], c, Color.white, 20, () => { _shopSubTab = st; ShowCareerHub(); }, 60f);
            }

            if (_shopSubTab == ShopSubTab.AgentSponsor)
            {
                BuildAgentAndSponsorSection(content, s);
                return;
            }

            ShopCategory catFilter = (ShopCategory)(int)_shopSubTab;
            List<ShopItemConfig> catalog = _engine.GetShopCatalog();
            for (int i = 0; i < catalog.Count; i++)
            {
                ShopItemConfig item = catalog[i];
                if (item.category != catFilter) continue;

                string itemId = item.id;
                bool owned = !item.isConsumable && s.OwnsItem(itemId);
                int price = _mod.freeShopItems ? 0 : item.cost;

                UIStyle.CreateCard($"Item_{itemId}", content, out _, 14, 8f);
                Transform card = content.Find($"Item_{itemId}");
                RectTransform row = UIStyle.CreateHorizontalRow("Row", card, 14f, false);

                UIStyle.CreateArtThumbnail("Icon", row, item.iconKey, 98f, owned ? UIStyle.AccentEmerald : UIStyle.AccentGold);

                RectTransform col = UIStyle.CreateRect("Col", row);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 4f;
                UIStyle.CreateText("Name", col, item.name, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("Desc", col, item.description, 19, UIStyle.TextSecondary);

                string btnTxt = owned ? "OWNED ✓" : (price == 0 ? "FREE" : $"${price:N0}");
                Color btnCol = owned ? UIStyle.SurfaceInset : (s.money >= price ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated);
                Button buyBtn = UIStyle.CreateButton("Buy", row, btnTxt, btnCol, owned ? UIStyle.AccentEmerald : Color.white, 21, () =>
                {
                    string res = _engine.BuyShopItem(itemId);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    ShowCareerHub();
                }, 72f);
                buyBtn.GetComponent<LayoutElement>().preferredWidth = 174f;
                buyBtn.interactable = !owned;
            }
        }

        private void BuildAgentAndSponsorSection(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("AgentCard", content, out _, 18, 10f, UIStyle.SurfaceElevated);
            Transform ac = content.Find("AgentCard");
            UIStyle.CreateText("AHdr", ac, "FOOTBALL AGENT REPRESENTATION", 24, UIStyle.AccentPurple, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("ACur", ac, $"Current: {CareerEngine.GetAgentTitle(s.agentTier)}", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.agentTier < 3)
            {
                int nextTier = s.agentTier + 1;
                int cost = _mod.freeShopItems ? 0 : CareerEngine.GetAgentHireCost(nextTier);
                UIStyle.CreateText("ANext", ac, $"Next: {CareerEngine.GetAgentTitle(nextTier)}", 20, UIStyle.AccentSky);
                UIStyle.CreateButton("HireAgent", ac, $"HIRE TIER {nextTier} AGENT (${cost:N0})", UIStyle.AccentPurple, Color.white, 23, () =>
                {
                    string res = _engine.HireNextAgent();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    ShowCareerHub();
                }, 70f);
            }
            else
            {
                UIStyle.CreateText("AMax", ac, "MAX TIER REACHED — Global Super-Agent active!", 21, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            UIStyle.CreateCard("SpCurCard", content, out _, 18, 8f);
            Transform sc = content.Find("SpCurCard");
            UIStyle.CreateText("SHdr", sc, "ACTIVE SPONSORSHIP", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.activeSponsor != null && s.activeSponsor.weeksRemaining > 0 && !string.IsNullOrEmpty(s.activeSponsor.brandName))
                UIStyle.CreateText("SInfo", sc, $"{s.activeSponsor.brandName} ({s.activeSponsor.tierLabel})\n${s.activeSponsor.weeklyPay:N0}/wk  •  ${s.activeSponsor.goalBonus:N0}/goal  •  {s.activeSponsor.weeksRemaining}w left", 21, UIStyle.AccentEmerald);
            else
                UIStyle.CreateText("SNone", sc, "No active sponsor! Pick a brand deal below.", 21, UIStyle.TextMuted);

            if (s.sponsorOffers.Count == 0) _engine.RefreshSponsorOffers();
            for (int i = 0; i < s.sponsorOffers.Count; i++)
            {
                SponsorDeal sp = s.sponsorOffers[i];
                string spId = sp.id;
                bool unlocked = s.fans >= sp.minFansRequired || _mod.freeShopItems;

                UIStyle.CreateCard($"Sp_{spId}", content, out _, 16, 8f);
                Transform card = content.Find($"Sp_{spId}");
                UIStyle.CreateText("T", card, $"{sp.brandName} [{sp.tierLabel}]", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("D", card, $"${sp.weeklyPay:N0}/wk • ${sp.goalBonus:N0}/goal • {sp.weeksRemaining}w • Req: {sp.minFansRequired:N0} Fans", 20, unlocked ? UIStyle.AccentSky : UIStyle.TextMuted);
                Button signBtn = UIStyle.CreateButton("SignSp", card, unlocked ? "SIGN DEAL" : $"NEED {sp.minFansRequired:N0} FANS", unlocked ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated, Color.white, 22, () =>
                {
                    string res = _engine.SignSponsorDeal(spId);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    ShowCareerHub();
                }, 64f);
                signBtn.interactable = unlocked;
            }
        }

        // =====================================================================
        // MANAGER TACTICS & MARKET TABS
        // =====================================================================
        private void BuildManagerTacticsTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int fac = s.GetClubFacilities(s.manager.clubId, club != null ? club.facilities : 1);

            UIStyle.CreateCard("TacCard", content, out _, 18, 10f, UIStyle.SurfaceElevated);
            Transform tc = content.Find("TacCard");
            UIStyle.CreateText("THdr", tc, $"TACTICAL SYSTEM: {s.manager.tactic}", 25, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform tRow1 = UIStyle.CreateHorizontalRow("TR1", tc, 10f);
            RectTransform tRow2 = UIStyle.CreateHorizontalRow("TR2", tc, 10f);
            ManagerTactic[] tacs = { ManagerTactic.Balanced, ManagerTactic.Gegenpress, ManagerTactic.FastCounter, ManagerTactic.LowBlock };
            for (int i = 0; i < tacs.Length; i++)
            {
                ManagerTactic mt = tacs[i];
                Color col = s.manager.tactic == mt ? UIStyle.AccentEmerald : UIStyle.SurfaceCard;
                UIStyle.CreateButton($"T_{mt}", i < 2 ? tRow1 : tRow2, mt.ToString(), col, Color.white, 22, () =>
                {
                    ShowToast(_engine.ManagerSetTactic(mt));
                    ConfigAndSaveService.SaveCareer(s);
                    ShowCareerHub();
                }, 66f);
            }

            UIStyle.CreateCard("SqTrain", content, out _, 18, 10f);
            Transform st = content.Find("SqTrain");
            UIStyle.CreateText("SHdr", st, $"SQUAD TRAINING ({s.manager.squadSessionsLeftThisWeek} left)", 24, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform sRow1 = UIStyle.CreateHorizontalRow("SR1", st, 10f);
            RectTransform sRow2 = UIStyle.CreateHorizontalRow("SR2", st, 10f);
            ManagerTrainFocus[] foci = { ManagerTrainFocus.Attacking, ManagerTrainFocus.Defensive, ManagerTrainFocus.Fitness, ManagerTrainFocus.YouthAcademy };
            for (int i = 0; i < foci.Length; i++)
            {
                ManagerTrainFocus f = foci[i];
                Button b = UIStyle.CreateButton($"F_{f}", i < 2 ? sRow1 : sRow2, f.ToString(), UIStyle.AccentPurple, Color.white, 21, () =>
                {
                    ShowToast(_engine.ManagerTrainSquad(f));
                    ConfigAndSaveService.SaveCareer(s);
                    ShowCareerHub();
                }, 64f);
                b.interactable = s.manager.squadSessionsLeftThisWeek > 0;
            }

            UIStyle.CreateCard("FacCard", content, out _, 18, 10f);
            Transform fc = content.Find("FacCard");
            UIStyle.CreateText("FHdr", fc, $"INFRASTRUCTURE & OWNERSHIP (Lv.{fac}/5)", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            int facCost = _mod.freeShopItems ? 0 : fac * 450000;
            Button upFac = UIStyle.CreateButton("UpFac", fc, fac >= 5 ? "MAX FACILITIES (Lv.5)" : $"UPGRADE FACILITIES (${facCost:N0})", UIStyle.AccentEmerald, Color.white, 22, () =>
            {
                ShowToast(_engine.ManagerUpgradeFacilities());
                ConfigAndSaveService.SaveCareer(s);
                ShowCareerHub();
            }, 68f);
            upFac.interactable = fac < 5;

            RectTransform invRow = UIStyle.CreateHorizontalRow("InvRow", fc, 10f);
            UIStyle.CreateButton("InjectBtn", invRow, "INJECT $250K CASH", UIStyle.AccentSky, UIStyle.BgCanvas, 20, () =>
            {
                ShowToast(_engine.ManagerInjectPersonalFunds(250000));
                ConfigAndSaveService.SaveCareer(s);
                ShowCareerHub();
            }, 64f);
            if (!s.manager.ownsClub)
            {
                UIStyle.CreateButton("BuyClubBtn", invRow, "BUY CLUB ($2M)", UIStyle.AccentGold, UIStyle.BgCanvas, 20, () =>
                {
                    ShowToast(_engine.BuyClubOwnership());
                    ConfigAndSaveService.SaveCareer(s);
                    ShowCareerHub();
                }, 64f);
            }
        }

        private void BuildManagerMarketTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("MktHdr", content, out _, 16, 6f, UIStyle.SurfaceElevated);
            Transform hdr = content.Find("MktHdr");
            UIStyle.CreateText("B", hdr, $"Club Budget: ${s.manager.clubBudget:N0}  •  Team OVR: {s.GetClubRating(s.manager.clubId)}", 23, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);

            if (s.manager.transferMarket.Count == 0) _engine.RefreshManagerTransferMarket();
            for (int i = 0; i < s.manager.transferMarket.Count; i++)
            {
                ManagerTransferTarget t = s.manager.transferMarket[i];
                string tid = t.id;
                int fee = _mod.freeShopItems ? 0 : t.fee;
                UIStyle.CreateCard($"Tgt_{tid}", content, out _, 16, 8f);
                Transform card = content.Find($"Tgt_{tid}");
                UIStyle.CreateText("N", card, $"{t.playerName} ({t.position}) • Age {t.age} • OVR {t.rating}", 25, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("D", card, $"+{t.squadRatingBoost} Team OVR • Fee: ${fee:N0}", 21, UIStyle.AccentSky);
                UIStyle.CreateButton("SignBtn", card, $"SIGN (${fee:N0})", s.manager.clubBudget >= fee ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated, Color.white, 22, () =>
                {
                    ShowToast(_engine.ManagerSignPlayer(tid));
                    ConfigAndSaveService.SaveCareer(s);
                    ShowCareerHub();
                }, 64f);
            }
            UIStyle.CreateButton("ScoutNew", content, "REFRESH SCOUT SHORTLIST", UIStyle.SurfaceElevated, UIStyle.AccentGold, 22, () =>
            {
                _engine.RefreshManagerTransferMarket();
                ConfigAndSaveService.SaveCareer(s);
                ShowToast("Fresh scout shortlist loaded!");
                ShowCareerHub();
            }, 64f);
        }

        // =====================================================================
        // LEAGUE & CUPS TAB
        // =====================================================================
        private void BuildLeagueTab(Transform content, CareerSaveData s)
        {
            RectTransform filterRow = UIStyle.CreateHorizontalRow("DivFilters", content, 8f);
            string[] names = { "DIV 1", "DIV 2", "DIV 3", "CUPS" };
            int[] values = { 1, 2, 3, 0 };
            for (int i = 0; i < names.Length; i++)
            {
                int val = values[i];
                Color c = _leagueFilterTier == val ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"F_{val}", filterRow, names[i], c, Color.white, 22, () => { _leagueFilterTier = val; ShowCareerHub(); }, 62f);
            }

            if (_leagueFilterTier == 0) { BuildCupBracketSection(content, s); return; }

            DivisionConfig div = _world.GetDivision(_leagueFilterTier);
            UIStyle.CreateCard("TableCard", content, out _, 14, 6f);
            Transform tCard = content.Find("TableCard");
            UIStyle.CreateText("DivTitle", tCard, $"{div?.name ?? "League"} (S{s.seasonNumber})", 25, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            AddStandingRow(tCard, "#", "CLUB", "P", "W-D-L", "GD", "PTS", UIStyle.SurfaceInset, UIStyle.TextSecondary, true);

            List<ClubStanding> table = _engine.GetSortedStandings(_leagueFilterTier);
            for (int i = 0; i < table.Count; i++)
            {
                ClubStanding row = table[i];
                bool isUserClub = row.clubId == s.ActiveClubId;
                Color bg = isUserClub ? UIStyle.Hex("#1E3A5F") : (i % 2 == 0 ? UIStyle.SurfaceCard : UIStyle.SurfaceInset);
                Color rankCol = UIStyle.TextPrimary;
                if (_leagueFilterTier == 1 && i < 4) rankCol = UIStyle.AccentEmerald;
                else if (_leagueFilterTier > 1 && i < 2) rankCol = UIStyle.AccentEmerald;
                else if (_leagueFilterTier < 3 && i >= table.Count - 2) rankCol = UIStyle.AccentDanger;
                if (isUserClub) rankCol = UIStyle.AccentGold;
                string gd = row.GoalDifference >= 0 ? $"+{row.GoalDifference}" : row.GoalDifference.ToString();
                AddStandingRow(tCard, (i + 1).ToString(), row.clubName, row.played.ToString(), $"{row.won}-{row.drawn}-{row.lost}", gd, row.points.ToString(), bg, rankCol, isUserClub);
            }

            UIStyle.CreateCard("ScorersCard", content, out _, 14, 6f);
            Transform sCard = content.Find("ScorersCard");
            UIStyle.CreateText("STitle", sCard, $"DIV {_leagueFilterTier} GOLDEN BOOT RACE", 24, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            List<ScorerEntry> scorers = _engine.GetSortedScorers(_leagueFilterTier);
            int maxShow = Mathf.Min(8, scorers.Count);
            for (int i = 0; i < maxShow; i++)
            {
                ScorerEntry sc = scorers[i];
                UIStyle.CreateText($"Sc_{i}", sCard, $"{i + 1}. {sc.playerName} ({sc.clubShort}) — {sc.goals}G | {sc.assists}A", 21, sc.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, sc.isUser ? FontStyle.Bold : FontStyle.Normal);
            }
        }

        private void AddStandingRow(Transform parent, string pos, string club, string p, string wdl, string gd, string pts, Color bg, Color textCol, bool bold)
        {
            Image rowImg = UIStyle.CreatePanel($"Row_{pos}_{club}", parent, bg, false);
            rowImg.gameObject.AddComponent<LayoutElement>().minHeight = 44f;
            HorizontalLayoutGroup hlg = rowImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            FontStyle fs = bold ? FontStyle.Bold : FontStyle.Normal;
            AddCell(rowImg.transform, pos, 42f, textCol, TextAnchor.MiddleCenter, fs);
            Text clubTxt = AddCell(rowImg.transform, club, 240f, textCol, TextAnchor.MiddleLeft, fs);
            clubTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(rowImg.transform, p, 48f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, wdl, 114f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, gd, 66f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, pts, 64f, bold ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        private Text AddCell(Transform parent, string text, float width, Color color, TextAnchor align, FontStyle style)
        {
            Text t = UIStyle.CreateText("C", parent, text, 20, color, align, style);
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            return t;
        }

        private void BuildCupBracketSection(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("FACard", content, out _, 18, 8f);
            Transform fa = content.Find("FACard");
            UIStyle.CreateText("FAT", fa, _world.nationalCupName.ToUpperInvariant(), 25, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold);
            string faRound = s.nationalCup.userRoundReached == 4 ? "CHAMPIONS!" : (s.nationalCup.userRoundReached == 3 ? "FINAL (Wk 17)" : (s.nationalCup.userRoundReached == 2 ? "Semi-Final (Wk 12)" : "Quarter-Final (Wk 6)"));
            UIStyle.CreateText("FAD", fa, $"30-club domestic knockout • Status: {faRound}", 21, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreateCard("CupCard", content, out _, 18, 10f);
            Transform card = content.Find("CupCard");
            RectTransform chdr = UIStyle.CreateHorizontalRow("CHdr", card, 12f, false);
            UIStyle.CreateArtThumbnail("CIc", chdr, "trophy_continental", 78f, UIStyle.AccentGold);
            Text cTitle = UIStyle.CreateText("Title", chdr, _world.continentalCupName.ToUpperInvariant(), 25, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            cTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            CupBracketState cup = s.continentalCup;
            if (cup == null || !cup.active) UIStyle.CreateText("Wait", card, "Top 4 of Div 1 qualify after Matchday 18.", 22, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            else
            {
                UIStyle.CreateText("S1", card, $"SEMI 1: {_world.GetClub(cup.semi1HomeId)?.name} {(cup.semi1Played ? $"{cup.semi1HomeGoals}-{cup.semi1AwayGoals}" : "vs")} {_world.GetClub(cup.semi1AwayId)?.name}", 22, UIStyle.TextPrimary, TextAnchor.MiddleCenter);
                UIStyle.CreateText("S2", card, $"SEMI 2: {_world.GetClub(cup.semi2HomeId)?.name} {(cup.semi2Played ? $"{cup.semi2HomeGoals}-{cup.semi2AwayGoals}" : "vs")} {_world.GetClub(cup.semi2AwayId)?.name}", 22, UIStyle.TextPrimary, TextAnchor.MiddleCenter);
                if (!string.IsNullOrEmpty(cup.championClubId))
                    UIStyle.CreateText("Ch", card, $"CHAMPION: {_world.GetClub(cup.championClubId)?.name}", 26, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            UIStyle.CreateCard("WCCard", content, out _, 18, 8f);
            Transform wc = content.Find("WCCard");
            RectTransform whdr = UIStyle.CreateHorizontalRow("WHdr", wc, 12f, false);
            UIStyle.CreateArtThumbnail("WIc", whdr, "trophy_worldcup", 78f, UIStyle.AccentEmerald);
            Text wTitle = UIStyle.CreateText("WT", whdr, $"WORLD CUP • {s.nationality.ToUpperInvariant()}", 25, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            wTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            int nextWc = ((s.seasonNumber + 3) / 4) * 4;
            UIStyle.CreateText("WInfo", wc, $"Status: {(s.international.calledUp ? "CALLED UP" : "Reach OVR 68")} • {s.international.caps} Caps, {s.international.goals}G, {s.international.worldCupTitles} World Cups\nNext World Cup: Season {nextWc} (or Force World Cup in MODS)", 20, UIStyle.TextSecondary);
        }

        // =====================================================================
        // CLUB, BALLON D'OR, HONORS GALLERY & MANAGER TRANSITION
        // =====================================================================
        private void BuildClubTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            UIStyle.CreateCard("ContractCard", content, out _, 18, 8f, UIStyle.SurfaceElevated);
            Transform cCard = content.Find("ContractCard");
            UIStyle.CreateText("CTitle", cCard, club?.name ?? "Club", 28, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.manager.isActive)
            {
                UIStyle.CreateText("CInfo", cCard, $"Head Coach • {s.manager.totalWins}W-{s.manager.totalDraws}D-{s.manager.totalLosses}L • {s.manager.managerTrophies} Trophies • {(s.manager.ownsClub ? "OWNER" : "Employee")}", 21, UIStyle.TextSecondary);
            }
            else
            {
                UIStyle.CreateText("CInfo", cCard, $"Div {_engine.GetUserDivisionTier()} • Team OVR {s.GetClubRating(s.contract.clubId)} • Salary ${s.contract.weeklySalary:N0}/wk • Goal Bonus ${s.contract.goalBonus:N0} • {s.contract.weeksRemaining}w left ({s.contract.role})", 21, UIStyle.TextSecondary);
                if (s.contractRenewalAvailable)
                {
                    UIStyle.CreateButton("RenewBtn", cCard, $"ACCEPT RENEWAL (${s.renewalSalaryOffer:N0}/wk)", UIStyle.AccentEmerald, Color.white, 22, () =>
                    {
                        ShowToast(_engine.AcceptContractRenewal());
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowCareerHub();
                    }, 66f);
                }
            }

            if (!s.manager.isActive)
            {
                UIStyle.CreateCard("OffersCard", content, out _, 18, 10f);
                Transform oCard = content.Find("OffersCard");
                UIStyle.CreateText("OTitle", oCard, $"TRANSFER OFFERS ({s.transferOffers.Count})", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (s.transferOffers.Count == 0) UIStyle.CreateText("NoOffers", oCard, "No active bids yet. Hire a better Agent in SHOP!", 20, UIStyle.TextMuted);
                else
                {
                    for (int i = 0; i < s.transferOffers.Count; i++)
                    {
                        TransferOffer offer = s.transferOffers[i];
                        string offerId = offer.id;
                        UIStyle.CreateCard($"Offer_{offerId}", oCard, out _, 14, 6f, UIStyle.SurfaceInset);
                        Transform oc = oCard.Find($"Offer_{offerId}");
                        UIStyle.CreateText("OName", oc, $"{offer.clubName} (Div {offer.divisionTier} • OVR {offer.clubRating})", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                        UIStyle.CreateText("OTerms", oc, $"${offer.weeklySalary:N0}/wk • Bonus ${offer.goalBonus:N0} • {offer.promisedRole}", 20, UIStyle.AccentSky);
                        RectTransform row = UIStyle.CreateHorizontalRow("Btns", oc, 10f);
                        UIStyle.CreateButton("Acc", row, "SIGN", UIStyle.AccentEmerald, Color.white, 21, () =>
                        {
                            ShowToast(_engine.AcceptTransferOffer(offerId));
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            ConfigAndSaveService.SaveCareer(_engine.Save);
                            ShowCareerHub();
                        }, 60f);
                        UIStyle.CreateButton("Dec", row, "DECLINE", UIStyle.SurfaceElevated, UIStyle.TextSecondary, 21, () =>
                        {
                            _engine.DeclineTransferOffer(offerId);
                            ConfigAndSaveService.SaveCareer(_engine.Save);
                            ShowCareerHub();
                        }, 60f);
                    }
                }
            }

            if (s.lastBallonDorRanking != null && s.lastBallonDorRanking.Count >= 3)
            {
                UIStyle.CreateCard("BallonCard", content, out _, 18, 8f, UIStyle.Hex("#241F14"));
                Transform bc = content.Find("BallonCard");
                RectTransform bh = UIStyle.CreateHorizontalRow("BH", bc, 12f, false);
                UIStyle.CreateArtThumbnail("BIc", bh, "trophy_ballondor", 76f, UIStyle.AccentGold);
                Text bt = UIStyle.CreateText("BT", bh, "BALLON D'OR VOTING TOP 3", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                bt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                for (int i = 0; i < 3; i++)
                {
                    BallonDorNominee n = s.lastBallonDorRanking[i];
                    UIStyle.CreateText($"BN_{i}", bc, $"#{i + 1} {n.playerName} ({n.clubName}) — {n.votePoints} pts", 20, n.isUser ? UIStyle.AccentEmerald : UIStyle.TextPrimary, TextAnchor.MiddleLeft, n.isUser ? FontStyle.Bold : FontStyle.Normal);
                }
            }

            UIStyle.CreateCard("AwardsCard", content, out _, 18, 8f);
            Transform awCard = content.Find("AwardsCard");
            UIStyle.CreateText("AwTitle", awCard, $"TROPHY CABINET & HONORS ({s.awards.Count})", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("Totals", awCard, $"Career: {s.careerAppearances} Apps • {s.careerGoals}G • {s.careerAssists}A • {s.potmCount} POTM • {s.careerTrophies} Trophies", 20, UIStyle.TextSecondary);
            if (s.awards.Count == 0) UIStyle.CreateText("NoneAw", awCard, "Win POTM, Golden Boy, Golden Boot, Playmaker, FA Cup, League, Treble, World Cup, or Ballon d'Or!", 19, UIStyle.TextMuted);
            else
            {
                int maxAwards = Mathf.Min(18, s.awards.Count);
                for (int i = s.awards.Count - 1; i >= s.awards.Count - maxAwards; i--)
                {
                    AwardRecord a = s.awards[i];
                    RectTransform aRow = UIStyle.CreateHorizontalRow($"Aw_{i}", awCard, 12f, false);
                    UIStyle.CreateArtThumbnail("AIc", aRow, string.IsNullOrEmpty(a.iconKey) ? "trophy_continental" : a.iconKey, 58f, UIStyle.AccentGold);
                    Text at = UIStyle.CreateText("AT", aRow, $"[S{a.seasonNumber}] {a.title}\n{a.detail}", 19, a.category == AwardCategory.WorldHonor ? UIStyle.AccentGold : UIStyle.TextPrimary);
                    at.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                }
            }

            if (s.seasonHistory.Count > 0)
            {
                UIStyle.CreateCard("HistCard", content, out _, 16, 6f);
                Transform hCard = content.Find("HistCard");
                UIStyle.CreateText("HTitle", hCard, "SEASON HISTORY", 23, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int i = s.seasonHistory.Count - 1; i >= 0; i--)
                {
                    CareerSeasonRecord r = s.seasonHistory[i];
                    string st = r.isManagerSeason ? $"MGR {r.goals}W-{r.assists}D" : $"{r.appearances}A {r.goals}G {r.assists}Ast ({r.averageRating:0.00})";
                    UIStyle.CreateText($"H_{i}", hCard, $"S{r.seasonNumber} ({r.age}y) {r.clubName} [D{r.divisionTier} #{r.finalLeaguePosition}] • {st}", 19, UIStyle.TextSecondary);
                }
            }

            if (!s.manager.isActive)
            {
                UIStyle.CreateButton("RetireBtn", content, "RETIRE & ENTER MANAGER MODE", UIStyle.AccentPurple, Color.white, 23, () =>
                {
                    _engine.RetireCareer();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowCareerHub();
                }, 70f);
            }
            else
            {
                UIStyle.CreateButton("SwitchClubMgr", content, "EXPLORE NEW MANAGER OFFERS", UIStyle.AccentPurple, Color.white, 22, () =>
                {
                    _engine.GenerateManagerJobOffers();
                    ShowManagerJobModal();
                }, 68f);
            }
        }

        // =====================================================================
        // MODS & SANDBOX TAB
        // =====================================================================
        private void BuildModTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("MultCard", content, out _, 16, 10f);
            Transform mc = content.Find("MultCard");
            AddMultiplierRow(mc, "XP Multiplier", $"{_mod.xpMultiplier:0.0}x",
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });
            AddMultiplierRow(mc, "Salary & Prize Multiplier", $"{_mod.salaryMultiplier:0.0}x",
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });

            UIStyle.CreateCard("ToggleCard", content, out _, 16, 8f);
            Transform tc = content.Find("ToggleCard");
            AddModToggle(tc, "Unlimited Stamina (∞ HP)", _mod.unlimitedStamina, () => { _mod.unlimitedStamina = !_mod.unlimitedStamina; ApplyAndSaveMod(); });
            AddModToggle(tc, "No Injuries", _mod.noInjuries, () => { _mod.noInjuries = !_mod.noInjuries; ApplyAndSaveMod(); });
            AddModToggle(tc, "Always Starting XI", _mod.alwaysStarter, () => { _mod.alwaysStarter = !_mod.alwaysStarter; ApplyAndSaveMod(); });
            AddModToggle(tc, "Frequent Transfer Offers", _mod.easyTransferOffers, () => { _mod.easyTransferOffers = !_mod.easyTransferOffers; ApplyAndSaveMod(); });
            AddModToggle(tc, "Boost Key Moment Odds (+18%)", _mod.boostKeyMomentOdds, () => { _mod.boostKeyMomentOdds = !_mod.boostKeyMomentOdds; ApplyAndSaveMod(); });
            AddModToggle(tc, "Free Shop, Agent & Upgrades", _mod.freeShopItems, () => { _mod.freeShopItems = !_mod.freeShopItems; ApplyAndSaveMod(); });
            AddModToggle(tc, "Force World Cup This Season", _mod.forceWorldCupThisSeason, () => { _mod.forceWorldCupThisSeason = !_mod.forceWorldCupThisSeason; ApplyAndSaveMod(); });

            UIStyle.CreateCard("SandboxCard", content, out _, 16, 10f);
            Transform sb = content.Find("SandboxCard");
            UIStyle.CreateText("ST", sb, "INSTANT SANDBOX BOOSTERS", 22, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform sbRow1 = UIStyle.CreateHorizontalRow("SBR1", sb, 10f);
            UIStyle.CreateButton("FullStam", sbRow1, "FULL HP", UIStyle.AccentEmerald, Color.white, 21, () =>
            {
                s.stamina = 100f; s.injuryWeeksRemaining = 0; ConfigAndSaveService.SaveCareer(s); ShowToast("HP 100% & healed!"); ShowCareerHub();
            }, 62f);
            UIStyle.CreateButton("AddCash", sbRow1, "+$500,000", UIStyle.AccentGold, UIStyle.BgCanvas, 21, () =>
            {
                s.money += 500000; if (s.manager.isActive) s.manager.clubBudget += 1000000; ConfigAndSaveService.SaveCareer(s); ShowToast("+$500,000 added!"); ShowCareerHub();
            }, 62f);

            RectTransform sbRow2 = UIStyle.CreateHorizontalRow("SBR2", sb, 10f);
            UIStyle.CreateButton("BoostStats", sbRow2, "+3 ALL STATS", UIStyle.AccentPurple, Color.white, 21, () =>
            {
                s.stats.shooting.level = Mathf.Min(99, s.stats.shooting.level + 3);
                s.stats.passing.level = Mathf.Min(99, s.stats.passing.level + 3);
                s.stats.dribbling.level = Mathf.Min(99, s.stats.dribbling.level + 3);
                s.stats.pace.level = Mathf.Min(99, s.stats.pace.level + 3);
                s.stats.physical.level = Mathf.Min(99, s.stats.physical.level + 3);
                s.stats.defending.level = Mathf.Min(99, s.stats.defending.level + 3);
                ConfigAndSaveService.SaveCareer(s); ShowToast("+3 all stats!"); ShowCareerHub();
            }, 62f);
            UIStyle.CreateButton("AddFans", sbRow2, "+10K FANS", UIStyle.AccentSky, UIStyle.BgCanvas, 21, () =>
            {
                s.fans += 10000; _engine.RefreshSponsorOffers(); ConfigAndSaveService.SaveCareer(s); ShowToast("+10,000 Fans!"); ShowCareerHub();
            }, 62f);

            if (!s.manager.isActive)
            {
                UIStyle.CreateButton("JumpMgr", sb, "SANDBOX: ENTER MANAGER MODE NOW", UIStyle.AccentPurple, Color.white, 21, () =>
                {
                    _engine.GenerateManagerJobOffers(); ShowManagerJobModal();
                }, 62f);
            }

            UIStyle.CreateCard("JsonCard", content, out _, 16, 8f, UIStyle.SurfaceInset);
            Transform jc = content.Find("JsonCard");
            UIStyle.CreateText("JPath", jc, $"JSON Path:\n{ConfigAndSaveService.PersistentDir}", 18, UIStyle.TextMuted);
            RectTransform jRow = UIStyle.CreateHorizontalRow("JRow", jc, 10f);
            UIStyle.CreateButton("ReloadJson", jRow, "RELOAD JSON", UIStyle.SurfaceElevated, UIStyle.AccentEmerald, 20, () =>
            {
                _mod = ConfigAndSaveService.LoadModConfig(); _world = ConfigAndSaveService.LoadWorldConfig();
                _engine.SetModConfig(_mod); _engine.SetWorldConfig(_world);
                ShowToast("Reloaded JSON!"); ShowCareerHub();
            }, 60f);
            UIStyle.CreateButton("ResetMods", jRow, "RESET MODS", UIStyle.SurfaceElevated, UIStyle.AccentDanger, 20, () =>
            {
                _mod = new ModConfig(); ApplyAndSaveMod(); ShowToast("Mods reset.");
            }, 60f);

            UIStyle.CreateButton("SaveExit", content, "SAVE & TITLE SCREEN", UIStyle.SurfaceElevated, UIStyle.TextPrimary, 23, () =>
            {
                ConfigAndSaveService.SaveCareer(_engine.Save); ShowTitleScreen();
            }, 68f);
        }

        private void AddMultiplierRow(Transform parent, string label, string valueStr, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Mult_{label}", parent, 8f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIStyle.CreateButton("Dec", row, "-", UIStyle.SurfaceElevated, Color.white, 26, onDec, 54f).GetComponent<LayoutElement>().preferredWidth = 76f;
            Text val = UIStyle.CreateText("Val", row, valueStr, 23, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            val.gameObject.AddComponent<LayoutElement>().minWidth = 88f;
            UIStyle.CreateButton("Inc", row, "+", UIStyle.AccentEmerald, Color.white, 26, onInc, 54f).GetComponent<LayoutElement>().preferredWidth = 76f;
        }

        private void AddModToggle(Transform parent, string label, bool isOn, UnityEngine.Events.UnityAction onToggle)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Tog_{label}", parent, 10f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 20, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button btn = UIStyle.CreateButton("State", row, isOn ? "ON" : "OFF", isOn ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated, Color.white, 21, onToggle, 54f);
            btn.GetComponent<LayoutElement>().preferredWidth = 120f;
        }

        private void ApplyAndSaveMod()
        {
            _engine.SetModConfig(_mod);
            ConfigAndSaveService.SaveModConfig(_mod);
            if (_engine.Save != null) ConfigAndSaveService.SaveCareer(_engine.Save);
            ShowCareerHub();
        }

        // =====================================================================
        // 4. BROADCAST-STYLE LIVE 2D STADIUM MATCH SCREEN
        // =====================================================================
        private void StartLiveMatch(MatchContext ctx)
        {
            _screen = AppScreen.LiveMatch;
            _matchResultModalOpen = false;
            _renderedKeyMoment = null;
            _matchSpeed = Mathf.Clamp(_mod.fastSimSpeed, 1, 4);
            _matchSim = new MatchSimulator(ctx, _engine.Save, _mod);

            CloseModal();
            ClearContainer(_screenContainer);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("MatchScroll", _screenContainer, out RectTransform content, 12f, 16);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            // TV Broadcast Score Bug Header
            UIStyle.CreateCard("ScoreBug", content, out _, 14, 6f, UIStyle.SurfaceElevated);
            Transform sb = content.Find("ScoreBug");
            UIStyle.CreateText("Comp", sb, ctx.competitionTitle.ToUpperInvariant(), 19, ctx.isWorldCupMatch ? UIStyle.AccentGold : UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold);
            RectTransform bugRow = UIStyle.CreateHorizontalRow("BugRow", sb, 12f, false);
            _matchScoreText = UIStyle.CreateText("Score", bugRow, $"{ctx.HomeShort}  0 - 0  {ctx.AwayShort}", 40, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            _matchScoreText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _matchMinuteText = UIStyle.CreateText("Min", bugRow, "0'", 30, UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold);
            _matchMinuteText.gameObject.AddComponent<LayoutElement>().minWidth = 140f;
            _matchUserStatText = UIStyle.CreateText("UserStat", sb, "", 21, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 2D Tactical Stadium
            Color homeCol = ctx.hasCustomColors ? ctx.homeColorOverride : UIStyle.Hex(ctx.homeClub.primaryColor);
            Color awayCol = ctx.hasCustomColors ? ctx.awayColorOverride : UIStyle.Hex(ctx.awayClub.primaryColor);
            if (Vector3.Distance(new Vector3(homeCol.r, homeCol.g, homeCol.b), new Vector3(awayCol.r, awayCol.g, awayCol.b)) < 0.35f)
                awayCol = UIStyle.Hex("#F8FAFC");
            _pitchView = TacticalPitchView.Build(content, homeCol, awayCol);

            // Speed & Fast Sim Controls
            RectTransform ctrlRow = UIStyle.CreateHorizontalRow("Controls", content, 8f);
            UIStyle.CreateButton("Spd1", ctrlRow, "1x", UIStyle.SurfaceElevated, Color.white, 22, () => { _matchSpeed = 1f; ShowToast("1x", 0.8f); }, 58f);
            UIStyle.CreateButton("Spd2", ctrlRow, "2x", UIStyle.SurfaceElevated, Color.white, 22, () => { _matchSpeed = 2f; ShowToast("2x", 0.8f); }, 58f);
            UIStyle.CreateButton("Spd4", ctrlRow, "4x", UIStyle.SurfaceElevated, Color.white, 22, () => { _matchSpeed = 4f; ShowToast("4x", 0.8f); }, 58f);
            UIStyle.CreateButton("FastSim", ctrlRow, "FAST SIM", UIStyle.AccentGold, UIStyle.BgCanvas, 21, () =>
            {
                if (_matchSim != null && !_matchSim.IsFinished) { _matchSim.FastSimRemaining(); UpdateLiveMatchUI(); }
            }, 58f);

            // Key Moment Decision Card
            Image kmCard = UIStyle.CreateCard("KeyMomentBox", content, out _, 18, 10f, UIStyle.Hex("#1E2942"));
            _keyMomentBox = kmCard.rectTransform;
            _keyMomentBox.gameObject.SetActive(false);

            _matchContinueBtn = UIStyle.CreateButton("ContinueMatchBtn", content, "FULL TIME — CONTINUE", UIStyle.AccentEmerald, Color.white, 26, () =>
            {
                if (_matchSim == null) return;
                MatchOutcome outcome = _matchSim.BuildOutcome();
                _matchResultModalOpen = true;
                _engine.CompleteMatchAndAdvanceWeek(outcome);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                _activeTab = CareerTab.Home;
                ShowCareerHub();
                if (!_engine.Save.seasonEndedWaitingSummary) ShowPostMatchModal(outcome);
            }, 82f);
            _matchContinueBtn.gameObject.SetActive(false);

            UIStyle.CreateCard("CommCard", content, out _, 14, 6f, UIStyle.SurfaceCard);
            Transform cc = content.Find("CommCard");
            UIStyle.CreateText("CHdr", cc, "MATCH TICKER", 19, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            _matchCommentaryText = UIStyle.CreateText("CommText", cc, "", 20, UIStyle.TextSecondary);

            UpdateLiveMatchUI();
        }

        private void UpdateLiveMatchUI()
        {
            if (_matchSim == null) return;
            MatchContext ctx = _matchSim.Context;
            _pitchView?.Sync(_matchSim);

            if (_matchScoreText != null) _matchScoreText.text = $"{ctx.HomeShort}  {_matchSim.HomeGoals} - {_matchSim.AwayGoals}  {ctx.AwayShort}";
            if (_matchMinuteText != null) _matchMinuteText.text = _matchSim.IsFinished ? "FT" : $"{Mathf.FloorToInt(_matchSim.CurrentMinute)}'";
            if (_matchUserStatText != null)
            {
                _matchUserStatText.text = ctx.isManagerMatch
                    ? $"MANAGER ({ctx.managerTactic}) • Touchline Control"
                    : (_matchSim.UserOnPitch
                        ? $"{_engine.Save.playerName} • Rating {_matchSim.UserRating:0.0} • {_matchSim.UserGoals}G {_matchSim.UserAssists}A"
                        : $"{_engine.Save.playerName} • {(ctx.userInjured ? "Injured" : "On Bench")}");
            }
            if (_matchCommentaryText != null) _matchCommentaryText.text = string.Join("\n", _matchSim.Commentary);

            if (_matchSim.ActiveKeyMoment != _renderedKeyMoment)
            {
                _renderedKeyMoment = _matchSim.ActiveKeyMoment;
                RebuildKeyMomentPanel(_renderedKeyMoment);
            }
            if (_matchContinueBtn != null) _matchContinueBtn.gameObject.SetActive(_matchSim.IsFinished);
        }

        private void RebuildKeyMomentPanel(MatchKeyMoment km)
        {
            if (_keyMomentBox == null) return;
            ClearContainer(_keyMomentBox);
            if (km == null) { _keyMomentBox.gameObject.SetActive(false); return; }

            _keyMomentBox.gameObject.SetActive(true);
            UIStyle.CreateText("KMHdr", _keyMomentBox, km.headline, 26, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("KMDesc", _keyMomentBox, km.narrative, 22, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            for (int i = 0; i < km.options.Count; i++)
            {
                int idx = i;
                MatchChoiceOption opt = km.options[i];
                int pct = Mathf.RoundToInt(opt.successChance * 100f);
                Color btnCol = pct >= 65 ? UIStyle.AccentEmerald : (pct >= 48 ? UIStyle.AccentSky : UIStyle.AccentPurple);
                UIStyle.CreateButton($"Opt_{i}", _keyMomentBox, $"{opt.label}  [{pct}%]\n{opt.description}", btnCol, Color.white, 22, () =>
                {
                    if (_matchSim != null) { _matchSim.ResolveKeyMoment(idx); UpdateLiveMatchUI(); }
                }, 84f);
            }
        }

        // =====================================================================
        // 5. MODALS (PLAYER PROFILE, POST-MATCH, SEASON CEREMONY, RETIRED, MANAGER JOBS)
        // =====================================================================
        private void ShowPlayerProfileModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            Transform card = OpenModalCard(s.manager.isActive ? "MANAGER PROFILE" : "PLAYER PROFILE & STATS");

            RectTransform top = UIStyle.CreateHorizontalRow("PTop", card, 14f, false);
            UIStyle.CreateArtThumbnail("PAv", top, s.manager.isActive ? "manager_clipboard" : "avatar_player", 112f, UIStyle.AccentGold);
            Text pInfo = UIStyle.CreateText("PInf", top,
                $"{s.playerName} ({(s.manager.isActive ? "HEAD COACH" : s.position.ToString())})\n" +
                $"Age {s.age} • {s.nationality} • OVR {s.GetOverall()}\n" +
                $"Career: {s.careerAppearances} Apps • {s.careerGoals}G • {s.careerAssists}A • {s.awards.Count} Honors",
                22, UIStyle.TextPrimary);
            pInfo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 6-Attribute Compact 2x3 Readout
            string[] statNames = { "SHOOTING", "PASSING", "DRIBBLING", "PACE", "PHYSICAL", "DEFENDING" };
            int[] statVals = { s.stats.shooting.level, s.stats.passing.level, s.stats.dribbling.level, s.stats.pace.level, s.stats.physical.level, s.stats.defending.level };
            for (int r = 0; r < 3; r++)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"PR_{r}", card, 10f);
                for (int c = 0; c < 2; c++)
                {
                    int idx = r * 2 + c;
                    UIStyle.CreatePillBadge($"St_{idx}", row, $"{statNames[idx]}:  {statVals[idx]}", UIStyle.SurfaceCard, statVals[idx] >= 80 ? UIStyle.AccentGold : UIStyle.AccentEmerald, 21, 0f, 54f);
                }
            }

            UIStyle.CreateText("OwnInfo", card, $"Owned Gear/Lifestyle Items: {s.ownedShopItemIds.Count} • Agent: Tier {s.agentTier} • Int'l Caps: {s.international.caps}", 20, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            UIStyle.CreateButton("CloseProf", card, "CLOSE", UIStyle.AccentEmerald, Color.white, 25, CloseModal, 72f);
        }

        private void ShowPostMatchModal(MatchOutcome o)
        {
            if (o == null) return;
            Transform card = OpenModalCard(o.isWorldCupMatch ? "WORLD CUP FULL TIME" : "MATCH RESULT");
            string hName = !string.IsNullOrEmpty(o.fixture.homeDisplayName) ? o.fixture.homeDisplayName : _world.GetClub(o.fixture.homeClubId)?.name;
            string aName = !string.IsNullOrEmpty(o.fixture.awayDisplayName) ? o.fixture.awayDisplayName : _world.GetClub(o.fixture.awayClubId)?.name;

            UIStyle.CreateText("Score", card, $"{hName}  {o.homeGoals} - {o.awayGoals}  {aName}", 28, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (o.isManagerMatch) UIStyle.CreateText("MRes", card, "Squad morale, club budget & board confidence updated!", 22, UIStyle.AccentSky, TextAnchor.MiddleCenter);
            else if (o.userPlayed)
            {
                string motm = o.userMotm ? "  ★ MAN OF THE MATCH!" : "";
                UIStyle.CreateText("Stats", card, $"Match Rating: {o.userRating:0.0}{motm}\nGoals: {o.userGoals}  |  Assists: {o.userAssists}\nMatch XP: +{Mathf.RoundToInt(o.xpEarned * _mod.xpMultiplier * _engine.GetShopXpMultiplier())}", 23, UIStyle.AccentSky, TextAnchor.MiddleCenter);
            }
            else UIStyle.CreateText("NoPlay", card, "You did not feature in this match.", 22, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            UIStyle.CreateButton("OkBtn", card, "CONTINUE", UIStyle.AccentEmerald, Color.white, 26, CloseModal, 76f);
        }

        private void ShowSeasonSummaryModal()
        {
            Transform card = OpenModalCard($"SEASON {_engine.Save.seasonNumber} AWARDS CEREMONY");
            RectTransform icRow = UIStyle.CreateHorizontalRow("CerIcons", card, 12f, false);
            UIStyle.CreateArtThumbnail("T1", icRow, "trophy_ballondor", 80f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T2", icRow, "trophy_continental", 80f, UIStyle.AccentSky);
            UIStyle.CreateArtThumbnail("T3", icRow, "trophy_goldenboot", 80f, UIStyle.AccentEmerald);

            UIStyle.CreateText("Body", card, _engine.Save.pendingSeasonSummaryText, 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            UIStyle.CreateButton("NextSeasonBtn", card, "BEGIN NEXT SEASON ->", UIStyle.AccentEmerald, Color.white, 26, () =>
            {
                _engine.StartNextSeason();
                _leagueFilterTier = _engine.GetUserDivisionTier();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                ShowCareerHub();
            }, 78f);
        }

        private void ShowRetiredModal()
        {
            CareerSaveData s = _engine.Save;
            Transform card = OpenModalCard("HALL OF FAME — CAREER LEGACY");
            RectTransform r = UIStyle.CreateHorizontalRow("HR", card, 14f, false);
            UIStyle.CreateArtThumbnail("A", r, "trophy_ballondor", 88f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("B", r, "trophy_worldcup", 88f, UIStyle.AccentEmerald);

            UIStyle.CreateText("Legacy", card,
                $"{s.playerName} ({s.position}) • {s.nationality}\n" +
                $"Retired at Age {s.age} ({s.seasonNumber} Seasons) • Final OVR {s.GetOverall()}\n" +
                $"Apps: {s.careerAppearances} • Goals: {s.careerGoals} • Assists: {s.careerAssists}\n" +
                $"Int'l Caps: {s.international.caps} • World Cups: {s.international.worldCupTitles}\n" +
                $"Honors: {s.awards.Count} • Net Worth: ${s.money:N0}",
                22, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            UIStyle.CreateButton("GoMgr", card, "BEGIN MANAGER CAREER ->", UIStyle.AccentPurple, Color.white, 25, ShowManagerJobModal, 78f);
            UIStyle.CreateButton("BackTitle", card, "SAVE SLOTS", UIStyle.SurfaceCard, UIStyle.AccentGold, 23, ShowTitleScreen, 68f);
        }

        private void ShowManagerJobModal()
        {
            Transform card = OpenModalCard("CHOOSE CLUB TO MANAGE");
            List<ManagerJobOffer> offers = _engine.Save.manager.jobOffers;
            if (offers == null || offers.Count == 0) offers = _engine.GenerateManagerJobOffers();

            UIStyle.CreateText("Intro", card, "Pick a club to lead as Head Coach:", 21, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            for (int i = 0; i < offers.Count; i++)
            {
                ManagerJobOffer job = offers[i];
                string cid = job.clubId;
                UIStyle.CreateButton($"Job_{cid}", card, $"{job.clubName} (Div {job.divisionTier} • OVR {job.clubRating})\nBudget: ${job.transferBudget:N0}", UIStyle.AccentPurple, Color.white, 22, () =>
                {
                    string res = _engine.StartManagerCareer(cid);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    _activeTab = CareerTab.Home;
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(res);
                    ShowCareerHub();
                }, 82f);
            }
            UIStyle.CreateButton("CancelMgr", card, "CANCEL", UIStyle.SurfaceCard, UIStyle.TextSecondary, 22, CloseModal, 62f);
        }

        private Transform OpenModalCard(string title)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.80f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Image card = UIStyle.CreateCard("ModalCard", _modalLayer, out _, 24, 12f, UIStyle.SurfaceElevated);
            card.rectTransform.anchorMin = new Vector2(0.05f, 0.12f);
            card.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            UIStyle.CreateText("ModalTitle", card.transform, title, 29, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            return card.transform;
        }

        private void CloseModal()
        {
            if (_modalLayer == null) return;
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(false);
        }

        private string FormatCompactNumber(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 1000) return $"{n / 1000f:0.0}K";
            return n.ToString();
        }
    }
}
