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
        private enum CareerTab { Home, Train, League, Club, Mod }

        private WorldConfig _world;
        private ModConfig _mod;
        private CareerEngine _engine;

        private AppScreen _screen = AppScreen.Title;
        private CareerTab _activeTab = CareerTab.Home;
        private int _selectedSlotForCreate = 1;
        private int _leagueFilterTier = 3; // 1,2,3 or 0 for Cup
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
        private MatchOutcome _lastMatchOutcome;

        // Core Canvas & UI containers
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _screenContainer;
        private RectTransform _modalLayer;
        private Image _toastBg;
        private Text _toastText;

        // Live Match UI dynamic refs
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
                if (_toastTimer <= 0f && _toastBg != null)
                {
                    _toastBg.gameObject.SetActive(false);
                }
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

            // Background full bleed
            Image bg = UIStyle.CreatePanel("BgFull", canvasGo.transform, UIStyle.BgCanvas, false);
            UIStyle.StretchFill(bg.rectTransform);

            // Safe area container
            _safeRoot = UIStyle.CreateRect("SafeRoot", canvasGo.transform);
            ApplySafeArea(_safeRoot);

            _screenContainer = UIStyle.CreateRect("ScreenContainer", _safeRoot);
            UIStyle.StretchFill(_screenContainer);

            _modalLayer = UIStyle.CreateRect("ModalLayer", _safeRoot);
            UIStyle.StretchFill(_modalLayer);
            _modalLayer.gameObject.SetActive(false);

            // Floating toast banner
            _toastBg = UIStyle.CreatePanel("Toast", _safeRoot, new Color(0.06f, 0.12f, 0.22f, 0.96f), true);
            _toastBg.rectTransform.anchorMin = new Vector2(0.06f, 0.09f);
            _toastBg.rectTransform.anchorMax = new Vector2(0.94f, 0.15f);
            _toastBg.rectTransform.offsetMin = Vector2.zero;
            _toastBg.rectTransform.offsetMax = Vector2.zero;
            _toastText = UIStyle.CreateText("ToastText", _toastBg.transform, "", 26, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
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
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Destroy(t.GetChild(i).gameObject);
            }
        }

        private void ShowToast(string msg, float seconds = 2.6f)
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

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TitleScroll", _screenContainer, out RectTransform content, 22f, 32);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            // Hero Header Card
            UIStyle.CreateCard("HeroCard", content, out _, 32, 12f, UIStyle.SurfaceElevated);
            Transform hero = content.Find("HeroCard");
            UIStyle.CreateText("Badge", hero, "100% OFFLINE • ZERO ADS • MODDABLE", 22, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Title", hero, "PITCH LEGEND", 62, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Subtitle", hero, "Football Player Career Simulator", 28, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreateText("SlotsHeader", content, "CAREER SAVE SLOTS", 26, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int slot = 1; slot <= 3; slot++)
            {
                int slotCapture = slot;
                SaveSlotSummary sum = ConfigAndSaveService.GetSlotSummary(slot, _world);
                UIStyle.CreateCard($"Slot_{slot}", content, out _, 24, 12f);
                Transform card = content.Find($"Slot_{slot}");

                if (sum.exists)
                {
                    string statusTag = sum.isRetired ? " [RETIRED]" : "";
                    UIStyle.CreateText("Name", card, $"Slot {slot}: {sum.playerName} ({sum.positionLabel}){statusTag}", 32, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("Meta", card, $"{sum.clubName}  •  OVR {sum.overall}  •  Age {sum.age}  •  S{sum.seasonNumber} W{sum.currentWeek}", 24, UIStyle.TextSecondary);

                    RectTransform btnRow = UIStyle.CreateHorizontalRow("Actions", card, 14f);
                    UIStyle.CreateButton("ContinueBtn", btnRow, "CONTINUE CAREER", UIStyle.AccentEmerald, Color.white, 26, () =>
                    {
                        CareerSaveData loaded = ConfigAndSaveService.LoadCareer(slotCapture);
                        if (loaded != null)
                        {
                            _engine = new CareerEngine(_world, _mod, loaded);
                            _leagueFilterTier = _engine.GetUserDivisionTier();
                            _activeTab = CareerTab.Home;
                            ShowCareerHub();
                        }
                    }, 76f);

                    Button delBtn = UIStyle.CreateButton("DeleteBtn", btnRow, "DELETE", UIStyle.AccentDanger, Color.white, 24, () =>
                    {
                        ConfigAndSaveService.DeleteCareer(slotCapture);
                        ShowToast($"Slot {slotCapture} deleted.");
                        ShowTitleScreen();
                    }, 76f);
                    delBtn.GetComponent<LayoutElement>().preferredWidth = 200f;
                    delBtn.GetComponent<LayoutElement>().flexibleWidth = 0f;
                }
                else
                {
                    UIStyle.CreateText("EmptyTitle", card, $"Slot {slot}: Empty Career Slot", 28, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateButton("NewBtn", card, "+ START NEW CAREER", UIStyle.AccentSky, UIStyle.BgCanvas, 26, () =>
                    {
                        _selectedSlotForCreate = slotCapture;
                        ShowCreatePlayerScreen();
                    }, 76f);
                }
            }

            // World info footer
            UIStyle.CreateCard("InfoCard", content, out _, 20, 8f, UIStyle.SurfaceInset);
            Transform info = content.Find("InfoCard");
            UIStyle.CreateText("WorldInfo", info, $"Loaded World: {_world.worldName} ({_world.clubs.Count} Clubs, {_world.divisions.Count} Divisions)", 22, UIStyle.TextSecondary);
            UIStyle.CreateText("PathInfo", info, $"JSON Mod Folder:\n{ConfigAndSaveService.PersistentDir}", 20, UIStyle.TextMuted);
        }

        // =====================================================================
        // 2. CREATE PLAYER SCREEN
        // =====================================================================
        private void ShowCreatePlayerScreen()
        {
            _screen = AppScreen.CreatePlayer;
            CloseModal();
            ClearContainer(_screenContainer);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("CreateScroll", _screenContainer, out RectTransform content, 20f, 30);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            UIStyle.CreateText("Header", content, $"CREATE PLAYER (SLOT {_selectedSlotForCreate})", 38, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Sub", content, "Start at Age 16 in Division 3 and climb to become a World Legend!", 24, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            // Name card
            UIStyle.CreateCard("NameCard", content, out _, 22, 10f);
            Transform nameCard = content.Find("NameCard");
            UIStyle.CreateText("Label", nameCard, "PLAYER NAME", 22, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            InputField nameInput = UIStyle.CreateInputField("NameInput", nameCard, "Enter player name...", _draftName, 84f);
            nameInput.onValueChanged.AddListener(v => _draftName = v);

            // Position selector
            Array positions = Enum.GetValues(typeof(PlayerPosition));
            UIStyle.CreateCard("PosCard", content, out _, 22, 12f);
            Transform posCard = content.Find("PosCard");
            UIStyle.CreateText("Label", posCard, $"POSITION: {(PlayerPosition)positions.GetValue(_draftPosIndex)}", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);

            RectTransform posRow1 = UIStyle.CreateHorizontalRow("PosRow1", posCard, 10f);
            RectTransform posRow2 = UIStyle.CreateHorizontalRow("PosRow2", posCard, 10f);
            for (int i = 0; i < positions.Length; i++)
            {
                int idx = i;
                PlayerPosition p = (PlayerPosition)positions.GetValue(i);
                Transform targetRow = i < 5 ? posRow1 : posRow2;
                Color c = idx == _draftPosIndex ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"Pos_{p}", targetRow, p.ToString(), c, Color.white, 24, () =>
                {
                    _draftPosIndex = idx;
                    ShowCreatePlayerScreen();
                }, 70f);
            }

            // Archetype selector
            Array archs = Enum.GetValues(typeof(PlayerArchetype));
            UIStyle.CreateCard("ArchCard", content, out _, 22, 12f);
            Transform archCard = content.Find("ArchCard");
            UIStyle.CreateText("Label", archCard, $"PLAYING STYLE: {(PlayerArchetype)archs.GetValue(_draftArchIndex)}", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform archRow = UIStyle.CreateHorizontalRow("ArchRow", archCard, 8f);
            for (int i = 0; i < archs.Length; i++)
            {
                int idx = i;
                PlayerArchetype a = (PlayerArchetype)archs.GetValue(i);
                Color c = idx == _draftArchIndex ? UIStyle.AccentPurple : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"Arch_{a}", archRow, a.ToString(), c, Color.white, 20, () =>
                {
                    _draftArchIndex = idx;
                    ShowCreatePlayerScreen();
                }, 70f);
            }

            // Nationality cycler
            List<string> nats = _world.nationalities != null && _world.nationalities.Count > 0
                ? _world.nationalities
                : new List<string> { "Indonesia", "England", "Spain", "Brazil" };
            _draftNatIndex = Mathf.Clamp(_draftNatIndex, 0, nats.Count - 1);

            UIStyle.CreateCard("NatCard", content, out _, 22, 10f);
            Transform natCard = content.Find("NatCard");
            UIStyle.CreateText("Label", natCard, "NATIONALITY", 22, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform natRow = UIStyle.CreateHorizontalRow("NatRow", natCard, 12f);
            UIStyle.CreateButton("PrevNat", natRow, "<", UIStyle.SurfaceElevated, Color.white, 28, () =>
            {
                _draftNatIndex = (_draftNatIndex - 1 + nats.Count) % nats.Count;
                ShowCreatePlayerScreen();
            }, 72f).GetComponent<LayoutElement>().preferredWidth = 110f;
            UIStyle.CreateText("NatVal", natRow, nats[_draftNatIndex], 30, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateButton("NextNat", natRow, ">", UIStyle.SurfaceElevated, Color.white, 28, () =>
            {
                _draftNatIndex = (_draftNatIndex + 1) % nats.Count;
                ShowCreatePlayerScreen();
            }, 72f).GetComponent<LayoutElement>().preferredWidth = 110f;

            // Start & Back actions
            UIStyle.CreateButton("StartBtn", content, "SIGN YOUTH CONTRACT & BEGIN", UIStyle.AccentEmerald, Color.white, 30, () =>
            {
                PlayerPosition chosenPos = (PlayerPosition)positions.GetValue(_draftPosIndex);
                PlayerArchetype chosenArch = (PlayerArchetype)archs.GetValue(_draftArchIndex);
                CareerSaveData newSave = _engine.CreateNewCareer(_selectedSlotForCreate, _draftName, nats[_draftNatIndex], chosenPos, chosenArch);
                ConfigAndSaveService.SaveCareer(newSave);
                _leagueFilterTier = _engine.GetUserDivisionTier();
                _activeTab = CareerTab.Home;
                ShowCareerHub();
            }, 92f);

            UIStyle.CreateButton("BackBtn", content, "BACK TO SAVE SLOTS", UIStyle.SurfaceElevated, UIStyle.TextSecondary, 24, ShowTitleScreen, 72f);
        }

        // =====================================================================
        // 3. CAREER HUB (TOP HUD + TAB CONTENT + BOTTOM NAV)
        // =====================================================================
        private void ShowCareerHub()
        {
            _screen = AppScreen.CareerHub;
            ClearContainer(_screenContainer);

            CareerSaveData s = _engine.Save;
            if (s == null) { ShowTitleScreen(); return; }

            // Root vertical layout: Top HUD (220px), Middle Scroll (flex), Bottom Nav (130px)
            RectTransform hubRoot = UIStyle.CreateRect("HubRoot", _screenContainer);
            UIStyle.StretchFill(hubRoot);

            BuildTopHud(hubRoot, s);

            RectTransform bodyArea = UIStyle.CreateRect("BodyArea", hubRoot);
            bodyArea.anchorMin = new Vector2(0f, 0f);
            bodyArea.anchorMax = new Vector2(1f, 1f);
            bodyArea.offsetMin = new Vector2(0f, 134f);
            bodyArea.offsetMax = new Vector2(0f, -228f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("TabScroll", bodyArea, out RectTransform content, 18f, 22);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            switch (_activeTab)
            {
                case CareerTab.Home: BuildHomeTab(content, s); break;
                case CareerTab.Train: BuildTrainTab(content, s); break;
                case CareerTab.League: BuildLeagueTab(content, s); break;
                case CareerTab.Club: BuildClubTab(content, s); break;
                case CareerTab.Mod: BuildModTab(content, s); break;
            }

            BuildBottomNav(hubRoot);

            if (s.seasonEndedWaitingSummary)
            {
                ShowSeasonSummaryModal();
            }
            else if (s.isRetired)
            {
                ShowRetiredModal();
            }
        }

        private void BuildTopHud(Transform parent, CareerSaveData s)
        {
            Image hudBg = UIStyle.CreatePanel("TopHud", parent, UIStyle.SurfaceCard, false);
            hudBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            hudBg.rectTransform.anchoredPosition = Vector2.zero;
            hudBg.rectTransform.sizeDelta = new Vector2(0f, 224f);

            VerticalLayoutGroup vlg = hudBg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 18, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Row 1: Player Name + OVR badge
            RectTransform row1 = UIStyle.CreateHorizontalRow("Row1", hudBg.transform, 12f, false);
            Text nameTxt = UIStyle.CreateText("Name", row1, $"{s.playerName}  •  {s.position}", 32, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            nameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Image ovrBadge = UIStyle.CreatePanel("OvrBadge", row1, UIStyle.AccentGold, true);
            LayoutElement ovrLe = ovrBadge.gameObject.AddComponent<LayoutElement>();
            ovrLe.minWidth = 150f;
            ovrLe.minHeight = 52f;
            Text ovrTxt = UIStyle.CreateText("OvrTxt", ovrBadge.transform, $"OVR {s.GetOverall()}", 28, UIStyle.BgCanvas, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.StretchFill(ovrTxt.rectTransform);

            // Row 2: Club, Season/Week, Money
            ClubConfig club = _engine.GetUserClub();
            int tier = _engine.GetUserDivisionTier();
            int rank = _engine.GetUserClubStandingRank();
            string weekLabel = s.currentWeek <= 18 ? $"Wk {s.currentWeek}/18" : (s.currentWeek == 19 ? "Cup Semi" : "Cup Final");
            UIStyle.CreateText("SubRow", hudBg.transform,
                $"{club?.name ?? "Club"} (Div {tier} #{rank})  •  S{s.seasonNumber} {weekLabel}  •  Age {s.age}",
                23, UIStyle.TextSecondary);

            // Row 3: Stamina bar + Cash
            RectTransform row3 = UIStyle.CreateHorizontalRow("Row3", hudBg.transform, 16f, false);
            string stamLabel = _mod.unlimitedStamina ? "STAMINA ∞" : $"STAMINA {Mathf.RoundToInt(s.stamina)}%";
            Text stamTxt = UIStyle.CreateText("StamLbl", row3, stamLabel, 22, s.stamina < 30f && !_mod.unlimitedStamina ? UIStyle.AccentDanger : UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            stamTxt.gameObject.AddComponent<LayoutElement>().minWidth = 180f;

            Image barFill = UIStyle.CreateProgressBar("StamBar", row3, _mod.unlimitedStamina ? 1f : s.stamina / 100f,
                s.stamina < 30f && !_mod.unlimitedStamina ? UIStyle.AccentDanger : UIStyle.AccentEmerald, 20f);
            barFill.transform.parent.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text cashTxt = UIStyle.CreateText("Cash", row3, $"${s.money:N0}", 26, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold);
            cashTxt.gameObject.AddComponent<LayoutElement>().minWidth = 210f;
        }

        private void BuildBottomNav(Transform parent)
        {
            Image navBg = UIStyle.CreatePanel("BottomNav", parent, UIStyle.SurfaceCard, false);
            navBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            navBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            navBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            navBg.rectTransform.anchoredPosition = Vector2.zero;
            navBg.rectTransform.sizeDelta = new Vector2(0f, 130f);

            HorizontalLayoutGroup hlg = navBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 16, 16);
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CareerTab[] tabs = { CareerTab.Home, CareerTab.Train, CareerTab.League, CareerTab.Club, CareerTab.Mod };
            string[] labels = { "HOME", "TRAIN", "LEAGUE", "CLUB", "MODS" };

            for (int i = 0; i < tabs.Length; i++)
            {
                CareerTab tab = tabs[i];
                bool active = tab == _activeTab;
                Color bg = active ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                Color tc = active ? Color.white : UIStyle.TextSecondary;
                UIStyle.CreateButton($"Tab_{tab}", navBg.transform, labels[i], bg, tc, 23, () =>
                {
                    _activeTab = tab;
                    ShowCareerHub();
                }, 92f);
            }
        }

        private void BuildHomeTab(Transform content, CareerSaveData s)
        {
            // Next Match Card
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();
            UIStyle.CreateCard("NextMatchCard", content, out _, 24, 14f, UIStyle.SurfaceElevated);
            Transform mCard = content.Find("NextMatchCard");

            if (nextMatch != null)
            {
                UIStyle.CreateText("Comp", mCard, nextMatch.competitionTitle.ToUpperInvariant(), 22, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIStyle.CreateText("Vs", mCard, $"{nextMatch.homeClub.name}  vs  {nextMatch.awayClub.name}", 32, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
                string roleStatus = nextMatch.userInjured
                    ? $"INJURED ({s.injuryWeeksRemaining}w left) - Watching from stands"
                    : (nextMatch.userIsStarter ? "STARTING XI" : "SUBSTITUTE BENCH (60' Sub)");
                Color roleColor = nextMatch.userInjured ? UIStyle.AccentDanger : (nextMatch.userIsStarter ? UIStyle.AccentEmerald : UIStyle.AccentGold);
                UIStyle.CreateText("Role", mCard, $"{roleStatus}  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}", 23, roleColor, TextAnchor.MiddleCenter, FontStyle.Bold);

                RectTransform ctaRow = UIStyle.CreateHorizontalRow("MatchCTAs", mCard, 12f);
                UIStyle.CreateButton("PlayMatchBtn", ctaRow, "PLAY 2D MATCH", UIStyle.AccentEmerald, Color.white, 28, () => StartLiveMatch(nextMatch), 88f);
                Button simBtn = UIStyle.CreateButton("QuickSimBtn", ctaRow, "FAST SIM", UIStyle.SurfaceCard, UIStyle.AccentGold, 24, () =>
                {
                    MatchSimulator sim = new MatchSimulator(nextMatch, s, _mod);
                    MatchOutcome outcome = sim.FastSimRemaining();
                    _engine.CompleteMatchAndAdvanceWeek(outcome);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    _lastMatchOutcome = outcome;
                    ShowCareerHub();
                    ShowPostMatchModal(outcome);
                }, 88f);
                simBtn.GetComponent<LayoutElement>().preferredWidth = 250f;
                simBtn.GetComponent<LayoutElement>().flexibleWidth = 0f;
            }
            else
            {
                UIStyle.CreateText("NoMatch", mCard, "No match scheduled this week.", 28, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
                UIStyle.CreateButton("AdvanceBtn", mCard, "ADVANCE WEEK", UIStyle.AccentEmerald, Color.white, 28, () =>
                {
                    _engine.AdvanceWeekWithoutMatch();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowCareerHub();
                }, 84f);
            }

            // Actionable Alerts (Transfers / Renewal / Training)
            if (s.transferOffers.Count > 0 || s.contractRenewalAvailable)
            {
                UIStyle.CreateCard("AlertsCard", content, out _, 20, 10f, UIStyle.Hex("#251D3A"));
                Transform aCard = content.Find("AlertsCard");
                if (s.transferOffers.Count > 0)
                    UIStyle.CreateText("OfferAlert", aCard, $"TRANSFER INBOX: {s.transferOffers.Count} active club offer(s) waiting in CLUB tab!", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (s.contractRenewalAvailable)
                    UIStyle.CreateText("RenewAlert", aCard, $"CONTRACT EXPIRING: New ${s.renewalSalaryOffer:N0}/wk renewal offer ready in CLUB tab!", 24, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateButton("OpenClubBtn", aCard, "REVIEW OFFERS IN CLUB TAB", UIStyle.AccentPurple, Color.white, 24, () => { _activeTab = CareerTab.Club; ShowCareerHub(); }, 68f);
            }

            if (s.trainingSessionsLeftThisWeek > 0)
            {
                UIStyle.CreateButton("TrainPrompt", content, $"TRAINING READY ({s.trainingSessionsLeftThisWeek} sessions left this week) ->", UIStyle.SurfaceCard, UIStyle.AccentSky, 24, () =>
                {
                    _activeTab = CareerTab.Train;
                    ShowCareerHub();
                }, 70f);
            }

            // Season Stats Grid Card
            UIStyle.CreateCard("SeasonStats", content, out _, 22, 12f);
            Transform stCard = content.Find("SeasonStats");
            UIStyle.CreateText("Hdr", stCard, $"SEASON {s.seasonNumber} PERFORMANCE", 24, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);

            RectTransform r1 = UIStyle.CreateHorizontalRow("R1", stCard, 12f);
            AddStatChip(r1, "APPS", s.currentSeasonStats.appearances.ToString(), UIStyle.TextPrimary);
            AddStatChip(r1, "GOALS", s.currentSeasonStats.goals.ToString(), UIStyle.AccentEmerald);
            AddStatChip(r1, "ASSISTS", s.currentSeasonStats.assists.ToString(), UIStyle.AccentSky);
            AddStatChip(r1, "AVG RTG", s.currentSeasonStats.appearances > 0 ? s.currentSeasonStats.AverageRating.ToString("0.00") : "-", UIStyle.AccentGold);

            RectTransform r2 = UIStyle.CreateHorizontalRow("R2", stCard, 12f);
            AddStatChip(r2, "TRUST", $"{Mathf.RoundToInt(s.coachTrust)}%", UIStyle.AccentEmerald);
            AddStatChip(r2, "MORALE", $"{Mathf.RoundToInt(s.morale)}%", UIStyle.AccentSky);
            AddStatChip(r2, "ROLE", s.contract.role.ToString(), UIStyle.AccentPurple);
            AddStatChip(r2, "FANS", FormatCompactNumber(s.fans), UIStyle.AccentGold);

            // Recent News Feed
            UIStyle.CreateCard("NewsCard", content, out _, 22, 12f);
            Transform nCard = content.Find("NewsCard");
            UIStyle.CreateText("Hdr", nCard, "LATEST CAREER NEWS", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            int count = Mathf.Min(6, s.newsFeed.Count);
            for (int i = 0; i < count; i++)
            {
                NewsItem item = s.newsFeed[i];
                UIStyle.CreateText($"N_{i}", nCard, $"[S{item.season} W{item.week}] {item.headline}\n{item.body}", 22, i == 0 ? UIStyle.TextPrimary : UIStyle.TextSecondary);
            }
        }

        private void AddStatChip(Transform row, string label, string value, Color valueColor)
        {
            UIStyle.CreateCard($"Chip_{label}", row, out _, 12, 4f, UIStyle.SurfaceInset);
            Transform chip = row.Find($"Chip_{label}");
            UIStyle.CreateText("Val", chip, value, 30, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Lbl", chip, label, 18, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildTrainTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            UIStyle.CreateCard("TrainHdr", content, out _, 22, 8f, UIStyle.SurfaceElevated);
            Transform hdr = content.Find("TrainHdr");
            UIStyle.CreateText("T", hdr, $"WEEKLY TRAINING  •  {s.trainingSessionsLeftThisWeek} / 2 SESSIONS LEFT", 28, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            string modInfo = $"XP Mult: {_mod.xpMultiplier:0.0}x  •  Club Facilities: {club?.facilities ?? 1}/5  •  Cost: {(_mod.unlimitedStamina ? "0 Stamina (MOD)" : "18 Stamina")}";
            UIStyle.CreateText("S", hdr, modInfo, 22, UIStyle.AccentSky);

            TrainingType[] drills =
            {
                TrainingType.Shooting, TrainingType.Passing, TrainingType.Dribbling,
                TrainingType.Pace, TrainingType.Physical, TrainingType.Defending
            };

            for (int i = 0; i < drills.Length; i++)
            {
                TrainingType drill = drills[i];
                AttributeValue attr = s.stats.GetByTraining(drill);

                UIStyle.CreateCard($"Drill_{drill}", content, out _, 18, 10f);
                Transform card = content.Find($"Drill_{drill}");
                RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 12f, false);

                Text lbl = UIStyle.CreateText("Lbl", top, $"{drill.ToString().ToUpperInvariant()}   Lv.{attr.level}", 28, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                Button trainBtn = UIStyle.CreateButton("Btn", top, "TRAIN", UIStyle.AccentEmerald, Color.white, 24, () =>
                {
                    string res = _engine.PerformTraining(drill);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    ShowCareerHub();
                }, 66f);
                trainBtn.GetComponent<LayoutElement>().preferredWidth = 200f;
                trainBtn.interactable = s.trainingSessionsLeftThisWeek > 0;

                UIStyle.CreateProgressBar("Bar", card, attr.NormalizedProgress(), UIStyle.AccentSky, 16f);
            }

            // Rest & Recovery card
            UIStyle.CreateCard("RestCard", content, out _, 20, 10f, UIStyle.Hex("#132A2E"));
            Transform rCard = content.Find("RestCard");
            UIStyle.CreateText("RestTitle", rCard, "REST & PHYSIO RECOVERY", 26, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("RestDesc", rCard, "Restore +34% Stamina, +4% Morale, and speed up injury healing by 1 week.", 22, UIStyle.TextSecondary);
            Button restBtn = UIStyle.CreateButton("RestBtn", rCard, "USE 1 SESSION TO REST", UIStyle.AccentEmeraldDark, Color.white, 25, () =>
            {
                string res = _engine.PerformTraining(TrainingType.RestRecovery);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowToast(res);
                ShowCareerHub();
            }, 72f);
            restBtn.interactable = s.trainingSessionsLeftThisWeek > 0;
        }

        private void BuildLeagueTab(Transform content, CareerSaveData s)
        {
            // Filter bar
            RectTransform filterRow = UIStyle.CreateHorizontalRow("DivFilters", content, 10f);
            string[] names = { "DIV 1", "DIV 2", "DIV 3", "CUP" };
            int[] values = { 1, 2, 3, 0 };
            for (int i = 0; i < names.Length; i++)
            {
                int val = values[i];
                Color c = _leagueFilterTier == val ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated;
                UIStyle.CreateButton($"F_{val}", filterRow, names[i], c, Color.white, 24, () =>
                {
                    _leagueFilterTier = val;
                    ShowCareerHub();
                }, 70f);
            }

            if (_leagueFilterTier == 0)
            {
                BuildCupBracketSection(content, s);
                return;
            }

            DivisionConfig div = _world.GetDivision(_leagueFilterTier);
            UIStyle.CreateCard("TableCard", content, out _, 18, 8f);
            Transform tCard = content.Find("TableCard");
            UIStyle.CreateText("DivTitle", tCard, $"{div?.name ?? "League"} (Season {s.seasonNumber})", 28, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("Legend", tCard, "Green = Promotion / Cup Qualification   •   Red = Relegation Zone", 19, UIStyle.TextMuted);

            // Header row
            AddStandingRow(tCard, "#", "CLUB", "P", "W-D-L", "GD", "PTS", UIStyle.SurfaceInset, UIStyle.TextSecondary, true);

            List<ClubStanding> table = _engine.GetSortedStandings(_leagueFilterTier);
            for (int i = 0; i < table.Count; i++)
            {
                ClubStanding row = table[i];
                bool isUserClub = row.clubId == s.contract.clubId;
                Color bg = isUserClub ? UIStyle.Hex("#1E3A5F") : (i % 2 == 0 ? UIStyle.SurfaceCard : UIStyle.SurfaceInset);
                Color rankCol = UIStyle.TextPrimary;
                if (_leagueFilterTier == 1 && i < 4) rankCol = UIStyle.AccentEmerald;
                else if (_leagueFilterTier > 1 && i < 2) rankCol = UIStyle.AccentEmerald;
                else if (_leagueFilterTier < 3 && i >= table.Count - 2) rankCol = UIStyle.AccentDanger;
                if (isUserClub) rankCol = UIStyle.AccentGold;

                string gd = row.GoalDifference >= 0 ? $"+{row.GoalDifference}" : row.GoalDifference.ToString();
                AddStandingRow(tCard, (i + 1).ToString(), row.clubName, row.played.ToString(), $"{row.won}-{row.drawn}-{row.lost}", gd, row.points.ToString(), bg, rankCol, isUserClub);
            }

            // Top Scorers
            UIStyle.CreateCard("ScorersCard", content, out _, 18, 8f);
            Transform sCard = content.Find("ScorersCard");
            UIStyle.CreateText("STitle", sCard, $"DIV {_leagueFilterTier} TOP SCORERS", 26, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            List<ScorerEntry> scorers = _engine.GetSortedScorers(_leagueFilterTier);
            int maxShow = Mathf.Min(8, scorers.Count);
            for (int i = 0; i < maxShow; i++)
            {
                ScorerEntry sc = scorers[i];
                Color col = sc.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary;
                UIStyle.CreateText($"Sc_{i}", sCard, $"{i + 1}. {sc.playerName} ({sc.clubShort})   —   {sc.goals} G  |  {sc.assists} A", 23, col, TextAnchor.MiddleLeft, sc.isUser ? FontStyle.Bold : FontStyle.Normal);
            }
        }

        private void AddStandingRow(Transform parent, string pos, string club, string p, string wdl, string gd, string pts, Color bg, Color textCol, bool bold)
        {
            Image rowImg = UIStyle.CreatePanel($"Row_{pos}_{club}", parent, bg, false);
            LayoutElement rowLe = rowImg.gameObject.AddComponent<LayoutElement>();
            rowLe.minHeight = 46f;
            HorizontalLayoutGroup hlg = rowImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 4, 4);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            FontStyle fs = bold ? FontStyle.Bold : FontStyle.Normal;
            AddCell(rowImg.transform, pos, 46f, textCol, TextAnchor.MiddleCenter, fs);
            Text clubTxt = AddCell(rowImg.transform, club, 260f, textCol, TextAnchor.MiddleLeft, fs);
            clubTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(rowImg.transform, p, 52f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, wdl, 120f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, gd, 74f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs);
            AddCell(rowImg.transform, pts, 70f, bold ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        private Text AddCell(Transform parent, string text, float width, Color color, TextAnchor align, FontStyle style)
        {
            Text t = UIStyle.CreateText("C", parent, text, 21, color, align, style);
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            return t;
        }

        private void BuildCupBracketSection(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("CupCard", content, out _, 24, 14f);
            Transform card = content.Find("CupCard");
            UIStyle.CreateText("Title", card, _world.continentalCupName.ToUpperInvariant(), 30, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("Desc", card, "Top 4 clubs of Division 1 qualify automatically after Matchday 18.", 22, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            CupBracketState cup = s.continentalCup;
            if (cup == null || !cup.active)
            {
                UIStyle.CreateText("Wait", card, "Bracket will be seeded after Matchday 18 of Division 1!", 25, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold);
                return;
            }

            string n1h = _world.GetClub(cup.semi1HomeId)?.name ?? cup.semi1HomeId;
            string n1a = _world.GetClub(cup.semi1AwayId)?.name ?? cup.semi1AwayId;
            string n2h = _world.GetClub(cup.semi2HomeId)?.name ?? cup.semi2HomeId;
            string n2a = _world.GetClub(cup.semi2AwayId)?.name ?? cup.semi2AwayId;

            string s1Score = cup.semi1Played ? $"{cup.semi1HomeGoals} - {cup.semi1AwayGoals}" : "vs";
            string s2Score = cup.semi2Played ? $"{cup.semi2HomeGoals} - {cup.semi2AwayGoals}" : "vs";

            UIStyle.CreateText("Semi1", card, $"SEMI-FINAL 1:\n{n1h}  {s1Score}  {n1a}", 25, UIStyle.TextPrimary, TextAnchor.MiddleCenter);
            UIStyle.CreateText("Semi2", card, $"SEMI-FINAL 2:\n{n2h}  {s2Score}  {n2a}", 25, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            if (!string.IsNullOrEmpty(cup.finalHomeId))
            {
                string fh = _world.GetClub(cup.finalHomeId)?.name ?? cup.finalHomeId;
                string fa = _world.GetClub(cup.finalAwayId)?.name ?? cup.finalAwayId;
                string fScore = cup.finalPlayed ? $"{cup.finalHomeGoals} - {cup.finalAwayGoals}" : "vs";
                UIStyle.CreateText("Final", card, $"GRAND FINAL:\n{fh}  {fScore}  {fa}", 28, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (!string.IsNullOrEmpty(cup.championClubId))
            {
                string champ = _world.GetClub(cup.championClubId)?.name ?? cup.championClubId;
                UIStyle.CreateText("Champ", card, $"CHAMPION: {champ}", 30, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private void BuildClubTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            UIStyle.CreateCard("ContractCard", content, out _, 22, 10f, UIStyle.SurfaceElevated);
            Transform cCard = content.Find("ContractCard");
            UIStyle.CreateText("CTitle", cCard, club?.name ?? "Club", 32, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("CInfo", cCard,
                $"Division {_engine.GetUserDivisionTier()}  •  Club Rating: {s.GetClubRating(s.contract.clubId)}  •  Facilities: {club?.facilities ?? 1}/5\n" +
                $"Weekly Salary: ${s.contract.weeklySalary:N0} (x{_mod.salaryMultiplier:0.0})  •  Goal Bonus: ${s.contract.goalBonus:N0}\n" +
                $"Squad Role: {s.contract.role}  •  Contract Left: {s.contract.weeksRemaining} weeks",
                23, UIStyle.TextSecondary);

            if (s.contractRenewalAvailable)
            {
                UIStyle.CreateButton("RenewBtn", cCard, $"ACCEPT RENEWAL (${s.renewalSalaryOffer:N0}/wk for 2 Seasons)", UIStyle.AccentEmerald, Color.white, 24, () =>
                {
                    string res = _engine.AcceptContractRenewal();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    ShowCareerHub();
                }, 76f);
            }

            // Transfer Offers Inbox
            UIStyle.CreateCard("OffersCard", content, out _, 22, 12f);
            Transform oCard = content.Find("OffersCard");
            UIStyle.CreateText("OTitle", oCard, $"TRANSFER OFFERS ({s.transferOffers.Count})", 26, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.transferOffers.Count == 0)
            {
                UIStyle.CreateText("NoOffers", oCard, "No active bids right now. Perform well or enable 'Frequent Transfers' in Mods!", 22, UIStyle.TextMuted);
            }
            else
            {
                for (int i = 0; i < s.transferOffers.Count; i++)
                {
                    TransferOffer offer = s.transferOffers[i];
                    string offerId = offer.id;
                    UIStyle.CreateCard($"Offer_{offerId}", oCard, out _, 16, 8f, UIStyle.SurfaceInset);
                    Transform oc = oCard.Find($"Offer_{offerId}");
                    UIStyle.CreateText("OName", oc, $"{offer.clubName} (Div {offer.divisionTier} • Rating {offer.clubRating})", 26, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("OTerms", oc, $"Salary: ${offer.weeklySalary:N0}/wk  •  Bonus: ${offer.goalBonus:N0}  •  Role: {offer.promisedRole}", 22, UIStyle.AccentSky);
                    RectTransform row = UIStyle.CreateHorizontalRow("Btns", oc, 12f);
                    UIStyle.CreateButton("Acc", row, "SIGN CONTRACT", UIStyle.AccentEmerald, Color.white, 23, () =>
                    {
                        string msg = _engine.AcceptTransferOffer(offerId);
                        _leagueFilterTier = _engine.GetUserDivisionTier();
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowToast(msg);
                        ShowCareerHub();
                    }, 68f);
                    UIStyle.CreateButton("Dec", row, "DECLINE", UIStyle.SurfaceElevated, UIStyle.TextSecondary, 23, () =>
                    {
                        _engine.DeclineTransferOffer(offerId);
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowCareerHub();
                    }, 68f);
                }
            }

            // Trophy Cabinet & Awards
            UIStyle.CreateCard("AwardsCard", content, out _, 22, 10f);
            Transform awCard = content.Find("AwardsCard");
            UIStyle.CreateText("AwTitle", awCard, $"TROPHY CABINET & AWARDS ({s.awards.Count})", 26, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("Totals", awCard, $"Career Totals: {s.careerAppearances} Apps  •  {s.careerGoals} Goals  •  {s.careerAssists} Assists  •  {s.careerMotm} MOTM  •  {s.careerTrophies} Trophies", 22, UIStyle.TextSecondary);
            if (s.awards.Count == 0)
            {
                UIStyle.CreateText("NoneAw", awCard, "Win leagues, Golden Boots, or the Continental Cup to fill your cabinet!", 21, UIStyle.TextMuted);
            }
            else
            {
                for (int i = s.awards.Count - 1; i >= 0; i--)
                {
                    AwardRecord a = s.awards[i];
                    UIStyle.CreateText($"Aw_{i}", awCard, $"★ S{a.seasonNumber} {a.title} — {a.detail}", 22, UIStyle.TextPrimary);
                }
            }

            // Season History
            if (s.seasonHistory.Count > 0)
            {
                UIStyle.CreateCard("HistCard", content, out _, 22, 8f);
                Transform hCard = content.Find("HistCard");
                UIStyle.CreateText("HTitle", hCard, "SEASON HISTORY", 25, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int i = s.seasonHistory.Count - 1; i >= 0; i--)
                {
                    CareerSeasonRecord r = s.seasonHistory[i];
                    UIStyle.CreateText($"H_{i}", hCard, $"S{r.seasonNumber} (Age {r.age}) {r.clubName} [Div {r.divisionTier} #{r.finalLeaguePosition}] • {r.appearances}A {r.goals}G {r.assists}Ast • Avg {r.averageRating:0.00}", 21, UIStyle.TextSecondary);
                }
            }

            // Retirement option
            UIStyle.CreateButton("RetireBtn", content, "RETIRE & VIEW HALL OF FAME", UIStyle.SurfaceElevated, UIStyle.AccentDanger, 23, () =>
            {
                _engine.RetireCareer();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowCareerHub();
            }, 72f);
        }

        private void BuildModTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateCard("ModHdr", content, out _, 22, 8f, UIStyle.SurfaceElevated);
            Transform hdr = content.Find("ModHdr");
            UIStyle.CreateText("T", hdr, "SANDBOX & MOD SETTINGS", 30, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("D", hdr, "Customize your progression freely — zero ads, zero paywalls. Changes auto-save to mod_config.json!", 22, UIStyle.TextSecondary);

            // Multipliers Card
            UIStyle.CreateCard("MultCard", content, out _, 20, 14f);
            Transform mc = content.Find("MultCard");
            AddMultiplierRow(mc, "XP Multiplier", $"{_mod.xpMultiplier:0.0}x",
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });

            AddMultiplierRow(mc, "Salary & Bonus Multiplier", $"{_mod.salaryMultiplier:0.0}x",
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });

            // Toggles Card
            UIStyle.CreateCard("ToggleCard", content, out _, 20, 12f);
            Transform tc = content.Find("ToggleCard");
            AddModToggle(tc, "Unlimited Stamina (0 training/match drain)", _mod.unlimitedStamina, () => { _mod.unlimitedStamina = !_mod.unlimitedStamina; ApplyAndSaveMod(); });
            AddModToggle(tc, "No Injuries (Always fit to play)", _mod.noInjuries, () => { _mod.noInjuries = !_mod.noInjuries; ApplyAndSaveMod(); });
            AddModToggle(tc, "Always Starting XI (Skip bench time)", _mod.alwaysStarter, () => { _mod.alwaysStarter = !_mod.alwaysStarter; ApplyAndSaveMod(); });
            AddModToggle(tc, "Frequent Transfer Offers", _mod.easyTransferOffers, () => { _mod.easyTransferOffers = !_mod.easyTransferOffers; ApplyAndSaveMod(); });
            AddModToggle(tc, "Boost Key Moment Success (+18% odds)", _mod.boostKeyMomentOdds, () => { _mod.boostKeyMomentOdds = !_mod.boostKeyMomentOdds; ApplyAndSaveMod(); });

            // Sandbox Instant Actions
            UIStyle.CreateCard("SandboxCard", content, out _, 20, 12f);
            Transform sb = content.Find("SandboxCard");
            UIStyle.CreateText("ST", sb, "INSTANT SANDBOX ACTIONS", 24, UIStyle.AccentSky, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform sbRow1 = UIStyle.CreateHorizontalRow("SBR1", sb, 12f);
            UIStyle.CreateButton("FullStam", sbRow1, "FULL STAMINA", UIStyle.AccentEmerald, Color.white, 22, () =>
            {
                s.stamina = 100f;
                s.injuryWeeksRemaining = 0;
                ConfigAndSaveService.SaveCareer(s);
                ShowToast("Stamina restored to 100% & injuries cleared!");
                ShowCareerHub();
            }, 68f);
            UIStyle.CreateButton("AddCash", sbRow1, "+$100,000 CASH", UIStyle.AccentGold, UIStyle.BgCanvas, 22, () =>
            {
                s.money += 100000;
                ConfigAndSaveService.SaveCareer(s);
                ShowToast("Added $100,000 to bank!");
                ShowCareerHub();
            }, 68f);

            RectTransform sbRow2 = UIStyle.CreateHorizontalRow("SBR2", sb, 12f);
            UIStyle.CreateButton("BoostStats", sbRow2, "+2 ALL ATTRIBUTES", UIStyle.AccentPurple, Color.white, 22, () =>
            {
                s.stats.shooting.level = Mathf.Min(99, s.stats.shooting.level + 2);
                s.stats.passing.level = Mathf.Min(99, s.stats.passing.level + 2);
                s.stats.dribbling.level = Mathf.Min(99, s.stats.dribbling.level + 2);
                s.stats.pace.level = Mathf.Min(99, s.stats.pace.level + 2);
                s.stats.physical.level = Mathf.Min(99, s.stats.physical.level + 2);
                s.stats.defending.level = Mathf.Min(99, s.stats.defending.level + 2);
                ConfigAndSaveService.SaveCareer(s);
                ShowToast("+2 added to all 6 attributes!");
                ShowCareerHub();
            }, 68f);
            UIStyle.CreateButton("AddTrain", sbRow2, "+2 TRAIN SESSIONS", UIStyle.AccentSky, UIStyle.BgCanvas, 22, () =>
            {
                s.trainingSessionsLeftThisWeek += 2;
                ConfigAndSaveService.SaveCareer(s);
                ShowToast("+2 training sessions added this week!");
                ShowCareerHub();
            }, 68f);

            // External JSON & Save controls
            UIStyle.CreateCard("JsonCard", content, out _, 20, 10f, UIStyle.SurfaceInset);
            Transform jc = content.Find("JsonCard");
            UIStyle.CreateText("JTitle", jc, "EXTERNAL JSON CONFIG FILES", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("JPath", jc, $"Mod JSON:\n{ConfigAndSaveService.ModConfigPath}\n\nWorld JSON (Clubs/Divisions):\n{ConfigAndSaveService.WorldConfigPath}", 19, UIStyle.TextMuted);

            RectTransform jRow = UIStyle.CreateHorizontalRow("JRow", jc, 12f);
            UIStyle.CreateButton("ReloadJson", jRow, "RELOAD EXTERNAL JSON", UIStyle.SurfaceElevated, UIStyle.AccentEmerald, 22, () =>
            {
                _mod = ConfigAndSaveService.LoadModConfig();
                _world = ConfigAndSaveService.LoadWorldConfig();
                _engine.SetModConfig(_mod);
                _engine.SetWorldConfig(_world);
                ShowToast("Reloaded mod_config.json & world_config.json!");
                ShowCareerHub();
            }, 68f);
            UIStyle.CreateButton("ResetMods", jRow, "RESET MODS", UIStyle.SurfaceElevated, UIStyle.AccentDanger, 22, () =>
            {
                _mod = new ModConfig();
                ApplyAndSaveMod();
                ShowToast("Reset mods to realistic defaults.");
            }, 68f);

            UIStyle.CreateButton("SaveExit", content, "SAVE & RETURN TO TITLE SCREEN", UIStyle.SurfaceElevated, UIStyle.TextPrimary, 25, () =>
            {
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowTitleScreen();
            }, 78f);
        }

        private void AddMultiplierRow(Transform parent, string label, string valueStr, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Mult_{label}", parent, 10f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            UIStyle.CreateButton("Dec", row, "-", UIStyle.SurfaceElevated, Color.white, 30, onDec, 62f).GetComponent<LayoutElement>().preferredWidth = 84f;
            Text val = UIStyle.CreateText("Val", row, valueStr, 26, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            val.gameObject.AddComponent<LayoutElement>().minWidth = 100f;
            UIStyle.CreateButton("Inc", row, "+", UIStyle.AccentEmerald, Color.white, 30, onInc, 62f).GetComponent<LayoutElement>().preferredWidth = 84f;
        }

        private void AddModToggle(Transform parent, string label, bool isOn, UnityEngine.Events.UnityAction onToggle)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Tog_{label}", parent, 12f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button btn = UIStyle.CreateButton("State", row, isOn ? "ON" : "OFF", isOn ? UIStyle.AccentEmerald : UIStyle.SurfaceElevated, Color.white, 23, onToggle, 62f);
            btn.GetComponent<LayoutElement>().preferredWidth = 136f;
        }

        private void ApplyAndSaveMod()
        {
            _engine.SetModConfig(_mod);
            ConfigAndSaveService.SaveModConfig(_mod);
            if (_engine.Save != null) ConfigAndSaveService.SaveCareer(_engine.Save);
            ShowCareerHub();
        }

        // =====================================================================
        // 4. LIVE 2D TACTICAL MATCH SCREEN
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

            ScrollRect sr = UIStyle.CreateVerticalScrollView("MatchScroll", _screenContainer, out RectTransform content, 16f, 20);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());

            // Scoreboard Card
            UIStyle.CreateCard("Scoreboard", content, out _, 20, 8f, UIStyle.SurfaceElevated);
            Transform sb = content.Find("Scoreboard");
            UIStyle.CreateText("Comp", sb, ctx.competitionTitle.ToUpperInvariant(), 21, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold);
            _matchScoreText = UIStyle.CreateText("Score", sb, $"{ctx.homeClub.shortName}  0 - 0  {ctx.awayClub.shortName}", 44, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            _matchMinuteText = UIStyle.CreateText("Min", sb, "0'  •  LIVE", 26, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold);
            _matchUserStatText = UIStyle.CreateText("UserStat", sb, $"{_engine.Save.playerName}  •  Rating 6.5  •  0G 0A", 23, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // 2D Tactical Pitch
            Color homeCol = UIStyle.Hex(ctx.homeClub.primaryColor);
            Color awayCol = UIStyle.Hex(ctx.awayClub.primaryColor);
            if (Vector3.Distance(new Vector3(homeCol.r, homeCol.g, homeCol.b), new Vector3(awayCol.r, awayCol.g, awayCol.b)) < 0.35f)
            {
                awayCol = UIStyle.Hex("#F8FAFC");
            }
            _pitchView = TacticalPitchView.Build(content, homeCol, awayCol);

            // Speed & Fast Sim Controls
            RectTransform ctrlRow = UIStyle.CreateHorizontalRow("Controls", content, 10f);
            UIStyle.CreateButton("Spd1", ctrlRow, "1x", UIStyle.SurfaceElevated, Color.white, 24, () => { _matchSpeed = 1f; ShowToast("Speed: 1x", 1f); }, 66f);
            UIStyle.CreateButton("Spd2", ctrlRow, "2x", UIStyle.SurfaceElevated, Color.white, 24, () => { _matchSpeed = 2f; ShowToast("Speed: 2x", 1f); }, 66f);
            UIStyle.CreateButton("Spd4", ctrlRow, "4x", UIStyle.SurfaceElevated, Color.white, 24, () => { _matchSpeed = 4f; ShowToast("Speed: 4x", 1f); }, 66f);
            UIStyle.CreateButton("FastSim", ctrlRow, "FAST SIM", UIStyle.AccentGold, UIStyle.BgCanvas, 23, () =>
            {
                if (_matchSim != null && !_matchSim.IsFinished)
                {
                    _matchSim.FastSimRemaining();
                    UpdateLiveMatchUI();
                }
            }, 66f);

            // Dynamic Key Moment Container
            Image kmCard = UIStyle.CreateCard("KeyMomentBox", content, out _, 22, 12f, UIStyle.Hex("#1E2942"));
            _keyMomentBox = kmCard.rectTransform;
            _keyMomentBox.gameObject.SetActive(false);

            // Continue button (shown when Full Time)
            _matchContinueBtn = UIStyle.CreateButton("ContinueMatchBtn", content, "FULL TIME — COLLECT REWARDS", UIStyle.AccentEmerald, Color.white, 28, () =>
            {
                if (_matchSim == null) return;
                MatchOutcome outcome = _matchSim.BuildOutcome();
                _lastMatchOutcome = outcome;
                _matchResultModalOpen = true;
                _engine.CompleteMatchAndAdvanceWeek(outcome);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowCareerHub();
                if (!_engine.Save.seasonEndedWaitingSummary)
                {
                    ShowPostMatchModal(outcome);
                }
            }, 88f);
            _matchContinueBtn.gameObject.SetActive(false);

            // Commentary Card
            UIStyle.CreateCard("CommCard", content, out _, 18, 8f, UIStyle.SurfaceCard);
            Transform cc = content.Find("CommCard");
            UIStyle.CreateText("CHdr", cc, "MATCH COMMENTARY", 22, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            _matchCommentaryText = UIStyle.CreateText("CommText", cc, "", 22, UIStyle.TextSecondary);

            UpdateLiveMatchUI();
        }

        private void UpdateLiveMatchUI()
        {
            if (_matchSim == null) return;
            MatchContext ctx = _matchSim.Context;

            _pitchView?.Sync(_matchSim);

            if (_matchScoreText != null)
                _matchScoreText.text = $"{ctx.homeClub.shortName}  {_matchSim.HomeGoals} - {_matchSim.AwayGoals}  {ctx.awayClub.shortName}";

            if (_matchMinuteText != null)
                _matchMinuteText.text = _matchSim.IsFinished ? "90'  •  FULL TIME" : $"{Mathf.FloorToInt(_matchSim.CurrentMinute)}'  •  LIVE ({_matchSpeed:0}x)";

            if (_matchUserStatText != null)
                _matchUserStatText.text = _matchSim.UserOnPitch
                    ? $"{_engine.Save.playerName}  •  Rating {_matchSim.UserRating:0.0}  •  {_matchSim.UserGoals}G {_matchSim.UserAssists}A"
                    : $"{_engine.Save.playerName}  •  {(ctx.userInjured ? "Injured" : "On Bench")}";

            if (_matchCommentaryText != null)
                _matchCommentaryText.text = string.Join("\n", _matchSim.Commentary);

            // Key Moment Panel sync
            if (_matchSim.ActiveKeyMoment != _renderedKeyMoment)
            {
                _renderedKeyMoment = _matchSim.ActiveKeyMoment;
                RebuildKeyMomentPanel(_renderedKeyMoment);
            }

            if (_matchContinueBtn != null)
            {
                _matchContinueBtn.gameObject.SetActive(_matchSim.IsFinished);
            }
        }

        private void RebuildKeyMomentPanel(MatchKeyMoment km)
        {
            if (_keyMomentBox == null) return;
            ClearContainer(_keyMomentBox);

            if (km == null)
            {
                _keyMomentBox.gameObject.SetActive(false);
                return;
            }

            _keyMomentBox.gameObject.SetActive(true);
            UIStyle.CreateText("KMHdr", _keyMomentBox, km.headline, 30, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateText("KMDesc", _keyMomentBox, km.narrative, 24, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            for (int i = 0; i < km.options.Count; i++)
            {
                int idx = i;
                MatchChoiceOption opt = km.options[i];
                int pct = Mathf.RoundToInt(opt.successChance * 100f);
                Color btnCol = pct >= 65 ? UIStyle.AccentEmerald : (pct >= 48 ? UIStyle.AccentSky : UIStyle.AccentPurple);
                string btnLabel = $"{opt.label}  [{pct}%]\n{opt.description}";
                UIStyle.CreateButton($"Opt_{i}", _keyMomentBox, btnLabel, btnCol, Color.white, 24, () =>
                {
                    if (_matchSim != null)
                    {
                        _matchSim.ResolveKeyMoment(idx);
                        UpdateLiveMatchUI();
                    }
                }, 92f);
            }
        }

        // =====================================================================
        // 5. MODALS (POST-MATCH, SEASON SUMMARY, RETIRED HALL OF FAME)
        // =====================================================================
        private void ShowPostMatchModal(MatchOutcome o)
        {
            if (o == null) return;
            Transform card = OpenModalCard("MATCH RESULT");
            ClubConfig h = _world.GetClub(o.fixture.homeClubId);
            ClubConfig a = _world.GetClub(o.fixture.awayClubId);

            UIStyle.CreateText("Score", card, $"{h?.name}  {o.homeGoals} - {o.awayGoals}  {a?.name}", 30, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (o.userPlayed)
            {
                string motm = o.userMotm ? "  ★ MAN OF THE MATCH!" : "";
                UIStyle.CreateText("Stats", card,
                    $"Match Rating: {o.userRating:0.0}{motm}\n" +
                    $"Goals: {o.userGoals}  |  Assists: {o.userAssists}\n" +
                    $"Match XP Earned: +{Mathf.RoundToInt(o.xpEarned * _mod.xpMultiplier)}\n" +
                    (o.userInjuredInMatch ? $"Injured: Out for {o.injuryWeeks} week(s)" : "Fitness: Match completed cleanly"),
                    24, UIStyle.AccentSky, TextAnchor.MiddleCenter);
            }
            else
            {
                UIStyle.CreateText("NoPlay", card, "You did not feature in this match.", 24, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            }

            UIStyle.CreateButton("OkBtn", card, "CONTINUE", UIStyle.AccentEmerald, Color.white, 28, CloseModal, 82f);
        }

        private void ShowSeasonSummaryModal()
        {
            Transform card = OpenModalCard($"SEASON {_engine.Save.seasonNumber} COMPLETE");
            UIStyle.CreateText("Body", card, _engine.Save.pendingSeasonSummaryText, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            UIStyle.CreateButton("NextSeasonBtn", card, "BEGIN NEXT SEASON ->", UIStyle.AccentEmerald, Color.white, 28, () =>
            {
                _engine.StartNextSeason();
                _leagueFilterTier = _engine.GetUserDivisionTier();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                ShowCareerHub();
            }, 86f);
        }

        private void ShowRetiredModal()
        {
            CareerSaveData s = _engine.Save;
            Transform card = OpenModalCard("HALL OF FAME — CAREER LEGACY");
            string summary =
                $"{s.playerName} ({s.position}) • {s.nationality}\n" +
                $"Retired at Age {s.age} after {s.seasonNumber} Seasons\n\n" +
                $"Final OVR: {s.GetOverall()}\n" +
                $"Appearances: {s.careerAppearances}\n" +
                $"Career Goals: {s.careerGoals}\n" +
                $"Career Assists: {s.careerAssists}\n" +
                $"Man of the Match: {s.careerMotm}\n" +
                $"Major Trophies & Awards: {s.awards.Count}\n" +
                $"Career Earnings: ${s.money:N0}  |  Fans: {FormatCompactNumber(s.fans)}";

            UIStyle.CreateText("Legacy", card, summary, 25, UIStyle.TextPrimary, TextAnchor.MiddleCenter);
            UIStyle.CreateButton("BackTitle", card, "RETURN TO SAVE SLOTS", UIStyle.AccentGold, UIStyle.BgCanvas, 28, ShowTitleScreen, 84f);
        }

        private Transform OpenModalCard(string title)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.78f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Image card = UIStyle.CreateCard("ModalCard", _modalLayer, out _, 30, 18f, UIStyle.SurfaceElevated);
            card.rectTransform.anchorMin = new Vector2(0.06f, 0.16f);
            card.rectTransform.anchorMax = new Vector2(0.94f, 0.84f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            UIStyle.CreateText("ModalTitle", card.transform, title, 34, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold);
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
