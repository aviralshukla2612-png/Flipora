using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Flipora.Core;
using Flipora.Network;
using UnityEngine;
using UnityEngine.Networking;

namespace Flipora.Gameplay
{
    public struct BotChatRequest
    {
        public string BotName;
        public string PlayerName;
        public string CityName;
        public string EventType;     // "opener", "user_chat", "bot_attacked_human", "human_attacked_bot", "uno"
        public string GameContext;
        public string UserMessage;
        public string[] RecentHistory;
    }

    /// <summary>
    /// Generates realistic, non-cringe conversational replies for the 10 Indian female AI opponents:
    ///   1) Server-side Gemini proxy (`bot_chat_request`, keeps API keys off Android/iOS bundles)
    ///   2) Optional local Gemini Interactions REST API (`gemini-3.5-flash-lite`) when offline & dev key provided
    ///   3) Context-aware Indian persona banter fallback
    /// </summary>
    public class BotChatDirector : MonoBehaviour
    {
        private const string PrefLocalGeminiKey = "Flipora_GeminiDevApiKey_V1";
        private const string GeminiInteractionsEndpoint = "https://generativelanguage.googleapis.com/v1/interactions";
        private const string GeminiModel = "gemini-3.5-flash-lite";

        public static string LocalDevGeminiApiKey
        {
            get => PlayerPrefs.GetString(PrefLocalGeminiKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(PrefLocalGeminiKey, string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim());
                PlayerPrefs.Save();
            }
        }

        private readonly Dictionary<string, int> _lastPoolIndex = new Dictionary<string, int>();
        private int _reqCounter = 1;

        private static readonly Dictionary<string, string> s_personaVibes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Aanya",  "Mumbai witty, warm, light Hinglish teasing" },
            { "Kiara",  "confident card shark, sharp playful comebacks" },
            { "Meera",  "poised, clever strategist, dry witty charm" },
            { "Riya",   "cheerful, upbeat, friendly laugh" },
            { "Ananya", "competitive grandmaster, hates getting skipped" },
            { "Diya",   "chill late-night gamer, relaxed humor" },
            { "Sana",   "polite Lucknow charm with warm subtle wit" },
            { "Kavya",  "bold risk-taker, loves Wild plays" },
            { "Tara",   "upbeat, playful rival energy" },
            { "Ishita", "cool poker-face strategist with half-smile teasing" }
        };

        private static readonly string[] s_greetingLines =
        {
            "Hey! Let's see what you've got tonight",
            "Ready? Don't go easy on me yaar",
            "Chalo, let's play a proper game",
            "Good luck! May the better hand win :)",
            "Alright, show me your best cards"
        };

        private static readonly string[] s_playfulBanterLines =
        {
            "Smooth try, focus on your cards first :)",
            "Acha ji? Beat me on the table first",
            "Nice charm, let's see if your luck matches",
            "Hahaha okay, coffee on winner then?",
            "Distracting me won't save your cards!"
        };

        private static readonly string[] s_botAttackedHumanLines =
        {
            "Had to do it, sorry not sorry :)",
            "Caught you at just the right moment!",
            "Keep those extra cards safe for me",
            "Wait, don't look at me like that haha",
            "That card was waiting for you"
        };

        private static readonly string[] s_humanAttackedBotLines =
        {
            "Arre yaar, why me specifically?",
            "Okay that hurt, remembering that one!",
            "Seriously? Just wait for my next turn",
            "Smooth move, not bad at all",
            "Alright, now it's personal haha"
        };

        private static readonly string[] s_unoLines =
        {
            "Down to the wire now, watch closely",
            "Last card already? Hold on yaar!",
            "Don't blink or this ends fast",
            "Close finish coming up :)",
            "One card left, pressure's on!"
        };

        private static readonly string[] s_casualLines =
        {
            "Haha nice one!",
            "Wait, I'm actually thinking here",
            "Okay that was clever, I'll admit",
            "Your move looks dangerous right now",
            "Not bad! Let's see where this goes"
        };

        public Coroutine RequestReply(BotChatRequest req, Action<string, string> onCompleted)
        {
            return StartCoroutine(ResolveReplyCoroutine(req, onCompleted));
        }

