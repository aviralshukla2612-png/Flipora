#pragma warning disable 0649, 0169
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Navigation;
using Flipora.Core;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Master controller for the Four-Player Classic Gameplay screen in FLIPORA.
    /// Inherits from BaseScreen for seamless integration with ScreenManager and NavigationManager.
    /// </summary>
    public class GameplayScreenView : BaseScreen
    {
        [Header("Header Elements")]
        [SerializeField] internal Button _settingsButton;
        [SerializeField] internal Button _chatButton;
        [SerializeField] internal Button _pauseButton;
        [SerializeField] internal Button _exitButton;
        [SerializeField] internal TextMeshProUGUI _modePillText;

        [Header("Table & Play Area")]
        [SerializeField] internal Image _tableFeltImage;
        [SerializeField] internal Image _goldBumperImage;

        [Header("Seats (Top=Aanya, Left=Kiara, Right=Meera, Bottom=Srajan)")]
        [SerializeField] internal PlayerSeatHUDView[] _playerSeats;

        [Header("Central Play Zone & Timer")]
        [SerializeField] internal CentralPlayZoneView _centralPlayZone;
        [SerializeField] internal TurnTimerView _turnTimer;

        [Header("Player Hand & Actions")]
        [SerializeField] internal PlayerHandView _playerHand;
        [SerializeField] internal GameplayActionDockView _actionDock;

        [Header("Audio Clips")]
        [SerializeField] internal AudioClip _bgmClip;
        [SerializeField] internal AudioClip _sfxShuffle;
        [SerializeField] internal AudioClip _sfxDeal;
        [SerializeField] internal AudioClip _sfxCardPlay;
        [SerializeField] internal AudioClip _sfxCardDraw;
        [SerializeField] internal AudioClip _sfxUnoCall;
        [SerializeField] internal AudioClip _sfxButtonClick;

        [Header("Card Sprites")]
        [SerializeField] internal Sprite _cardBackSprite;

        private CardAnimationManager _animManager;
        private MatchActionFXOverlay _actionFx;
        private Flipora.Gameplay.CardColor _lastTableColor = Flipora.Gameplay.CardColor.Wild;
        private int _lastTickSecond = -1;
        private SettingsPopup _settingsPopup;
        private ChatPopup _chatPopup;
        private ExitMatchPopup _exitPopup;

        private sealed class SeatSpeechSlot
        {
            public GameObject Root;
            public Image Background;
            public TextMeshProUGUI Text;
            public Coroutine FadeCoroutine;
        }

        private readonly Dictionary<int, SeatSpeechSlot> _speechSlots = new Dictionary<int, SeatSpeechSlot>();
        private readonly List<string> _recentChatEntries = new List<string>(3);
        private GameObject _multiChatBannerObj;
        private TextMeshProUGUI _multiChatBannerText;
        private Coroutine _multiChatBannerCoroutine;
        private Coroutine _botOpenerCoroutine;
        private Coroutine _botReplyCoroutine;
        private Flipora.Gameplay.BotChatDirector _botChatDirector;
        private float _lastBotBanterTime = -99f;
        private bool _isSubscribedOnlineChat = false;
        private GameObject _spectateBannerObj;
        private TextMeshProUGUI _spectateBannerText;
        private Button _fastFinishBtn;
        private bool _matchResultRecorded;

        protected override void OnInitialize()
        {
            base.OnInitialize();

#if UNITY_EDITOR
            if (_bgmClip == null) _bgmClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/BGM_CasinoLounge.wav");
            if (_sfxShuffle == null) _sfxShuffle = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_Shuffle.wav");
            if (_sfxDeal == null) _sfxDeal = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardDeal.wav");
            if (_sfxCardPlay == null) _sfxCardPlay = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardPlay.wav");
            if (_sfxCardDraw == null) _sfxCardDraw = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardDraw.wav");
            if (_sfxUnoCall == null) _sfxUnoCall = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_UnoCall.wav");
            if (_sfxButtonClick == null) _sfxButtonClick = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_ButtonClick.wav");
            if (_cardBackSprite == null) _cardBackSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Card_Back_Flipora.png");
#endif

            _animManager = GetComponent<CardAnimationManager>();
            if (_animManager == null) _animManager = gameObject.AddComponent<CardAnimationManager>();
            _animManager.Initialize(transform, _cardBackSprite);

            EnsureActionFX();
            ApplyDynamicArenaTheme();
            if (_sfxCardPlay == null) _sfxCardPlay = _actionFx.FallbackCardPlay;
            if (_sfxCardDraw == null) _sfxCardDraw = _actionFx.FallbackCardDraw;
            if (_sfxButtonClick == null) _sfxButtonClick = _actionFx.FallbackButtonClick;
            if (_sfxUnoCall == null) _sfxUnoCall = _actionFx.FallbackUnoCall;

            // Wire Header Buttons
            if (_settingsButton != null)
                _settingsButton.onClick.AddListener(HandleSettingsClicked);

            if (_chatButton != null)
                _chatButton.onClick.AddListener(HandleChatClicked);

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(HandlePauseClicked);

            if (_exitButton == null)
            {
                Transform exitTrans = transform.Find("Header_HUD/Btn_Exit");
                if (exitTrans != null) _exitButton = exitTrans.GetComponent<Button>();
            }
            if (_exitButton != null)
                _exitButton.onClick.AddListener(HandleExitClicked);

            if (_modePillText == null)
            {
                Transform modeTrans = transform.Find("Header_HUD/ModePill_Center/Txt_Mode");
                if (modeTrans != null) _modePillText = modeTrans.GetComponent<TextMeshProUGUI>();
            }
            if (_modePillText != null)
                _modePillText.text = GameModeContext.ModeDisplayName;

            // Wire Hand Selection & Direct Play
            if (_playerHand != null)
            {
                _playerHand.OnCardSelected += HandleCardSelected;
                _playerHand.OnCardPlayRequested += (card) => HandlePlayClicked();
            }

            // Wire Action Dock
            if (_actionDock != null)
            {
                _actionDock.OnDrawClicked += HandleDrawClicked;
                _actionDock.OnUnoClicked += HandleUnoClicked;
                _actionDock.OnPlayClicked += HandlePlayClicked;
            }

            // Wire Central Play Zone (clicking Discard Pile plays selected card)
            if (_centralPlayZone != null)
            {
                _centralPlayZone.OnDrawPileClicked += HandleDrawClicked;
                _centralPlayZone.OnDiscardPileClicked += HandlePlayClicked;
            }

            // Bind to GameManager
            BindToGameManager();
        }

        private float _feedbackTimeRemaining = 0f;
        private string _feedbackMessage = null;
        private bool _isBoundToGameManager = false;
        private bool _hasStarted = false;
        private bool _isDealing = false;

        // Dynamic Top Rival Strip for >4 player matches (6P, 8P, 12P, 15P+)
        private RectTransform _multiRivalRoot;
        private readonly Dictionary<int, MultiRivalChip> _multiRivalChips = new Dictionary<int, MultiRivalChip>();

        private sealed class MultiRivalChip
        {
            public RectTransform Root;
            public Image Bg;
            public Outline Rim;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI CountText;
        }

        private void EnsureActionFX()
        {
            if (_actionFx == null)
            {
                _actionFx = GetComponent<MatchActionFXOverlay>();
                if (_actionFx == null) _actionFx = gameObject.AddComponent<MatchActionFXOverlay>();
                _actionFx.Initialize(transform);
            }
        }

        private void ApplyDynamicArenaTheme()
        {
            TableThemeType resolvedTheme = GameModeContext.ResolveEffectiveTableTheme();
            Color arrowCol = new Color(0.98f, 0.82f, 0.30f, 1f);

            switch (resolvedTheme)
            {
                case TableThemeType.EmeraldClassic:
                    arrowCol = new Color(1.00f, 0.80f, 0.24f, 1f);
                    break;

                case TableThemeType.WinterSapphire:
                    arrowCol = new Color(0.06f, 0.38f, 0.88f, 1f);
                    break;

                case TableThemeType.VegasGold:
                    arrowCol = new Color(1.00f, 0.84f, 0.24f, 1f);
                    break;

                case TableThemeType.MonteCarloVelvet:
                    arrowCol = new Color(0.45f, 0.88f, 1.00f, 1f);
                    break;

                case TableThemeType.CrimsonRoyal:
                    arrowCol = new Color(1.00f, 0.78f, 0.26f, 1f);
                    break;
            }

            Transform bgTr = transform.Find("Background_DeepNavy");
            Image fullBgImg = bgTr != null ? bgTr.GetComponent<Image>() : null;
            if (fullBgImg != null)
            {
                string arenaBgPath = GameModeContext.GetArenaBackdropResourcePath(resolvedTheme);
                Sprite fullArenaSp = LoadArenaSpriteSafe(arenaBgPath) ?? FliporaPremiumSkin.GetPageBackdropSprite();
                fullBgImg.sprite = fullArenaSp;
                fullBgImg.type = Image.Type.Simple;
                fullBgImg.preserveAspect = false;
                fullBgImg.color = Color.white;
            }

            // Ensure validation placeholder Table_ArenaGraphic never renders a dark rectangle cutout around the oval
            Transform legacyArenaTr = transform.Find("Table_Container/Table_ArenaGraphic");
            if (legacyArenaTr != null && legacyArenaTr.Find("Felt_Mask") == null)
            {
                Image legacyImg = legacyArenaTr.GetComponent<Image>();
                if (legacyImg != null)
                {
                    legacyImg.color = Color.clear;
                    legacyImg.enabled = false;
                }
            }

            Transform ovalTr = transform.Find("Table_Container/Table_ArenaGraphic/Felt_Mask/Felt_Artwork") != null
                ? transform.Find("Table_Container/Table_ArenaGraphic")
                : transform.Find("Table_Container/Oval_Table_Composite");
            if (ovalTr is RectTransform ovalRt)
            {
                FliporaLandscapeKit.UpdateOvalTableTheme(ovalRt, resolvedTheme, showTableOverlay: false);
            }

            _centralPlayZone?.SetThemeArrowColor(arrowCol);
        }

        private static Sprite LoadArenaSpriteSafe(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null) return sp;
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            return null;
        }

        private void OnEnable()
        {
            BindToGameManager();
            GameModeContext.OnTableThemeChanged -= ApplyDynamicArenaTheme;
            GameModeContext.OnTableThemeChanged += ApplyDynamicArenaTheme;
            SettingsPopup.OnTableThemeChanged -= ApplyDynamicArenaTheme;
            SettingsPopup.OnTableThemeChanged += ApplyDynamicArenaTheme;
            ApplyDynamicArenaTheme();
        }

        private void OnDestroy()
        {
            GameModeContext.OnTableThemeChanged -= ApplyDynamicArenaTheme;
            SettingsPopup.OnTableThemeChanged -= ApplyDynamicArenaTheme;
            StopAllChatCoroutines();
            if (_isSubscribedOnlineChat && Flipora.Network.FliporaOnlineClient.Instance != null)
            {
                Flipora.Network.FliporaOnlineClient.Instance.OnChatReceived -= HandleOnlineChatReceived;
                _isSubscribedOnlineChat = false;
            }
            _actionFx?.CancelAllFX();
            if (_isBoundToGameManager)
            {
                var gm = Flipora.Gameplay.GameManager.Instance;
                if (gm == null) gm = UnityEngine.Object.FindFirstObjectByType<Flipora.Gameplay.GameManager>();
                if (gm != null)
                {
                    gm.OnMatchStarted -= HandleMatchStarted;
                    gm.OnTurnStarted -= HandleTurnStarted;
                    gm.OnCardPlayed -= HandleCardPlayed;
                    gm.OnCardsDrawn -= HandleCardsDrawn;
                    gm.OnActiveColorChanged -= HandleActiveColorChanged;
                    gm.OnUnoDeclared -= HandleUnoDeclared;
                    gm.OnUnoChallenged -= HandleUnoChallenged;
                    gm.OnIllegalMoveAttempted -= HandleIllegalMoveAttempted;
                    gm.OnPlayerFinishedRank -= HandlePlayerFinishedRank;
                    gm.OnMatchEnded -= HandleMatchEnded;
                    gm.DeferTurnStartForDealing = false;
                }
                _isBoundToGameManager = false;
            }
        }

        private void Start()
        {
            _hasStarted = true;
            BindToGameManager();
            if (_bgmClip != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlayMusic(_bgmClip, loop: true);
            }

            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) gm = UnityEngine.Object.FindFirstObjectByType<Flipora.Gameplay.GameManager>();

            if (gm != null)
            {
                if (gm.CurrentPhase == Flipora.Gameplay.GamePhase.NotStarted)
                {
                    gm.StartNewMatch(autoStartTurn: false);
                }
                else if (gm.CurrentPhase != Flipora.Gameplay.GamePhase.Dealing && !_isDealing)
                {
                    RefreshAllUI();
                }
            }
        }

        protected override void OnShow(object args)
        {
            base.OnShow(args);
            BindToGameManager();
            if (_bgmClip != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlayMusic(_bgmClip, loop: true);
            }

            // Defer initial StartNewMatch() until Start() so Awake() ordering cannot race with PlayerHandView.Awake()
            if (!_hasStarted) return;

            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) gm = UnityEngine.Object.FindFirstObjectByType<Flipora.Gameplay.GameManager>();

            if (gm != null)
            {
                if (gm.CurrentPhase == Flipora.Gameplay.GamePhase.NotStarted)
                {
                    gm.StartNewMatch(autoStartTurn: false);
                }
                else if (gm.CurrentPhase != Flipora.Gameplay.GamePhase.Dealing && !_isDealing)
                {
                    RefreshAllUI();
                }
            }
        }

        private void Update()
        {
            var gm = Flipora.Gameplay.GameManager.Instance;
            float totalDuration = (gm != null && gm.RuleConfig != null && gm.RuleConfig.TurnDurationSeconds > 0f)
                ? gm.RuleConfig.TurnDurationSeconds
                : 15f;

            bool isTurnTimerActive = !_isDealing
                && gm != null
                && gm.CurrentPhase == Flipora.Gameplay.GamePhase.TurnActive
                && gm.IsTimerRunning
                && gm.CurrentPlayer != null;

            // Unconditionally drive active seat ring drain even while feedback text is displayed
            if (isTurnTimerActive && _playerSeats != null)
            {
                int activeUISeat = gm.GetUISeatIndex(gm.CurrentPlayer.SeatIndex);
                float normalizedRemaining = Mathf.Clamp01(gm.RemainingTurnTime / totalDuration);
                for (int i = 0; i < _playerSeats.Length; i++)
                {
                    if (_playerSeats[i] == null || !_playerSeats[i].gameObject.activeSelf) continue;
                    if (i == activeUISeat)
                    {
                        _playerSeats[i].SetTurnTimerProgress(normalizedRemaining);
                    }
                    else if (_playerSeats[i]._activeTurnGlow != null && _playerSeats[i]._activeTurnGlow.gameObject.activeSelf)
                    {
                        _playerSeats[i].SetTurnActive(false);
                    }
                }
            }

            if (isTurnTimerActive && gm.CurrentPlayer.IsHuman && gm.RemainingTurnTime > 0f && gm.RemainingTurnTime <= 5.05f)
            {
                int secLeft = Mathf.CeilToInt(gm.RemainingTurnTime);
                if (secLeft >= 1 && secLeft <= 5 && secLeft != _lastTickSecond)
                {
                    _lastTickSecond = secLeft;
                    _actionFx?.PlayTurnTimerTick(secLeft);
                }
            }
            else
            {
                _lastTickSecond = -1;
            }

            if (_feedbackTimeRemaining > 0f)
            {
                _feedbackTimeRemaining -= Time.deltaTime;
                if (_turnTimer != null)
                {
                    float remainingForRing = isTurnTimerActive ? gm.RemainingTurnTime : -1f;
                    _turnTimer.SetFeedback(_feedbackMessage, remainingForRing, totalDuration);
                }
                return;
            }

            if (isTurnTimerActive && _turnTimer != null)
            {
                _turnTimer.SetTurn(gm.CurrentPlayer.Name, gm.RemainingTurnTime, gm.CurrentPlayer.IsHuman, totalDuration);
            }
        }

        private void BindToGameManager()
        {
            if (_isBoundToGameManager) return;
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) gm = UnityEngine.Object.FindFirstObjectByType<Flipora.Gameplay.GameManager>();
            if (gm == null) return;

            _isBoundToGameManager = true;
            gm.DeferTurnStartForDealing = true;
            gm.OnMatchStarted += HandleMatchStarted;
            gm.OnTurnStarted += HandleTurnStarted;
            gm.OnCardPlayed += HandleCardPlayed;
            gm.OnCardsDrawn += HandleCardsDrawn;
            gm.OnActiveColorChanged += HandleActiveColorChanged;
            gm.OnUnoDeclared += HandleUnoDeclared;
            gm.OnUnoChallenged += HandleUnoChallenged;
            gm.OnIllegalMoveAttempted += HandleIllegalMoveAttempted;
            gm.OnPlayerFinishedRank += HandlePlayerFinishedRank;
            gm.OnMatchEnded += HandleMatchEnded;

            if (!_isSubscribedOnlineChat && Flipora.Network.FliporaOnlineClient.Instance != null)
            {
                Flipora.Network.FliporaOnlineClient.Instance.OnChatReceived += HandleOnlineChatReceived;
                _isSubscribedOnlineChat = true;
            }
        }

        private void HandleUnoChallenged(Flipora.Gameplay.UnoChallengeResult res)
        {
            Debug.Log($"[GameplayScreenView] UNO Challenge: {res.Message}");
            _feedbackMessage = res.Message;
            _feedbackTimeRemaining = 2.5f;
            RefreshAllUI();
        }

        private void HandleIllegalMoveAttempted(string reason)
        {
            Debug.LogWarning($"[GameplayScreenView] Illegal move attempt: {reason}");
            var gm = Flipora.Gameplay.GameManager.Instance;
            string top = gm != null && gm.TopDiscard != null ? $"{gm.TopDiscard.GetDisplayValue()} ({gm.ActiveColor})" : "table";
            _feedbackMessage = $"{reason.ToUpper()} • Match {top}";
            _feedbackTimeRemaining = 2.0f;
        }

        private void HandleMatchStarted()
        {
            EnsureActionFX();
            _actionFx?.CancelAllFX();
            _animManager?.CancelAllAnimations();
            StopAllChatCoroutines();
            HideAllSpeechBubbles();
            _recentChatEntries.Clear();
            _chatPopup?.SetHistoryLines(_recentChatEntries);
            _isDealing = true;
            _matchResultRecorded = false;
            _lastTickSecond = -1;
            _feedbackTimeRemaining = 0f;
            _feedbackMessage = null;
            if (_wildColorPickerObj != null) _wildColorPickerObj.SetActive(false);
            if (_spectateBannerObj != null) _spectateBannerObj.SetActive(false);

            ApplyDynamicArenaTheme();

            var gm = Flipora.Gameplay.GameManager.Instance;
            int cardsPerSeat = (gm != null && gm.RuleConfig != null) ? gm.RuleConfig.StartingHandSize : 7;
            _lastTableColor = gm != null ? gm.ActiveColor : Flipora.Gameplay.CardColor.Wild;

            // 1. Prepare hand with 0 active cards
            if (_playerHand != null)
            {
                _playerHand.PrepareForDeal(cardsPerSeat);
            }

            if (_modePillText != null)
            {
                int pot = GameModeContext.GetWinCoinPrize();
                string arena = string.IsNullOrEmpty(GameModeContext.ModeDisplayName)
                    ? "CLASSIC 4P"
                    : GameModeContext.ModeDisplayName.ToUpperInvariant();
                _modePillText.text = pot > 0
                    ? $"{arena} • PRIZE\n<color=#FFE048>{GameModeContext.FormatIndianCoins(pot)}</color>"
                    : arena;
            }

            Transform coinsTr = transform.Find("Header_HUD/Coins_Counter/Txt_Coins");
            if (coinsTr != null)
            {
                var coinsTmp = coinsTr.GetComponent<TextMeshProUGUI>();
                if (coinsTmp != null) coinsTmp.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
            }

            // 2. Configure active seats dynamically (2P uses Top+Bottom; 4P uses all 4; 5+ uses Bottom Human + Dynamic Multi-Rival Strip)
            bool isTwoPlayer = gm != null && gm.Players.Count == 2;
            bool isMultiPlayerTable = gm != null && gm.Players.Count > 4;
            if (_playerSeats != null)
            {
                for (int uiIdx = 0; uiIdx < _playerSeats.Length; uiIdx++)
                {
                    if (_playerSeats[uiIdx] == null) continue;
                    bool shouldShow = isMultiPlayerTable
                        ? (uiIdx == 3)
                        : (!isTwoPlayer || uiIdx == 0 || uiIdx == 3);
                    _playerSeats[uiIdx].gameObject.SetActive(shouldShow);
                    if (shouldShow)
                    {
                        _playerSeats[uiIdx].SetTurnActive(false);
                    }
                }

                if (gm != null)
                {
                    string coinLabel = $"{GameModeContext.Coins:N0} Coins";
                    for (int pIdx = 0; pIdx < gm.Players.Count; pIdx++)
                    {
                        int uiIdx = gm.GetUISeatIndex(pIdx);
                        if (uiIdx >= 0 && uiIdx < _playerSeats.Length && _playerSeats[uiIdx] != null)
                        {
                            var p = gm.Players[pIdx];
                            _playerSeats[uiIdx].SetPlayer(p.Name, 0, p.IsHuman ? coinLabel : null, p.IsHuman);
                            _playerSeats[uiIdx].SetFinishedRank(0, p.IsHuman);
                            Sprite av = p.AvatarIndex >= 0
                                ? GameModeContext.LoadAvatarByIndexOrName(p.AvatarIndex, p.Name)
                                : GameModeContext.LoadAvatarForPlayer(p.Name, pIdx + 1);
                            _playerSeats[uiIdx].SetAvatar(av);
                            bool isAlly = !p.IsHuman && GameModeContext.IsTeamHumanAlly(p);
                            _playerSeats[uiIdx].SetTeamAllyBadge(isAlly);
                        }
                    }
                }
            }
            RebuildMultiRivalStrip(gm, isDealingStart: true);

            // 3. Clear action dock so controls are inactive during dealing
            if (_actionDock != null)
            {
                _actionDock.SetDrawButtonState(false, false);
                _actionDock.SetPlayButtonState(false, null, null, gm != null ? gm.ActiveColor : Flipora.Gameplay.CardColor.Red);
                _actionDock.SetUnoButtonState(GameplayActionDockView.UnoButtonMode.Inactive);
            }

            // 4. Update top discard card & active color so no stale card from a previous match remains
            if (_centralPlayZone != null && gm != null && gm.TopDiscard != null)
            {
                Color topCol = ColorFromCardColor(gm.TopDiscard.Color);
                _centralPlayZone.SetDiscardCard(gm.TopDiscard.GetDisplayValue(), topCol);
                _centralPlayZone.SetActiveColor(gm.ActiveColor.ToString(), ColorFromCardColor(gm.ActiveColor));
                if (gm.Turns != null)
                {
                    _centralPlayZone.SetDirection(gm.Turns.IsClockwise);
                }
            }

            void BeginDealSequence()
            {
                if (_turnTimer != null)
                {
                    float totalDuration = (gm != null && gm.RuleConfig != null && gm.RuleConfig.TurnDurationSeconds > 0f)
                        ? gm.RuleConfig.TurnDurationSeconds
                        : 15f;
                    _turnTimer.SetFeedback("DEALING...", 0f, totalDuration);
                }

                if (_sfxShuffle != null)
                {
                    Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxShuffle);
                }

                if (_animManager != null && _centralPlayZone != null && _playerSeats != null && _playerSeats.Length > 0 && gm != null && gm.Players.Count > 0)
                {
                    Vector3 deckPos = _centralPlayZone._drawPileButton != null ? _centralPlayZone._drawPileButton.transform.position : transform.position;
                    int pCount = gm.Players.Count;
                    Vector3[] seatPositions = new Vector3[pCount];
                    for (int pIdx = 0; pIdx < pCount; pIdx++)
                    {
                        seatPositions[pIdx] = GetSeatWorldPosition(pIdx);
                    }

                    // Deal cards sequentially to all participating seats
                    _animManager.PlayDealAnimation(deckPos, seatPositions,
                        onCardArrived: (pIdx, cardIdx) =>
                        {
                            if (gm == null || gm.CurrentPhase != Flipora.Gameplay.GamePhase.Dealing) return;
                            if (pIdx < 0 || pIdx >= gm.Players.Count) return;

                            if (_sfxDeal != null)
                            {
                                Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxDeal);
                            }

                            var p = gm.Players[pIdx];
                            int uiIdx = gm.GetUISeatIndex(pIdx);
                            int currentCount = cardIdx + 1;
                            if (_playerSeats != null && uiIdx >= 0 && uiIdx < _playerSeats.Length && _playerSeats[uiIdx] != null)
                            {
                                _playerSeats[uiIdx].SetCardCount(currentCount, p.IsHuman);
                            }
                            if (_multiRivalChips.TryGetValue(pIdx, out MultiRivalChip chip) && chip.CountText != null)
                            {
                                chip.CountText.text = currentCount.ToString();
                            }

                            if (p.IsHuman && _playerHand != null && cardIdx < p.Hand.Count)
                            {
                                _playerHand.RevealDealtCard(cardIdx, p.Hand[cardIdx]);
                            }
                        },
                        onComplete: () =>
                        {
                            _isDealing = false;
                            if (_sfxDeal != null)
                            {
                                Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxDeal);
                            }
                            gm?.CompleteDealingPhase();
                            RefreshAllUI();
                            ScheduleOfflineBotOpener();
                        },
                        cardsPerSeat: cardsPerSeat
                    );
                }
                else
                {
                    if (_sfxDeal != null)
                    {
                        Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxDeal);
                    }
                    _isDealing = false;
                    gm?.CompleteDealingPhase();
                    RefreshAllUI();
                    ScheduleOfflineBotOpener();
                }
            }

            if (_actionFx != null && gm != null && gm.Players.Count > 0)
            {
                if (_turnTimer != null)
                {
                    float totalDuration = (gm.RuleConfig != null && gm.RuleConfig.TurnDurationSeconds > 0f)
                        ? gm.RuleConfig.TurnDurationSeconds
                        : 15f;
                    _turnTimer.SetFeedback("VERSUS...", 0f, totalDuration);
                }
                _actionFx.PlayPreMatchVSIntro(gm.Players, BeginDealSequence);
            }
            else
            {
                BeginDealSequence();
            }
        }

        private void HandleTurnStarted(Flipora.Gameplay.PlayerData player, float turnDuration)
        {
            _lastTickSecond = -1;
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (_isDealing || (gm != null && gm.CurrentPhase == Flipora.Gameplay.GamePhase.Dealing)) return;

            if (_playerSeats != null && gm != null && player != null)
            {
                int activeUISeat = gm.GetUISeatIndex(player.SeatIndex);
                for (int i = 0; i < _playerSeats.Length; i++)
                {
                    if (_playerSeats[i] != null && _playerSeats[i].gameObject.activeSelf)
                    {
                        _playerSeats[i].SetTurnActive(i == activeUISeat);
                    }
                }
            }
            UpdateMultiRivalStripStates(gm);

            if (_turnTimer != null && player != null)
            {
                float totalDuration = (gm != null && gm.RuleConfig != null && gm.RuleConfig.TurnDurationSeconds > 0f)
                    ? gm.RuleConfig.TurnDurationSeconds
                    : 15f;
                _turnTimer.SetTurn(player.Name, turnDuration, player.IsHuman, totalDuration);
            }

            if (gm != null && _playerHand != null)
            {
                bool isHumanActiveTurn = player != null && player.IsHuman && !player.IsFinished;
                _playerHand.UpdatePlayableHighlights(gm.TopDiscard, gm.ActiveColor, isHumanActiveTurn);
            }

            UpdatePlayDockState();
        }

        private void HandleCardPlayed(Flipora.Gameplay.PlayerData player, Flipora.Gameplay.CardData card, Flipora.Gameplay.CardColor newColor)
        {
            if (_sfxCardPlay != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxCardPlay);
            }

            EnsureActionFX();
            var gm = Flipora.Gameplay.GameManager.Instance;
            Vector3? affectedSeatPos = null;
            if (gm != null && gm.Turns != null && gm.Players.Count > 0)
            {
                int count = gm.Players.Count;
                int step = gm.Turns.IsClockwise ? 1 : -1;
                int affectedPIdx = ((player.SeatIndex + step) % count + count) % count;
                for (int s = 1; s < count; s++)
                {
                    int candidate = ((player.SeatIndex + step * s) % count + count) % count;
                    if (gm.Players[candidate] != null && !gm.Players[candidate].IsFinished)
                    {
                        affectedPIdx = candidate;
                        break;
                    }
                }
                int affectedUiIdx = gm.GetUISeatIndex(affectedPIdx);
                if (_playerSeats != null && affectedUiIdx >= 0 && affectedUiIdx < _playerSeats.Length && _playerSeats[affectedUiIdx] != null)
                {
                    affectedSeatPos = _playerSeats[affectedUiIdx].transform.position;
                }
                else if (gm.Players[affectedPIdx].IsHuman && _playerHand != null)
                {
                    affectedSeatPos = _playerHand.transform.position;
                }
            }

            Flipora.Gameplay.CardColor prevColor = _lastTableColor;
            _lastTableColor = newColor;
            _actionFx?.PlayCardActionFX(
                player,
                card,
                newColor,
                prevColor,
                _centralPlayZone != null ? _centralPlayZone.transform : transform,
                _centralPlayZone != null ? _centralPlayZone.transform as RectTransform : null,
                affectedSeatPos,
                gm?.Turns?.IsClockwise ?? true,
                _centralPlayZone != null ? _centralPlayZone.ThemeArrowColor : (Color?)null);

            if (!player.IsHuman)
            {
                string desc = card.Color == Flipora.Gameplay.CardColor.Wild
                    ? $"{player.Name} played {card.GetDisplayValue()} ({newColor})"
                    : $"{player.Name} played {card.Color} {card.GetDisplayValue()}";
                _feedbackMessage = desc;
                _feedbackTimeRemaining = 1.2f;

                if (gm != null && !gm.IsOnlineMatch &&
                    (card.Type == Flipora.Gameplay.CardType.DrawTwo ||
                     card.Type == Flipora.Gameplay.CardType.WildDrawFour ||
                     card.Type == Flipora.Gameplay.CardType.Skip))
                {
                    TryTriggerOfflineBotEventBanter(player.SeatIndex, "bot_attacked_human", desc, 0.35f);
                }
            }
            else if (gm != null && !gm.IsOnlineMatch &&
                     (card.Type == Flipora.Gameplay.CardType.DrawTwo ||
                      card.Type == Flipora.Gameplay.CardType.WildDrawFour ||
                      card.Type == Flipora.Gameplay.CardType.Skip ||
                      (card.Type == Flipora.Gameplay.CardType.Reverse && gm.Players.Count == 2)))
            {
                int targetSeat = PickRandomBotPlayerIndex(gm);
                string desc = $"{player.Name} played {card.GetDisplayValue()}";
                if (targetSeat >= 0) TryTriggerOfflineBotEventBanter(targetSeat, "human_attacked_bot", desc, 0.40f);
            }

            if (_animManager != null && _centralPlayZone != null)
            {
                Vector3 startPos = player.IsHuman
                    ? (_playerHand != null ? _playerHand.transform.position : transform.position)
                    : GetSeatWorldPosition(player.SeatIndex);
                Vector3 discardPos = _centralPlayZone._discardCardFace != null ? _centralPlayZone._discardCardFace.transform.position : transform.position;

                _animManager.PlayCardAnimation(startPos, discardPos, () => RefreshAllUI());
            }
            else
            {
                RefreshAllUI();
            }
        }

        private void HandleCardsDrawn(Flipora.Gameplay.PlayerData player, int count)
        {
            if (_sfxCardDraw != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxCardDraw);
            }

            string desc = player.IsHuman
                ? $"You drew {count} card{(count > 1 ? "s" : "")}"
                : $"{player.Name} drew {count} card{(count > 1 ? "s" : "")}";
            _feedbackMessage = desc;
            _feedbackTimeRemaining = 1.2f;

            if (_animManager != null && _centralPlayZone != null)
            {
                Vector3 deckPos = _centralPlayZone._drawPileButton != null ? _centralPlayZone._drawPileButton.transform.position : transform.position;
                Vector3 targetPos = player.IsHuman
                    ? (_playerHand != null ? _playerHand.transform.position : transform.position)
                    : GetSeatWorldPosition(player.SeatIndex);

                _animManager.PlayDrawAnimation(deckPos, targetPos, () => RefreshAllUI());
            }
            else
            {
                RefreshAllUI();
            }
        }

        private void HandleActiveColorChanged(Flipora.Gameplay.CardColor color)
        {
            if (_centralPlayZone != null)
            {
                Color cVal = ColorFromCardColor(color);
                _centralPlayZone.SetActiveColor(color.ToString(), cVal);
            }
        }

        private void HandleUnoDeclared(Flipora.Gameplay.PlayerData player)
        {
            Debug.Log($"[GameplayScreenView] {player.Name} shouted FLIP!");
            _feedbackMessage = $"{player.Name.ToUpper()} CALLED FLIP!";
            _feedbackTimeRemaining = 2.0f;

            EnsureActionFX();
            Vector3 callerPos = player.IsHuman && _playerHand != null
                ? _playerHand.transform.position
                : GetSeatWorldPosition(player.SeatIndex);
            _actionFx?.PlayUnoCalloutFX(callerPos, player.Name);

            var gmUno = Flipora.Gameplay.GameManager.Instance;
            if (gmUno != null && !gmUno.IsOnlineMatch)
            {
                int speaker = player.IsHuman ? PickRandomBotPlayerIndex(gmUno) : player.SeatIndex;
                if (speaker >= 0) TryTriggerOfflineBotEventBanter(speaker, "uno", $"{player.Name} has 1 card left!", 0.45f);
            }

            RefreshAllUI();
        }

        private void HandlePlayerFinishedRank(Flipora.Gameplay.PlayerData player, int rank)
        {
            if (player == null) return;
            if (_sfxUnoCall != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlaySFX(_sfxUnoCall);
            }

            _feedbackMessage = player.IsHuman
                ? $"YOU FINISHED #{rank}! MATCH CONTINUES..."
                : $"{player.Name.ToUpper()} FINISHED #{rank}! KEEP PLAYING!";
            _feedbackTimeRemaining = 2.5f;

            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm != null && !gm.IsOnlineMatch && gm.ActivePlayerCount > 1)
            {
                int speaker = player.IsHuman ? PickRandomBotPlayerIndex(gm) : player.SeatIndex;
                if (speaker >= 0)
                {
                    TryTriggerOfflineBotEventBanter(speaker, "uno", $"{player.Name} finished #{rank}, {gm.ActivePlayerCount} players still playing!", 0.45f);
                }
            }

            RefreshAllUI();
        }

        private void HandleMatchEnded(Flipora.Gameplay.PlayerData winner)
        {
            Debug.Log($"[GameplayScreenView] Match ended! Winner: {winner.Name}");
            StopAllChatCoroutines();
            if (_spectateBannerObj != null) _spectateBannerObj.SetActive(false);
            bool humanWon = GameModeContext.IsTeamHumanAlly(winner);
            if (!_matchResultRecorded)
            {
                _matchResultRecorded = true;
                var gm = Flipora.Gameplay.GameManager.Instance;
                int humanRank = humanWon ? 1 : 2;
                int totalPlayers = 4;
                if (gm != null)
                {
                    var standings = gm.GetRankedStandings();
                    totalPlayers = Mathf.Max(2, standings.Count);
                    for (int i = 0; i < standings.Count; i++)
                    {
                        if (standings[i] != null && standings[i].IsHuman)
                        {
                            humanRank = standings[i].IsFinished ? standings[i].FinishRank : (i + 1);
                            break;
                        }
                    }
                }
                GameModeContext.RecordMatchResult(humanWon, humanRank, totalPlayers);
            }
            _actionFx?.PlayMatchOutcomeAudio(humanWon);

            if (_playerSeats != null)
            {
                for (int i = 0; i < _playerSeats.Length; i++)
                {
                    if (_playerSeats[i] != null)
                    {
                        _playerSeats[i].SetTurnActive(false);
                    }
                }
            }
            EnsureMatchResultsPopup();
            PopupManager.Instance?.OpenPopup(PopupIds.MatchResults, winner);
        }

        private void EnsureMatchResultsPopup()
        {
            if (PopupManager.Instance == null) return;
            var field = typeof(PopupManager).GetField("_popupRegistry", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var registry = field?.GetValue(PopupManager.Instance) as System.Collections.Generic.Dictionary<string, BasePopup>;
            if (registry == null || !registry.ContainsKey(PopupIds.MatchResults))
            {
                var newPopup = MatchResultsPopup.CreateDynamic(PopupManager.Instance.PopupRoot);
                PopupManager.Instance.RegisterPopup(newPopup);
            }
        }

        public void RefreshAllUI()
        {
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (_isDealing || gm == null || gm.CurrentPhase == Flipora.Gameplay.GamePhase.Dealing) return;

            // 1. Refresh Discard Pile & Active Color
            if (_centralPlayZone != null && gm.TopDiscard != null)
            {
                Color topCol = ColorFromCardColor(gm.TopDiscard.Color);
                _centralPlayZone.SetDiscardCard(gm.TopDiscard.GetDisplayValue(), topCol);

                Color activeCol = ColorFromCardColor(gm.ActiveColor);
                _centralPlayZone.SetActiveColor(gm.ActiveColor.ToString(), activeCol);

                if (gm.Turns != null)
                {
                    _centralPlayZone.SetDirection(gm.Turns.IsClockwise);
                }
            }

            if (_modePillText != null)
            {
                int pot = GameModeContext.GetWinCoinPrize();
                string arena = string.IsNullOrEmpty(GameModeContext.ModeDisplayName)
                    ? "CLASSIC 4P"
                    : GameModeContext.ModeDisplayName.ToUpperInvariant();
                _modePillText.text = pot > 0
                    ? $"{arena} • PRIZE\n<color=#FFE048>{GameModeContext.FormatIndianCoins(pot)}</color>"
                    : arena;
            }

            Transform coinsTr = transform.Find("Header_HUD/Coins_Counter/Txt_Coins");
            if (coinsTr != null)
            {
                var coinsTmp = coinsTr.GetComponent<TextMeshProUGUI>();
                if (coinsTmp != null) coinsTmp.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
            }

            // 2. Refresh Player Seats dynamically for 2P, 4P, or 5+ multi-player strip
            bool isTwoPlayer = gm.Players.Count == 2;
            bool isMultiPlayerTable = gm.Players.Count > 4;
            string coinLabel = $"{GameModeContext.Coins:N0} Coins";
            if (_playerSeats != null)
            {
                for (int uiIdx = 0; uiIdx < _playerSeats.Length; uiIdx++)
                {
                    if (_playerSeats[uiIdx] == null) continue;
                    bool shouldShow = isMultiPlayerTable
                        ? (uiIdx == 3)
                        : (!isTwoPlayer || uiIdx == 0 || uiIdx == 3);
                    _playerSeats[uiIdx].gameObject.SetActive(shouldShow);
                }

                for (int pIdx = 0; pIdx < gm.Players.Count; pIdx++)
                {
                    int uiIdx = gm.GetUISeatIndex(pIdx);
                    if (uiIdx >= 0 && uiIdx < _playerSeats.Length && _playerSeats[uiIdx] != null)
                    {
                        var p = gm.Players[pIdx];
                        _playerSeats[uiIdx].SetPlayer(p.Name, p.CardCount, p.IsHuman ? coinLabel : null, p.IsHuman);
                        Sprite av = p.AvatarIndex >= 0
                            ? GameModeContext.LoadAvatarByIndexOrName(p.AvatarIndex, p.Name)
                            : GameModeContext.LoadAvatarForPlayer(p.Name, pIdx + 1);
                        _playerSeats[uiIdx].SetAvatar(av);
                        _playerSeats[uiIdx].SetFinishedRank(p.FinishRank, p.IsHuman);
                    }
                }
            }
            UpdateMultiRivalStripStates(gm);

            var human = gm.LocalHumanPlayer;
            int humanIdx = gm.LocalHumanSeatIndex;
            bool humanFinished = human != null && human.IsFinished;

            // 3. Refresh Local Player Hand
            if (_playerHand != null && human != null)
            {
                _playerHand.PopulateCards(human.Hand);
                bool isMyTurn = !humanFinished && gm.CurrentPlayer != null && gm.CurrentPlayer.IsHuman && !gm.CurrentPlayer.IsFinished;
                _playerHand.UpdatePlayableHighlights(gm.TopDiscard, gm.ActiveColor, isMyTurn);
            }

            // 4. Update Action Dock (Draw, Uno, Play)
            if (_actionDock != null && human != null)
            {
                bool isHumanTurn = !humanFinished && gm.CurrentPlayer != null && gm.CurrentPlayer.IsHuman && !gm.CurrentPlayer.IsFinished;
                _actionDock.SetDrawButtonState(isHumanTurn, gm.HasDrawnThisTurn);

                int oppIdx = (!humanFinished && gm.UnoManager != null)
                    ? gm.UnoManager.FindFirstChallengeableOpponent(gm.Players, humanIdx, Time.time)
                    : -1;
                if (oppIdx >= 0)
                {
                    _actionDock.SetUnoButtonState(GameplayActionDockView.UnoButtonMode.Challenge, gm.Players[oppIdx].Name);
                }
                else if (!humanFinished && human.CardCount == 1 && !human.UnoDeclared)
                {
                    // Human has 1 card and needs to call UNO before an opponent challenges
                    _actionDock.SetUnoButtonState(GameplayActionDockView.UnoButtonMode.Declare, null, false);
                }
                else if (!humanFinished && human.CardCount == 2 && isHumanTurn)
                {
                    _actionDock.SetUnoButtonState(GameplayActionDockView.UnoButtonMode.Declare, null, gm.LocalPlayerUnoDeclaredThisTurn);
                }
                else
                {
                    _actionDock.SetUnoButtonState(GameplayActionDockView.UnoButtonMode.Inactive);
                }
            }

            UpdateSpectateBanner(gm, human);
            UpdatePlayDockState();
        }

        private Color ColorFromCardColor(Flipora.Gameplay.CardColor color)
        {
            return color switch
            {
                Flipora.Gameplay.CardColor.Red => new Color(0.85f, 0.24f, 0.28f),
                Flipora.Gameplay.CardColor.Yellow => new Color(0.90f, 0.73f, 0.17f),
                Flipora.Gameplay.CardColor.Green => new Color(0.15f, 0.60f, 0.41f),
                Flipora.Gameplay.CardColor.Blue => new Color(0.16f, 0.46f, 0.84f),
                _ => new Color(0.04f, 0.15f, 0.25f)
            };
        }

        private void HandleSettingsClicked()
        {
            if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);
            if (_settingsPopup == null)
            {
                Transform popupRoot = transform.root.Find("[UI_Canvas]/PopupRoot");
                Transform parent = popupRoot != null ? popupRoot : transform;
                _settingsPopup = SettingsPopup.CreateDynamic(parent);
            }
            _settingsPopup.Show();
        }

        private void HandleChatClicked()
        {
            if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);
            if (_chatPopup == null)
            {
                Transform popupRoot = transform.root.Find("[UI_Canvas]/PopupRoot");
                Transform parent = popupRoot != null ? popupRoot : transform;
                _chatPopup = ChatPopup.CreateDynamic(parent);
                _chatPopup.OnChatSelected += HandleChatSelected;
            }
            _chatPopup.SetHistoryLines(_recentChatEntries);
            _chatPopup.Show();
        }

        private void RecordRecentChat(string sender, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            string who = string.IsNullOrEmpty(sender) ? "Player" : sender;
            string entry = $"<color=#FFE066>{who}:</color> {message.Trim()}";
            if (_recentChatEntries.Count >= 3) _recentChatEntries.RemoveAt(0);
            _recentChatEntries.Add(entry);
            _chatPopup?.SetHistoryLines(_recentChatEntries);
        }

        private void HandleChatSelected(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            var gm = Flipora.Gameplay.GameManager.Instance;
            int humanUiSeat = gm != null ? gm.GetUISeatIndex(gm.LocalHumanSeatIndex) : 3;
            RecordRecentChat("You", message);
            ShowSpeechBubble(message, humanUiSeat);

            if (gm != null && gm.IsOnlineMatch && Flipora.Network.FliporaOnlineClient.Instance != null && Flipora.Network.FliporaOnlineClient.Instance.IsConnected)
            {
                Flipora.Network.FliporaOnlineClient.Instance.SendChat(GameModeContext.OnlineRoomId, message);
            }
            else if (gm != null && !gm.IsOnlineMatch && AreTableChatsEnabled())
            {
                int botIdx = PickRandomBotPlayerIndex(gm);
                if (botIdx >= 0)
                {
                    if (_botReplyCoroutine != null) StopCoroutine(_botReplyCoroutine);
                    _botReplyCoroutine = StartCoroutine(DelayedOfflineBotReplyRoutine(botIdx, "user_chat", null, message));
                }
            }
        }

        private Flipora.Gameplay.BotChatDirector GetBotChatDirector()
        {
            if (_botChatDirector == null)
            {
                _botChatDirector = GetComponent<Flipora.Gameplay.BotChatDirector>();
                if (_botChatDirector == null) _botChatDirector = gameObject.AddComponent<Flipora.Gameplay.BotChatDirector>();
            }
            return _botChatDirector;
        }

        private static int PickRandomBotPlayerIndex(Flipora.Gameplay.GameManager gm)
        {
            if (gm == null || gm.Players == null || gm.Players.Count == 0) return -1;
            var bots = new List<int>(gm.Players.Count);
            for (int i = 0; i < gm.Players.Count; i++)
            {
                if (gm.Players[i] != null && !gm.Players[i].IsHuman)
                    bots.Add(i);
            }
            return bots.Count > 0 ? bots[Random.Range(0, bots.Count)] : -1;
        }

        private void ScheduleOfflineBotOpener()
        {
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null || gm.IsOnlineMatch || !AreTableChatsEnabled()) return;
            int speaker = PickRandomBotPlayerIndex(gm);
            if (speaker < 0) return;
            if (_botOpenerCoroutine != null) StopCoroutine(_botOpenerCoroutine);
            _botOpenerCoroutine = StartCoroutine(DelayedOfflineBotReplyRoutine(speaker, "opener", "Match just started", null, 1.8f));
        }

        private void TryTriggerOfflineBotEventBanter(int botSeatIdx, string eventType, string gameContext, float chance)
        {
            if (!AreTableChatsEnabled()) return;
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null || gm.IsOnlineMatch || gm.CurrentPhase != Flipora.Gameplay.GamePhase.TurnActive) return;
            if (Time.unscaledTime - _lastBotBanterTime < 15.0f) return;
            if (Random.value > chance) return;

            _lastBotBanterTime = Time.unscaledTime;
            StartCoroutine(DelayedOfflineBotReplyRoutine(botSeatIdx, eventType, gameContext, null, 0.7f));
        }

        private System.Collections.IEnumerator DelayedOfflineBotReplyRoutine(int botSeatIdx, string eventType, string eventContext, string userMsg, float delaySec = 1.05f)
        {
            yield return new WaitForSecondsRealtime(delaySec);
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null || gm.IsOnlineMatch || gm.CurrentPhase != Flipora.Gameplay.GamePhase.TurnActive) yield break;
            if (!AreTableChatsEnabled()) yield break;
            if (botSeatIdx < 0 || botSeatIdx >= gm.Players.Count) yield break;

            var bot = gm.Players[botSeatIdx];
            var human = gm.LocalHumanPlayer;
            string boardState = $"{eventContext ?? "Active turn"} | Active color: {gm.ActiveColor}, {bot.Name} cards: {bot.CardCount}, You cards: {(human != null ? human.CardCount : 7)}";

            var dir = GetBotChatDirector();
            bool done = false;
            string replyText = null;

            var req = new Flipora.Gameplay.BotChatRequest
            {
                BotName = bot.Name,
                PlayerName = GameModeContext.Username,
                CityName = GameModeContext.ModeDisplayName,
                EventType = eventType,
                GameContext = boardState,
                UserMessage = userMsg,
                RecentHistory = _recentChatEntries.ToArray()
            };

            dir.RequestReply(req, (msg, _) =>
            {
                replyText = msg;
                done = true;
            });

            while (!done) yield return null;

            gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null || gm.CurrentPhase != Flipora.Gameplay.GamePhase.TurnActive || string.IsNullOrWhiteSpace(replyText))
                yield break;

            _lastBotBanterTime = Time.unscaledTime;
            RecordRecentChat(bot.Name, replyText);
            if (gm.Players.Count <= 4)
            {
                int uiSeat = gm.GetUISeatIndex(botSeatIdx);
                if (uiSeat >= 0) { ShowSpeechBubble(replyText, uiSeat); yield break; }
            }
            ShowMultiRivalChatToast(bot.Name, replyText);
        }

        private void HandleOnlineChatReceived(Flipora.Network.OnlineChatMsg msg)
        {
            if (msg == null || string.IsNullOrEmpty(msg.message)) return;
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null || !gm.IsOnlineMatch) return;
            if (msg.seatIndex == gm.LocalHumanSeatIndex) return; // Already shown locally on send

            RecordRecentChat(msg.senderName, msg.message);
            if (!AreTableChatsEnabled()) return;

            if (gm.Players != null && gm.Players.Count <= 4)
            {
                int uiSeat = gm.GetUISeatIndex(msg.seatIndex);
                if (uiSeat >= 0)
                {
                    ShowSpeechBubble(msg.message, uiSeat);
                    return;
                }
            }
            ShowMultiRivalChatToast(msg.senderName, msg.message);
        }

        private void StopAllChatCoroutines()
        {
            if (_botOpenerCoroutine != null)
            {
                StopCoroutine(_botOpenerCoroutine);
                _botOpenerCoroutine = null;
            }
            if (_botReplyCoroutine != null)
            {
                StopCoroutine(_botReplyCoroutine);
                _botReplyCoroutine = null;
            }
            if (_multiChatBannerCoroutine != null)
            {
                StopCoroutine(_multiChatBannerCoroutine);
                _multiChatBannerCoroutine = null;
            }
        }

        private void HideAllSpeechBubbles()
        {
            foreach (var kv in _speechSlots)
            {
                if (kv.Value != null)
                {
                    if (kv.Value.FadeCoroutine != null) StopCoroutine(kv.Value.FadeCoroutine);
                    if (kv.Value.Root != null) kv.Value.Root.SetActive(false);
                }
            }
            if (_multiChatBannerObj != null) _multiChatBannerObj.SetActive(false);
        }

        private static bool AreTableChatsEnabled()
        {
            return PlayerPrefs.GetInt("Flipora_Emotes", 1) == 1;
        }

        public void ShowSpeechBubble(string message, int seatIndex)
        {
            if (_playerSeats == null || seatIndex < 0 || seatIndex >= _playerSeats.Length || _playerSeats[seatIndex] == null) return;
            Transform seatTransform = _playerSeats[seatIndex].transform;
            if (!seatTransform.gameObject.activeInHierarchy) return;

            if (!_speechSlots.TryGetValue(seatIndex, out SeatSpeechSlot slot) || slot == null || slot.Root == null)
            {
                slot = CreateSpeechSlot(seatIndex, seatTransform);
                _speechSlots[seatIndex] = slot;
            }

            bool isHuman = seatIndex == 3;
            slot.Background.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                isHuman ? FliporaPremiumSkin.CardStyle.NavyGold : FliporaPremiumSkin.CardStyle.RoyalPurple);
            slot.Text.text = message;
            slot.Root.SetActive(true);
            slot.Root.transform.SetAsLastSibling();

            if (slot.FadeCoroutine != null) StopCoroutine(slot.FadeCoroutine);
            slot.FadeCoroutine = StartCoroutine(SpeechBubbleFadeRoutine(slot));
        }

        private SeatSpeechSlot CreateSpeechSlot(int seatIndex, Transform seatTransform)
        {
            // Parent to Table_Container so bubbles stay inside Canvas coordinates cleanly at all aspect ratios
            Transform tableParent = seatTransform.parent != null ? seatTransform.parent : transform;
            GameObject root = new GameObject($"SpeechBubble_Seat{seatIndex}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            root.layer = gameObject.layer;
            root.transform.SetParent(tableParent, false);

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(336f, 78f);

            // Smart per-seat placement inside open sky areas, clear of card piles & screen edges
            Vector2 seatLocal = ((RectTransform)seatTransform).anchoredPosition;
            Vector2 offset = seatIndex switch
            {
                0 => new Vector2(268f, 4f),     // Top Seat (1v1 / 4P): place to the right in open navy area
                1 => new Vector2(198f, 96f),    // Left Seat: upper-right
                2 => new Vector2(-198f, 96f),   // Right Seat: upper-left
                _ => new Vector2(120f, 118f)    // Bottom Human Seat: upper-right clear of player hand
            };
            rt.anchoredPosition = seatLocal + offset;

            Image bg = root.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RoyalPurple);
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            GameObject txtGO = new GameObject("Txt_Bubble", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.layer = gameObject.layer;
            txtGO.transform.SetParent(root.transform, false);
            RectTransform trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 8f);
            trt.offsetMax = new Vector2(-16f, -8f);

            TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(tmp);
            tmp.fontSize = 18f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = 19f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;

            return new SeatSpeechSlot
            {
                Root = root,
                Background = bg,
                Text = tmp
            };
        }

        private System.Collections.IEnumerator SpeechBubbleFadeRoutine(SeatSpeechSlot slot)
        {
            if (slot == null || slot.Root == null) yield break;
            CanvasGroup cg = slot.Root.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            slot.Root.transform.localScale = new Vector3(0.86f, 0.86f, 1f);

            float pop = 0f;
            while (pop < 0.16f)
            {
                pop += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(0.86f, 1f, Mathf.Clamp01(pop / 0.16f));
                slot.Root.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            slot.Root.transform.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(3.4f);

            float fade = 0f;
            while (fade < 0.35f)
            {
                fade += Time.unscaledDeltaTime;
                if (cg != null) cg.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(fade / 0.35f));
                yield return null;
            }

            if (slot.Root != null) slot.Root.SetActive(false);
            if (cg != null) cg.alpha = 1f;
        }

        private void ShowMultiRivalChatToast(string senderName, string message)
        {
            if (_multiChatBannerObj == null)
            {
                _multiChatBannerObj = new GameObject("MultiRival_ChatToast", typeof(RectTransform), typeof(Image));
                _multiChatBannerObj.layer = gameObject.layer;
                _multiChatBannerObj.transform.SetParent(transform, false);
                RectTransform rt = _multiChatBannerObj.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.75f);
                rt.sizeDelta = new Vector2(620f, 52f);
                Image bg = _multiChatBannerObj.GetComponent<Image>();
                bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RoyalPurple);
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = false;

                GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.layer = gameObject.layer;
                txtGo.transform.SetParent(_multiChatBannerObj.transform, false);
                RectTransform trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(16f, 4f); trt.offsetMax = new Vector2(-16f, -4f);
                _multiChatBannerText = txtGo.GetComponent<TextMeshProUGUI>();
                FliporaLandscapeKit.ApplyDefaultFont(_multiChatBannerText);
                _multiChatBannerText.fontSize = 18f;
                _multiChatBannerText.fontStyle = FontStyles.Bold;
                _multiChatBannerText.color = Color.white;
                _multiChatBannerText.alignment = TextAlignmentOptions.Center;
                _multiChatBannerText.raycastTarget = false;
            }

            _multiChatBannerText.text = $"<color=#FFE066>{senderName}:</color> {message}";
            _multiChatBannerObj.SetActive(true);
            _multiChatBannerObj.transform.SetAsLastSibling();

            if (_multiChatBannerCoroutine != null) StopCoroutine(_multiChatBannerCoroutine);
            _multiChatBannerCoroutine = StartCoroutine(HideMultiChatBannerRoutine());
        }

        private System.Collections.IEnumerator HideMultiChatBannerRoutine()
        {
            yield return new WaitForSecondsRealtime(3.5f);
            if (_multiChatBannerObj != null) _multiChatBannerObj.SetActive(false);
        }

        private void HandlePauseClicked()
        {
            ShowExitPopup();
        }

        private void HandleExitClicked()
        {
            ShowExitPopup();
        }

        private void ShowExitPopup()
        {
            if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);

            if (PopupManager.Instance != null)
            {
                var field = typeof(PopupManager).GetField("_popupRegistry", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var registry = field?.GetValue(PopupManager.Instance) as System.Collections.Generic.Dictionary<string, BasePopup>;
                if (registry == null || !registry.ContainsKey(PopupIds.ExitMatch))
                {
                    var created = ExitMatchPopup.CreateDynamic(PopupManager.Instance.PopupRoot);
                    PopupManager.Instance.RegisterPopup(created);
                }
                PopupManager.Instance.OpenPopup(PopupIds.ExitMatch);
                return;
            }

            if (_exitPopup == null)
            {
                Transform popupRoot = transform.root.Find("[UI_Canvas]/PopupRoot");
                Transform parent = popupRoot != null ? popupRoot : transform;
                _exitPopup = ExitMatchPopup.CreateDynamic(parent);
            }
            _exitPopup.Show();
        }

        private void HandleCardSelected(CardView selectedCard)
        {
            if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);
            UpdatePlayDockState();
        }

        private void UpdatePlayDockState()
        {
            if (_actionDock != null)
            {
                var gm = Flipora.Gameplay.GameManager.Instance;
                bool isMyTurn = gm != null && gm.CurrentPlayer != null && gm.CurrentPlayer.IsHuman && !gm.CurrentPlayer.IsFinished;
                CardView sel = _playerHand != null ? _playerHand.SelectedCard : null;
                _actionDock.SetPlayButtonState(isMyTurn, sel, gm?.TopDiscard, gm != null ? gm.ActiveColor : Flipora.Gameplay.CardColor.Red);
            }
        }

        private void UpdateSpectateBanner(Flipora.Gameplay.GameManager gm, Flipora.Gameplay.PlayerData human)
        {
            bool show = gm != null && human != null && human.IsFinished && gm.CurrentPhase != Flipora.Gameplay.GamePhase.MatchEnded;
            if (!show)
            {
                if (_spectateBannerObj != null) _spectateBannerObj.SetActive(false);
                return;
            }

            if (_spectateBannerObj == null)
            {
                _spectateBannerObj = new GameObject("Spectate_FinishBanner", typeof(RectTransform), typeof(Image));
                _spectateBannerObj.layer = 5;
                _spectateBannerObj.transform.SetParent(transform, false);
                RectTransform bRt = _spectateBannerObj.GetComponent<RectTransform>();
                bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.13f);
                bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.sizeDelta = new Vector2(740f, 82f);

                Image bImg = _spectateBannerObj.GetComponent<Image>();
                bImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
                bImg.type = Image.Type.Sliced;
                bImg.raycastTarget = true;

                GameObject txtGO = new GameObject("Txt_Spectate", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGO.layer = 5;
                txtGO.transform.SetParent(_spectateBannerObj.transform, false);
                RectTransform tRt = txtGO.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0f, 0f);
                tRt.anchorMax = new Vector2(0.70f, 1f);
                tRt.offsetMin = new Vector2(22f, 6f);
                tRt.offsetMax = new Vector2(-8f, -6f);
                _spectateBannerText = txtGO.GetComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) _spectateBannerText.font = TMP_Settings.defaultFontAsset;
                _spectateBannerText.fontSize = 20f;
                _spectateBannerText.enableAutoSizing = true;
                _spectateBannerText.fontSizeMin = 14f;
                _spectateBannerText.fontSizeMax = 21f;
                _spectateBannerText.fontStyle = FontStyles.Bold;
                _spectateBannerText.color = new Color(1f, 0.88f, 0.34f, 1f);
                _spectateBannerText.alignment = TextAlignmentOptions.MidlineLeft;
                _spectateBannerText.raycastTarget = false;

                GameObject ffGO = FliporaPremiumSkin.CreateBeveledButton(
                    _spectateBannerObj.transform, "FAST FINISH", FliporaPremiumSkin.BtnStyle.Emerald, 196f, 54f, 18f, null);
                ffGO.name = "Btn_FastFinish";
                RectTransform ffRt = ffGO.GetComponent<RectTransform>();
                ffRt.anchorMin = ffRt.anchorMax = new Vector2(1f, 0.5f);
                ffRt.pivot = new Vector2(1f, 0.5f);
                ffRt.anchoredPosition = new Vector2(-18f, 0f);
                _fastFinishBtn = ffGO.GetComponent<Button>();
                _fastFinishBtn.onClick.AddListener(() =>
                {
                    if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);
                    Flipora.Gameplay.GameManager.Instance?.FastFinishOfflineRemainingMatch();
                });

                Transform fxLayer = transform.Find("FX_ActionOverlayLayer");
                if (fxLayer != null) fxLayer.SetAsLastSibling();
            }

            _spectateBannerObj.SetActive(true);
            bool allowFastFinish = !gm.IsOnlineMatch;
            if (_fastFinishBtn != null) _fastFinishBtn.gameObject.SetActive(allowFastFinish);
            if (_spectateBannerText != null)
            {
                RectTransform tRt = _spectateBannerText.rectTransform;
                tRt.anchorMax = new Vector2(allowFastFinish ? 0.70f : 1f, 1f);
                tRt.offsetMax = new Vector2(allowFastFinish ? -8f : -22f, -6f);
                _spectateBannerText.alignment = allowFastFinish ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                _spectateBannerText.text = $"YOU FINISHED #{human.FinishRank}! {gm.ActivePlayerCount} PLAYERS LEFT IN ARENA...";
            }
        }

        private void HandleDrawClicked()
        {
            if (_sfxButtonClick != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_sfxButtonClick);
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) return;

            if (gm.HasDrawnThisTurn)
            {
                gm.HumanPassTurn();
            }
            else
            {
                gm.HumanDrawCard();
            }
        }

        private void HandleUnoClicked()
        {
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) return;
            var human = gm.LocalHumanPlayer;
            int humanIdx = gm.LocalHumanSeatIndex;

            // 1. Opportunistic challenge check: if any opponent is challengeable, challenge them!
            int oppIdx = gm.UnoManager != null ? gm.UnoManager.FindFirstChallengeableOpponent(gm.Players, humanIdx, Time.time) : -1;
            if (oppIdx >= 0)
            {
                gm.HumanChallengeUno(oppIdx);
                return;
            }

            // 2. Otherwise declare FLIP! for local human player (when holding 1 card or 2 cards)
            bool isHumanTurn = gm.CurrentPlayer != null && gm.CurrentPlayer.IsHuman;
            if (human != null && (human.CardCount == 1 || (human.CardCount == 2 && isHumanTurn)))
            {
                gm.HumanDeclareUno();
                _feedbackMessage = "FLIP! DECLARED!";
                _feedbackTimeRemaining = 2.0f;
                RefreshAllUI();
                return;
            }

            _feedbackMessage = "No FLIP! declaration or challenge active";
            _feedbackTimeRemaining = 1.5f;
        }

        private GameObject _wildColorPickerObj;

        private void HandlePlayClicked()
        {
            var gm = Flipora.Gameplay.GameManager.Instance;
            if (gm == null) return;
            var human = gm.LocalHumanPlayer;
            if (human == null) return;

            if (_playerHand != null && _playerHand.SelectedCardData != null)
            {
                var card = _playerHand.SelectedCardData;

                // Validate before submitting
                if (!Flipora.Gameplay.RuleValidator.CanPlayCard(card, gm.TopDiscard, gm.ActiveColor, human.Hand, gm.RuleConfig.AllowWildDrawFourBluffChallenge))
                {
                    HandleIllegalMoveAttempted("Illegal card");
                    return;
                }

                if (gm.HasDrawnThisTurn && card != gm.DrawnCardThisTurn)
                {
                    HandleIllegalMoveAttempted("Must play drawn card or pass");
                    return;
                }

                if (card.Color == Flipora.Gameplay.CardColor.Wild)
                {
                    ShowWildColorPicker(card);
                    return;
                }

                gm.HumanPlayCard(card, gm.ActiveColor);
            }
            else
            {
                HandleIllegalMoveAttempted("Please select a card first");
            }
        }

        private void ShowWildColorPicker(Flipora.Gameplay.CardData wildCard)
        {
            if (_wildColorPickerObj == null)
            {
                _wildColorPickerObj = CreateWildColorPickerUI();
            }

            _wildColorPickerObj.SetActive(true);
            _wildColorPickerObj.transform.SetAsLastSibling();

            // Setup buttons
            Transform panel = _wildColorPickerObj.transform.Find("Panel");
            if (panel != null)
            {
                WireColorButton(panel, "Btn_Red", Flipora.Gameplay.CardColor.Red, wildCard);
                WireColorButton(panel, "Btn_Yellow", Flipora.Gameplay.CardColor.Yellow, wildCard);
                WireColorButton(panel, "Btn_Green", Flipora.Gameplay.CardColor.Green, wildCard);
                WireColorButton(panel, "Btn_Blue", Flipora.Gameplay.CardColor.Blue, wildCard);

                Transform closeBtn = panel.Find("Btn_Close");
                if (closeBtn != null)
                {
                    Button b = closeBtn.GetComponent<Button>();
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => _wildColorPickerObj.SetActive(false));
                }
            }
        }

        private void WireColorButton(Transform panel, string btnName, Flipora.Gameplay.CardColor color, Flipora.Gameplay.CardData wildCard)
        {
            Transform t = panel.Find(btnName);
            if (t != null)
            {
                Button btn = t.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    _wildColorPickerObj.SetActive(false);
                    Flipora.Gameplay.GameManager.Instance?.HumanPlayCard(wildCard, color);
                });
            }
        }

        private GameObject CreateWildColorPickerUI()
        {
            GameObject overlay = new GameObject("WildColorPickerOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(transform, false);
            RectTransform ort = overlay.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero;
            ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;

            Image oImg = overlay.GetComponent<Image>();
            oImg.color = new Color(0, 0, 0, 0.65f);

            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(overlay.transform, false);
            RectTransform prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(520f, 320f);

            Image pImg = panel.GetComponent<Image>();
            pImg.color = new Color(0.04f, 0.15f, 0.25f, 0.98f); // Deep navy

            // Header text
            GameObject titleGO = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(panel.transform, false);
            RectTransform trt = titleGO.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0, 105f);
            trt.sizeDelta = new Vector2(460f, 50f);
            TextMeshProUGUI titleTxt = titleGO.GetComponent<TextMeshProUGUI>();
            titleTxt.text = "SELECT ACTIVE COLOR";
            titleTxt.fontSize = 28f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.color = new Color(0.96f, 0.78f, 0.26f); // Gold

            // 4 color buttons in 2x2 grid
            CreateColorButton(panel.transform, "Btn_Red", "RED", new Color(0.85f, 0.24f, 0.28f), new Vector2(-120f, 35f));
            CreateColorButton(panel.transform, "Btn_Yellow", "YELLOW", new Color(0.90f, 0.73f, 0.17f), new Vector2(120f, 35f));
            CreateColorButton(panel.transform, "Btn_Green", "GREEN", new Color(0.15f, 0.60f, 0.41f), new Vector2(-120f, -55f));
            CreateColorButton(panel.transform, "Btn_Blue", "BLUE", new Color(0.16f, 0.46f, 0.84f), new Vector2(120f, -55f));

            // Close button
            GameObject closeGO = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(panel.transform, false);
            RectTransform crt = closeGO.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.anchoredPosition = new Vector2(-25f, -25f);
            crt.sizeDelta = new Vector2(40f, 40f);
            closeGO.GetComponent<Image>().color = new Color(1, 1, 1, 0.2f);

            GameObject closeTxtGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeTxtGO.transform.SetParent(closeGO.transform, false);
            TextMeshProUGUI cTxt = closeTxtGO.GetComponent<TextMeshProUGUI>();
            cTxt.text = "X";
            cTxt.fontSize = 22f;
            cTxt.alignment = TextAlignmentOptions.Center;
            cTxt.color = Color.white;

            return overlay;
        }

        private void CreateColorButton(Transform parent, string name, string label, Color color, Vector2 pos)
        {
            GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(210f, 75f);
            Image img = btnGO.GetComponent<Image>();
            img.color = color;

            GameObject txtGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI txt = txtGO.GetComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 26f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = label == "YELLOW" ? new Color(0.04f, 0.15f, 0.25f) : Color.white;
        }

        private Vector3 GetSeatWorldPosition(int playerIndex)
        {
            if (_multiRivalChips.TryGetValue(playerIndex, out MultiRivalChip chip) && chip.Root != null)
            {
                return chip.Root.position;
            }
            var gm = Flipora.Gameplay.GameManager.Instance;
            int uiIdx = gm != null ? gm.GetUISeatIndex(playerIndex) : playerIndex;
            if (_playerSeats != null && uiIdx >= 0 && uiIdx < _playerSeats.Length && _playerSeats[uiIdx] != null)
            {
                return _playerSeats[uiIdx].transform.position;
            }
            return transform.position;
        }

        private void RebuildMultiRivalStrip(Flipora.Gameplay.GameManager gm, bool isDealingStart)
        {
            if (_multiRivalRoot != null)
            {
                Destroy(_multiRivalRoot.gameObject);
                _multiRivalRoot = null;
            }
            _multiRivalChips.Clear();

            if (gm == null || gm.Players == null || gm.Players.Count <= 4) return;

            GameObject rootGO = new GameObject("MultiPlayer_RivalStrip", typeof(RectTransform), typeof(VerticalLayoutGroup));
            rootGO.layer = 5;
            rootGO.transform.SetParent(transform, false);
            _multiRivalRoot = rootGO.GetComponent<RectTransform>();
            _multiRivalRoot.anchorMin = new Vector2(0.18f, 0.78f);
            _multiRivalRoot.anchorMax = new Vector2(0.82f, 0.91f);
            _multiRivalRoot.offsetMin = Vector2.zero;
            _multiRivalRoot.offsetMax = Vector2.zero;
            Transform fxLayer = transform.Find("FX_ActionOverlayLayer");
            if (fxLayer != null)
            {
                _multiRivalRoot.SetSiblingIndex(fxLayer.GetSiblingIndex());
                fxLayer.SetAsLastSibling();
            }

            VerticalLayoutGroup vlg = rootGO.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            List<int> rivalIndices = new List<int>(gm.Players.Count);
            for (int i = 0; i < gm.Players.Count; i++)
            {
                if (gm.Players[i] != null && !gm.Players[i].IsHuman) rivalIndices.Add(i);
            }

            int maxPerRow = rivalIndices.Count > 12 ? 6 : (rivalIndices.Count > 6 ? 5 : rivalIndices.Count);
            int rows = Mathf.CeilToInt(rivalIndices.Count / (float)Mathf.Max(1, maxPerRow));
            float chipH = rows >= 3 ? 40f : 48f;
            float chipW = maxPerRow >= 6 ? 190f : 220f;

            Sprite pillSprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            int cursor = 0;
            for (int r = 0; r < rows; r++)
            {
                int inRow = Mathf.Min(maxPerRow, rivalIndices.Count - cursor);
                GameObject rowGO = new GameObject($"RivalRow_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                rowGO.layer = 5;
                rowGO.transform.SetParent(_multiRivalRoot, false);
                rowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(1020f, chipH);

                HorizontalLayoutGroup hlg = rowGO.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                for (int c = 0; c < inRow; c++)
                {
                    int pIdx = rivalIndices[cursor++];
                    var p = gm.Players[pIdx];

                    GameObject chipGO = new GameObject($"Chip_{p.Name}", typeof(RectTransform), typeof(Image));
                    chipGO.layer = 5;
                    chipGO.transform.SetParent(rowGO.transform, false);
                    RectTransform cRt = chipGO.GetComponent<RectTransform>();
                    cRt.sizeDelta = new Vector2(chipW, chipH);

                    Image cBg = chipGO.GetComponent<Image>();
                    cBg.sprite = pillSprite;
                    cBg.type = Image.Type.Sliced;
                    cBg.color = new Color(0.95f, 0.97f, 1f, 0.94f);
                    cBg.raycastTarget = false;

                    Outline ol = chipGO.AddComponent<Outline>();
                    ol.effectColor = new Color(0.28f, 0.56f, 0.95f, 0.85f);
                    ol.effectDistance = new Vector2(2f, -2f);

                    GameObject nameGO = new GameObject("Txt_Name", typeof(RectTransform), typeof(TextMeshProUGUI));
                    nameGO.layer = 5;
                    nameGO.transform.SetParent(chipGO.transform, false);
                    RectTransform nRt = nameGO.GetComponent<RectTransform>();
                    nRt.anchorMin = new Vector2(0f, 0f);
                    nRt.anchorMax = new Vector2(0.68f, 1f);
                    nRt.offsetMin = new Vector2(10f, 2f);
                    nRt.offsetMax = new Vector2(-2f, -2f);
                    TextMeshProUGUI nTmp = nameGO.GetComponent<TextMeshProUGUI>();
                    if (TMP_Settings.defaultFontAsset != null) nTmp.font = TMP_Settings.defaultFontAsset;
                    nTmp.text = p.Name;
                    nTmp.fontSize = rows >= 3 ? 16f : 18f;
                    nTmp.enableAutoSizing = true;
                    nTmp.fontSizeMin = 12f;
                    nTmp.fontSizeMax = rows >= 3 ? 16f : 18f;
                    nTmp.fontStyle = FontStyles.Bold;
                    nTmp.color = Color.white;
                    nTmp.alignment = TextAlignmentOptions.MidlineLeft;
                    nTmp.overflowMode = TextOverflowModes.Truncate;
                    nTmp.raycastTarget = false;

                    GameObject cntGO = new GameObject("Txt_Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                    cntGO.layer = 5;
                    cntGO.transform.SetParent(chipGO.transform, false);
                    RectTransform cntRt = cntGO.GetComponent<RectTransform>();
                    cntRt.anchorMin = new Vector2(0.68f, 0f);
                    cntRt.anchorMax = new Vector2(1f, 1f);
                    cntRt.offsetMin = new Vector2(2f, 2f);
                    cntRt.offsetMax = new Vector2(-10f, -2f);
                    TextMeshProUGUI cntTmp = cntGO.GetComponent<TextMeshProUGUI>();
                    if (TMP_Settings.defaultFontAsset != null) cntTmp.font = TMP_Settings.defaultFontAsset;
                    cntTmp.text = isDealingStart ? "0" : p.CardCount.ToString();
                    cntTmp.fontSize = rows >= 3 ? 18f : 20f;
                    cntTmp.fontStyle = FontStyles.Bold;
                    cntTmp.color = new Color(1f, 0.86f, 0.28f, 1f);
                    cntTmp.alignment = TextAlignmentOptions.MidlineRight;
                    cntTmp.raycastTarget = false;

                    _multiRivalChips[pIdx] = new MultiRivalChip
                    {
                        Root = cRt,
                        Bg = cBg,
                        Rim = ol,
                        NameText = nTmp,
                        CountText = cntTmp
                    };
                }
            }

            Canvas.ForceUpdateCanvases();
        }

        private void UpdateMultiRivalStripStates(Flipora.Gameplay.GameManager gm)
        {
            if (gm == null || _multiRivalChips.Count == 0) return;

            int activeSeat = (gm.CurrentPhase == Flipora.Gameplay.GamePhase.TurnActive && gm.CurrentPlayer != null)
                ? gm.CurrentPlayer.SeatIndex
                : -1;

            foreach (var kv in _multiRivalChips)
            {
                int pIdx = kv.Key;
                MultiRivalChip chip = kv.Value;
                if (chip == null || pIdx < 0 || pIdx >= gm.Players.Count) continue;

                var p = gm.Players[pIdx];
                bool isFinished = p.IsFinished;
                bool isTurn = !isFinished && pIdx == activeSeat;
                bool isUno = !isFinished && p.CardCount == 1;

                if (chip.CountText != null)
                {
                    chip.CountText.text = isFinished
                        ? $"#{p.FinishRank}"
                        : (isUno ? "FLIP!" : p.CardCount.ToString());
                    chip.CountText.color = isFinished
                        ? (p.FinishRank == 1 ? new Color(1f, 0.86f, 0.24f, 1f) : new Color(0.50f, 0.92f, 1f, 1f))
                        : (isUno ? new Color(1f, 0.34f, 0.34f, 1f) : new Color(1f, 0.86f, 0.28f, 1f));
                }
                if (chip.Rim != null)
                {
                    chip.Rim.effectColor = isFinished
                        ? new Color(0.32f, 0.82f, 0.95f, 0.85f)
                        : (isTurn ? new Color(1f, 0.86f, 0.18f, 1f) : (isUno ? new Color(1f, 0.28f, 0.28f, 0.95f) : new Color(0.28f, 0.56f, 0.95f, 0.80f)));
                    chip.Rim.effectDistance = isTurn ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
                }
                if (chip.Bg != null)
                {
                    chip.Bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                        isTurn ? FliporaPremiumSkin.CardStyle.AmberGold : FliporaPremiumSkin.CardStyle.NavyGold);
                    if (chip.NameText != null)
                    {
                        chip.NameText.color = isTurn ? new Color(0.18f, 0.08f, 0f, 1f) : (isFinished ? new Color(0.75f, 0.90f, 1f, 0.9f) : Color.white);
                    }
                    if (chip.CountText != null && isTurn && !isUno && !isFinished)
                    {
                        chip.CountText.color = new Color(0.20f, 0.08f, 0f, 1f);
                    }
                }
            }
        }
    }
}
