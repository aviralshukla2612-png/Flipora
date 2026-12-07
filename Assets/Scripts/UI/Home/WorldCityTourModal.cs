#pragma warning disable 0649
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Flipora.Audio;
using Flipora.Core;
using Flipora.Network;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Flipora.UI.Home
{
    /// <summary>
    /// 16:9 Landscape World City Tour arena selector (Practice -> New Delhi -> London ->
    /// Paris -> Dubai -> Las Vegas -> Monte Carlo 1 Lakh) featuring a 3-card panoramic monument showcase,
    /// bottom-left 5 luxury oval Table Felt selector, and bottom-right emerald PLAY [CITY] CTA.
    /// </summary>
    public class WorldCityTourModal : MonoBehaviour
    {
        public struct CityArenaTier
        {
            public string CityName;
            public string Subtitle;
            public string ResourceArtPath;
            public int EntryCoins;
            public string OnlinePlayersLabel;
            public Color AccentColor;
            public bool ShowCrown;
            public bool IsEmperorTier;
        }

        private static readonly CityArenaTier[] s_tiers = new CityArenaTier[]
        {
            new CityArenaTier
            {
                CityName = "CASUAL",
                Subtitle = "OPEN ARENA",
                ResourceArtPath = "UI/Cities/City_Practice",
                EntryCoins = 0,
                OnlinePlayersLabel = "Practice & Live",
                AccentColor = new Color(0.36f, 0.72f, 0.96f, 1f),
                ShowCrown = false,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "NEW DELHI",
                Subtitle = "INDIA GATE",
                ResourceArtPath = "UI/Cities/City_Delhi",
                EntryCoins = 500,
                OnlinePlayersLabel = "500 Coin Entry",
                AccentColor = new Color(0.98f, 0.66f, 0.16f, 1f),
                ShowCrown = false,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "LONDON",
                Subtitle = "TOWER BRIDGE",
                ResourceArtPath = "UI/Cities/City_London",
                EntryCoins = 2500,
                OnlinePlayersLabel = "2,500 Coin Entry",
                AccentColor = new Color(0.94f, 0.78f, 0.28f, 1f),
                ShowCrown = true,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "PARIS",
                Subtitle = "MIDNIGHT EIFFEL",
                ResourceArtPath = "UI/Cities/City_Paris",
                EntryCoins = 10000,
                OnlinePlayersLabel = "10,000 Coin Entry",
                AccentColor = new Color(0.74f, 0.44f, 1f, 1f),
                ShowCrown = true,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "DUBAI",
                Subtitle = "ROYAL SKYLINE",
                ResourceArtPath = "UI/Cities/City_Dubai",
                EntryCoins = 25000,
                OnlinePlayersLabel = "25,000 Coin Entry",
                AccentColor = new Color(0.14f, 0.86f, 0.54f, 1f),
                ShowCrown = true,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "LAS VEGAS",
                Subtitle = "NEON STRIP",
                ResourceArtPath = "UI/Cities/City_Vegas",
                EntryCoins = 50000,
                OnlinePlayersLabel = "50,000 Coin Entry",
                AccentColor = new Color(0.98f, 0.36f, 0.82f, 1f),
                ShowCrown = true,
                IsEmperorTier = false
            },
            new CityArenaTier
            {
                CityName = "MONTE CARLO",
                Subtitle = "1 LAKH EMPEROR",
                ResourceArtPath = "UI/Cities/City_MonteCarlo",
                EntryCoins = 100000,
                OnlinePlayersLabel = "1 Lakh Grand Tour",
                AccentColor = new Color(1.00f, 0.78f, 0.24f, 1f),
                ShowCrown = true,
                IsEmperorTier = true
            }
        };

        private Transform _modalRoot;
        private Transform _modalParent;
        private MonoBehaviour _coroutineHost;
        private MatchModeType _mode;
        private Action _onWalletUpdated;
        private Action _onLaunchMatch;

        private RectTransform _viewportRt;
        private RectTransform _contentRt;
        private CarouselScrollRect _scrollRect;
        private Canvas _rootCanvas;
        private TextMeshProUGUI _walletTxt;
        private TextMeshProUGUI _statusTxt;
        private GameObject _statusPillObj;

        private Button _bottomPlayBtn;
        private Image _bottomPlayBg;
        private TextMeshProUGUI _bottomPlayTxt;

        private readonly List<RectTransform> _cardRects = new List<RectTransform>();
        private readonly List<CanvasGroup> _cardGroups = new List<CanvasGroup>();
        private readonly List<Image> _cardFrames = new List<Image>();
        private readonly List<GameObject> _cardCrowns = new List<GameObject>();

        private bool _pointerPressedInCarousel = false;
        private bool _prevPointerHeld = false;
        private bool _eventDragActive = false;
        private bool _backupDragActive = false;
        private bool _coastPendingSnap = false;
        private bool _snapGliding = false;
        private float _pointerDownLocalX = 0f;
        private float _lastPointerLocalX = 0f;
        private float _contentAtPressX = 0f;
        private float _dragStartContentX = 0f;
        private int _dragStartIndex = 0;
        private float _dragVelocityX = 0f;
        private float _lastDragEndTime = -10f;
        private float _lastWheelStepTime = -10f;

        private const float CardWidth = 540f;
        private const float CardHeight = 468f;
        private const float CardSpacing = 592f;

        private int _selectedIndex = 2;
        private bool _isDragging = false;
        private bool _isSearching = false;
        private int _searchSessionId = 0;
        private int _pendingStake = 0;
        private Coroutine _searchRoutine;
        private GameObject _rollerOverlayObj;
        private GameObject _onlineQueueOverlayObj;

        private OnlineMatchStartMsg _receivedOnlineMatch;
        private string _onlineErrorMsg = string.Empty;
        private int _queueSize = 0;
        private int _queueTarget = 2;
        private string _queuePlayersSummary = string.Empty;
        private bool _playBotFallbackRequested = false;
        private bool _isSubscribedToOnline = false;

        public static WorldCityTourModal Show(
            Transform parent,
            MonoBehaviour coroutineHost,
            MatchModeType mode,
            Action onWalletUpdated,
            Action onLaunchMatch,
            int initialIndex = -1)
        {
            HomeLobbyModals.CloseActiveModal();

            GameObject root = new GameObject("WorldCityTour_ModalRoot", typeof(RectTransform), typeof(Image), typeof(WorldCityTourModal));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            root.transform.SetAsLastSibling();

            RectTransform rrt = root.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            Image bg = root.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            bg.color = Color.white;

            WorldCityTourModal modal = root.GetComponent<WorldCityTourModal>();
            modal.Initialize(root.transform, parent, coroutineHost, mode, onWalletUpdated, onLaunchMatch, initialIndex);
            HomeLobbyModals.RegisterExternalActiveModal(root);
            return modal;
        }

        private void Initialize(
            Transform modalRoot,
            Transform modalParent,
            MonoBehaviour coroutineHost,
            MatchModeType mode,
            Action onWalletUpdated,
            Action onLaunchMatch,
            int initialIndex)
        {
            _modalRoot = modalRoot;
            _modalParent = modalParent;
            _coroutineHost = coroutineHost;
            _mode = mode;
            _onWalletUpdated = onWalletUpdated;
            _onLaunchMatch = onLaunchMatch;

            if (initialIndex >= 0 && initialIndex < s_tiers.Length)
            {
                _selectedIndex = initialIndex;
            }
            else
            {
                int bestIdx = 1;
                for (int i = 1; i < s_tiers.Length; i++)
                {
                    if (GameModeContext.Coins >= s_tiers[i].EntryCoins && s_tiers[i].EntryCoins <= 100000)
                        bestIdx = i;
                }
                _selectedIndex = bestIdx;
            }

            BuildUI();
            SnapImmediateTo(_selectedIndex);
            RefreshCardsState();
            InitOnlineConnectionStatus();
        }

        private void OnDestroy()
        {
            UnsubscribeOnlineEvents();
            AbortActiveMatchmaking(refundCoins: true, refreshUi: false);
        }

        private bool IsSearchSessionActive(int sessionId)
        {
            return this != null && _modalRoot != null && _isSearching && sessionId == _searchSessionId;
        }

        private void SubscribeOnlineEvents()
        {
            if (_isSubscribedToOnline) return;
            var client = FliporaOnlineClient.Instance;
            if (client == null) return;
            _isSubscribedToOnline = true;
            client.OnConnectionChanged += HandleOnlineConnectionChanged;
            client.OnStatsUpdated += HandleOnlineStatsUpdated;
            client.OnQueueUpdated += HandleOnlineQueueUpdated;
            client.OnMatchStarted += HandleOnlineMatchStarted;
        }

        private void UnsubscribeOnlineEvents()
        {
            if (!_isSubscribedToOnline) return;
            _isSubscribedToOnline = false;
            var client = FliporaOnlineClient.Instance;
            if (client == null) return;
            client.OnConnectionChanged -= HandleOnlineConnectionChanged;
            client.OnStatsUpdated -= HandleOnlineStatsUpdated;
            client.OnQueueUpdated -= HandleOnlineQueueUpdated;
            client.OnMatchStarted -= HandleOnlineMatchStarted;
        }

        private void InitOnlineConnectionStatus()
        {
            SubscribeOnlineEvents();
            var client = FliporaOnlineClient.Instance;
            if (client == null)
            {
                UpdateLiveServerStatusBanner(false, 0, "OFFLINE");
                return;
            }
            if (client.IsConnected)
            {
                client.SendHello();
                client.RequestStats();
                UpdateLiveServerStatusBanner(true, client.OnlinePlayersCount, null);
            }
            else
            {
                UpdateLiveServerStatusBanner(false, 0, "CONNECTING...");
                client.EnsureConnected((ok, err) =>
                {
                    if (this == null || _modalRoot == null) return;
                    UpdateLiveServerStatusBanner(ok, client.OnlinePlayersCount, ok ? null : err);
                }, 3.0f);
            }
        }

        private void UpdateLiveServerStatusBanner(bool connected, int onlinePlayers, string note)
        {
            if (_isSearching || _statusPillObj == null || _statusTxt == null) return;
            _statusPillObj.SetActive(true);
            if (connected)
            {
                _statusTxt.color = new Color(0.50f, 1f, 0.72f);
                _statusTxt.text = $"LIVE MULTIPLAYER ARENA  •  {Mathf.Max(1, onlinePlayers)} ONLINE";
            }
            else
            {
                _statusTxt.color = new Color(0.70f, 0.92f, 1f);
                _statusTxt.text = "WORLD ARENA  •  GLOBAL MATCHMAKING READY";
            }
        }

        private void HandleOnlineConnectionChanged(bool connected, string err)
        {
            if (!connected && _isSearching)
            {
                _onlineErrorMsg = string.IsNullOrEmpty(err) ? "Disconnected from online server." : err;
            }
            UpdateLiveServerStatusBanner(connected, FliporaOnlineClient.Instance != null ? FliporaOnlineClient.Instance.OnlinePlayersCount : 0, err);
        }

        private void HandleOnlineStatsUpdated(int onlinePlayers, int queuedPlayers, int activeRooms)
        {
            UpdateLiveServerStatusBanner(true, onlinePlayers, null);
        }

        private void HandleOnlineQueueUpdated(OnlineQueueMsg msg)
        {
            if (msg == null) return;
            _queueSize = msg.queueSize;
            _queueTarget = Mathf.Max(2, msg.targetPlayers);
            if (msg.players != null && msg.players.Length > 0)
            {
                var names = new List<string>(msg.players.Length);
                for (int i = 0; i < msg.players.Length; i++)
                {
                    if (msg.players[i] != null && !string.IsNullOrEmpty(msg.players[i].name))
                        names.Add(msg.players[i].name);
                }
                _queuePlayersSummary = string.Join(", ", names);
            }
            else
            {
                _queuePlayersSummary = string.Empty;
            }
        }

        private void HandleOnlineMatchStarted(OnlineMatchStartMsg msg)
        {
            if (msg == null || !_isSearching || _searchRoutine == null) return;
            _receivedOnlineMatch = msg;
        }

        private void BuildUI()
        {
            Sprite capsule = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Capsule");
            Sprite circle = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            Sprite crownSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Crown_Gold");

            string modeBadge = _mode switch
            {
                MatchModeType.Duel1v1 => "1v1 DUEL",
                MatchModeType.Team2v2 => "TEAM 2v2",
                MatchModeType.QuickMatch => "QUICK MATCH",
                _ => "CLASSIC 4P"
            };

            // 1. Unified 16:9 Top Header Bar
            FliporaLandscapeKit.CreateTopHeaderStrip(
                _modalRoot,
                "WORLD CITY TOUR",
                HandleBackClicked,
                out _walletTxt,
                out _,
                onCoinsPlus: OpenShopKeepTour,
                onGemsPlus: null,
                onSettingsOrUtility: OpenSettingsKeepTour,
                extraBadgeText: modeBadge);

            // 2. Panoramic 3-Card Landmark Carousel Viewport (Unity ScrollRect + Direct Pointer backup + wheel + 3D coverflow)
            GameObject viewportObj = new GameObject("Carousel_Viewport", typeof(RectTransform), typeof(Image), typeof(CarouselScrollRect));
            viewportObj.layer = 5;
            viewportObj.transform.SetParent(_modalRoot, false);
            _viewportRt = viewportObj.GetComponent<RectTransform>();
            _viewportRt.anchorMin = new Vector2(0f, 0.5f);
            _viewportRt.anchorMax = new Vector2(1f, 0.5f);
            _viewportRt.anchoredPosition = new Vector2(0f, 64f);
            _viewportRt.sizeDelta = new Vector2(0f, 620f);
            Image vpImg = viewportObj.GetComponent<Image>();
            vpImg.color = new Color(0.01f, 0.03f, 0.08f, 0.01f);
            vpImg.raycastTarget = true;
            _rootCanvas = _modalRoot.GetComponentInParent<Canvas>();

            _scrollRect = viewportObj.GetComponent<CarouselScrollRect>();
            _scrollRect.horizontal = true;
            _scrollRect.vertical = false;
            _scrollRect.movementType = ScrollRect.MovementType.Elastic;
            _scrollRect.elasticity = 0.10f;
            _scrollRect.inertia = true;
            _scrollRect.decelerationRate = 0.08f;
            _scrollRect.scrollSensitivity = 36f;
            _scrollRect.viewport = _viewportRt;
            _scrollRect.OnPointerDownAction = HandleScrollPointerDown;
            _scrollRect.OnBeginDragAction = HandleScrollBeginDrag;
            _scrollRect.OnDragAction = HandleScrollDrag;
            _scrollRect.OnEndDragAction = HandleScrollEndDrag;
            _scrollRect.OnWheelAction = HandleWheelDelta;

            GameObject contentObj = new GameObject("Carousel_Content", typeof(RectTransform));
            contentObj.layer = 5;
            contentObj.transform.SetParent(viewportObj.transform, false);
            _contentRt = contentObj.GetComponent<RectTransform>();
            _contentRt.anchorMin = _contentRt.anchorMax = new Vector2(0.5f, 0.5f);
            _contentRt.pivot = new Vector2(0.5f, 0.5f);

            Canvas.ForceUpdateCanvases();
            float vpWidth = _viewportRt.rect.width > 120f ? _viewportRt.rect.width : 1920f;
            float contentWidth = (s_tiers.Length - 1) * CardSpacing + vpWidth;
            _contentRt.sizeDelta = new Vector2(contentWidth, 540f);
            _scrollRect.content = _contentRt;

            float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
            int mult = (_mode == MatchModeType.Classic4P || _mode == MatchModeType.QuickMatch) ? 4 : 2;

            for (int i = 0; i < s_tiers.Length; i++)
            {
                int idx = i;
                var tier = s_tiers[i];

                GameObject cardObj = new GameObject($"CityCard_{tier.CityName}", typeof(RectTransform), typeof(CanvasGroup));
                cardObj.layer = 5;
                cardObj.transform.SetParent(_contentRt, false);
                RectTransform cRt = cardObj.GetComponent<RectTransform>();
                cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
                cRt.anchoredPosition = new Vector2(-halfSpan + i * CardSpacing, 0f);
                cRt.sizeDelta = new Vector2(CardWidth, CardHeight);
                _cardRects.Add(cRt);
                _cardGroups.Add(cardObj.GetComponent<CanvasGroup>());

                // Outer Metallic Gold / Sapphire Bevel Frame (bubbles drag/scroll up to CarouselScrollRect; handles quick card tap)
                GameObject frameObj = new GameObject("Frame_Metallic", typeof(RectTransform), typeof(Image));
                frameObj.layer = 5;
                frameObj.transform.SetParent(cardObj.transform, false);
                Stretch(frameObj.GetComponent<RectTransform>());
                Image fImg = frameObj.GetComponent<Image>();
                fImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
                fImg.type = Image.Type.Sliced;
                fImg.color = Color.white;
                fImg.raycastTarget = true;
                frameObj.AddComponent<CardTapHandler>().Bind(this, idx);
                _cardFrames.Add(fImg);

                // Inner Clipped Landmark Mat (true rounded corner mask matching NavyGold 22px bezel)
                GameObject innerMat = new GameObject("Inner_Mat", typeof(RectTransform), typeof(Image), typeof(Mask));
                innerMat.layer = 5;
                innerMat.transform.SetParent(frameObj.transform, false);
                Stretch(innerMat.GetComponent<RectTransform>(), 8f, 8f);
                Image imBg = innerMat.GetComponent<Image>();
                imBg.sprite = FliporaLandscapeKit.GetRoundedRectSprite(20);
                imBg.type = Image.Type.Sliced;
                imBg.color = new Color(0.05f, 0.08f, 0.18f, 1f);
                imBg.raycastTarget = false;
                innerMat.GetComponent<Mask>().showMaskGraphic = true;

                // Full-bleed City Artwork
                Sprite cityArt = Resources.Load<Sprite>(tier.ResourceArtPath);
                if (cityArt != null)
                {
                    GameObject artObj = new GameObject("City_Artwork", typeof(RectTransform), typeof(Image));
                    artObj.layer = 5;
                    artObj.transform.SetParent(innerMat.transform, false);
                    Stretch(artObj.GetComponent<RectTransform>());
                    Image artImg = artObj.GetComponent<Image>();
                    artImg.sprite = cityArt;
                    artImg.preserveAspect = false;
                    artImg.raycastTarget = false;
                }

                // Smooth Vertical Gradient Bottom Fade inside Card (zero hard horizontal line!)
                GameObject botScrim = new GameObject("Bottom_Scrim", typeof(RectTransform), typeof(Image));
                botScrim.layer = 5;
                botScrim.transform.SetParent(innerMat.transform, false);
                RectTransform bsRt = botScrim.GetComponent<RectTransform>();
                bsRt.anchorMin = new Vector2(0f, 0f);
                bsRt.anchorMax = new Vector2(1f, 0.58f);
                bsRt.offsetMin = bsRt.offsetMax = Vector2.zero;
                Image bsImg = botScrim.GetComponent<Image>();
                bsImg.sprite = FliporaLandscapeKit.GetVerticalDarkFadeSprite();
                bsImg.type = Image.Type.Simple;
                bsImg.color = Color.white;
                bsImg.raycastTarget = false;

                // Top Live Players Pill (legible badge)
                GameObject livePill = new GameObject("Live_Pill", typeof(RectTransform), typeof(Image));
                livePill.layer = 5;
                livePill.transform.SetParent(innerMat.transform, false);
                RectTransform lpRt = livePill.GetComponent<RectTransform>();
                lpRt.anchorMin = lpRt.anchorMax = new Vector2(0f, 1f);
                lpRt.pivot = new Vector2(0f, 1f);
                lpRt.anchoredPosition = new Vector2(16f, -14f);
                lpRt.sizeDelta = new Vector2(228f, 38f);
                Image lpBg = livePill.GetComponent<Image>();
                if (capsule != null) { lpBg.sprite = capsule; lpBg.type = Image.Type.Sliced; }
                lpBg.color = new Color(0.03f, 0.07f, 0.18f, 0.88f);
                lpBg.raycastTarget = false;

                GameObject dotGreen = new GameObject("GreenDot", typeof(RectTransform), typeof(Image));
                dotGreen.layer = 5;
                dotGreen.transform.SetParent(livePill.transform, false);
                RectTransform dgRt = dotGreen.GetComponent<RectTransform>();
                dgRt.anchorMin = dgRt.anchorMax = new Vector2(0f, 0.5f);
                dgRt.anchoredPosition = new Vector2(18f, 0f);
                dgRt.sizeDelta = new Vector2(12f, 12f);
                Image dgImg = dotGreen.GetComponent<Image>();
                if (circle != null) dgImg.sprite = circle;
                dgImg.color = new Color(0.16f, 0.94f, 0.45f, 1f);
                dgImg.raycastTarget = false;

                var liveTxt = CreateText(livePill.transform, tier.OnlinePlayersLabel, 17f, new Color(0.92f, 0.98f, 1f), FontStyles.Bold);
                liveTxt.enableAutoSizing = true;
                liveTxt.fontSizeMin = 14f;
                liveTxt.fontSizeMax = 18f;
                liveTxt.rectTransform.offsetMin = new Vector2(32f, 0f);
                liveTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);

                // Royal Crown Crest perched atop active center card only
                GameObject crObj = null;
                if (crownSprite != null)
                {
                    crObj = new GameObject("Royal_Crown", typeof(RectTransform), typeof(Image));
                    crObj.layer = 5;
                    crObj.transform.SetParent(cardObj.transform, false);
                    RectTransform crRt = crObj.GetComponent<RectTransform>();
                    crRt.anchorMin = crRt.anchorMax = new Vector2(0.5f, 1f);
                    crRt.pivot = new Vector2(0.5f, 0.25f);
                    crRt.anchoredPosition = new Vector2(0f, 12f);
                    crRt.sizeDelta = tier.IsEmperorTier ? new Vector2(114f, 78f) : new Vector2(96f, 66f);
                    Image crImg = crObj.GetComponent<Image>();
                    crImg.sprite = crownSprite;
                    crImg.preserveAspect = true;
                    crImg.raycastTarget = false;
                }
                _cardCrowns.Add(crObj);

                // City Name
                TextMeshProUGUI cityNameTxt = CreateText(innerMat.transform, tier.CityName, 38f, Color.white, FontStyles.Bold);
                cityNameTxt.rectTransform.anchorMin = cityNameTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                cityNameTxt.rectTransform.anchoredPosition = new Vector2(0f, 114f);
                cityNameTxt.rectTransform.sizeDelta = new Vector2(490f, 50f);
                cityNameTxt.outlineWidth = 0.28f;
                cityNameTxt.outlineColor = new Color32(4, 10, 26, 245);

                // Entry / Pot Plaque
                int prize = tier.EntryCoins > 0 ? tier.EntryCoins * mult : 200;
                string entryStr = tier.EntryCoins > 0
                    ? $"{GameModeContext.FormatIndianCoins(tier.EntryCoins)} ENTRY • {GameModeContext.FormatIndianCoins(prize)} PRIZE"
                    : "CASUAL • WIN +200 COINS";

                GameObject plaque = new GameObject("Entry_Pot_Plaque", typeof(RectTransform), typeof(Image));
                plaque.layer = 5;
                plaque.transform.SetParent(innerMat.transform, false);
                RectTransform pRt = plaque.GetComponent<RectTransform>();
                pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0f);
                pRt.anchoredPosition = new Vector2(0f, 44f);
                pRt.sizeDelta = new Vector2(464f, 46f);
                Image pImg = plaque.GetComponent<Image>();
                pImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                    tier.IsEmperorTier ? FliporaPremiumSkin.BtnStyle.Gold : FliporaPremiumSkin.BtnStyle.DarkSlate);
                pImg.type = Image.Type.Sliced;
                pImg.raycastTarget = false;

                Color plaqueTxtCol = tier.IsEmperorTier ? new Color(0.16f, 0.08f, 0.01f, 1f) : FliporaLandscapeKit.GoldAccent;
                TextMeshProUGUI pTmp = CreateText(plaque.transform, entryStr, 19f, plaqueTxtCol, FontStyles.Bold);
                pTmp.enableAutoSizing = true;
                pTmp.fontSizeMin = 14f;
                pTmp.fontSizeMax = 21f;
            }

            // 3. Matchmaking Status Pill (always visible: shows live online server count & search state)
            _statusPillObj = new GameObject("Online_StatusPill", typeof(RectTransform), typeof(Image));
            _statusPillObj.layer = 5;
            _statusPillObj.transform.SetParent(_modalRoot, false);
            RectTransform stRt = _statusPillObj.GetComponent<RectTransform>();
            stRt.anchorMin = stRt.anchorMax = new Vector2(1f, 0f);
            stRt.pivot = new Vector2(1f, 0f);
            stRt.anchoredPosition = new Vector2(-42f, 148f);
            stRt.sizeDelta = new Vector2(560f, 58f);
            Image stImg = _statusPillObj.GetComponent<Image>();
            stImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            stImg.type = Image.Type.Sliced;
            _statusTxt = CreateText(_statusPillObj.transform, "ONLINE SERVER: CONNECTING...", 18f, new Color(0.55f, 1f, 0.72f), FontStyles.Bold);
            _statusTxt.enableAutoSizing = true; _statusTxt.fontSizeMin = 13f; _statusTxt.fontSizeMax = 19f;
            Stretch(_statusTxt.rectTransform, 14f, 4f);
            _statusPillObj.SetActive(true);

            // 4. Bottom Dock Row: Left 5-Table Felt Selector + Right Emerald PLAY [CITY] Capsule
            BuildBottomTableFeltSelector(_modalRoot);
            BuildBottomPlayButton(_modalRoot);
        }

        private void BuildBottomTableFeltSelector(Transform parent)
        {
            GameObject barObj = new GameObject("Table_Felt_Bar", typeof(RectTransform), typeof(Image));
            barObj.layer = 5;
            barObj.transform.SetParent(parent, false);
            RectTransform bRt = barObj.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(0f, 0f);
            bRt.pivot = new Vector2(0f, 0f);
            bRt.anchoredPosition = new Vector2(40f, 30f);
            bRt.sizeDelta = new Vector2(920f, 196f);
            Image bBg = barObj.GetComponent<Image>();
            bBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.GlassSapphire);
            bBg.type = Image.Type.Sliced;

            TextMeshProUGUI hdrTxt = CreateText(barObj.transform, "ARENA THEME", 22f, Color.white, FontStyles.Bold);
            hdrTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            hdrTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            hdrTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            hdrTxt.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            hdrTxt.rectTransform.sizeDelta = new Vector2(0f, 34f);

            TableThemeType[] themes =
            {
                TableThemeType.VegasGold,
                TableThemeType.CrimsonRoyal,
                TableThemeType.MonteCarloVelvet,
                TableThemeType.EmeraldClassic,
                TableThemeType.WinterSapphire
            };

            var checkBadges = new List<GameObject>(themes.Length);
            var frameImgs = new List<Image>(themes.Length);
            Image autoBtnBg = null;
            TextMeshProUGUI autoBtnTxt = null;

            void RefreshFeltSelection()
            {
                TableThemeType cur = GameModeContext.SelectedTableTheme;
                bool isAuto = cur == TableThemeType.Auto;

                if (autoBtnBg != null)
                {
                    autoBtnBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                        isAuto ? FliporaPremiumSkin.BtnStyle.Gold : FliporaPremiumSkin.BtnStyle.DarkSlate);
                    if (autoBtnTxt != null)
                        autoBtnTxt.color = isAuto ? new Color(0.16f, 0.08f, 0.01f) : Color.white;
                }

                for (int i = 0; i < themes.Length; i++)
                {
                    bool selected = themes[i] == cur;
                    if (frameImgs[i] != null)
                    {
                        frameImgs[i].sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                            selected ? FliporaPremiumSkin.CardStyle.NavyGold : FliporaPremiumSkin.CardStyle.RecessedWell);
                        Outline ol = frameImgs[i].GetComponent<Outline>();
                        if (ol != null) ol.enabled = selected;
                    }
                    if (checkBadges[i] != null)
                    {
                        checkBadges[i].SetActive(selected);
                    }
                }
            }

            // Compact AUTO button top-right of Table Felt bar
            GameObject autoGo = FliporaPremiumSkin.CreateBeveledButton(
                barObj.transform, "AUTO", FliporaPremiumSkin.BtnStyle.DarkSlate, 114f, 34f, 15f,
                () =>
                {
                    PlayClickSound();
                    GameModeContext.SelectedTableTheme = TableThemeType.Auto;
                    RefreshFeltSelection();
                });
            RectTransform aRt = autoGo.GetComponent<RectTransform>();
            aRt.anchorMin = aRt.anchorMax = new Vector2(1f, 1f);
            aRt.pivot = new Vector2(1f, 1f);
            aRt.anchoredPosition = new Vector2(-18f, -10f);
            autoBtnBg = autoGo.GetComponent<Image>();
            autoBtnTxt = autoGo.GetComponentInChildren<TextMeshProUGUI>();

            // 5 Horizontal Oval Table Previews
            GameObject row = new GameObject("Felt_Oval_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = 5;
            row.transform.SetParent(barObj.transform, false);
            RectTransform rRt = row.GetComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
            rRt.offsetMin = new Vector2(18f, 14f); rRt.offsetMax = new Vector2(-18f, -48f);

            HorizontalLayoutGroup rHlg = row.GetComponent<HorizontalLayoutGroup>();
            rHlg.spacing = 12f;
            rHlg.childControlWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childForceExpandHeight = true;

            Sprite checkSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Check_Green");

            for (int i = 0; i < themes.Length; i++)
            {
                TableThemeType t = themes[i];
                GameObject slot = new GameObject($"FeltSlot_{t}", typeof(RectTransform), typeof(Image), typeof(Button));
                slot.layer = 5;
                slot.transform.SetParent(row.transform, false);

                Image sImg = slot.GetComponent<Image>();
                sImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
                sImg.type = Image.Type.Sliced;
                Outline slotOl = slot.AddComponent<Outline>();
                slotOl.effectColor = new Color(0.98f, 0.84f, 0.34f, 1f);
                slotOl.effectDistance = new Vector2(2.5f, -2.5f);
                slotOl.enabled = false;
                frameImgs.Add(sImg);

                Sprite roomThumb = FliporaPremiumSkin.LoadSpriteSafe(GameModeContext.GetArenaBackdropResourcePath(t));
                if (roomThumb != null)
                {
                    GameObject thGo = new GameObject("RoomThumb", typeof(RectTransform), typeof(Image));
                    thGo.layer = 5; thGo.transform.SetParent(slot.transform, false);
                    RectTransform thRt = thGo.GetComponent<RectTransform>();
                    thRt.anchorMin = Vector2.zero; thRt.anchorMax = Vector2.one;
                    thRt.offsetMin = new Vector2(6f, 28f); thRt.offsetMax = new Vector2(-6f, -6f);
                    Image thImg = thGo.GetComponent<Image>();
                    thImg.sprite = roomThumb; thImg.preserveAspect = false; thImg.raycastTarget = false;
                }

                RectTransform oval = FliporaLandscapeKit.CreateOvalTableComposite(
                    slot.transform, $"Oval_{t}", t, new Vector2(118f, 68f), showMiniCardAccent: true);
                oval.anchorMin = oval.anchorMax = new Vector2(0.5f, 0.58f);
                oval.anchoredPosition = Vector2.zero;
                FliporaLandscapeKit.UpdateOvalTableTheme(oval, t, showTableOverlay: false);

                TextMeshProUGUI lbl = CreateText(
                    slot.transform, FliporaLandscapeKit.GetTableShortLabel(t), 16f, Color.white, FontStyles.Bold);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(1f, 0.24f);
                lbl.rectTransform.offsetMin = new Vector2(4f, 4f);
                lbl.rectTransform.offsetMax = new Vector2(-4f, 0f);

                GameObject chk = new GameObject("CheckBadge", typeof(RectTransform), typeof(Image));
                chk.layer = 5;
                chk.transform.SetParent(slot.transform, false);
                RectTransform cRt = chk.GetComponent<RectTransform>();
                cRt.anchorMin = cRt.anchorMax = new Vector2(1f, 1f);
                cRt.anchoredPosition = new Vector2(-14f, -14f);
                cRt.sizeDelta = new Vector2(26f, 26f);
                Image cImg = chk.GetComponent<Image>();
                if (checkSprite != null) { cImg.sprite = checkSprite; cImg.preserveAspect = true; }
                cImg.raycastTarget = false;
                checkBadges.Add(chk);

                slot.GetComponent<Button>().onClick.AddListener(() =>
                {
                    PlayClickSound();
                    GameModeContext.SelectedTableTheme = t;
                    RefreshFeltSelection();
                });
            }

            RefreshFeltSelection();
        }

        private void BuildBottomPlayButton(Transform parent)
        {
            GameObject btnGo = new GameObject("Btn_PlaySelectedCity", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.layer = 5;
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-42f, 36f);
            rt.sizeDelta = new Vector2(520f, 102f);

            _bottomPlayBg = btnGo.GetComponent<Image>();
            _bottomPlayBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
            _bottomPlayBg.type = Image.Type.Sliced;

            _bottomPlayBtn = btnGo.GetComponent<Button>();
            _bottomPlayBtn.onClick.AddListener(() => HandlePlayCityClicked(_selectedIndex));

            Sprite playArrow = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_PlayArrow");
            if (playArrow != null)
            {
                GameObject arr = new GameObject("Icon_Play", typeof(RectTransform), typeof(Image));
                arr.layer = 5;
                arr.transform.SetParent(btnGo.transform, false);
                RectTransform aRt = arr.GetComponent<RectTransform>();
                aRt.anchorMin = aRt.anchorMax = new Vector2(0f, 0.5f);
                aRt.anchoredPosition = new Vector2(44f, 0f);
                aRt.sizeDelta = new Vector2(34f, 34f);
                Image aImg = arr.GetComponent<Image>();
                aImg.sprite = playArrow;
                aImg.preserveAspect = true;
                aImg.raycastTarget = false;
            }

            _bottomPlayTxt = CreateText(btnGo.transform, "PLAY MONTE CARLO", 31f, Color.white, FontStyles.Bold);
            _bottomPlayTxt.enableAutoSizing = true;
            _bottomPlayTxt.fontSizeMin = 20f;
            _bottomPlayTxt.fontSizeMax = 32f;
            _bottomPlayTxt.rectTransform.offsetMin = new Vector2(68f, 4f);
            _bottomPlayTxt.rectTransform.offsetMax = new Vector2(-24f, -4f);
        }

        private float GetTargetContentX(int index)
        {
            float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
            return halfSpan - index * CardSpacing;
        }

        private void SnapImmediateTo(int index)
        {
            _selectedIndex = Mathf.Clamp(index, 0, s_tiers.Length - 1);
            _coastPendingSnap = false;
            _snapGliding = false;
            _eventDragActive = false;
            _backupDragActive = false;
            _isDragging = false;
            if (_scrollRect != null) _scrollRect.StopMovement();
            if (_contentRt != null)
            {
                _contentRt.anchoredPosition = new Vector2(GetTargetContentX(_selectedIndex), _contentRt.anchoredPosition.y);
            }
            UpdateCarouselVisuals();
        }

        private void SelectCityIndex(int index)
        {
            if (_isSearching) return;
            int clamped = Mathf.Clamp(index, 0, s_tiers.Length - 1);
            if (clamped != _selectedIndex)
            {
                PlayClickSound();
                _selectedIndex = clamped;
                RefreshCardsState();
            }
            _coastPendingSnap = false;
            _snapGliding = true;
            if (_scrollRect != null) _scrollRect.StopMovement();
        }

        private void HandlePlayCityClicked(int index)
        {
            if (_isSearching) return;
            PlayClickSound();

            var tier = s_tiers[index];
            int entry = tier.EntryCoins;

            if (entry > 0 && GameModeContext.Coins < entry)
            {
                OpenShopKeepTour();
                return;
            }

            if (entry > 0 && !GameModeContext.TrySpendCoins(entry))
            {
                RefreshCardsState();
                return;
            }

            _pendingStake = entry;
            _isSearching = true;
            _searchSessionId++;
            _receivedOnlineMatch = null;
            _onlineErrorMsg = string.Empty;
            _playBotFallbackRequested = false;
            _queueSize = 0;
            _queueTarget = _mode == MatchModeType.Duel1v1 ? 2 : 4;
            _queuePlayersSummary = string.Empty;

            _isDragging = false;
            _eventDragActive = false;
            _backupDragActive = false;
            _coastPendingSnap = false;
            _snapGliding = false;
            _pointerPressedInCarousel = false;
            if (_scrollRect != null) _scrollRect.StopMovement();
            _onWalletUpdated?.Invoke();
            RefreshCardsState();

            switch (_mode)
            {
                case MatchModeType.Duel1v1: GameModeContext.SelectDuel1v1(entry, tier.CityName); break;
                case MatchModeType.Team2v2: GameModeContext.SelectTeam2v2(entry, tier.CityName); break;
                case MatchModeType.QuickMatch: GameModeContext.SelectQuickMatch(entry, tier.CityName); break;
                default: GameModeContext.SelectClassic4P(entry, tier.CityName); break;
            }

            int winPot = GameModeContext.GetWinCoinPrize();

            // Practice Arena (0 entry) runs immediate offline warm-up vs Practice Bots
            if (entry == 0)
            {
                if (_mode == MatchModeType.Duel1v1 && _coroutineHost != null && _coroutineHost.gameObject.activeInHierarchy)
                {
                    _searchRoutine = _coroutineHost.StartCoroutine(Duel1v1RollerMatchmakingRoutine(tier.CityName, winPot, false, entry));
                }
                else
                {
                    if (_mode == MatchModeType.Duel1v1)
                    {
                        var roster = GameModeContext.FemaleRoster;
                        GameModeContext.SetSelected1v1Opponent(roster[UnityEngine.Random.Range(0, roster.Length)].Name);
                    }
                    CompleteAndLaunch();
                }
                return;
            }

            // Online Arena (Real Players via WebSocket Queue, with explicit Practice Bot option)
            if (_mode == MatchModeType.Duel1v1)
            {
                if (_coroutineHost != null && _coroutineHost.gameObject.activeInHierarchy)
                {
                    _searchRoutine = _coroutineHost.StartCoroutine(Duel1v1RollerMatchmakingRoutine(tier.CityName, winPot, true, entry));
                }
                else
                {
                    CancelRollerAndRefund();
                }
                return;
            }

            if (_coroutineHost != null && _coroutineHost.gameObject.activeInHierarchy)
            {
                _searchRoutine = _coroutineHost.StartCoroutine(OnlineMatchSearchRoutine(tier.CityName, entry, winPot));
            }
            else
            {
                CancelRollerAndRefund();
            }
        }

        private IEnumerator OnlineMatchSearchRoutine(string cityName, int entryCoins, int winPot)
        {
            int sessionId = _searchSessionId;
            if (_onlineQueueOverlayObj != null)
            {
                Destroy(_onlineQueueOverlayObj);
                _onlineQueueOverlayObj = null;
            }

            SubscribeOnlineEvents();
            int targetPlayers = 4;
            _queueTarget = targetPlayers;
            _queueSize = 0;
            _receivedOnlineMatch = null;
            _onlineErrorMsg = string.Empty;
            _playBotFallbackRequested = false;

            _onlineQueueOverlayObj = new GameObject("OnlineQueue_Overlay", typeof(RectTransform), typeof(Image));
            _onlineQueueOverlayObj.layer = 5;
            _onlineQueueOverlayObj.transform.SetParent(_modalRoot, false);
            _onlineQueueOverlayObj.transform.SetAsLastSibling();
            Stretch(_onlineQueueOverlayObj.GetComponent<RectTransform>());
            Image scrim = _onlineQueueOverlayObj.GetComponent<Image>();
            scrim.color = new Color(0.02f, 0.05f, 0.14f, 0.90f);
            scrim.raycastTarget = true;

            GameObject backBtn = FliporaPremiumSkin.CreateBeveledButton(
                _onlineQueueOverlayObj.transform, "< CANCEL & REFUND", FliporaPremiumSkin.BtnStyle.DarkSlate, 224f, 56f, 18f,
                CancelRollerAndRefund);
            RectTransform bbRt = backBtn.GetComponent<RectTransform>();
            bbRt.anchorMin = bbRt.anchorMax = new Vector2(0f, 1f);
            bbRt.pivot = new Vector2(0f, 1f);
            bbRt.anchoredPosition = new Vector2(40f, -28f);

            GameObject cardObj = new GameObject("Queue_Card", typeof(RectTransform), typeof(Image));
            cardObj.layer = 5;
            cardObj.transform.SetParent(_onlineQueueOverlayObj.transform, false);
            RectTransform cRt = cardObj.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(920f, 440f);
            Image cImg = cardObj.GetComponent<Image>();
            cImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.GlassSapphire);
            cImg.type = Image.Type.Sliced;

            var hdrTmp = CreateText(cardObj.transform, $"{(_mode == MatchModeType.Team2v2 ? "2v2 TEAM" : "4-PLAYER")} MATCHMAKING  •  {cityName}", 25f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold);
            hdrTmp.rectTransform.anchorMin = hdrTmp.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hdrTmp.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            hdrTmp.rectTransform.sizeDelta = new Vector2(860f, 44f);

            var statusTmp = CreateText(cardObj.transform, $"FINDING PLAYERS IN {cityName}...", 22f, Color.white, FontStyles.Bold);
            statusTmp.textWrappingMode = TextWrappingModes.Normal;
            statusTmp.rectTransform.anchorMin = statusTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            statusTmp.rectTransform.sizeDelta = new Vector2(820f, 120f);

            var playersTmp = CreateText(cardObj.transform, $"PLAYERS IN QUEUE: 0 / {targetPlayers}", 20f, new Color(0.55f, 1f, 0.72f), FontStyles.Bold);
            playersTmp.rectTransform.anchorMin = playersTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.34f);
            playersTmp.rectTransform.sizeDelta = new Vector2(820f, 52f);

            GameObject botBtn = FliporaPremiumSkin.CreateBeveledButton(
                cardObj.transform, "INSTANT START", FliporaPremiumSkin.BtnStyle.Gold, 300f, 64f, 19f, () =>
                {
                    PlayClickSound();
                    _playBotFallbackRequested = true;
                });
            RectTransform btRt = botBtn.GetComponent<RectTransform>();
            btRt.anchorMin = btRt.anchorMax = new Vector2(0.5f, 0f);
            btRt.pivot = new Vector2(0.5f, 0f);
            btRt.anchoredPosition = new Vector2(0f, 28f);

            var client = FliporaOnlineClient.Instance;
            bool connectFinished = false;
            bool connectOk = false;
            if (client != null)
            {
                client.EnsureConnected((ok, err) =>
                {
                    if (!IsSearchSessionActive(sessionId))
                    {
                        connectFinished = true;
                        connectOk = false;
                        return;
                    }
                    connectFinished = true;
                    connectOk = ok;
                    if (ok) client.JoinQueue(_mode, cityName, entryCoins, targetPlayers);
                    else _onlineErrorMsg = string.IsNullOrEmpty(err) ? "Server unreachable." : err;
                }, 2.0f);
            }
            else
            {
                connectFinished = true;
                connectOk = false;
                _onlineErrorMsg = "Online client unavailable.";
            }

            const float offlineGraceSec = 1.0f;
            const float onlineSearchTimeoutSec = 5.5f;
            float dotTimer = 0f;
            float postConnectElapsed = 0f;
            int dots = 0;
            bool offlineAutoBotTriggered = false;
            while (_receivedOnlineMatch == null && !_playBotFallbackRequested)
            {
                if (!IsSearchSessionActive(sessionId) || _onlineQueueOverlayObj == null) yield break;
                dotTimer += Time.unscaledDeltaTime;
                if (dotTimer >= 0.4f)
                {
                    dotTimer = 0f;
                    dots = (dots + 1) % 4;
                }
                string ellipsis = new string('.', dots);

                if (connectFinished)
                {
                    postConnectElapsed += Time.unscaledDeltaTime;
                }

                if (!connectFinished)
                {
                    statusTmp.color = Color.white;
                    statusTmp.text = $"CONNECTING TO {cityName} ARENA{ellipsis}";
                }
                else if (!connectOk || !string.IsNullOrEmpty(_onlineErrorMsg))
                {
                    statusTmp.color = new Color(0.75f, 0.94f, 1f);
                    statusTmp.text = $"FINDING PLAYERS IN {cityName}{ellipsis}\nSEATING TABLE...";
                    playersTmp.text = $"MATCHING {targetPlayers}-PLAYER TABLE...";
                    if (!offlineAutoBotTriggered && postConnectElapsed >= offlineGraceSec)
                    {
                        offlineAutoBotTriggered = true;
                        _playBotFallbackRequested = true;
                    }
                }
                else
                {
                    int onCount = client != null ? Mathf.Max(1, client.OnlinePlayersCount) : 1;
                    int secLeft = Mathf.CeilToInt(Mathf.Max(0f, onlineSearchTimeoutSec - postConnectElapsed));
                    statusTmp.color = new Color(0.55f, 1f, 0.72f);
                    statusTmp.text = $"SEARCHING PLAYERS IN {cityName} ({secLeft}s){ellipsis}\nPRIZE: {GameModeContext.FormatIndianCoins(winPot)} COINS  •  {onCount} ONLINE";
                    string who = string.IsNullOrEmpty(_queuePlayersSummary) ? "Finding players..." : _queuePlayersSummary;
                    playersTmp.text = $"PLAYERS IN QUEUE: {Mathf.Max(1, _queueSize)} / {targetPlayers}  ({who})";
                    if (postConnectElapsed >= onlineSearchTimeoutSec)
                    {
                        _playBotFallbackRequested = true;
                    }
                }
                yield return null;
            }

            if (_playBotFallbackRequested)
            {
                if (client != null && client.IsConnected)
                {
                    if (_onlineQueueOverlayObj != null)
                    {
                        statusTmp.color = FliporaLandscapeKit.GoldAccent;
                        statusTmp.text = $"PAIRING REMAINING SEATS IN {cityName}...";
                    }
                    // Pairs waiting players and seamlessly fills remaining seats for zero-wait start
                    client.FillQueueWithBots();
                    float waitBotStart = 0f;
                    while (_receivedOnlineMatch == null && waitBotStart < 1.5f)
                    {
                        if (!IsSearchSessionActive(sessionId) || _onlineQueueOverlayObj == null) yield break;
                        waitBotStart += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
                if (!IsSearchSessionActive(sessionId)) yield break;
                if (_receivedOnlineMatch == null)
                {
                    client?.LeaveQueue();
                    GameModeContext.ClearOnlineMatch();
                    if (_onlineQueueOverlayObj != null)
                    {
                        playersTmp.text = $"MATCH LOCKED  •  {targetPlayers} PLAYERS READY!";
                        statusTmp.color = new Color(0.55f, 1f, 0.72f);
                        statusTmp.text = $"ENTERING {cityName} ARENA...";
                    }
                    yield return new WaitForSecondsRealtime(0.45f);
                    if (!IsSearchSessionActive(sessionId)) yield break;
                    CompleteAndLaunch();
                    yield break;
                }
            }

            if (!IsSearchSessionActive(sessionId)) yield break;
            if (_onlineQueueOverlayObj != null)
            {
                playersTmp.text = $"MATCH LOCKED  •  {_receivedOnlineMatch.seats.Length} PLAYERS READY!";
                statusTmp.text = $"ENTERING LIVE ARENA IN {cityName}...";
            }
            yield return new WaitForSecondsRealtime(0.45f);
            if (!IsSearchSessionActive(sessionId)) yield break;
            CompleteAndLaunch();
        }

        private IEnumerator Duel1v1RollerMatchmakingRoutine(string cityName, int winPot, bool onlineMode = false, int entryCoins = 0)
        {
            int sessionId = _searchSessionId;
            if (_rollerOverlayObj != null)
            {
                Destroy(_rollerOverlayObj);
                _rollerOverlayObj = null;
            }

            SubscribeOnlineEvents();
            _receivedOnlineMatch = null;
            _onlineErrorMsg = string.Empty;
            _playBotFallbackRequested = false;

            // Build shuffled list for visual roller reel & offline fallback
            var roster = GameModeContext.FemaleRoster;
            var shuffled = new List<BotProfile>(roster);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            int totalSlots = 36;
            int targetIdx = UnityEngine.Random.Range(24, 32);
            BotProfile chosen = shuffled[targetIdx % shuffled.Count];

            // Overlay scrim
            _rollerOverlayObj = new GameObject("Duel1v1_RollerOverlay", typeof(RectTransform), typeof(Image));
            _rollerOverlayObj.layer = 5;
            _rollerOverlayObj.transform.SetParent(_modalRoot, false);
            _rollerOverlayObj.transform.SetAsLastSibling();
            Stretch(_rollerOverlayObj.GetComponent<RectTransform>());
            Image scrim = _rollerOverlayObj.GetComponent<Image>();
            scrim.color = new Color(0.02f, 0.05f, 0.14f, 0.90f);
            scrim.raycastTarget = true;

            // Cancel / Back button top-left of roller overlay
            GameObject cancelBtn = FliporaPremiumSkin.CreateBeveledButton(
                _rollerOverlayObj.transform, "< BACK", FliporaPremiumSkin.BtnStyle.DarkSlate, 148f, 56f, 20f,
                CancelRollerAndRefund);
            RectTransform cbRt = cancelBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = cbRt.anchorMax = new Vector2(0f, 1f);
            cbRt.pivot = new Vector2(0f, 1f);
            cbRt.anchoredPosition = new Vector2(40f, -28f);

            // Top Matchmaking Banner
            GameObject hdrObj = new GameObject("Roller_Header", typeof(RectTransform), typeof(Image));
            hdrObj.layer = 5;
            hdrObj.transform.SetParent(_rollerOverlayObj.transform, false);
            RectTransform hdrRt = hdrObj.GetComponent<RectTransform>();
            hdrRt.anchorMin = hdrRt.anchorMax = new Vector2(0.5f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.anchoredPosition = new Vector2(0f, -26f);
            hdrRt.sizeDelta = new Vector2(820f, 68f);
            Image hdrImg = hdrObj.GetComponent<Image>();
            hdrImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            hdrImg.type = Image.Type.Sliced;
            hdrImg.raycastTarget = false;
            string hdrText = onlineMode
                ? $"1v1 MATCHMAKING  •  {cityName}  •  PRIZE {GameModeContext.FormatIndianCoins(winPot)}"
                : $"1v1 ARENA  •  {cityName}";
            var hdrTmp = CreateText(hdrObj.transform, hdrText, 23f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold);
            hdrTmp.enableAutoSizing = true; hdrTmp.fontSizeMin = 15f; hdrTmp.fontSizeMax = 24f;
            Stretch(hdrTmp.rectTransform, 18f, 4f);

            // Center Luxury Matchmaking Stage Card
            GameObject cardObj = new GameObject("Roller_StageCard", typeof(RectTransform), typeof(Image));
            cardObj.layer = 5;
            cardObj.transform.SetParent(_rollerOverlayObj.transform, false);
            RectTransform stRt = cardObj.GetComponent<RectTransform>();
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 0.5f);
            stRt.anchoredPosition = new Vector2(0f, -10f);
            stRt.sizeDelta = new Vector2(1240f, 540f);
            Image stImg = cardObj.GetComponent<Image>();
            stImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.GlassSapphire);
            stImg.type = Image.Type.Sliced;
            stImg.raycastTarget = false;

            // Spotlight glow behind center stage
            GameObject spot = new GameObject("Center_Spot", typeof(RectTransform), typeof(Image));
            spot.layer = 5;
            spot.transform.SetParent(cardObj.transform, false);
            RectTransform spRt = spot.GetComponent<RectTransform>();
            spRt.anchorMin = spRt.anchorMax = new Vector2(0.5f, 0.54f);
            spRt.sizeDelta = new Vector2(760f, 520f);
            Image spImg = spot.GetComponent<Image>();
            spImg.sprite = FliporaPremiumSkin.GetSpotlightGlowSprite();
            spImg.color = new Color(1f, 0.84f, 0.30f, 0.32f);
            spImg.raycastTarget = false;

            // LEFT COLUMN: Local Human Player Card (YOU)
            GameObject youBox = new GameObject("You_Side", typeof(RectTransform), typeof(Image));
            youBox.layer = 5;
            youBox.transform.SetParent(cardObj.transform, false);
            RectTransform yRt = youBox.GetComponent<RectTransform>();
            yRt.anchorMin = yRt.anchorMax = new Vector2(0.5f, 0.55f);
            yRt.anchoredPosition = new Vector2(-360f, 0f);
            yRt.sizeDelta = new Vector2(360f, 340f);
            Image yImg = youBox.GetComponent<Image>();
            yImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            yImg.type = Image.Type.Sliced;
            yImg.raycastTarget = false;

            Image youAv = FliporaLandscapeKit.CreateCircularPortrait(
                youBox.transform, "You_Portrait", GameModeContext.LoadAvatarByIndexOrName(GameModeContext.SelectedAvatarIndex, GameModeContext.Username), 184f);
            RectTransform yaRt = youAv.GetComponent<RectTransform>();
            yaRt.anchorMin = yaRt.anchorMax = new Vector2(0.5f, 0.62f);
            yaRt.anchoredPosition = Vector2.zero;

            var youName = CreateText(youBox.transform, $"{GameModeContext.Username.ToUpperInvariant()} (YOU)", 26f, Color.white, FontStyles.Bold);
            youName.rectTransform.anchorMin = youName.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            youName.rectTransform.anchoredPosition = new Vector2(0f, 58f);
            youName.rectTransform.sizeDelta = new Vector2(320f, 36f);

            var youSub = CreateText(youBox.transform, $"LV {GameModeContext.Level}  •  CHALLENGER", 17f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold);
            youSub.rectTransform.anchorMin = youSub.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            youSub.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            youSub.rectTransform.sizeDelta = new Vector2(320f, 28f);

            // CENTER: VS Clash Emblem
            Sprite vsSprite = Resources.Load<Sprite>("UI/Arena/VS_Emblem_Clash");
            GameObject vsGo = new GameObject("VS_Emblem", typeof(RectTransform), typeof(Image));
            vsGo.layer = 5;
            vsGo.transform.SetParent(cardObj.transform, false);
            RectTransform vsRt = vsGo.GetComponent<RectTransform>();
            vsRt.anchorMin = vsRt.anchorMax = new Vector2(0.5f, 0.55f);
            vsRt.sizeDelta = new Vector2(148f, 148f);
            Image vsImg = vsGo.GetComponent<Image>();
            if (vsSprite != null)
            {
                vsImg.sprite = vsSprite;
                vsImg.preserveAspect = true;
            }
            else
            {
                vsImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                vsImg.type = Image.Type.Sliced;
                var vsTxt = CreateText(vsGo.transform, "VS", 44f, Color.white, FontStyles.Bold);
                Stretch(vsTxt.rectTransform);
            }
            vsImg.raycastTarget = false;

            // RIGHT COLUMN: Casino Slot Roller Reel
            GameObject reelFrame = new GameObject("Opponent_ReelFrame", typeof(RectTransform), typeof(Image));
            reelFrame.layer = 5;
            reelFrame.transform.SetParent(cardObj.transform, false);
            RectTransform rfRt = reelFrame.GetComponent<RectTransform>();
            rfRt.anchorMin = rfRt.anchorMax = new Vector2(0.5f, 0.55f);
            rfRt.anchoredPosition = new Vector2(360f, 0f);
            rfRt.sizeDelta = new Vector2(380f, 340f);
            Image rfImg = reelFrame.GetComponent<Image>();
            rfImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            rfImg.type = Image.Type.Sliced;
            rfImg.raycastTarget = false;

            GameObject reelMask = new GameObject("Reel_Mask", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            reelMask.layer = 5;
            reelMask.transform.SetParent(reelFrame.transform, false);
            Stretch(reelMask.GetComponent<RectTransform>(), 12f, 12f);
            Image rmImg = reelMask.GetComponent<Image>();
            rmImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
            rmImg.type = Image.Type.Sliced;
            rmImg.color = new Color(0.04f, 0.08f, 0.22f, 0.96f);
            rmImg.raycastTarget = false;

            GameObject trackObj = new GameObject("Reel_Track", typeof(RectTransform));
            trackObj.layer = 5;
            trackObj.transform.SetParent(reelMask.transform, false);
            RectTransform trackRt = trackObj.GetComponent<RectTransform>();
            trackRt.anchorMin = trackRt.anchorMax = new Vector2(0.5f, 0.5f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.sizeDelta = new Vector2(340f, 320f);

            const float slotStride = 236f;
            var slotRts = new RectTransform[totalSlots];
            Image targetPortraitImg = null;
            TextMeshProUGUI targetNameTxt = null;
            TextMeshProUGUI targetSubTxt = null;

            for (int k = 0; k < totalSlots; k++)
            {
                BotProfile prof = shuffled[k % shuffled.Count];
                GameObject sObj = new GameObject($"ReelSlot_{k}_{prof.Name}", typeof(RectTransform), typeof(Image));
                sObj.layer = 5;
                sObj.transform.SetParent(trackRt, false);
                RectTransform sRt = sObj.GetComponent<RectTransform>();
                sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.anchoredPosition = new Vector2(0f, k * slotStride);
                sRt.sizeDelta = new Vector2(320f, 212f);
                slotRts[k] = sRt;

                Image sBg = sObj.GetComponent<Image>();
                sBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                    k == targetIdx ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.NavyGold);
                sBg.type = Image.Type.Sliced;
                sBg.raycastTarget = false;

                Image av = FliporaLandscapeKit.CreateCircularPortrait(
                    sObj.transform, "Portrait", Resources.Load<Sprite>(prof.AvatarPath), 128f);
                RectTransform aRt = av.GetComponent<RectTransform>();
                aRt.anchorMin = aRt.anchorMax = new Vector2(0.5f, 0.63f);
                aRt.anchoredPosition = Vector2.zero;

                var nmTxt = CreateText(sObj.transform, prof.Name.ToUpperInvariant(), 23f, Color.white, FontStyles.Bold);
                nmTxt.rectTransform.anchorMin = nmTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                nmTxt.rectTransform.anchoredPosition = new Vector2(0f, 38f);
                nmTxt.rectTransform.sizeDelta = new Vector2(280f, 30f);

                var subTxt = CreateText(sObj.transform, onlineMode ? "SEARCHING..." : $"LV {prof.Level}  •  {prof.RankTitle.ToUpperInvariant()}", 14f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold);
                subTxt.rectTransform.anchorMin = subTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                subTxt.rectTransform.anchoredPosition = new Vector2(0f, 14f);
                subTxt.rectTransform.sizeDelta = new Vector2(290f, 22f);

                if (k == targetIdx)
                {
                    Transform innerPortrait = av.transform.Find("Mask/Portrait");
                    targetPortraitImg = innerPortrait != null ? innerPortrait.GetComponent<Image>() : null;
                    targetNameTxt = nmTxt;
                    targetSubTxt = subTxt;
                }
            }

            // Soft top & bottom fade curtains inside reel window
            Sprite fadeSp = FliporaLandscapeKit.GetVerticalDarkFadeSprite();
            if (fadeSp != null)
            {
                GameObject botFade = new GameObject("BotFade", typeof(RectTransform), typeof(Image));
                botFade.layer = 5; botFade.transform.SetParent(reelMask.transform, false);
                RectTransform bfRt = botFade.GetComponent<RectTransform>();
                bfRt.anchorMin = new Vector2(0f, 0f); bfRt.anchorMax = new Vector2(1f, 0.24f);
                bfRt.offsetMin = bfRt.offsetMax = Vector2.zero;
                Image bfImg = botFade.GetComponent<Image>();
                bfImg.sprite = fadeSp; bfImg.color = new Color(1f, 1f, 1f, 0.85f); bfImg.raycastTarget = false;

                GameObject topFade = new GameObject("TopFade", typeof(RectTransform), typeof(Image));
                topFade.layer = 5; topFade.transform.SetParent(reelMask.transform, false);
                RectTransform tfRt = topFade.GetComponent<RectTransform>();
                tfRt.anchorMin = new Vector2(0f, 0.76f); tfRt.anchorMax = new Vector2(1f, 1f);
                tfRt.offsetMin = tfRt.offsetMax = Vector2.zero;
                tfRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
                Image tfImg = topFade.GetComponent<Image>();
                tfImg.sprite = fadeSp; tfImg.color = new Color(1f, 1f, 1f, 0.85f); tfImg.raycastTarget = false;
            }

            // Gold Lock Pointers on left & right of reel frame
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject ptr = new GameObject(side < 0 ? "PtrLeft" : "PtrRight", typeof(RectTransform), typeof(Image));
                ptr.layer = 5;
                ptr.transform.SetParent(reelFrame.transform, false);
                RectTransform prt = ptr.GetComponent<RectTransform>();
                prt.anchorMin = prt.anchorMax = new Vector2(side < 0 ? 0f : 1f, 0.5f);
                prt.anchoredPosition = new Vector2(side * 6f, 0f);
                prt.sizeDelta = new Vector2(22f, 14f);
                Image pImg = ptr.GetComponent<Image>();
                pImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                pImg.type = Image.Type.Sliced;
                pImg.raycastTarget = false;
            }

            // Bottom Status Banner inside Stage Card
            GameObject statusBar = new GameObject("Roller_StatusBar", typeof(RectTransform), typeof(Image));
            statusBar.layer = 5;
            statusBar.transform.SetParent(cardObj.transform, false);
            RectTransform sbRt = statusBar.GetComponent<RectTransform>();
            sbRt.anchorMin = sbRt.anchorMax = new Vector2(0.5f, 0f);
            sbRt.pivot = new Vector2(0.5f, 0f);
            sbRt.anchoredPosition = new Vector2(0f, 22f);
            sbRt.sizeDelta = new Vector2(980f, 56f);
            Image sbImg = statusBar.GetComponent<Image>();
            sbImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
            sbImg.type = Image.Type.Sliced;
            sbImg.raycastTarget = false;
            TextMeshProUGUI statusLabel = CreateText(statusBar.transform,
                onlineMode ? $"SEARCHING OPPONENT IN {cityName}..." : $"FINDING CHALLENGER IN {cityName}...",
                22f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold);
            statusLabel.enableAutoSizing = true;
            statusLabel.fontSizeMin = 14f;
            statusLabel.fontSizeMax = 22f;
            Stretch(statusLabel.rectTransform, 18f, 4f);

            AudioClip tickClip = Resources.Load<AudioClip>("Audio/SFX_Timer_Tick") ?? Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            AudioClip lockClip = Resources.Load<AudioClip>("Audio/SFX_VS_Clash") ?? Resources.Load<AudioClip>("Audio/SFX_Coin_Cascade");

            GameObject botFallbackObj = null;
            string finalOppName = chosen.Name;

            if (onlineMode)
            {
                // Instant match button for zero-wait opponent pairing
                botFallbackObj = FliporaPremiumSkin.CreateBeveledButton(
                    _rollerOverlayObj.transform, "INSTANT MATCH", FliporaPremiumSkin.BtnStyle.Gold, 226f, 54f, 18f, () =>
                    {
                        PlayClickSound();
                        _playBotFallbackRequested = true;
                    });
                RectTransform bfBtnRt = botFallbackObj.GetComponent<RectTransform>();
                bfBtnRt.anchorMin = bfBtnRt.anchorMax = new Vector2(1f, 1f);
                bfBtnRt.pivot = new Vector2(1f, 1f);
                bfBtnRt.anchoredPosition = new Vector2(-36f, -28f);

                var client = FliporaOnlineClient.Instance;
                bool connectFinished = false;
                bool connectOk = false;
                if (client != null)
                {
                    client.EnsureConnected((ok, err) =>
                    {
                        if (!IsSearchSessionActive(sessionId))
                        {
                            connectFinished = true;
                            connectOk = false;
                            return;
                        }
                        connectFinished = true;
                        connectOk = ok;
                        if (ok) client.JoinQueue(MatchModeType.Duel1v1, cityName, entryCoins, 2);
                        else _onlineErrorMsg = string.IsNullOrEmpty(err) ? "Server unreachable." : err;
                    }, 2.0f);
                }
                else
                {
                    connectFinished = true;
                    connectOk = false;
                    _onlineErrorMsg = "Online client unavailable.";
                }

                // Spin smoothly while pairing an opponent cleanly with zero bot labels
                const float offlineGraceSec = 1.0f;
                const float onlineSearchTimeoutSec = 5.0f;
                float idlePos = 0f;
                float postConnectElapsed = 0f;
                int loopWrapCount = Mathf.Max(4, targetIdx - 10);
                while (_receivedOnlineMatch == null && !_playBotFallbackRequested)
                {
                    if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;
                    idlePos += Time.unscaledDeltaTime * 4.5f;
                    if (connectFinished) postConnectElapsed += Time.unscaledDeltaTime;

                    float wrappedSlot = idlePos % loopWrapCount;
                    trackRt.anchoredPosition = new Vector2(0f, -wrappedSlot * slotStride);
                    vsRt.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(idlePos * Mathf.PI * 0.8f));

                    if (!connectFinished)
                    {
                        statusLabel.color = FliporaLandscapeKit.GoldAccent;
                        statusLabel.text = $"SEARCHING OPPONENT IN {cityName}...";
                    }
                    else if (!connectOk || !string.IsNullOrEmpty(_onlineErrorMsg))
                    {
                        statusLabel.color = new Color(0.75f, 0.94f, 1f);
                        statusLabel.text = $"FINDING CHALLENGER IN {cityName}...";
                        if (postConnectElapsed >= offlineGraceSec)
                        {
                            _playBotFallbackRequested = true;
                        }
                    }
                    else
                    {
                        int secLeft = Mathf.CeilToInt(Mathf.Max(0f, onlineSearchTimeoutSec - postConnectElapsed));
                        statusLabel.color = new Color(0.55f, 1f, 0.72f);
                        statusLabel.text = $"SEARCHING OPPONENT IN {cityName}... ({secLeft}s)";
                        if (postConnectElapsed >= onlineSearchTimeoutSec)
                        {
                            _playBotFallbackRequested = true;
                        }
                    }
                    yield return null;
                }

                if (botFallbackObj != null) botFallbackObj.SetActive(false);

                if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;
                if (_playBotFallbackRequested && client != null && client.IsConnected)
                {
                    statusLabel.color = FliporaLandscapeKit.GoldAccent;
                    statusLabel.text = $"PAIRING OPPONENT IN {cityName}...";
                    client.FillQueueWithBots();
                    float waitBotStart = 0f;
                    while (_receivedOnlineMatch == null && waitBotStart < 1.5f)
                    {
                        if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;
                        idlePos += Time.unscaledDeltaTime * 4.5f;
                        float wrappedSlot = idlePos % loopWrapCount;
                        trackRt.anchoredPosition = new Vector2(0f, -wrappedSlot * slotStride);
                        waitBotStart += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
                if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;

                if (_receivedOnlineMatch != null)
                {
                    OnlineSeatDto oppSeat = null;
                    if (_receivedOnlineMatch.seats != null)
                    {
                        for (int s = 0; s < _receivedOnlineMatch.seats.Length; s++)
                        {
                            var st = _receivedOnlineMatch.seats[s];
                            if (st != null && st.seatIndex != _receivedOnlineMatch.yourSeatIndex)
                            {
                                oppSeat = st;
                                break;
                            }
                        }
                    }

                    if (oppSeat != null)
                    {
                        finalOppName = oppSeat.name;
                        string rankTag = GameModeContext.GetRankTitleForPlayer(oppSeat.name, oppSeat.level).ToUpperInvariant();
                        if (targetPortraitImg != null)
                            targetPortraitImg.sprite = GameModeContext.LoadAvatarByIndexOrName(oppSeat.avatarIndex, oppSeat.name);
                        if (targetNameTxt != null)
                            targetNameTxt.text = oppSeat.name.ToUpperInvariant();
                        if (targetSubTxt != null)
                            targetSubTxt.text = $"LV {oppSeat.level}  •  {rankTag}";
                    }
                }
                else
                {
                    client?.LeaveQueue();
                    GameModeContext.ClearOnlineMatch();
                    string rankTag = GameModeContext.GetRankTitleForPlayer(chosen.Name, chosen.Level).ToUpperInvariant();
                    if (targetSubTxt != null)
                        targetSubTxt.text = $"LV {chosen.Level}  •  {rankTag}";
                }
            }

            // Decelerating Roller Lock Animation onto the matched opponent
            float startY = trackRt.anchoredPosition.y;
            float endY = -targetIdx * slotStride;
            float spinDuration = onlineMode ? 1.55f : 2.15f;
            float elapsed = 0f;
            int lastTickIdx = -1;

            if (onlineMode)
            {
                statusLabel.color = new Color(0.55f, 1f, 0.72f);
                statusLabel.text = "OPPONENT FOUND! LOCKING ARENA...";
            }

            while (elapsed < spinDuration)
            {
                if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / spinDuration);
                float eased = 1f - Mathf.Pow(1f - u, 3.2f);
                float curY = Mathf.Lerp(startY, endY, eased);
                trackRt.anchoredPosition = new Vector2(0f, curY);

                float exactIdx = -curY / slotStride;
                int centerIdx = Mathf.RoundToInt(exactIdx);
                if (centerIdx != lastTickIdx)
                {
                    lastTickIdx = centerIdx;
                    if (tickClip != null && u < 0.98f) AudioManager.Instance?.PlayUI(tickClip);
                }

                for (int k = Mathf.Max(0, centerIdx - 2); k <= Mathf.Min(totalSlots - 1, centerIdx + 2); k++)
                {
                    float dist = Mathf.Abs(k - exactIdx);
                    float s = Mathf.Lerp(1.05f, 0.86f, Mathf.Clamp01(dist));
                    slotRts[k].localScale = new Vector3(s, s, 1f);
                }

                vsRt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(u * Mathf.PI * 10f));
                yield return null;
            }

            if (_rollerOverlayObj == null) yield break;
            trackRt.anchoredPosition = new Vector2(0f, endY);
            slotRts[targetIdx].localScale = new Vector3(1.06f, 1.06f, 1f);
            vsRt.localScale = Vector3.one;

            GameModeContext.SetSelected1v1Opponent(finalOppName);
            rfImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.ActiveGold);
            if (lockClip != null) AudioManager.Instance?.PlayUI(lockClip);

            sbImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.Emerald);
            statusLabel.color = Color.white;
            statusLabel.text = $"{finalOppName.ToUpperInvariant()} JOINED  •  1v1 ARENA ({cityName})";

            float popTime = 0f;
            while (popTime < 0.78f)
            {
                if (!IsSearchSessionActive(sessionId) || _rollerOverlayObj == null) yield break;
                popTime += Time.unscaledDeltaTime;
                float punch = popTime < 0.24f ? 1f + 0.08f * Mathf.Sin((popTime / 0.24f) * Mathf.PI) : 1f;
                rfRt.localScale = new Vector3(punch, punch, 1f);
                yield return null;
            }

            if (!IsSearchSessionActive(sessionId)) yield break;
            CompleteAndLaunch();
        }

        private void AbortActiveMatchmaking(bool refundCoins, bool refreshUi)
        {
            bool wasSearching = _isSearching;
            _searchSessionId++;
            _isSearching = false;
            _receivedOnlineMatch = null;
            _onlineErrorMsg = string.Empty;
            _playBotFallbackRequested = false;

            if (_searchRoutine != null && _coroutineHost != null)
            {
                _coroutineHost.StopCoroutine(_searchRoutine);
            }
            _searchRoutine = null;

            if (_rollerOverlayObj != null)
            {
                Destroy(_rollerOverlayObj);
                _rollerOverlayObj = null;
            }
            if (_onlineQueueOverlayObj != null)
            {
                Destroy(_onlineQueueOverlayObj);
                _onlineQueueOverlayObj = null;
            }

            if (wasSearching)
            {
                FliporaOnlineClient.Instance?.LeaveQueue();
                FliporaOnlineClient.Instance?.LeaveRoom();
                GameModeContext.ClearOnlineMatch();
            }

            if (wasSearching && refundCoins)
            {
                if (GameModeContext.EntryFee > 0)
                {
                    GameModeContext.RefundAndClearEntryFee();
                }
                else if (_pendingStake > 0)
                {
                    GameModeContext.AddCoins(_pendingStake);
                }
                _pendingStake = 0;
                if (refreshUi) _onWalletUpdated?.Invoke();
            }
            else
            {
                _pendingStake = 0;
                if (wasSearching) GameModeContext.ClearEntryFee();
            }

            if (refreshUi && this != null && _modalRoot != null)
            {
                RefreshCardsState();
                UpdateLiveServerStatusBanner(
                    FliporaOnlineClient.Instance != null && FliporaOnlineClient.Instance.IsConnected,
                    FliporaOnlineClient.Instance != null ? FliporaOnlineClient.Instance.OnlinePlayersCount : 0,
                    null);
            }
        }

        private void CancelRollerAndRefund()
        {
            PlayClickSound();
            AbortActiveMatchmaking(refundCoins: true, refreshUi: true);
        }

        private void CompleteAndLaunch()
        {
            _searchSessionId++;
            _isSearching = false;
            _pendingStake = 0;
            _searchRoutine = null;
            UnsubscribeOnlineEvents();
            if (_rollerOverlayObj != null)
            {
                Destroy(_rollerOverlayObj);
                _rollerOverlayObj = null;
            }
            if (_onlineQueueOverlayObj != null)
            {
                Destroy(_onlineQueueOverlayObj);
                _onlineQueueOverlayObj = null;
            }
            HomeLobbyModals.CloseActiveModal();
            _onLaunchMatch?.Invoke();
        }

        private void HandleBackClicked()
        {
            PlayClickSound();
            UnsubscribeOnlineEvents();
            AbortActiveMatchmaking(refundCoins: true, refreshUi: false);
            HomeLobbyModals.CloseActiveModal();
        }

        private void OpenShopKeepTour()
        {
            PlayClickSound();
            int savedIdx = _selectedIndex;
            var parent = _modalParent;
            var host = _coroutineHost;
            var mode = _mode;
            var walletCb = _onWalletUpdated;
            var launchCb = _onLaunchMatch;

            HomeLobbyModals.ShowShopDialog(parent, () =>
            {
                walletCb?.Invoke();
            }, () =>
            {
                Show(parent, host, mode, walletCb, launchCb, savedIdx);
            });
        }

        private void OpenSettingsKeepTour()
        {
            PlayClickSound();
            int savedIdx = _selectedIndex;
            var parent = _modalParent;
            var host = _coroutineHost;
            var mode = _mode;
            var walletCb = _onWalletUpdated;
            var launchCb = _onLaunchMatch;

            HomeLobbyModals.ShowSettingsDialog(parent, () =>
            {
                Show(parent, host, mode, walletCb, launchCb, savedIdx);
            }, () =>
            {
                walletCb?.Invoke();
            });
        }

        private sealed class CarouselScrollRect : ScrollRect
        {
            public Action<PointerEventData> OnPointerDownAction;
            public Action<PointerEventData> OnBeginDragAction;
            public Action<PointerEventData> OnDragAction;
            public Action<PointerEventData> OnEndDragAction;
            public Action<Vector2> OnWheelAction;

            public override void OnInitializePotentialDrag(PointerEventData eventData)
            {
                base.OnInitializePotentialDrag(eventData);
                OnPointerDownAction?.Invoke(eventData);
            }

            public override void OnBeginDrag(PointerEventData eventData)
            {
                base.OnBeginDrag(eventData);
                OnBeginDragAction?.Invoke(eventData);
            }

            public override void OnDrag(PointerEventData eventData)
            {
                base.OnDrag(eventData);
                OnDragAction?.Invoke(eventData);
            }

            public override void OnEndDrag(PointerEventData eventData)
            {
                base.OnEndDrag(eventData);
                OnEndDragAction?.Invoke(eventData);
            }

            public override void OnScroll(PointerEventData data)
            {
                OnWheelAction?.Invoke(data.scrollDelta);
            }
        }

        private sealed class CardTapHandler : MonoBehaviour, IPointerClickHandler
        {
            private WorldCityTourModal _owner;
            private int _cardIndex;

            public void Bind(WorldCityTourModal owner, int cardIndex)
            {
                _owner = owner;
                _cardIndex = cardIndex;
            }

            public void OnPointerClick(PointerEventData eventData) => _owner?.HandleSurfaceClick(eventData, _cardIndex);
        }

        private void HandleScrollPointerDown(PointerEventData e)
        {
            if (_isSearching || _contentRt == null) return;
            _coastPendingSnap = false;
            _snapGliding = false;
            if (_scrollRect != null) _scrollRect.StopMovement();
        }

        private void HandleScrollBeginDrag(PointerEventData e)
        {
            if (_isSearching || _contentRt == null) return;
            _eventDragActive = true;
            _backupDragActive = false;
            _isDragging = true;
            _coastPendingSnap = false;
            _snapGliding = false;
            _dragStartContentX = _contentRt.anchoredPosition.x;
            _dragStartIndex = _selectedIndex;
        }

        private void HandleScrollDrag(PointerEventData e)
        {
            if (!_eventDragActive || _isSearching || _contentRt == null) return;
            SyncLiveNearestDuringMove(_contentRt.anchoredPosition.x);
        }

        private void HandleScrollEndDrag(PointerEventData e)
        {
            if (!_eventDragActive) return;
            _eventDragActive = false;
            float releaseVelX = _scrollRect != null ? _scrollRect.velocity.x : 0f;
            FinishCarouselDrag(releaseVelX);
        }

        private void HandleSurfaceClick(PointerEventData e, int cardIdx)
        {
            if (cardIdx < 0 || _isSearching) return;
            if (e.dragging || _isDragging || (Time.unscaledTime - _lastDragEndTime) <= 0.16f) return;
            SelectCityIndex(cardIdx);
        }

        private void HandleWheelDelta(Vector2 scrollDelta)
        {
            if (_isSearching) return;
            float absX = Mathf.Abs(scrollDelta.x);
            float absY = Mathf.Abs(scrollDelta.y);
            if (absX < 0.01f && absY < 0.01f) return;
            if ((Time.unscaledTime - _lastWheelStepTime) < 0.09f) return;

            _lastWheelStepTime = Time.unscaledTime;
            int step = absX > absY
                ? (scrollDelta.x > 0f ? 1 : -1)
                : (scrollDelta.y > 0f ? -1 : 1);
            SelectCityIndex(_selectedIndex + step);
        }

        private void SyncLiveNearestDuringMove(float curX)
        {
            float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
            int liveNearest = Mathf.Clamp(Mathf.RoundToInt((halfSpan - curX) / CardSpacing), 0, s_tiers.Length - 1);
            if (liveNearest != _selectedIndex)
            {
                _selectedIndex = liveNearest;
                RefreshCardsState();
            }
        }

        private void FinishCarouselDrag(float velX)
        {
            _isDragging = false;
            _lastDragEndTime = Time.unscaledTime;
            if (_contentRt == null) return;

            float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
            float curX = _contentRt.anchoredPosition.x;

            if (Mathf.Abs(velX) > 220f)
            {
                // Let native ScrollRect inertia glide until velocity settles in Update()
                _coastPendingSnap = true;
                _snapGliding = false;
                return;
            }

            if (_scrollRect != null) _scrollRect.StopMovement();
            int nearest = Mathf.Clamp(Mathf.RoundToInt((halfSpan - curX) / CardSpacing), 0, s_tiers.Length - 1);
            float dragDeltaX = curX - _dragStartContentX;
            if (nearest == _dragStartIndex && Mathf.Abs(dragDeltaX) > 70f)
            {
                nearest = Mathf.Clamp(_dragStartIndex + (dragDeltaX < 0f ? 1 : -1), 0, s_tiers.Length - 1);
            }

            if (nearest != _selectedIndex) PlayClickSound();
            _selectedIndex = nearest;
            _coastPendingSnap = false;
            _snapGliding = true;
            RefreshCardsState();
        }

        private bool ReadFallbackPointer(out bool heldNow, out Vector2 screenPos, out float scrollDeltaY)
        {
            heldNow = false;
            screenPos = Vector2.zero;
            scrollDeltaY = 0f;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null &&
                (Touchscreen.current.primaryTouch.press.isPressed ||
                 Touchscreen.current.primaryTouch.press.wasPressedThisFrame ||
                 Touchscreen.current.primaryTouch.press.wasReleasedThisFrame))
            {
                heldNow = Touchscreen.current.primaryTouch.press.isPressed;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            if (Mouse.current != null)
            {
                scrollDeltaY = Mouse.current.scroll.ReadValue().y;
                if (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    heldNow = Mouse.current.leftButton.isPressed;
                    screenPos = Mouse.current.position.ReadValue();
                    return true;
                }
            }

            if (Pointer.current != null)
            {
                heldNow = Pointer.current.press.isPressed;
                screenPos = Pointer.current.position.ReadValue();
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            scrollDeltaY = Input.mouseScrollDelta.y;
            if (Input.touchCount > 0)
            {
                UnityEngine.Touch t = Input.GetTouch(0);
                heldNow = (t.phase != UnityEngine.TouchPhase.Ended && t.phase != UnityEngine.TouchPhase.Canceled);
                screenPos = t.position;
                return true;
            }
            heldNow = Input.GetMouseButton(0);
            screenPos = Input.mousePosition;
            return true;
#else
            return heldNow || scrollDeltaY != 0f;
#endif
        }

        private void ProcessDirectPointerBackup()
        {
            if (_viewportRt == null || _contentRt == null || _isSearching)
            {
                _pointerPressedInCarousel = false;
                _backupDragActive = false;
                return;
            }

            if (!ReadFallbackPointer(out bool heldNow, out Vector2 screenPos, out float scrollDeltaY))
                return;

            if (_eventDragActive)
            {
                if (!heldNow && !_prevPointerHeld)
                {
                    _eventDragActive = false;
                    _isDragging = false;
                }
                _prevPointerHeld = heldNow;
                _pointerPressedInCarousel = false;
                _backupDragActive = false;
                return;
            }

            Camera cam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _rootCanvas.worldCamera
                : null;

            bool hasLocal = RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewportRt, screenPos, cam, out Vector2 localPos);
            bool insideCarousel = hasLocal && _viewportRt.rect.Contains(localPos);

            if (!_pointerPressedInCarousel && insideCarousel && Mathf.Abs(scrollDeltaY) > 0.01f)
            {
                HandleWheelDelta(new Vector2(0f, scrollDeltaY));
            }

            bool downThisFrame = heldNow && !_prevPointerHeld;
            _prevPointerHeld = heldNow;

            if (downThisFrame && insideCarousel)
            {
                _pointerPressedInCarousel = true;
                _backupDragActive = false;
                _pointerDownLocalX = localPos.x;
                _lastPointerLocalX = localPos.x;
                _contentAtPressX = _contentRt.anchoredPosition.x;
                _dragStartContentX = _contentAtPressX;
                _dragStartIndex = _selectedIndex;
                _dragVelocityX = 0f;
            }

            if (heldNow && _pointerPressedInCarousel && hasLocal)
            {
                float totalDelta = localPos.x - _pointerDownLocalX;
                if (!_backupDragActive && Mathf.Abs(totalDelta) > 10f)
                {
                    _backupDragActive = true;
                    _isDragging = true;
                    _coastPendingSnap = false;
                    _snapGliding = false;
                    if (_scrollRect != null) _scrollRect.StopMovement();
                }

                if (_backupDragActive)
                {
                    if (_scrollRect != null) _scrollRect.StopMovement();
                    float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
                    float targetRawX = _contentAtPressX + totalDelta;
                    if (targetRawX > halfSpan) targetRawX = halfSpan + (targetRawX - halfSpan) * 0.28f;
                    else if (targetRawX < -halfSpan) targetRawX = -halfSpan + (targetRawX + halfSpan) * 0.28f;

                    _contentRt.anchoredPosition = new Vector2(targetRawX, _contentRt.anchoredPosition.y);

                    float dt = Mathf.Max(Time.unscaledDeltaTime, 0.004f);
                    float instVel = (localPos.x - _lastPointerLocalX) / dt;
                    _dragVelocityX = Mathf.Lerp(_dragVelocityX, instVel, 0.55f);
                    _lastPointerLocalX = localPos.x;

                    SyncLiveNearestDuringMove(targetRawX);
                }
            }
            else if (!heldNow && _pointerPressedInCarousel)
            {
                if (_backupDragActive)
                {
                    _backupDragActive = false;
                    if (_scrollRect != null && Mathf.Abs(_dragVelocityX) > 240f)
                    {
                        _isDragging = false;
                        _coastPendingSnap = true;
                        _lastDragEndTime = Time.unscaledTime;
                        _scrollRect.velocity = new Vector2(Mathf.Clamp(_dragVelocityX, -3400f, 3400f), 0f);
                    }
                    else
                    {
                        FinishCarouselDrag(0f);
                    }
                }
                _pointerPressedInCarousel = false;
            }
        }

        private void CheckKeyboardNavigation()
        {
            if (IsEscapePressedThisFrame())
            {
                if (_isSearching)
                {
                    CancelRollerAndRefund();
                    return;
                }
                if (!_isDragging)
                {
                    HandleBackClicked();
                    return;
                }
            }

            if (_isSearching || _isDragging) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
                    SelectCityIndex(_selectedIndex - 1);
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
                    SelectCityIndex(_selectedIndex + 1);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                SelectCityIndex(_selectedIndex - 1);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                SelectCityIndex(_selectedIndex + 1);
#endif
        }

        private static bool IsEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                return true;