        private IEnumerator ResolveReplyCoroutine(BotChatRequest req, Action<string, string> onCompleted)
        {
            string fallback = PickNaturalPersonaReply(req);

            // 1. Try server-hosted Gemini proxy first (safe for Play Store builds — no key on device)
            var net = FliporaOnlineClient.Instance;
            if (net != null && net.IsConnected)
            {
                string reqId = $"bc_{_reqCounter++}";
                OnlineBotChatReplyMsg serverReply = null;
                void HandleReply(OnlineBotChatReplyMsg msg)
                {
                    if (msg != null && msg.requestId == reqId)
                        serverReply = msg;
                }

                net.OnBotChatReply += HandleReply;
                net.RequestBotChat(reqId, req.BotName, req.PlayerName, req.CityName, req.EventType, req.GameContext, req.UserMessage, req.RecentHistory);

                float waited = 0f;
                while (serverReply == null && waited < 3.8f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                net.OnBotChatReply -= HandleReply;

                if (serverReply != null && !string.IsNullOrWhiteSpace(serverReply.message))
                {
                    onCompleted?.Invoke(serverReply.message.Trim(), serverReply.source ?? "server");
                    yield break;
                }
            }

            // 2. If offline and developer provided an optional local key in Settings, call Gemini Interactions v1 API directly
            string devKey = LocalDevGeminiApiKey;
            if (!string.IsNullOrEmpty(devKey))
            {
                string geminiReply = null;
                yield return CallDirectGeminiCoroutine(req, devKey, txt => geminiReply = txt);
                if (!string.IsNullOrWhiteSpace(geminiReply))
                {
                    onCompleted?.Invoke(geminiReply, "gemini-direct");
                    yield break;
                }
            }

            // 3. Fast natural persona fallback
            onCompleted?.Invoke(fallback, "persona");
        }

        private IEnumerator CallDirectGeminiCoroutine(BotChatRequest req, string apiKey, Action<string> onResult)
        {
            string cleanBot = StripRoleSuffix(req.BotName);
            string vibe = s_personaVibes.TryGetValue(cleanBot, out string v)
                ? v
                : "warm, witty young Indian card player";

            string systemPrompt =
                $"You are {cleanBot}, a real young Indian woman ({vibe}) playing a card game (Flipora card rules) against {req.PlayerName} in {req.CityName}. " +
                "Reply naturally like texting across a card table: warm, witty, subtly charming, grounded in the game. " +
                "Rules: 1) Keep reply 4-12 words (under 80 ASCII chars). 2) Casual Indian English with at most one natural Hindi/Hinglish word (like yaar, arre, chalo, acha). " +
                "3) NEVER use cringey pickup lines, 'hey handsome', 'bad boy', or Unicode emojis (use ':)' at most). 4) Output ONLY the chat text.";

            string hist = (req.RecentHistory != null && req.RecentHistory.Length > 0)
                ? $"Recent chat:\n{string.Join("\n", req.RecentHistory)}\n"
                : string.Empty;

            string userInput =
                $"{hist}Board state: {req.GameContext}\nEvent: {req.EventType}\n" +
                (!string.IsNullOrWhiteSpace(req.UserMessage)
                    ? $"{req.PlayerName} just said: \"{req.UserMessage}\". Reply directly."
                    : "Give one brief natural reaction to what just happened.");

            var payload = new GeminiCreateInteractionReq
            {
                model = GeminiModel,
                system_instruction = systemPrompt,
                input = userInput,
                store = false,
                generation_config = new GeminiGenConfigDto { max_output_tokens = 56 }
            };

            byte[] bodyBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using (var webReq = new UnityWebRequest(GeminiInteractionsEndpoint, UnityWebRequest.kHttpVerbPOST))
            {
                webReq.uploadHandler = new UploadHandlerRaw(bodyBytes);
                webReq.downloadHandler = new DownloadHandlerBuffer();
                webReq.timeout = 4;
                webReq.SetRequestHeader("Content-Type", "application/json");
                webReq.SetRequestHeader("x-goog-api-key", apiKey);

                yield return webReq.SendWebRequest();

                if (webReq.result == UnityWebRequest.Result.Success && webReq.downloadHandler != null)
                {
                    string extracted = ExtractGeminiInteractionText(webReq.downloadHandler.text);
                    onResult?.Invoke(extracted);
                    yield break;
                }
            }
            onResult?.Invoke(null);
        }

        public static string ExtractGeminiInteractionText(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson)) return null;
            try
            {
                var resp = JsonUtility.FromJson<GeminiInteractionResp>(rawJson);
                if (resp == null) return null;

                string found = null;
                if (resp.steps != null)
                {
                    for (int i = resp.steps.Length - 1; i >= 0; i--)
                    {
                        var st = resp.steps[i];
                        if (st != null && st.type == "model_output" && st.content != null)
                        {
                            for (int k = 0; k < st.content.Length; k++)
                            {
                                if (st.content[k] != null && st.content[k].type == "text" && !string.IsNullOrWhiteSpace(st.content[k].text))
                                {
                                    found = st.content[k].text;
                                    break;
                                }
                            }
                        }
                        if (!string.IsNullOrEmpty(found)) break;
                    }
                }
                if (string.IsNullOrEmpty(found) && resp.outputs != null)
                {
                    for (int i = resp.outputs.Length - 1; i >= 0; i--)
                    {
                        if (resp.outputs[i] != null && !string.IsNullOrWhiteSpace(resp.outputs[i].text))
                        {
                            found = resp.outputs[i].text;
                            break;
                        }
                    }
                }
                return SanitizeAsciiForTmp(found, 90);
            }
            catch
            {
                return null;
            }
        }

        public static string SanitizeAsciiForTmp(string raw, int maxLen = 90)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string s = raw.Trim().Trim('"', '\'');
            var sb = new StringBuilder(Math.Min(s.Length, maxLen));
            for (int i = 0; i < s.Length && sb.Length < maxLen; i++)
            {
                char ch = s[i];
                if (ch >= 32 && ch <= 126) sb.Append(ch);
            }
            return sb.ToString().Trim();
        }

        private string PickNaturalPersonaReply(BotChatRequest req)
        {
            string low = string.IsNullOrEmpty(req.UserMessage) ? string.Empty : req.UserMessage.ToLowerInvariant();
            string poolKey;
            string[] pool;

            if (!string.IsNullOrEmpty(low))
            {
                if (low.Contains("hi") || low.Contains("hey") || low.Contains("hello") || low.Contains("luck"))
                {
                    poolKey = "greet"; pool = s_greetingLines;
                }
                else if (low.Contains("cute") || low.Contains("pretty") || low.Contains("coffee") ||
                         low.Contains("chai") || low.Contains("smile") || low.Contains("date") ||
                         low.Contains("like u") || low.Contains("like you"))
                {
                    poolKey = "playful"; pool = s_playfulBanterLines;
                }
                else if (low.Contains("+4") || low.Contains("+2") || low.Contains("skip") || low.Contains("unfair"))
                {
                    poolKey = "hit"; pool = s_humanAttackedBotLines;
                }
                else
                {
                    poolKey = "casual"; pool = s_casualLines;
                }
            }
            else if (req.EventType == "opener") { poolKey = "greet"; pool = s_greetingLines; }
            else if (req.EventType == "bot_attacked_human") { poolKey = "bot_hit"; pool = s_botAttackedHumanLines; }
            else if (req.EventType == "human_attacked_bot") { poolKey = "hit"; pool = s_humanAttackedBotLines; }
            else if (req.EventType == "uno") { poolKey = "uno"; pool = s_unoLines; }
            else { poolKey = "casual"; pool = s_casualLines; }

            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (_lastPoolIndex.TryGetValue(poolKey, out int prevIdx) && pool.Length > 1 && idx == prevIdx)
            {
                idx = (idx + 1) % pool.Length;
            }
            _lastPoolIndex[poolKey] = idx;
            return pool[idx];
        }

        private static string StripRoleSuffix(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Aanya";
            int paren = name.IndexOf('(');
            return paren > 0 ? name.Substring(0, paren).Trim() : name.Trim();
        }

        [Serializable] private class GeminiCreateInteractionReq { public string model; public string system_instruction; public string input; public bool store; public GeminiGenConfigDto generation_config; }
        [Serializable] private class GeminiGenConfigDto { public int max_output_tokens; }
        [Serializable] private class GeminiInteractionResp { public GeminiStepDto[] steps; public GeminiContentDto[] outputs; }
        [Serializable] private class GeminiStepDto { public string type; public GeminiContentDto[] content; }
        [Serializable] private class GeminiContentDto { public string type; public string text; }
    }
}
