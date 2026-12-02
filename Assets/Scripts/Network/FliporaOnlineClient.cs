using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Flipora.Core;
using UnityEngine;

namespace Flipora.Network
{
    [Serializable]
    public class OnlineMsgHeader
    {
        public string type;
    }

    [Serializable]
    public class OnlineCardDto
    {
        public string id;
        public int c;
        public int t;
        public int n;
        public int p;
    }

    [Serializable]
    public class OnlineSeatDto
    {
        public int seatIndex;
        public string clientId;
        public string name;
        public int avatarIndex;
        public int coins;
        public int level;
        public bool isBot;
        public OnlineCardDto[] hand;
    }

    [Serializable]
    public class OnlineRoomMemberDto
    {
        public string clientId;
        public int seatIndex;
        public string name;
        public int avatarIndex;
        public int coins;
        public int level;
        public bool isHost;
        public bool isBot;
    }

    [Serializable]
    public class OnlineQueuePlayerDto
    {
        public string name;
        public int avatarIndex;
        public int level;
    }

    [Serializable]
    public class OnlineStatsMsg
    {
        public string type;
        public int onlinePlayers;
        public int queuedPlayers;
        public int activeRooms;
        public string clientId;
        public string serverVersion;
        public string name;
        public int avatarIndex;
    }

    [Serializable]
    public class OnlineQueueMsg
    {
        public string type;
        public string queueKey;
        public string mode;
        public string city;
        public int entryCoins;
        public int queueSize;
        public int targetPlayers;
        public int onlinePlayers;
        public OnlineQueuePlayerDto[] players;
    }

    [Serializable]
    public class OnlineMatchFoundMsg
    {
        public string type;
        public string roomId;
        public string mode;
        public string city;
        public int entryCoins;
        public int yourSeatIndex;
        public OnlineRoomMemberDto[] opponents;
    }

    [Serializable]
    public class OnlineMatchStartMsg
    {
        public string type;
        public string roomId;
        public string mode;
        public string city;
        public int entryCoins;
        public bool isTeamMode;
        public string tableTheme;
        public int yourSeatIndex;
        public string yourClientId;
        public int currentTurnSeat;
        public bool isClockwise;
        public int activeColor;
        public OnlineCardDto topDiscard;
        public int drawPileCount;
        public OnlineSeatDto[] seats;
    }

    [Serializable]
    public class OnlineMatchEventMsg
    {
        public string type;
        public string kind;
        public int seq;
        public string roomId;
        public int actorSeat;
        public int currentTurnSeat;
        public bool isClockwise;
        public int activeColor;
        public OnlineCardDto topDiscard;
        public int drawPileCount;
        public int winnerSeat;
        public OnlineCardDto playedCard;
        public int chosenColor;
        public int prevColor;
        public int effectTargetSeat;
        public OnlineCardDto[] penaltyCards;
        public bool declaredUno;
        public OnlineCardDto drawnCard;
        public bool canPlayDrawn;
        public bool turnAdvanced;
        public string effectDesc;
        public string reason;
        public int[] seatsCardCount;
        public bool[] seatsUno;
        public bool[] seatsVulnerable;
        public int[] seatsFinishRank;
        public int finishedSeat;
        public int finishedRank;
    }

    [Serializable]
    public class OnlineRoomStateMsg
    {
        public string type;
        public string code;
        public string mode;
        public string status;
        public string hostClientId;
        public bool isHost;
        public int yourSeatIndex;
        public int maxPlayers;
        public bool isTeamMode;
        public int entryCoins;
        public string tableTheme;
        public int onlinePlayers;
        public OnlineRoomMemberDto[] members;
        public string message;
    }

    [Serializable]
    public class OnlineChatMsg
    {
        public string type;
        public string roomId;
        public int seatIndex;
        public string senderName;
        public string message;
        public long timestamp;
    }

    [Serializable]
    public class OnlineRematchStatusMsg
    {
        public string type;
        public string roomId;
        public int votes;
        public int needed;
    }

    [Serializable]
    public class OnlineErrorMsg
    {
        public string type;
        public string message;
        public string reason;
    }

