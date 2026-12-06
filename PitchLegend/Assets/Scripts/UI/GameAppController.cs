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
    {
        private enum AppScreen { Title, CreatePlayer, CareerHub, LiveMatch }
        private enum CareerTab { Home = 0, Train = 1, Shop = 2, League = 3, Club = 4, Mod = 5 }
        private enum ShopSubTab { Gear, Coaching, Lifestyle, Medical, Invest, AgentSponsor }
        private enum HomeFeedTab { Social, Timeline }
        private enum LeagueSubTab { Table, Scorers, Assists, Gloves, Ratings, TeamStats }
        private enum ClubSubTab { PitchXI, MySquad, ContractTarget, Honors }
        private enum AvatarSubTab { Face, EyesNose, HairBeard, FlairInk, KitAge }

        private WorldConfig _world;
        private ModConfig _mod;
        private CareerEngine _engine;

        private AppScreen _screen = AppScreen.Title;
        private CareerTab _activeTab = CareerTab.Home;
        private ShopSubTab _shopSubTab = ShopSubTab.Gear;
        private HomeFeedTab _homeFeedTab = HomeFeedTab.Social;
        private LeagueSubTab _leagueSubTab = LeagueSubTab.Table;
        private ClubSubTab _clubSubTab = ClubSubTab.PitchXI;
        private AvatarSubTab _avatarSubTab = AvatarSubTab.Face;
        private PortraitOutfitMode _studioOutfitPreview = PortraitOutfitMode.AutoClub;
        private bool _studioCaptainPreview = false;
        private bool _studioAgingPreview = false;
        private int _socialCarouselIndex = 0;
        private float _createScrollPos = 1f;
        private float _editAppScrollPos = 1f;
        private int _selectedSlotForCreate = 1;
        private int _leagueFilterTier = 3;
        private int _leagueRegionTab = 0;
        private string _selectedLeagueId = "lg_liga1";
        private int _galaModalTab = 0;
        private string _targetPickerLeagueId = "lg_epl";
        private string _toastMessage = "";
        private float _toastTimer = 0f;

        // Create Player draft state
        private string _draftName = "Alex Pratama";
        private CharacterAppearance _draftAppearance = new CharacterAppearance();
        private int _draftAge = 17;
        private bool _draftAgeManualOverride = false;
        private int _draftPosIndex = 0;
        private int _draftNatIndex = 0;
        private int _draftArchIndex = 1;
        private int _draftOriginIndex = 0;

        // Live match state
        private MatchSimulator _matchSim;
        private float _matchSpeed = 1f;
        private bool _matchResultModalOpen = false;

        // Core Canvas & persistent containers
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _screenContainer;
        private RectTransform _modalLayer;
        private Image _toastBg;
        private Text _toastText;

        // Persistent CareerHub views
        private RectTransform _hubRoot;
        private Image _clubAmbientGlow;
        private TopHudView _topHud;
        private BottomDockView _bottomDock;
        private readonly Dictionary<CareerTab, ScrollRect> _tabScrolls = new Dictionary<CareerTab, ScrollRect>();
        private readonly Dictionary<CareerTab, RectTransform> _tabContents = new Dictionary<CareerTab, RectTransform>();
        private readonly Dictionary<CareerTab, PanelFadeIn> _tabFaders = new Dictionary<CareerTab, PanelFadeIn>();
        private readonly Dictionary<CareerTab, float> _savedScrollPos = new Dictionary<CareerTab, float>();

        // Live Match UI refs
        private ScrollRect _matchScroll;
        private TacticalPitchView _pitchView;
        private Text _matchScoreText;
        private Text _matchMinuteText;
        private Text _matchUserStatText;
        private Text _matchCommentaryText;
        private RectTransform _keyMomentBox;
        private Button _matchContinueBtn;
        private Button _matchSpd1Btn;
        private Button _matchSpd2Btn;
        private Button _matchSpd4Btn;
        private MatchKeyMoment _renderedKeyMoment;

        private static readonly string[] AvatarKeys = { "avatar_player", "avatar_player_2", "avatar_player_3", "avatar_player_4" };

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            _world = ConfigAndSaveService.LoadWorldConfig();
            _mod = ConfigAndSaveService.LoadModConfig();
            _engine = new CareerEngine(_world, _mod);

            DesktopPortraitPreviewController desktopCtrl = gameObject.AddComponent<DesktopPortraitPreviewController>();
            desktopCtrl.OnEscapePressed = HandleBackKey;

            BuildRootCanvas();
            ShowTitleScreen();
        }

        private void HandleBackKey()
        {
            if (_modalLayer != null && _modalLayer.gameObject.activeSelf)
            {
                if (_engine.Save == null || (!_engine.Save.seasonEndedWaitingSummary && !_engine.Save.isRetired && !_engine.Save.awaitingOpeningClubChoice))
                    CloseModal();
                return;
            }
            if (_screen == AppScreen.CareerHub && _activeTab != CareerTab.Home) SwitchCareerTab(CareerTab.Home);
            else if (_screen == AppScreen.CreatePlayer) ShowTitleScreen();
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

            _toastBg = UIStyle.CreatePanel("Toast", _safeRoot, Color.white, true);
            Sprite toastSp = UIStyle.LoadUISprite("game_panel_cyan_focus") ?? UIStyle.LoadUISprite("pill_hairline");
            if (toastSp != null) { _toastBg.sprite = toastSp; _toastBg.type = Image.Type.Sliced; _toastBg.color = Color.white; }
            else _toastBg.color = new Color(0.05f, 0.09f, 0.16f, 0.96f);
            _toastBg.rectTransform.anchorMin = new Vector2(0.05f, 0.105f);
            _toastBg.rectTransform.anchorMax = new Vector2(0.95f, 0.158f);
            _toastBg.rectTransform.offsetMin = Vector2.zero;
            _toastBg.rectTransform.offsetMax = Vector2.zero;
            _toastText = UIStyle.CreateText("ToastText", _toastBg.transform, "", 20, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true, outline: true);
            UIStyle.StretchFill(_toastText.rectTransform, 22f, 8f, 22f, 8f);
            _toastBg.gameObject.SetActive(false);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Text deskHint = UIStyle.CreateText("DeskHint", canvasGo.transform, "MOBILE PREVIEW 9:16  •  F1 Resize  •  Esc Back", 13, new Color(1f, 1f, 1f, 0.36f), TextAnchor.UpperCenter, FontStyle.Normal, useMono: true);
            deskHint.rectTransform.anchorMin = new Vector2(0f, 1f);
            deskHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            deskHint.rectTransform.pivot = new Vector2(0.5f, 1f);
            deskHint.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            deskHint.rectTransform.sizeDelta = new Vector2(0f, 20f);
#endif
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

        private void ResetHubCache()
        {
            _hubRoot = null;
            _clubAmbientGlow = null;
            _topHud = null;
            _bottomDock = null;
            _tabScrolls.Clear();
            _tabContents.Clear();
            _tabFaders.Clear();
        }

        private void ShowToast(string msg, float seconds = 2.4f)
        {
            if (string.IsNullOrEmpty(msg)) return;
            _toastMessage = msg;
            _toastTimer = seconds;
            if (_toastText != null) _toastText.text = _toastMessage;
            if (_toastBg != null) _toastBg.gameObject.SetActive(true);
        }

        private void EnterCareerHub(bool suppressAutoModals = false)
        {
            _screen = AppScreen.CareerHub;
            CareerSaveData s = _engine.Save;
            if (s == null) { ShowTitleScreen(); return; }

            if (_hubRoot == null)
            {
                ClearContainer(_screenContainer);
                _hubRoot = UIStyle.CreateRect("HubRoot", _screenContainer);
                UIStyle.StretchFill(_hubRoot);

                UIStyle.CreateHeroBackdrop(_hubRoot, "bg_fc_hub_backdrop", 0.34f);
                _clubAmbientGlow = UIStyle.CreatePanel("ClubAmbientGlow", _hubRoot, new Color(0.06f, 0.72f, 0.50f, 0.22f), false);
                _clubAmbientGlow.sprite = UIStyle.CircleSprite;
                _clubAmbientGlow.raycastTarget = false;
                _clubAmbientGlow.rectTransform.anchorMin = new Vector2(-0.28f, 0.56f);
                _clubAmbientGlow.rectTransform.anchorMax = new Vector2(0.88f, 1.22f);
                _clubAmbientGlow.rectTransform.offsetMin = Vector2.zero;
                _clubAmbientGlow.rectTransform.offsetMax = Vector2.zero;

                Image goldRimGlow = UIStyle.CreatePanel("GoldAmbientGlow", _hubRoot, new Color(0.96f, 0.65f, 0.08f, 0.10f), false);
                goldRimGlow.sprite = UIStyle.CircleSprite;
                goldRimGlow.raycastTarget = false;
                goldRimGlow.rectTransform.anchorMin = new Vector2(0.28f, -0.15f);
                goldRimGlow.rectTransform.anchorMax = new Vector2(1.25f, 0.42f);
                goldRimGlow.rectTransform.offsetMin = Vector2.zero;
                goldRimGlow.rectTransform.offsetMax = Vector2.zero;

                RectTransform bodyArea = UIStyle.CreateRect("BodyArea", _hubRoot);
                bodyArea.anchorMin = new Vector2(0f, 0f);
                bodyArea.anchorMax = new Vector2(1f, 1f);
                bodyArea.offsetMin = new Vector2(0f, 130f);
                bodyArea.offsetMax = new Vector2(0f, -154f);

                foreach (CareerTab tab in Enum.GetValues(typeof(CareerTab)))
                {
                    ScrollRect sr = UIStyle.CreateVerticalScrollView($"Tab_{tab}", bodyArea, out RectTransform content, 16f, 18);
                    UIStyle.StretchFill(sr.GetComponent<RectTransform>());
                    PanelFadeIn fader = sr.gameObject.AddComponent<PanelFadeIn>();
                    sr.gameObject.SetActive(false);

                    _tabScrolls[tab] = sr;
                    _tabContents[tab] = content;
                    _tabFaders[tab] = fader;
                    if (!_savedScrollPos.ContainsKey(tab)) _savedScrollPos[tab] = 1f;
                }

                _topHud = TopHudView.Build(_hubRoot, ShowPlayerProfileModal, () =>
                {
                    SwitchCareerTab(_activeTab == CareerTab.Mod ? CareerTab.Home : CareerTab.Mod);
                });
                _bottomDock = BottomDockView.Build(_hubRoot);
            }

            RefreshCareerHub(animateTabFade: true, suppressAutoModals: suppressAutoModals);
        }

        private void SwitchCareerTab(CareerTab target)
        {
            if (_tabScrolls.TryGetValue(_activeTab, out ScrollRect oldSr) && oldSr != null)
            {
                _savedScrollPos[_activeTab] = oldSr.verticalNormalizedPosition;
            }
            _activeTab = target;
            RefreshCareerHub(animateTabFade: true);
        }

        private void RefreshCareerHub(bool animateTabFade = false, bool suppressAutoModals = false)
        {
            if (_hubRoot == null || _engine.Save == null) { EnterCareerHub(suppressAutoModals); return; }

            CareerSaveData s = _engine.Save;
            if (_tabScrolls.TryGetValue(_activeTab, out ScrollRect curSr) && curSr != null && curSr.gameObject.activeSelf)
            {
                _savedScrollPos[_activeTab] = curSr.verticalNormalizedPosition;
            }

            _topHud.Refresh(_engine, _mod, _activeTab == CareerTab.Mod);
            if (_clubAmbientGlow != null)
            {
                ClubConfig uClub = _engine.GetUserClub();
                Color cCol = uClub != null ? UIStyle.Hex(uClub.primaryColor) : UIStyle.AccentEmerald;
                _clubAmbientGlow.color = new Color(cCol.r, cCol.g, cCol.b, 0.14f);
            }

            foreach (KeyValuePair<CareerTab, ScrollRect> kv in _tabScrolls)
            {
                bool active = kv.Key == _activeTab;
                if (kv.Value.gameObject.activeSelf != active) kv.Value.gameObject.SetActive(active);
            }

            RectTransform content = _tabContents[_activeTab];
            ClearContainer(content);

            if (s.manager.isActive)
            {
                switch (_activeTab)
                {
                    case CareerTab.Home: BuildEditorialHome(content, s); break;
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
                    case CareerTab.Home: BuildEditorialHome(content, s); break;
                    case CareerTab.Train: BuildEditorialTrainTab(content, s); break;
                    case CareerTab.Shop: BuildEditorialShopTab(content, s); break;
                    case CareerTab.League: BuildLeagueTab(content, s); break;
                    case CareerTab.Club: BuildClubTab(content, s); break;
                    case CareerTab.Mod: BuildModTab(content, s); break;
                }
            }

            Canvas.ForceUpdateCanvases();
            if (_tabScrolls.TryGetValue(_activeTab, out ScrollRect activeSr))
            {
                activeSr.verticalNormalizedPosition = _savedScrollPos.TryGetValue(_activeTab, out float pos) ? pos : 1f;
            }
            if (animateTabFade && _tabFaders.TryGetValue(_activeTab, out PanelFadeIn fader)) fader.Play();

            _bottomDock.Refresh(
                _engine,
                (int)_activeTab,
                () => SwitchCareerTab(CareerTab.Home),
                () => SwitchCareerTab(CareerTab.Train),
                () => SwitchCareerTab(CareerTab.Shop),
                () => SwitchCareerTab(CareerTab.League),
                () => SwitchCareerTab(CareerTab.Club));

            if (!suppressAutoModals)
            {
                if (s.seasonEndedWaitingSummary) { _galaModalTab = 0; ShowSeasonSummaryModal(); }
                else if (s.isRetired) ShowRetiredModal();
                else if (s.awaitingOpeningClubChoice && s.openingOffers != null && s.openingOffers.Count > 0 && !_modalLayer.gameObject.activeSelf)
                    ShowOpeningClubOffersModal();
                else if (!s.manager.isActive && s.pendingPopupEvent != null && s.pendingPopupEvent.active && !_modalLayer.gameObject.activeSelf)
                    ShowStoryEventPopupModal();
            }
        }

        private void SyncSelectedLeagueToUserClub()
        {
            if (_engine == null || _engine.Save == null) return;
            _selectedLeagueId = _engine.GetUserLeagueId();
            _leagueRegionTab = GetRegionIndexForLeague(_selectedLeagueId);
        }

        private string FormatCompactNumber(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 1000) return $"{n / 1000f:0.0}K";
            return n.ToString();
        }
    }
}