#endif
            return false;
        }

        private void Update()
        {
            if (_contentRt == null) return;

            ProcessDirectPointerBackup();
            CheckKeyboardNavigation();

            float dt = Time.unscaledDeltaTime;

            if (!_isDragging && !_eventDragActive && !_backupDragActive && !_isSearching)
            {
                float velX = _scrollRect != null ? Mathf.Abs(_scrollRect.velocity.x) : 0f;

                if (velX > 220f && !_snapGliding)
                {
                    _coastPendingSnap = true;
                    SyncLiveNearestDuringMove(_contentRt.anchoredPosition.x);
                }
                else
                {
                    if (_scrollRect != null && velX > 0.01f)
                    {
                        _scrollRect.StopMovement();
                    }
                    if (_coastPendingSnap)
                    {
                        _coastPendingSnap = false;
                        float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;
                        int nearest = Mathf.Clamp(Mathf.RoundToInt((halfSpan - _contentRt.anchoredPosition.x) / CardSpacing), 0, s_tiers.Length - 1);
                        if (nearest != _selectedIndex)
                        {
                            PlayClickSound();
                            _selectedIndex = nearest;
                            RefreshCardsState();
                        }
                        _snapGliding = true;
                    }

                    float targetX = GetTargetContentX(_selectedIndex);
                    float curX = _contentRt.anchoredPosition.x;
                    if (_snapGliding || Mathf.Abs(curX - targetX) > 0.5f)
                    {
                        if (Mathf.Abs(curX - targetX) > 0.5f)
                        {
                            float nextX = Mathf.Lerp(curX, targetX, Mathf.Clamp01(dt * 13f));
                            _contentRt.anchoredPosition = new Vector2(nextX, _contentRt.anchoredPosition.y);
                        }
                        else
                        {
                            _contentRt.anchoredPosition = new Vector2(targetX, _contentRt.anchoredPosition.y);
                            _snapGliding = false;
                        }
                    }
                }
            }

            UpdateCarouselVisuals();
        }

        private void UpdateCarouselVisuals()
        {
            if (_contentRt == null || _cardRects.Count == 0) return;
            float curX = _contentRt.anchoredPosition.x;
            float halfSpan = ((s_tiers.Length - 1) * CardSpacing) * 0.5f;

            // Pre-pass: determine the true single closest card index BEFORE toggling crowns/borders
            int closestIdx = Mathf.Clamp(_selectedIndex, 0, _cardRects.Count - 1);
            float closestDist = float.MaxValue;
            for (int i = 0; i < _cardRects.Count; i++)
            {
                float absDist = Mathf.Abs(curX - GetTargetContentX(i));
                if (absDist < closestDist)
                {
                    closestDist = absDist;
                    closestIdx = i;
                }
            }

            for (int i = 0; i < _cardRects.Count; i++)
            {
                float signedDelta = curX - GetTargetContentX(i);
                float absDist = Mathf.Abs(signedDelta);

                float t = Mathf.Clamp01(absDist / CardSpacing);
                float signedNorm = Mathf.Clamp(signedDelta / CardSpacing, -1.5f, 1.5f);
                float scale = Mathf.Lerp(1.07f, 0.80f, t);

                RectTransform crt = _cardRects[i];
                crt.localScale = new Vector3(scale, scale, 1f);
                crt.anchoredPosition = new Vector2(-halfSpan + i * CardSpacing, -t * 20f);
                crt.localRotation = Quaternion.Euler(0f, Mathf.Clamp(-signedNorm * 10f, -12f, 12f), 0f);

                if (_cardGroups[i] != null)
                {
                    _cardGroups[i].alpha = Mathf.Lerp(1f, 0.72f, t);
                }
                if (_cardFrames[i] != null)
                {
                    _cardFrames[i].sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                        i == closestIdx ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.NavyGold);
                }
                if (i < _cardCrowns.Count && _cardCrowns[i] != null)
                {
                    bool showFocusedCrown = (i == closestIdx) && s_tiers[i].ShowCrown;
                    if (_cardCrowns[i].activeSelf != showFocusedCrown)
                        _cardCrowns[i].SetActive(showFocusedCrown);
                }
            }

            if (closestIdx >= 0 && closestIdx < _cardRects.Count &&
                _cardRects[closestIdx].GetSiblingIndex() != _contentRt.childCount - 1)
            {
                _cardRects[closestIdx].SetAsLastSibling();
            }
        }

        private void RefreshCardsState()
        {
            if (_walletTxt != null)
            {
                _walletTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
            }

            var tier = s_tiers[Mathf.Clamp(_selectedIndex, 0, s_tiers.Length - 1)];
            bool affordable = GameModeContext.Coins >= tier.EntryCoins;

            if (_bottomPlayTxt != null)
            {
                if (_isSearching)
                {
                    _bottomPlayTxt.text = "SEARCHING...";
                }
                else if (tier.EntryCoins == 0)
                {
                    _bottomPlayTxt.text = "PLAY CASUAL";
                }
                else if (!affordable)
                {
                    _bottomPlayTxt.text = tier.EntryCoins >= 100000
                        ? "GET COINS • 1 LAKH"
                        : $"GET COINS • {GameModeContext.FormatCompactCoins(tier.EntryCoins)}";
                }
                else
                {
                    _bottomPlayTxt.text = $"PLAY {tier.CityName}";
                }
            }

            if (_bottomPlayBg != null)
            {
                var btnStyle = (!affordable && tier.EntryCoins > 0)
                    ? FliporaPremiumSkin.BtnStyle.Gold
                    : FliporaPremiumSkin.BtnStyle.Emerald;
                _bottomPlayBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(btnStyle);
                _bottomPlayBg.color = Color.white;
                if (_bottomPlayTxt != null)
                {
                    _bottomPlayTxt.color = btnStyle == FliporaPremiumSkin.BtnStyle.Gold
                        ? new Color(0.18f, 0.08f, 0.01f, 1f)
                        : Color.white;
                }
            }
        }

        private static void PlayClickSound()
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (clip != null) AudioManager.Instance?.PlayUI(clip);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string txt, float size, Color col, FontStyles style)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(tmp);
            tmp.text = txt;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