    [Serializable]
    public class OnlineBotChatReplyMsg
    {
        public string type;
        public string requestId;
        public string botName;
        public string message;
        public string source;
    }

    /// <summary>
    /// Built-in .NET ClientWebSocket client linking Unity to Server/flipora_server.js.
    /// Safe against disabled domain reload via SubsystemRegistration reset.
    /// </summary>
    public class FliporaOnlineClient : MonoBehaviour
    {
        public const string DefaultServerUrl = "ws://127.0.0.1:8765";
        private const string PrefServerUrl = "Flipora_OnlineServerUrl_V1";

        private static FliporaOnlineClient _instance;
        private static bool _quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _quitting = false;
        }

        public static FliporaOnlineClient Instance
        {
            get
            {
                if (_quitting || !Application.isPlaying) return null;
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<FliporaOnlineClient>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[FliporaOnlineClient]");
                        _instance = go.AddComponent<FliporaOnlineClient>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public static bool IsUsingDefaultLocalhost =>
            string.Equals(ServerUrl, DefaultServerUrl, StringComparison.OrdinalIgnoreCase);

        public static string ServerUrl
        {
            get => PlayerPrefs.GetString(PrefServerUrl, DefaultServerUrl);
            set
            {
                string norm = NormalizeServerUrl(value);
                PlayerPrefs.SetString(PrefServerUrl, norm);
                PlayerPrefs.Save();
                if (_instance != null && _instance.IsConnected)
                {
                    _instance.Disconnect(notifyError: null);
                }
            }
        }

        public static string NormalizeServerUrl(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return DefaultServerUrl;
            string s = raw.Trim();
            if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                s = "wss://" + s.Substring(8);
            else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                s = "ws://" + s.Substring(7);
            else if (!s.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) &&
                     !s.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
                s = "ws://" + s;

            // Default port if host omits port on plain ws://
            if (Uri.TryCreate(s, UriKind.Absolute, out Uri uri) && uri.IsDefaultPort && s.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) && !s.Substring(5).Contains(":"))
            {
                s = s.TrimEnd('/') + ":8765";
            }
            return s;
        }

        private static bool IsPrivateLanHost(string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            return host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                   host.StartsWith("127.", StringComparison.Ordinal) ||
                   host.StartsWith("192.168.", StringComparison.Ordinal) ||
                   host.StartsWith("10.", StringComparison.Ordinal);
        }

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;
        public bool IsConnecting { get; private set; }
        public string ClientId { get; private set; } = string.Empty;
        public int OnlinePlayersCount { get; private set; }
        public string LastError { get; private set; } = string.Empty;
        public string ActiveRoomId { get; private set; } = string.Empty;
        public OnlineRoomStateMsg CurrentRoomState { get; private set; }

        public event Action<bool, string> OnConnectionChanged;
        public event Action<int, int, int> OnStatsUpdated;
        public event Action<OnlineQueueMsg> OnQueueUpdated;
        public event Action<OnlineMatchFoundMsg> OnMatchFound;
        public event Action<OnlineMatchStartMsg> OnMatchStarted;
        public event Action<OnlineMatchEventMsg> OnMatchEvent;
        public event Action<string> OnMoveRejected;
        public event Action<OnlineRoomStateMsg> OnRoomStateChanged;
        public event Action<string> OnRoomError;
        public event Action<OnlineChatMsg> OnChatReceived;
        public event Action<OnlineBotChatReplyMsg> OnBotChatReply;
        public event Action<OnlineRematchStatusMsg> OnRematchStatusChanged;

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<string> _rxQueue = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<string> _txQueue = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private readonly SemaphoreSlim _txSignal = new SemaphoreSlim(0);
        private readonly List<Action<bool, string>> _pendingConnectCallbacks = new List<Action<bool, string>>();
        private float _nextHeartbeatAt;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnApplicationQuit()
        {
            _quitting = true;
            DisposeSocketResources();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                DisposeSocketResources();
                _instance = null;
            }
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out Action act))
            {
                try { act?.Invoke(); }
                catch (Exception ex) { Debug.LogWarning($"[FliporaOnline] MainThread callback error: {ex.Message}"); }
            }

            while (_rxQueue.TryDequeue(out string rawJson))
            {
                DispatchJsonMessage(rawJson);
            }

            if (IsConnected && Time.realtimeSinceStartup >= _nextHeartbeatAt)
            {
                _nextHeartbeatAt = Time.realtimeSinceStartup + 10f;
                SendSimple("ping");
            }
        }

        public void EnsureConnected(Action<bool, string> onResult = null, float timeoutSeconds = 3.5f)
        {
            if (IsConnected)
            {
                SendHello();
                onResult?.Invoke(true, null);
                return;
            }

            if (!Application.isEditor && IsUsingDefaultLocalhost)
            {
                IsConnecting = false;
                LastError = string.Empty;
                onResult?.Invoke(false, "Offline practice mode active.");
                return;
            }

            if (onResult != null) _pendingConnectCallbacks.Add(onResult);
            if (IsConnecting) return;

            StartConnect(ServerUrl, timeoutSeconds);
        }

        public void Disconnect(string notifyError = null)
        {
            bool wasConnected = IsConnected;
            DisposeSocketResources();
            IsConnecting = false;
            ClientId = string.Empty;
            ActiveRoomId = string.Empty;
            CurrentRoomState = null;
            if (!string.IsNullOrEmpty(notifyError)) LastError = notifyError;
            if (wasConnected) OnConnectionChanged?.Invoke(false, notifyError);
        }

        private void StartConnect(string url, float timeoutSeconds)
        {
            DisposeSocketResources();
            IsConnecting = true;
            LastError = string.Empty;
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            string playerName = GameModeContext.Username;
            int avatarIdx = GameModeContext.SelectedAvatarIndex;
            int coins = GameModeContext.Coins;
            int level = GameModeContext.Level;

            Task.Run(async () =>
            {
                var ws = new ClientWebSocket();
                _ws = ws;
                try
                {
                    var uri = new Uri(url);
                    if (uri.IsLoopback || IsPrivateLanHost(uri.Host))
                    {
                        ws.Options.Proxy = null;
                    }
                    using (var connectTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        connectTimeoutCts.CancelAfter(TimeSpan.FromSeconds(Mathf.Clamp(timeoutSeconds, 1.5f, 10f)));
                        await ws.ConnectAsync(uri, connectTimeoutCts.Token);
                    }

                    _mainThreadQueue.Enqueue(() =>
                    {
                        IsConnecting = false;
                        _nextHeartbeatAt = Time.realtimeSinceStartup + 10f;
                        SendHello(playerName, avatarIdx, coins, level);
                        ResolvePendingConnectCallbacks(true, null);
                        OnConnectionChanged?.Invoke(true, null);
                    });

                    var sendTask = Task.Run(() => SendLoopAsync(ws, ct), ct);
                    var recvTask = Task.Run(() => ReceiveLoopAsync(ws, ct), ct);
                    await Task.WhenAny(sendTask, recvTask);
                }
                catch (OperationCanceledException)
                {
                    _mainThreadQueue.Enqueue(() => HandleConnectionFailure($"Server connection timed out ({url})"));
                }
                catch (Exception ex)
                {
                    string errMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                    _mainThreadQueue.Enqueue(() => HandleConnectionFailure(errMsg));
                }
            }, ct);
        }

        private void HandleConnectionFailure(string err)
        {
            bool wasConnected = IsConnected;
            DisposeSocketResources();
            IsConnecting = false;
            LastError = string.IsNullOrEmpty(err) ? "Unable to reach online server." : err;
            ResolvePendingConnectCallbacks(false, LastError);
            if (wasConnected || !string.IsNullOrEmpty(LastError))
                OnConnectionChanged?.Invoke(false, LastError);
        }

        private void ResolvePendingConnectCallbacks(bool ok, string err)
        {
            if (_pendingConnectCallbacks.Count == 0) return;
            var list = new List<Action<bool, string>>(_pendingConnectCallbacks);
            _pendingConnectCallbacks.Clear();
            foreach (var cb in list)
            {
                try { cb?.Invoke(ok, err); }
                catch (Exception ex) { Debug.LogWarning($"[FliporaOnline] Connect callback exception: {ex.Message}"); }
            }
        }

        private async Task SendLoopAsync(ClientWebSocket ws, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                await _txSignal.WaitAsync(ct);
                while (_txQueue.TryDequeue(out string json))
                {
                    if (ws.State != WebSocketState.Open || ct.IsCancellationRequested) break;
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
                }
            }
        }

        private async Task ReceiveLoopAsync(ClientWebSocket ws, CancellationToken ct)
        {
            byte[] buf = new byte[8192];
            using (var ms = new MemoryStream())
            {
                while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
                {
                    ms.SetLength(0);
                    WebSocketReceiveResult res;
                    do
                    {
                        res = await ws.ReceiveAsync(new ArraySegment<byte>(buf), ct);
                        if (res.MessageType == WebSocketMessageType.Close)
                        {
                            _mainThreadQueue.Enqueue(() => HandleConnectionFailure("Disconnected from server."));
                            return;
                        }
                        if (res.Count > 0) ms.Write(buf, 0, res.Count);
                    }
                    while (!res.EndOfMessage && !ct.IsCancellationRequested);

                    if (res.MessageType == WebSocketMessageType.Text && ms.Length > 0)
                    {
                        string text = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                        _rxQueue.Enqueue(text);
                    }
                }
            }
            if (!ct.IsCancellationRequested)
                _mainThreadQueue.Enqueue(() => HandleConnectionFailure("Server closed connection."));
        }

        private void DisposeSocketResources()
        {
            try { _cts?.Cancel(); } catch { }
            try { _ws?.Abort(); } catch { }
            try { _ws?.Dispose(); } catch { }
            try { _cts?.Dispose(); } catch { }
            _ws = null;
            _cts = null;
            while (_txQueue.TryDequeue(out _)) { }
        }

        private void EnqueueSend(object dto)
        {
            if (!IsConnected || dto == null) return;
            string json = JsonUtility.ToJson(dto);
            _txQueue.Enqueue(json);
            _txSignal.Release();
        }

        private void SendSimple(string type)
        {
            EnqueueSend(new ReqSimple { type = type });
        }

        // =====================================================================
        // PUBLIC PROTOCOL API
        // =====================================================================

        public void SendHello(string playerName = null, int? avatarIdx = null, int? coins = null, int? level = null)
        {
            EnqueueSend(new ReqHello
            {
                type = "hello",
                name = string.IsNullOrEmpty(playerName) ? GameModeContext.Username : playerName,
                avatarIndex = avatarIdx ?? GameModeContext.SelectedAvatarIndex,
                coins = coins ?? GameModeContext.Coins,
                level = level ?? GameModeContext.Level
            });
        }

        public void RequestStats() => SendSimple("get_stats");

        public void JoinQueue(MatchModeType mode, string city, int entryCoins, int targetPlayers)
        {
            EnsureConnected((ok, _) =>
            {
                if (!ok) return;
                EnqueueSend(new ReqQueueJoin
                {
                    type = "queue_join",
                    mode = mode.ToString(),
                    city = city ?? "NEW DELHI",
                    entryCoins = Mathf.Max(0, entryCoins),
                    targetPlayers = Mathf.Clamp(targetPlayers, 2, 10)
                });
            });
        }

        public void LeaveQueue()
        {
            if (IsConnected) SendSimple("queue_leave");
        }

        public void FillQueueWithBots()
        {
            if (IsConnected) SendSimple("queue_fill_bots");
        }

        public void CreateRoom(string code, int maxPlayers, bool isTeamMode, int entryCoins, string tableTheme)
        {
            EnsureConnected((ok, err) =>
            {
                if (!ok) { OnRoomError?.Invoke(err ?? "Cannot connect to server."); return; }
                EnqueueSend(new ReqCreateRoom
                {
                    type = "create_room",
                    code = code ?? string.Empty,
                    maxPlayers = Mathf.Clamp(maxPlayers, 2, 20),
                    isTeamMode = isTeamMode,
                    entryCoins = Mathf.Max(0, entryCoins),
                    tableTheme = tableTheme ?? "Auto"
                });
            });
        }

        public void JoinRoom(string code)
        {
            EnsureConnected((ok, err) =>
            {
                if (!ok) { OnRoomError?.Invoke(err ?? "Cannot connect to server."); return; }
                EnqueueSend(new ReqJoinRoom { type = "join_room", code = (code ?? "").Trim().ToUpperInvariant() });
            });
        }

        public void UpdateRoom(int maxPlayers, bool isTeamMode, int entryCoins, string tableTheme)
        {
            if (!IsConnected) return;
            EnqueueSend(new ReqUpdateRoom
            {
                type = "update_room",
                maxPlayers = Mathf.Clamp(maxPlayers, 2, 20),
                isTeamMode = isTeamMode,
                entryCoins = Mathf.Max(0, entryCoins),
                tableTheme = tableTheme ?? "Auto"
            });
        }

        public void StartRoom(bool fillBots)
        {
            if (!IsConnected) { OnRoomError?.Invoke("Not connected to server."); return; }
            EnqueueSend(new ReqStartRoom { type = "start_room", fillBots = fillBots });
        }

        public void LeaveRoom()
        {
            ActiveRoomId = string.Empty;
            CurrentRoomState = null;
            if (IsConnected) SendSimple("leave_room");
        }

        public void SendPlayCard(string roomId, string cardId, int chosenColor, bool declareUno)
        {
            EnqueueSend(new ReqPlayCard
            {
                type = "move_play",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId,
                cardId = cardId,
                chosenColor = chosenColor,
                declareUno = declareUno
            });
        }

        public void SendDrawCard(string roomId)
        {
            EnqueueSend(new ReqRoomAction
            {
                type = "move_draw",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId
            });
        }

        public void SendPassTurn(string roomId)
        {
            EnqueueSend(new ReqRoomAction
            {
                type = "move_pass",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId
            });
        }

        public void SendDeclareUno(string roomId)
        {
            EnqueueSend(new ReqRoomAction
            {
                type = "declare_uno",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId
            });
        }

        public void SendChallengeUno(string roomId, int targetSeat)
        {
            EnqueueSend(new ReqChallengeUno
            {
                type = "challenge_uno",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId,
                targetSeat = targetSeat
            });
        }

        public void SendChat(string roomId, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            EnqueueSend(new ReqChat
            {
                type = "chat",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId,
                message = message.Trim()
            });
        }

        public void SendRematch(string roomId)
        {
            EnqueueSend(new ReqRoomAction
            {
                type = "rematch",
                roomId = string.IsNullOrEmpty(roomId) ? ActiveRoomId : roomId
            });
        }

        public void RequestBotChat(string requestId, string botName, string playerName, string city, string eventType, string gameContext, string userMessage, string[] recentHistory)
        {
            if (!IsConnected) return;
            EnqueueSend(new ReqBotChat
            {
                type = "bot_chat_request",
                requestId = requestId ?? string.Empty,
                botName = botName ?? "Aanya",
                playerName = playerName ?? "Player",
                city = city ?? "Practice",
                eventType = eventType ?? "user_chat",
                gameContext = gameContext ?? string.Empty,
                userMessage = userMessage ?? string.Empty,
                recentHistory = recentHistory ?? Array.Empty<string>()
            });
        }

        // =====================================================================
        // INBOUND MESSAGE DISPATCH (Unity Main Thread)
        // =====================================================================

        private void DispatchJsonMessage(string rawJson)
        {
            OnlineMsgHeader hdr;
            try
            {
                hdr = JsonUtility.FromJson<OnlineMsgHeader>(rawJson);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FliporaOnline] Bad JSON frame: {ex.Message}");
                return;
            }
            if (hdr == null || string.IsNullOrEmpty(hdr.type)) return;

            switch (hdr.type)
            {
                case "welcome":
                case "hello_ack":
                case "online_stats":
                {
                    var m = JsonUtility.FromJson<OnlineStatsMsg>(rawJson);
                    if (!string.IsNullOrEmpty(m.clientId)) ClientId = m.clientId;
                    OnlinePlayersCount = m.onlinePlayers;
                    OnStatsUpdated?.Invoke(m.onlinePlayers, m.queuedPlayers, m.activeRooms);
                    break;
                }
                case "queue_joined":
                case "queue_update":
                case "queue_left":
                {
                    var m = JsonUtility.FromJson<OnlineQueueMsg>(rawJson);
                    OnlinePlayersCount = m.onlinePlayers;
                    OnQueueUpdated?.Invoke(m);
                    break;
                }
                case "match_found":
                {
                    var m = JsonUtility.FromJson<OnlineMatchFoundMsg>(rawJson);
                    ActiveRoomId = m.roomId;
                    OnMatchFound?.Invoke(m);
                    break;
                }
                case "match_start":
                {
                    var m = JsonUtility.FromJson<OnlineMatchStartMsg>(rawJson);
                    ActiveRoomId = m.roomId;
                    GameModeContext.SetOnlineMatch(m);
                    OnMatchStarted?.Invoke(m);
                    break;
                }
                case "match_event":
                {
                    var m = JsonUtility.FromJson<OnlineMatchEventMsg>(rawJson);
                    OnMatchEvent?.Invoke(m);
                    break;
                }
                case "move_rejected":
                {
                    var m = JsonUtility.FromJson<OnlineErrorMsg>(rawJson);
                    OnMoveRejected?.Invoke(!string.IsNullOrEmpty(m.reason) ? m.reason : m.message);
                    break;
                }
                case "room_state":
                {
                    var m = JsonUtility.FromJson<OnlineRoomStateMsg>(rawJson);
                    ActiveRoomId = m.code;
                    CurrentRoomState = m;
                    OnlinePlayersCount = m.onlinePlayers;
                    OnRoomStateChanged?.Invoke(m);
                    break;
                }
                case "room_left":
                {
                    ActiveRoomId = string.Empty;
                    CurrentRoomState = null;
                    OnRoomStateChanged?.Invoke(new OnlineRoomStateMsg { type = "room_left", status = "left" });
                    break;
                }
                case "room_error":
                {
                    var m = JsonUtility.FromJson<OnlineErrorMsg>(rawJson);
                    OnRoomError?.Invoke(!string.IsNullOrEmpty(m.message) ? m.message : "Room request failed.");
                    break;
                }
                case "chat_message":
                {
                    var m = JsonUtility.FromJson<OnlineChatMsg>(rawJson);
                    OnChatReceived?.Invoke(m);
                    break;
                }
                case "bot_chat_reply":
                {
                    var m = JsonUtility.FromJson<OnlineBotChatReplyMsg>(rawJson);
                    OnBotChatReply?.Invoke(m);
                    break;
                }
                case "rematch_status":
                {
                    var m = JsonUtility.FromJson<OnlineRematchStatusMsg>(rawJson);
                    OnRematchStatusChanged?.Invoke(m);
                    break;
                }
                case "error":
                {
                    var m = JsonUtility.FromJson<OnlineErrorMsg>(rawJson);
                    Debug.LogWarning($"[FliporaOnline] Server error: {m.message}");
                    break;
                }
            }
        }

        [Serializable] private class ReqSimple { public string type; }
        [Serializable] private class ReqHello { public string type; public string name; public int avatarIndex; public int coins; public int level; }
        [Serializable] private class ReqQueueJoin { public string type; public string mode; public string city; public int entryCoins; public int targetPlayers; }
        [Serializable] private class ReqCreateRoom { public string type; public string code; public int maxPlayers; public bool isTeamMode; public int entryCoins; public string tableTheme; }
        [Serializable] private class ReqJoinRoom { public string type; public string code; }
        [Serializable] private class ReqUpdateRoom { public string type; public int maxPlayers; public bool isTeamMode; public int entryCoins; public string tableTheme; }
        [Serializable] private class ReqStartRoom { public string type; public bool fillBots; }
        [Serializable] private class ReqPlayCard { public string type; public string roomId; public string cardId; public int chosenColor; public bool declareUno; }
        [Serializable] private class ReqRoomAction { public string type; public string roomId; }
        [Serializable] private class ReqChallengeUno { public string type; public string roomId; public int targetSeat; }
        [Serializable] private class ReqChat { public string type; public string roomId; public string message; }
        [Serializable] private class ReqBotChat { public string type; public string requestId; public string botName; public string playerName; public string city; public string eventType; public string gameContext; public string userMessage; public string[] recentHistory; }
    }
}
