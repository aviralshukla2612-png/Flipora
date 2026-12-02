using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Flipora.Network;

namespace Flipora.Gameplay
{
    public enum GamePhase
    {
        NotStarted,
        Dealing,
        TurnActive,
        ResolvingCardEffect,
        MatchEnded
    }

    /// <summary>
    /// Master match coordinator for the Four-Player Classic local card game.
    /// Manages the deck, turn manager, rule validator, AI opponents, and UNO challenges.
    /// Fully decoupled from visual views via C# actions and events.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGameManagerStatics()
        {
            Instance = null;
        }

        public static GameManager Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private MatchRuleConfig _ruleConfig;
        [SerializeField] private int _configuredPlayerCount = 0;

        public MatchRuleConfig RuleConfig
        {
            get
            {
                if (_ruleConfig == null)
                {
                    _ruleConfig = ScriptableObject.CreateInstance<MatchRuleConfig>();
                }
                return _ruleConfig;
            }
        }
        public DeckManager Deck { get; private set; }
        public TurnManager Turns { get; private set; }
        public UnoChallengeManager UnoManager { get; private set; }
        public List<PlayerData> Players { get; } = new List<PlayerData>();

        public int LocalHumanSeatIndex
        {
            get
            {
                for (int i = 0; i < Players.Count; i++)
                {
                    if (Players[i] != null && Players[i].IsHuman) return i;
                }
                return Players.Count > 0 ? Players.Count - 1 : -1;
            }
        }

        public PlayerData LocalHumanPlayer
        {
            get
            {
                int idx = LocalHumanSeatIndex;
                return (idx >= 0 && idx < Players.Count) ? Players[idx] : null;
            }
        }

        /// <summary>
        /// Maps a logical player index in GameManager.Players to the 4 visual UI seat slots
        /// (0 = Top, 1 = Left, 2 = Right, 3 = Bottom Local Human).
        /// For 2-player 1v1: Player 0 -> UI Seat 0 (Top), Player 1 -> UI Seat 3 (Bottom).
        /// For 3-player or 5+ player dynamic tables: Local Human maps to UI Seat 3 (Bottom),
        /// while extra seats use the dynamic multi-player rival strip.
        /// </summary>
        public int GetUISeatIndex(int playerIndex)
        {
            if (Players.Count == 2)
            {
                return playerIndex == LocalHumanSeatIndex ? 3 : 0;
            }
            if (Players.Count == 3)
            {
                if (playerIndex == LocalHumanSeatIndex) return 3;
                int rel3 = (playerIndex - LocalHumanSeatIndex + 3) % 3;
                return rel3 == 1 ? 1 : 2;
            }
            if (Players.Count > 4)
            {
                return playerIndex == LocalHumanSeatIndex ? 3 : -1;
            }
            if (!Flipora.Core.GameModeContext.IsOnlineMatch && LocalHumanSeatIndex == 3)
            {
                return playerIndex;
            }
            // Rotate 4-player table so the local player always sits at bottom UI seat 3
            int rel4 = (playerIndex - LocalHumanSeatIndex + 4) % 4;
            return rel4 switch
            {
                0 => 3,
                1 => 1,
                2 => 0,
                _ => 2
            };
        }

        public void ConfigurePlayerCount(int playerCount)
        {
            _configuredPlayerCount = Mathf.Clamp(playerCount, 2, 20);
            InitializePlayers();
        }

        public CardColor ActiveColor { get; private set; }
        public CardData TopDiscard => Deck?.TopDiscard;
        public GamePhase CurrentPhase { get; private set; } = GamePhase.NotStarted;
        public PlayerData CurrentPlayer => (Turns != null && Players.Count > Turns.CurrentPlayerIndex) ? Players[Turns.CurrentPlayerIndex] : null;

        public float RemainingTurnTime { get; private set; }
        public bool IsTimerRunning { get; private set; }
        public bool DeferTurnStartForDealing { get; set; } = false;
        public bool LocalPlayerUnoDeclaredThisTurn { get; set; }
        public bool HasDrawnThisTurn { get; private set; }
        public CardData DrawnCardThisTurn { get; private set; }

        public struct WildDrawFourChallengeResult
        {
            public bool Challenged;
            public bool WasBluff;
            public PlayerData Bluffer;
            public PlayerData Challenger;
            public int PenaltyCards;
            public string Message;
        }

        #region Events
        public event Action OnMatchStarted;
        public event Action<PlayerData, float> OnTurnStarted;
        public event Action<PlayerData, CardData, CardColor> OnCardPlayed;
        public event Action<PlayerData, int> OnCardsDrawn;
        public event Action<PlayerData> OnUnoDeclared;
        public event Action<UnoChallengeResult> OnUnoChallenged;
        public event Action<WildDrawFourChallengeResult> OnWildDrawFourResolved;
        public event Action<CardColor> OnActiveColorChanged;
        public event Action<PlayerData, int> OnPlayerFinishedRank;
        public event Action<PlayerData> OnMatchEnded;
        public event Action<string> OnIllegalMoveAttempted;
        #endregion

        private Coroutine _turnTimerCoroutine;
        private Coroutine _aiTurnCoroutine;

        private bool _isOnlineMatch = false;
        private string _onlineRoomId = string.Empty;
        private int _lastAppliedOnlineSeq = 0;
        private bool _subscribedOnline = false;
        private int _nextFinishRank = 1;
        private readonly Queue<OnlineMatchEventMsg> _pendingOnlineEvents = new Queue<OnlineMatchEventMsg>();

        public bool IsOnlineMatch => _isOnlineMatch;

        public int ActivePlayerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Players.Count; i++)
                {
                    if (Players[i] != null && !Players[i].IsFinished) count++;
                }
                return count;
            }
        }

        private bool IsSeatActiveInMatch(int seatIdx)
        {
            return seatIdx >= 0 && seatIdx < Players.Count && Players[seatIdx] != null && !Players[seatIdx].IsFinished;
        }

        public List<PlayerData> GetRankedStandings()
        {
            var ranked = new List<PlayerData>(Players);
            ranked.Sort((a, b) =>
            {
                if (ReferenceEquals(a, b)) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                if (a.IsFinished && b.IsFinished) return a.FinishRank.CompareTo(b.FinishRank);
                if (a.IsFinished) return -1;
                if (b.IsFinished) return 1;
                int cardCmp = a.CardCount.CompareTo(b.CardCount);
                return cardCmp != 0 ? cardCmp : a.SeatIndex.CompareTo(b.SeatIndex);
            });
            return ranked;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            EnsureInitialized();
        }

        private void OnDestroy()
        {
            UnsubscribeOnlineEvents();
            if (Instance == this) Instance = null;
        }

        private static readonly string[] s_botNamePool =
        {
            "Aanya", "Kiara", "Meera", "Riya", "Ananya",
            "Diya", "Sana", "Kavya", "Tara", "Ishita"
        };

        private int GetDesiredPlayerCount()
        {
            if (Flipora.Core.GameModeContext.IsOnlineMatch &&
                Flipora.Core.GameModeContext.PendingOnlineMatch != null &&
                Flipora.Core.GameModeContext.PendingOnlineMatch.seats != null &&
                Flipora.Core.GameModeContext.PendingOnlineMatch.seats.Length >= 2)
            {
                return Mathf.Clamp(Flipora.Core.GameModeContext.PendingOnlineMatch.seats.Length, 2, 20);
            }

            int count = (_configuredPlayerCount >= 2)
                ? _configuredPlayerCount
                : Flipora.Core.GameModeContext.SelectedPlayerCount;
            return Mathf.Clamp(count, 2, 20);
        }

        private void EnsureInitialized()
        {
            if (_ruleConfig == null)
            {
                _ruleConfig = ScriptableObject.CreateInstance<MatchRuleConfig>();
            }

            if (Players.Count != GetDesiredPlayerCount() || _isOnlineMatch != Flipora.Core.GameModeContext.IsOnlineMatch)
            {
                InitializePlayers();
            }
        }

        private void InitializePlayers()
        {
            Players.Clear();

            if (Flipora.Core.GameModeContext.IsOnlineMatch &&
                Flipora.Core.GameModeContext.PendingOnlineMatch != null &&
                Flipora.Core.GameModeContext.PendingOnlineMatch.seats != null &&
                Flipora.Core.GameModeContext.PendingOnlineMatch.seats.Length >= 2)
            {
                var msg = Flipora.Core.GameModeContext.PendingOnlineMatch;
                _isOnlineMatch = true;
                _onlineRoomId = msg.roomId ?? string.Empty;

                for (int i = 0; i < msg.seats.Length; i++)
                {
                    var s = msg.seats[i];
                    bool isLocal = s.seatIndex == msg.yourSeatIndex;
                    string label = msg.isTeamMode && !isLocal
                        ? ((s.seatIndex % 2 == msg.yourSeatIndex % 2) ? $"{s.name} (Ally)" : $"{s.name} (Opp)")
                        : s.name;
                    Players.Add(new PlayerData(s.seatIndex, label, isLocal)
                    {
                        IsRemoteHuman = !isLocal && !s.isBot,
                        AvatarIndex = s.avatarIndex,
                        Difficulty = BotDifficulty.Medium
                    });
                }
                return;
            }

            _isOnlineMatch = false;
            _onlineRoomId = string.Empty;
            int count = GetDesiredPlayerCount();
            string humanName = Flipora.Core.GameModeContext.Username;

            if (count == 2)
            {
                // 1v1 Duel: Seat 0 = Roller-selected opponent, Seat 1 = Human
                string rivalName = Flipora.Core.GameModeContext.GetOrPick1v1Opponent();
                BotDifficulty rivalDiff = (UnityEngine.Random.value < 0.35f) ? BotDifficulty.Hard : BotDifficulty.Medium;
                var opponent = new PlayerData(0, rivalName, false) { Difficulty = rivalDiff };
                Players.Add(opponent);
                Players.Add(new PlayerData(1, humanName, true) { AvatarIndex = Flipora.Core.GameModeContext.SelectedAvatarIndex });
            }
            else if (count == 4 && Flipora.Core.GameModeContext.ActiveMode == Flipora.Core.MatchModeType.Team2v2)
            {
                // Classic Team 2v2: 3 teammates/opponents + Human
                Players.Add(new PlayerData(0, $"{s_botNamePool[0]} (Ally)", false) { Difficulty = BotDifficulty.Hard });
                Players.Add(new PlayerData(1, $"{s_botNamePool[1]} (Opp)", false) { Difficulty = BotDifficulty.Medium });
                Players.Add(new PlayerData(2, $"{s_botNamePool[2]} (Opp)", false) { Difficulty = BotDifficulty.Easy });
                Players.Add(new PlayerData(3, humanName, true) { AvatarIndex = Flipora.Core.GameModeContext.SelectedAvatarIndex });
            }
            else
            {
                bool isTeam = Flipora.Core.GameModeContext.ActiveMode == Flipora.Core.MatchModeType.Team2v2;
                int botCount = count - 1;
                int startOffset = UnityEngine.Random.Range(0, s_botNamePool.Length);
                for (int i = 0; i < botCount; i++)
                {
                    int poolIdx = (startOffset + i) % s_botNamePool.Length;
                    string baseName = s_botNamePool[poolIdx];
                    if (i >= s_botNamePool.Length) baseName = $"{baseName} {i / s_botNamePool.Length + 1}";
                    string label = isTeam ? ((i % 2 == 0) ? $"{baseName} (Ally)" : $"{baseName} (Opp)") : baseName;
                    BotDifficulty diff = (BotDifficulty)((i + startOffset) % 3);
                    Players.Add(new PlayerData(i, label, false) { Difficulty = diff });
                }
                Players.Add(new PlayerData(count - 1, humanName, true) { AvatarIndex = Flipora.Core.GameModeContext.SelectedAvatarIndex });
            }
        }

        public void AbortMatch()
        {
            StopAllCoroutines();
            _turnTimerCoroutine = null;
            _aiTurnCoroutine = null;
            IsTimerRunning = false;
            RemainingTurnTime = 0f;
            HasDrawnThisTurn = false;
            DrawnCardThisTurn = null;
            LocalPlayerUnoDeclaredThisTurn = false;
            CurrentPhase = GamePhase.NotStarted;
            _pendingOnlineEvents.Clear();
            UnsubscribeOnlineEvents();
            Time.timeScale = 1f;
            FliporaOnlineClient.Instance?.LeaveQueue();
            if (_isOnlineMatch)
            {
                FliporaOnlineClient.Instance?.LeaveRoom();
                _isOnlineMatch = false;
                _onlineRoomId = string.Empty;
            }
            Flipora.Core.GameModeContext.ClearOnlineMatch();
        }

        /// <summary>
        /// Cleanly aborts any active/queued match, updates or clears entry fee state,
        /// restores normal timescale, and transitions back to 02_MainMenu.
        /// </summary>
        public static void ExitToMainMenu(bool refundEntryFee = false)
        {
            Time.timeScale = 1f;
            if (refundEntryFee)
            {
                Flipora.Core.GameModeContext.RefundAndClearEntryFee();
            }
            else
            {
                Flipora.Core.GameModeContext.ClearEntryFee();
            }

            if (Instance != null)
            {
                Instance.AbortMatch();
            }
            else
            {
                FliporaOnlineClient.Instance?.LeaveQueue();
                FliporaOnlineClient.Instance?.LeaveRoom();
                Flipora.Core.GameModeContext.ClearOnlineMatch();
            }

            if (Flipora.Core.SceneLoader.Instance != null && !Flipora.Core.SceneLoader.Instance.IsLoading)
            {
                Flipora.Core.SceneLoader.Instance.LoadScene(Flipora.Core.SceneNames.MainMenu);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(Flipora.Core.SceneNames.MainMenu);
            }
        }

        public void StartNewMatch(int? randomSeed = null, bool autoStartTurn = true)
        {
            StopAllCoroutines();
            _turnTimerCoroutine = null;
            _aiTurnCoroutine = null;
            IsTimerRunning = false;
            RemainingTurnTime = 0f;
            HasDrawnThisTurn = false;
            DrawnCardThisTurn = null;
            LocalPlayerUnoDeclaredThisTurn = false;
            _nextFinishRank = 1;
            _pendingOnlineEvents.Clear();
            _lastAppliedOnlineSeq = 0;

            EnsureInitialized();

            if (_isOnlineMatch && Flipora.Core.GameModeContext.PendingOnlineMatch != null)
            {
                StartOnlineSyncedMatch(Flipora.Core.GameModeContext.PendingOnlineMatch, autoStartTurn);
                return;
            }

            UnsubscribeOnlineEvents();
            Deck = new DeckManager(randomSeed, Players.Count);
            Deck.Shuffle();

            int startSeat = LocalHumanSeatIndex >= 0 ? LocalHumanSeatIndex : (Players.Count - 1);
            Turns = new TurnManager(Players.Count, startSeat); // Start with Human player
            Turns.SetActiveSeatPredicate(IsSeatActiveInMatch);
            UnoManager = new UnoChallengeManager(RuleConfig);

            foreach (var p in Players)
            {
                p.ClearHand();
                var hand = Deck.DealHand(RuleConfig.StartingHandSize);
                foreach (var c in hand) p.AddCard(c);
            }

            CardData firstDiscard = Deck.InitializeFirstDiscard();
            ActiveColor = firstDiscard.Color == CardColor.Wild ? CardColor.Red : firstDiscard.Color;

            bool shouldAutoStart = autoStartTurn && !DeferTurnStartForDealing;
            CurrentPhase = GamePhase.Dealing;
            OnMatchStarted?.Invoke();
            OnActiveColorChanged?.Invoke(ActiveColor);

            if (shouldAutoStart)
            {
                CompleteDealingPhase();
            }
        }

        private void StartOnlineSyncedMatch(OnlineMatchStartMsg msg, bool autoStartTurn)
        {
            InitializePlayers();
            SubscribeOnlineEvents();

            Deck = new DeckManager(null, Players.Count);
            CardData firstDiscard = CardFromDto(msg.topDiscard) ?? new CardData("sync_top", CardColor.Red, CardType.Number, 1, 1);
            Deck.ConfigureOnlineSync(firstDiscard, msg.drawPileCount);

            Turns = new TurnManager(Players.Count, msg.currentTurnSeat);
            Turns.SetActiveSeatPredicate(IsSeatActiveInMatch);
            Turns.SyncState(msg.currentTurnSeat, msg.isClockwise);
            UnoManager = new UnoChallengeManager(RuleConfig);

            for (int i = 0; i < Players.Count && msg.seats != null && i < msg.seats.Length; i++)
            {
                Players[i].ClearHand();
                var dtoHand = msg.seats[i].hand;
                if (dtoHand != null)
                {
                    for (int k = 0; k < dtoHand.Length; k++)
                    {
                        var c = CardFromDto(dtoHand[k]);
                        if (c != null) Players[i].AddCard(c);
                    }
                }
            }

            ActiveColor = (CardColor)Mathf.Clamp(msg.activeColor, 0, 3);
            bool shouldAutoStart = autoStartTurn && !DeferTurnStartForDealing;
            CurrentPhase = GamePhase.Dealing;
            OnMatchStarted?.Invoke();
            OnActiveColorChanged?.Invoke(ActiveColor);

            if (shouldAutoStart)
            {
                CompleteDealingPhase();
            }
        }

        public void CompleteDealingPhase()
        {
            if (CurrentPhase != GamePhase.Dealing) return;
            StartTurn();
            while (_isOnlineMatch && _pendingOnlineEvents.Count > 0 && CurrentPhase != GamePhase.MatchEnded)
            {
                ApplyOnlineMatchEvent(_pendingOnlineEvents.Dequeue());
            }
        }

        public void CompleteDealingAndStartTurn()
        {
            CompleteDealingPhase();
        }

        private void StartTurn()
        {
            if (CurrentPhase == GamePhase.MatchEnded) return;
            if (ActivePlayerCount <= 1 && Players.Count >= 2)
            {
                FinalizeMatchWhenOneLeft();
                return;
            }
            if (Turns != null && (CurrentPlayer == null || CurrentPlayer.IsFinished))
            {
                Turns.AdvanceTurn(1);
            }
            if (CurrentPlayer == null || CurrentPlayer.IsFinished) return;

            CurrentPhase = GamePhase.TurnActive;
            RemainingTurnTime = _ruleConfig.TurnDurationSeconds;
            IsTimerRunning = true;
            HasDrawnThisTurn = false;
            DrawnCardThisTurn = null;
            LocalPlayerUnoDeclaredThisTurn = false;

            // Canonical Mattel rule: Any un-challenged missed-UNO windows expire once the next player's turn begins
            UnoManager?.CloseChallengeWindowsForNonCurrentPlayers(Players, CurrentPlayer.SeatIndex);

            if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
            _turnTimerCoroutine = StartCoroutine(TurnTimerRoutine());

            OnTurnStarted?.Invoke(CurrentPlayer, RemainingTurnTime);

            if (!_isOnlineMatch && !CurrentPlayer.IsHuman)
            {
                if (_aiTurnCoroutine != null) StopCoroutine(_aiTurnCoroutine);
                _aiTurnCoroutine = StartCoroutine(AITurnRoutine());
            }
        }

        private IEnumerator TurnTimerRoutine()
        {
            while (RemainingTurnTime > 0f)
            {
                yield return null;
                RemainingTurnTime -= Time.deltaTime;
            }

            RemainingTurnTime = 0f;
            IsTimerRunning = false;
            if (!_isOnlineMatch)
            {
                HandleTurnTimeout();
            }
        }

        private void HandleTurnTimeout()
        {
            if (CurrentPhase != GamePhase.TurnActive) return;

            Debug.Log($"[GameManager] Turn timed out for {CurrentPlayer.Name}! Configured Policy: {_ruleConfig.TimeoutAction}");
            if (_ruleConfig.TimeoutAction == TimeoutActionType.DrawAndPass)
            {
                // Configured policy: Draw 1 card and pass turn to next seat
                PlayerDrawCard(CurrentPlayer);
                Turns.AdvanceTurn(1);
            }
            else if (_ruleConfig.TimeoutAction == TimeoutActionType.AutoPlayLowest)
            {
                // Configured policy: Auto-play first legal card if available, else draw and pass
                var playable = RuleValidator.GetPlayableCards(CurrentPlayer.Hand, TopDiscard, ActiveColor);
                if (playable.Count > 0)
                {
                    CardColor chosenColor = ActiveColor == CardColor.Wild ? CardColor.Red : ActiveColor;
                    ExecutePlayCard(CurrentPlayer, playable[0], chosenColor, false);
                    return;
                }
                else
                {
                    PlayerDrawCard(CurrentPlayer);
                    Turns.AdvanceTurn(1);
                }
            }

            StartTurn();
        }

        private IEnumerator AITurnRoutine()
        {
            bool fastPace = LocalHumanPlayer != null && LocalHumanPlayer.IsFinished;
            float delay = fastPace
                ? UnityEngine.Random.Range(0.28f, 0.45f)
                : UnityEngine.Random.Range(0.95f, 2.35f);
            yield return new WaitForSeconds(delay);

            if (CurrentPhase != GamePhase.TurnActive || CurrentPlayer == null || CurrentPlayer.IsHuman || CurrentPlayer.IsFinished)
                yield break;

            var decision = SimpleAIPlayer.DecideMove(
                CurrentPlayer,
                TopDiscard,
                ActiveColor,
                Deck,
                Players,
                Time.time,
                Turns);

            // Handle opportunistic challenge
            if (decision.ChallengedPlayerIndex >= 0 && decision.ChallengedPlayerIndex < Players.Count)
            {
                var challengeRes = UnoManager.ChallengePlayer(CurrentPlayer, Players[decision.ChallengedPlayerIndex], Deck, Time.time);
                if (challengeRes.Success)
                {
                    OnUnoChallenged?.Invoke(challengeRes);
                    yield return new WaitForSeconds(fastPace ? 0.25f : 0.6f);
                }
            }

            if (decision.DrewCard)
            {
                OnCardsDrawn?.Invoke(CurrentPlayer, 1);
                if (decision.CardToPlay != null)
                {
                    yield return new WaitForSeconds(fastPace ? 0.18f : 0.4f);
                }
            }

            if (decision.CardToPlay != null)
            {
                ExecutePlayCard(CurrentPlayer, decision.CardToPlay, decision.ChosenWildColor, decision.DeclaredUno);
            }
            else
            {
                // AI drew and couldn't play -> pass turn
                Turns.AdvanceTurn(1);
                StartTurn();
            }
        }

        public bool HumanPlayCard(CardData card, CardColor chosenWildColor = CardColor.Red)
        {
            if (CurrentPhase != GamePhase.TurnActive || CurrentPlayer == null || !CurrentPlayer.IsHuman || CurrentPlayer.IsFinished)
            {
                OnIllegalMoveAttempted?.Invoke("Not your turn!");
                return false;
            }

            // Rule constraint: After drawing, player may only play the newly drawn card or pass
            if (HasDrawnThisTurn && card != DrawnCardThisTurn)
            {
                OnIllegalMoveAttempted?.Invoke("After drawing, you may only play the drawn card or pass!");
                return false;
            }

            if (!RuleValidator.CanPlayCard(card, TopDiscard, ActiveColor, CurrentPlayer.Hand, _ruleConfig.AllowWildDrawFourBluffChallenge))
            {
                OnIllegalMoveAttempted?.Invoke($"Cannot play {card.GetDisplayValue()} on {TopDiscard.GetDisplayValue()} ({ActiveColor})!");
                return false;
            }

            // Strict Mattel rule: UNO is only registered if the player explicitly called UNO
            bool declareUno = LocalPlayerUnoDeclaredThisTurn;
            if (_isOnlineMatch)
            {
                FliporaOnlineClient.Instance?.SendPlayCard(_onlineRoomId, card.Id, (int)chosenWildColor, declareUno);
                return true;
            }

            ExecutePlayCard(CurrentPlayer, card, chosenWildColor, declareUno);
            return true;
        }

        public bool HumanDrawCard()
        {
            if (CurrentPhase != GamePhase.TurnActive || CurrentPlayer == null || !CurrentPlayer.IsHuman || CurrentPlayer.IsFinished)
            {
                OnIllegalMoveAttempted?.Invoke("Not your turn!");
                return false;
            }

            if (HasDrawnThisTurn)
            {
                OnIllegalMoveAttempted?.Invoke("Already drawn this turn! Play the drawn card or pass.");
                return false;
            }

            if (_isOnlineMatch)
            {
                FliporaOnlineClient.Instance?.SendDrawCard(_onlineRoomId);
                return true;
            }

            CardData drawn = PlayerDrawCard(CurrentPlayer);
            if (drawn != null)
            {
                HasDrawnThisTurn = true;
                DrawnCardThisTurn = drawn;
                OnCardsDrawn?.Invoke(CurrentPlayer, 1);

                // Check if drawn card can be played immediately per official rules
                bool canPlayDrawn = RuleValidator.CanPlayCard(drawn, TopDiscard, ActiveColor, CurrentPlayer.Hand, _ruleConfig.AllowWildDrawFourBluffChallenge);
                if (!canPlayDrawn)
                {
                    // If not playable, pass the turn immediately
                    Debug.Log($"[GameManager] Drawn card {drawn.GetDisplayValue()} is not playable on {TopDiscard.GetDisplayValue()} ({ActiveColor}). Passing turn.");
                    Turns.AdvanceTurn(1);
                    StartTurn();
                }
                else
                {
                    Debug.Log($"[GameManager] Drawn card {drawn.GetDisplayValue()} is playable! Human player may play it or pass.");
                }
            }
            else
            {
                // Deck & discard completely exhausted in hands -> advance turn cleanly
                Turns.AdvanceTurn(1);
                StartTurn();
            }
            return true;
        }

        public bool HumanPassTurn()
        {
            if (CurrentPhase != GamePhase.TurnActive || CurrentPlayer == null || !CurrentPlayer.IsHuman || CurrentPlayer.IsFinished)
            {
                OnIllegalMoveAttempted?.Invoke("Not your turn!");
                return false;
            }

            if (!HasDrawnThisTurn)
            {
                OnIllegalMoveAttempted?.Invoke("You must draw a card before passing!");
                return false;
            }

            if (_isOnlineMatch)
            {
                FliporaOnlineClient.Instance?.SendPassTurn(_onlineRoomId);
                return true;
            }

            Debug.Log("[GameManager] Human player chose to pass after drawing.");
            Turns.AdvanceTurn(1);
            StartTurn();
            return true;
        }

        public void HumanDeclareUno()
        {
            var human = (CurrentPlayer != null && CurrentPlayer.IsHuman) ? CurrentPlayer : LocalHumanPlayer;
            if (human == null || human.IsFinished) return;

            bool canCallBeforePlay = CurrentPlayer == human && human.CardCount == 2;
            bool canCallPostPlay = human.CardCount == 1 && !human.UnoDeclared;
            if (canCallBeforePlay || canCallPostPlay)
            {
                if (_isOnlineMatch)
                {
                    if (CurrentPlayer == human) LocalPlayerUnoDeclaredThisTurn = true;
                    FliporaOnlineClient.Instance?.SendDeclareUno(_onlineRoomId);
                    return;
                }

                if (CurrentPlayer == human) LocalPlayerUnoDeclaredThisTurn = true;
                UnoManager.PlayerCallUno(human);
                human.UnoDeclared = true;
                human.IsVulnerableToChallenge = false;
                OnUnoDeclared?.Invoke(human);
            }
        }

        public void HumanChallengeUno(int targetSeatIndex)
        {
            if (targetSeatIndex < 0 || targetSeatIndex >= Players.Count) return;
            if (_isOnlineMatch)
            {
                FliporaOnlineClient.Instance?.SendChallengeUno(_onlineRoomId, targetSeatIndex);
                return;
            }

            var target = Players[targetSeatIndex];
            var challenger = LocalHumanPlayer ?? Players[0];
            var result = UnoManager.ChallengePlayer(challenger, target, Deck, Time.time);
            OnUnoChallenged?.Invoke(result);
        }

        public WildDrawFourChallengeResult ResolveWildDrawFour(PlayerData bluffer, PlayerData challenger, bool wasBluff, bool doChallenge)
        {
            WildDrawFourChallengeResult result = new WildDrawFourChallengeResult
            {
                Challenged = doChallenge,
                WasBluff = wasBluff,
                Bluffer = bluffer,
                Challenger = challenger,
                PenaltyCards = 0,
                Message = string.Empty
            };

            if (doChallenge)
            {
                if (wasBluff)
                {
                    // Bluffer had matching color cards! Bluffer draws 4 penalty cards!
                    result.PenaltyCards = 4;
                    for (int i = 0; i < 4; i++)
                    {
                        var card = Deck.Draw();
                        if (card != null) bluffer.AddCard(card);
                    }
                    result.Message = $"CHALLENGE SUCCEEDED! {bluffer.Name} bluffed with active color and drew 4 penalty cards!";
                    Debug.Log($"[GameManager] {result.Message}");
                    Turns.AdvanceTurn(1); // Challenger takes turn
                }
                else
                {
                    // Bluffer was clean! Challenger must draw 6 cards (4 + 2 penalty) and is skipped
                    result.PenaltyCards = 6;
                    for (int i = 0; i < 6; i++)
                    {
                        var card = Deck.Draw();
                        if (card != null) challenger.AddCard(card);
                    }
                    result.Message = $"CHALLENGE FAILED! {bluffer.Name} had no matching cards. {challenger.Name} drew 6 cards and was skipped!";
                    Debug.Log($"[GameManager] {result.Message}");
                    Turns.AdvanceTurn(2); // Challenger skipped
                }
            }
            else
            {
                // Target accepted: draws 4 cards and is skipped
                result.PenaltyCards = 4;
                for (int i = 0; i < 4; i++)
                {
                    var card = Deck.Draw();
                    if (card != null) challenger.AddCard(card);
                }
                result.Message = $"{challenger.Name} drew 4 cards and was skipped.";
                Turns.AdvanceTurn(2);
            }

            OnWildDrawFourResolved?.Invoke(result);
            return result;
        }

        private void ExecutePlayCard(PlayerData player, CardData card, CardColor chosenWildColor, bool declaredUno)
        {
            CurrentPhase = GamePhase.ResolvingCardEffect;
            if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
            IsTimerRunning = false;

            CardColor prevColor = ActiveColor;
            bool wasBluff = false;
            if (card.Type == CardType.WildDrawFour && _ruleConfig.AllowWildDrawFourBluffChallenge)
            {
                // Capture offender's hand before card removal: check matching color and Wild cards per Mattel rules
                foreach (var c in player.Hand)
                {
                    if (c != card && (c.Color == prevColor || c.Type == CardType.Wild))
                    {
                        wasBluff = true;
                        break;
                    }
                }
            }

            player.RemoveCard(card);
            Deck.Discard(card);

            UnoManager.OnPlayerCardPlayed(player, declaredUno, Time.time);
            if (declaredUno) OnUnoDeclared?.Invoke(player);

            // Handle Wild Draw Four challenge or normal resolution
            if (card.Type == CardType.WildDrawFour && _ruleConfig.AllowWildDrawFourBluffChallenge)
            {
                ActiveColor = chosenWildColor;
                OnActiveColorChanged?.Invoke(ActiveColor);
                OnCardPlayed?.Invoke(player, card, ActiveColor);

                int targetSeat = Turns.GetNextPlayerIndex(1);
                PlayerData target = Players[targetSeat];

                bool doChallenge = false;
                if (!target.IsHuman)
                {
                    float bluffChance = target.Difficulty switch
                    {
                        BotDifficulty.Hard => wasBluff ? 0.85f : 0.15f,
                        BotDifficulty.Medium => 0.40f,
                        _ => 0.20f
                    };
                    doChallenge = UnityEngine.Random.value < bluffChance;
                }

                ResolveWildDrawFour(player, target, wasBluff, doChallenge);

                if (HandlePlayerEmptiedHand(player))
                {
                    return;
                }

                StartTurn();
                return;
            }

            var effectResult = CardEffectResolver.Resolve(
                card,
                chosenWildColor,
                Turns,
                Deck,
                Players,
                _ruleConfig);

            ActiveColor = effectResult.NewActiveColor;
            OnActiveColorChanged?.Invoke(ActiveColor);
            OnCardPlayed?.Invoke(player, card, ActiveColor);

            // Check Win / Finish-Rank Condition (continue 3+ player matches until only 1 active player remains)
            if (HandlePlayerEmptiedHand(player))
            {
                return;
            }

            StartTurn();
        }

        private bool HandlePlayerEmptiedHand(PlayerData player)
        {
            if (player == null || player.CardCount > 0 || player.IsFinished) return false;

            player.FinishRank = _nextFinishRank++;
            player.UnoDeclared = false;
            player.IsVulnerableToChallenge = false;

            int activeRemaining = ActivePlayerCount;
            if (activeRemaining <= 1)
            {
                OnPlayerFinishedRank?.Invoke(player, player.FinishRank);
                FinalizeMatchWhenOneLeft();
                return true;
            }

            OnPlayerFinishedRank?.Invoke(player, player.FinishRank);
            Debug.Log($"[GameManager] {player.Name} finished #{player.FinishRank}! {activeRemaining} active players remain.");

            if (Turns != null && (CurrentPlayer == null || CurrentPlayer.IsFinished))
            {
                Turns.AdvanceTurn(1);
            }
            return false;
        }

        private void FinalizeMatchWhenOneLeft()
        {
            if (CurrentPhase == GamePhase.MatchEnded) return;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (p != null && !p.IsFinished)
                {
                    p.FinishRank = _nextFinishRank++;
                }
            }

            var standings = GetRankedStandings();
            PlayerData winner = standings.Count > 0 ? standings[0] : null;
            CurrentPhase = GamePhase.MatchEnded;
            IsTimerRunning = false;
            if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
            if (_aiTurnCoroutine != null) StopCoroutine(_aiTurnCoroutine);
            OnMatchEnded?.Invoke(winner);
            Debug.Log($"[GameManager] MATCH ENDED! #1 Winner: {winner?.Name ?? "Unknown"}");
        }

        public void FastFinishOfflineRemainingMatch()
        {
            if (_isOnlineMatch || CurrentPhase == GamePhase.MatchEnded) return;
            if (LocalHumanPlayer == null || !LocalHumanPlayer.IsFinished) return;

            if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
            if (_aiTurnCoroutine != null) StopCoroutine(_aiTurnCoroutine);
            IsTimerRunning = false;

            int safetyTurns = 450;
            while (CurrentPhase != GamePhase.MatchEnded && ActivePlayerCount > 1 && safetyTurns-- > 0)
            {
                if (Turns == null) break;
                if (CurrentPlayer == null || CurrentPlayer.IsFinished)
                {
                    Turns.AdvanceTurn(1);
                }
                var actor = CurrentPlayer;
                if (actor == null || actor.IsFinished || actor.IsHuman) break;

                var decision = SimpleAIPlayer.DecideMove(actor, TopDiscard, ActiveColor, Deck, Players, Time.time, Turns);
                if (decision.ChallengedPlayerIndex >= 0 && decision.ChallengedPlayerIndex < Players.Count)
                {
                    UnoManager?.ChallengePlayer(actor, Players[decision.ChallengedPlayerIndex], Deck, Time.time);
                }

                if (decision.CardToPlay != null)
                {
                    CardData c = decision.CardToPlay;
                    actor.RemoveCard(c);
                    Deck.Discard(c);
                    UnoManager?.OnPlayerCardPlayed(actor, decision.DeclaredUno, Time.time);

                    var eff = CardEffectResolver.Resolve(c, decision.ChosenWildColor, Turns, Deck, Players, _ruleConfig);
                    ActiveColor = eff.NewActiveColor;

                    if (actor.CardCount == 0)
                    {
                        actor.FinishRank = _nextFinishRank++;
                        actor.UnoDeclared = false;
                        actor.IsVulnerableToChallenge = false;
                        if (ActivePlayerCount <= 1) break;
                        if (CurrentPlayer == null || CurrentPlayer.IsFinished) Turns.AdvanceTurn(1);
                    }
                }
                else
                {
                    Turns.AdvanceTurn(1);
                }
            }

            // Rank remaining unranked seats deterministically by CardCount if safety cap was reached
            var leftovers = new List<PlayerData>();
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i] != null && !Players[i].IsFinished) leftovers.Add(Players[i]);
            }
            leftovers.Sort((a, b) => a.CardCount.CompareTo(b.CardCount));
            for (int i = 0; i < leftovers.Count; i++)
            {
                leftovers[i].FinishRank = _nextFinishRank++;
            }

            FinalizeMatchWhenOneLeft();
        }

        private CardData PlayerDrawCard(PlayerData player)
        {
            CardData card = Deck.Draw();
            if (card != null)
            {
                player.AddCard(card);
            }
            return card;
        }

        public void RequestOnlineRematch()
        {
            if (!_isOnlineMatch) return;
            FliporaOnlineClient.Instance?.SendRematch(_onlineRoomId);
        }

        private void SubscribeOnlineEvents()
        {
            if (_subscribedOnline) return;
            var client = FliporaOnlineClient.Instance;
            if (client == null) return;
            _subscribedOnline = true;
            client.OnMatchEvent += HandleOnlineMatchEvent;
            client.OnMoveRejected += HandleOnlineMoveRejected;
            client.OnMatchStarted += HandleOnlineRematchStarted;
        }

        private void UnsubscribeOnlineEvents()
        {
            if (!_subscribedOnline) return;
            _subscribedOnline = false;
            var client = FliporaOnlineClient.Instance;
            if (client == null) return;
            client.OnMatchEvent -= HandleOnlineMatchEvent;
            client.OnMoveRejected -= HandleOnlineMoveRejected;
            client.OnMatchStarted -= HandleOnlineRematchStarted;
        }

        private void HandleOnlineMoveRejected(string reason)
        {
            if (!string.IsNullOrEmpty(reason))
                OnIllegalMoveAttempted?.Invoke(reason);
        }

        private void HandleOnlineRematchStarted(OnlineMatchStartMsg msg)
        {
            if (!_isOnlineMatch || msg == null) return;
            if (!string.IsNullOrEmpty(_onlineRoomId) && msg.roomId != _onlineRoomId) return;
            Flipora.Core.GameModeContext.SetOnlineMatch(msg);
            StartNewMatch(autoStartTurn: true);
        }

        private void HandleOnlineMatchEvent(OnlineMatchEventMsg ev)
        {
            if (!_isOnlineMatch || ev == null) return;
            if (!string.IsNullOrEmpty(_onlineRoomId) && ev.roomId != _onlineRoomId) return;

            if (CurrentPhase == GamePhase.Dealing)
            {
                _pendingOnlineEvents.Enqueue(ev);
                return;
            }
            ApplyOnlineMatchEvent(ev);
        }

        private void ApplyOnlineMatchEvent(OnlineMatchEventMsg ev)
        {
            if (ev == null || ev.seq <= _lastAppliedOnlineSeq) return;
            _lastAppliedOnlineSeq = ev.seq;

            switch (ev.kind)
            {
                case "card_played":
                {
                    if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
                    IsTimerRunning = false;

                    PlayerData actor = (ev.actorSeat >= 0 && ev.actorSeat < Players.Count) ? Players[ev.actorSeat] : null;
                    CardData played = CardFromDto(ev.playedCard);
                    if (actor != null && played != null)
                    {
                        RemoveCardById(actor, played.Id);
                        Deck.SetTopDiscardForSync(played, ev.drawPileCount);
                    }

                    if (ev.effectTargetSeat >= 0 && ev.effectTargetSeat < Players.Count && ev.penaltyCards != null)
                    {
                        PlayerData target = Players[ev.effectTargetSeat];
                        for (int i = 0; i < ev.penaltyCards.Length; i++)
                        {
                            var pc = CardFromDto(ev.penaltyCards[i]);
                            if (pc != null) target.AddCard(pc);
                        }
                    }

                    SyncSeatsUnoFlags(ev);
                    SyncSeatsFinishRanks(ev);
                    ReconcileNonLocalSeatCounts(ev.seatsCardCount);

                    if (actor != null && ev.declaredUno)
                        OnUnoDeclared?.Invoke(actor);

                    ActiveColor = (CardColor)Mathf.Clamp(ev.activeColor, 0, 3);
                    Turns?.SyncState(ev.currentTurnSeat, ev.isClockwise);

                    OnActiveColorChanged?.Invoke(ActiveColor);
                    if (actor != null && played != null)
                        OnCardPlayed?.Invoke(actor, played, ActiveColor);

                    if (ev.finishedSeat >= 0 && ev.finishedSeat < Players.Count && ev.finishedRank > 0)
                    {
                        Players[ev.finishedSeat].FinishRank = ev.finishedRank;
                        _nextFinishRank = Mathf.Max(_nextFinishRank, ev.finishedRank + 1);
                        OnPlayerFinishedRank?.Invoke(Players[ev.finishedSeat], ev.finishedRank);
                    }

                    if (ev.winnerSeat >= 0 && ev.winnerSeat < Players.Count)
                    {
                        CurrentPhase = GamePhase.MatchEnded;
                        IsTimerRunning = false;
                        if (_turnTimerCoroutine != null) StopCoroutine(_turnTimerCoroutine);
                        OnMatchEnded?.Invoke(Players[ev.winnerSeat]);
                        return;
                    }

                    StartTurn();
                    break;
                }

                case "card_drawn":
                {
                    PlayerData actor = (ev.actorSeat >= 0 && ev.actorSeat < Players.Count) ? Players[ev.actorSeat] : null;
                    CardData drawn = CardFromDto(ev.drawnCard);
                    if (actor != null && drawn != null)
                    {
                        actor.AddCard(drawn);
                    }
                    Deck.SetTopDiscardForSync(null, ev.drawPileCount);
                    SyncSeatsUnoFlags(ev);
                    ReconcileNonLocalSeatCounts(ev.seatsCardCount);

                    if (!ev.turnAdvanced && actor != null && actor.IsHuman)
                    {
                        HasDrawnThisTurn = true;
                        DrawnCardThisTurn = drawn;
                    }
                    else
                    {
                        Turns?.SyncState(ev.currentTurnSeat, ev.isClockwise);
                    }

                    if (actor != null) OnCardsDrawn?.Invoke(actor, 1);

                    if (ev.turnAdvanced)
                    {
                        StartTurn();
                    }
                    break;
                }

                case "turn_passed":
                {
                    Turns?.SyncState(ev.currentTurnSeat, ev.isClockwise);
                    StartTurn();
                    break;
                }

                case "uno_declared":
                {
                    if (ev.actorSeat >= 0 && ev.actorSeat < Players.Count)
                    {
                        Players[ev.actorSeat].UnoDeclared = true;
                        Players[ev.actorSeat].IsVulnerableToChallenge = false;
                        OnUnoDeclared?.Invoke(Players[ev.actorSeat]);
                    }
                    break;
                }

                case "uno_challenged":
                {
                    if (ev.effectTargetSeat >= 0 && ev.effectTargetSeat < Players.Count && ev.penaltyCards != null)
                    {
                        var target = Players[ev.effectTargetSeat];
                        for (int i = 0; i < ev.penaltyCards.Length; i++)
                        {
                            var pc = CardFromDto(ev.penaltyCards[i]);
                            if (pc != null) target.AddCard(pc);
                        }
                        ReconcileNonLocalSeatCounts(ev.seatsCardCount);
                        OnUnoChallenged?.Invoke(new UnoChallengeResult
                        {
                            Success = true,
                            PenaltyCards = ev.penaltyCards.Length,
                            Message = ev.effectDesc ?? $"{target.Name} caught (+2)!"
                        });
                    }
                    break;
                }

                case "turn_timeout":
                {
                    PlayerData actor = (ev.actorSeat >= 0 && ev.actorSeat < Players.Count) ? Players[ev.actorSeat] : null;
                    CardData drawn = CardFromDto(ev.drawnCard);
                    if (actor != null && drawn != null)
                    {
                        actor.AddCard(drawn);
                    }
                    Deck.SetTopDiscardForSync(null, ev.drawPileCount);
                    ReconcileNonLocalSeatCounts(ev.seatsCardCount);
                    Turns?.SyncState(ev.currentTurnSeat, ev.isClockwise);
                    if (actor != null && drawn != null) OnCardsDrawn?.Invoke(actor, 1);
                    StartTurn();
                    break;
                }

                case "player_left":
                {
                    if (ev.actorSeat >= 0 && ev.actorSeat < Players.Count)
                    {
                        var p = Players[ev.actorSeat];
                        p.IsRemoteHuman = false;
                        if (!p.Name.EndsWith(" (Auto)")) p.Name = $"{p.Name} (Auto)";
                    }
                    if (!string.IsNullOrEmpty(ev.effectDesc))
                        OnIllegalMoveAttempted?.Invoke(ev.effectDesc);
                    break;
                }
            }
        }

        private void SyncSeatsUnoFlags(OnlineMatchEventMsg ev)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (ev.seatsUno != null && i < ev.seatsUno.Length)
                    Players[i].UnoDeclared = ev.seatsUno[i];
                if (ev.seatsVulnerable != null && i < ev.seatsVulnerable.Length)
                    Players[i].IsVulnerableToChallenge = ev.seatsVulnerable[i];
            }
        }

        private void SyncSeatsFinishRanks(OnlineMatchEventMsg ev)
        {
            if (ev.seatsFinishRank == null) return;
            for (int i = 0; i < Players.Count && i < ev.seatsFinishRank.Length; i++)
            {
                int rk = ev.seatsFinishRank[i];
                if (rk > 0)
                {
                    Players[i].FinishRank = rk;
                    _nextFinishRank = Mathf.Max(_nextFinishRank, rk + 1);
                }
            }
        }

        private void ReconcileNonLocalSeatCounts(int[] counts)
        {
            if (counts == null) return;
            for (int i = 0; i < Players.Count && i < counts.Length; i++)
            {
                var p = Players[i];
                if (p.IsHuman) continue;
                int expected = Mathf.Max(0, counts[i]);
                while (p.Hand.Count > expected) p.Hand.RemoveAt(p.Hand.Count - 1);
                while (p.Hand.Count < expected) p.Hand.Add(new CardData($"sync_back_{i}_{p.Hand.Count}", CardColor.Red, CardType.Number, 0, 0));
            }
        }

        private static void RemoveCardById(PlayerData player, string cardId)
        {
            if (player == null || player.Hand.Count == 0) return;
            for (int i = 0; i < player.Hand.Count; i++)
            {
                if (player.Hand[i].Id == cardId)
                {
                    player.Hand.RemoveAt(i);
                    return;
                }
            }
            if (!player.IsHuman)
            {
                player.Hand.RemoveAt(0);
            }
        }

        private static CardData CardFromDto(OnlineCardDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.id)) return null;
            return new CardData(dto.id, (CardColor)dto.c, (CardType)dto.t, dto.n, dto.p);
        }
    }
}
