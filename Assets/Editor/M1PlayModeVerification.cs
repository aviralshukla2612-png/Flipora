using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Gameplay;
using Flipora.UI.Gameplay;

namespace Flipora.EditorTools
{
    [InitializeOnLoad]
    public static class M1PlayModeVerification
    {
        private const string KeyActive = "Flipora_M1_Verify_Active";
        private const string KeyAllPassed = "Flipora_M1_Verify_AllPassed";
        private const string KeyPhase = "Flipora_M1_Verify_Phase";
        private const string KeyPhaseStartTime = "Flipora_M1_Verify_PhaseStart";
        private const string KeyGlobalStartTime = "Flipora_M1_Verify_GlobalStart";
        private const string KeyPassCount = "Flipora_M1_Verify_PassCount";
        private const string KeyFailCount = "Flipora_M1_Verify_FailCount";
        private const string KeyLogs = "Flipora_M1_Verify_Logs";

        // Runtime tracking (persisted across frames while in PlayMode; DisableDomainReload=1)
        private static int[] s_prevCounts = new int[4];
        private static readonly HashSet<int>[] s_observedCounts =
        {
            new HashSet<int>(), new HashSet<int>(), new HashSet<int>(), new HashSet<int>()
        };
        private static bool s_checkedPreDealZero;

        private static float s_humanStartFill;
        private static float s_humanPrevFill;
        private static float s_humanMinFill;

        private static float s_ai0StartFill;
        private static float s_ai0PrevFill;
        private static float s_ai0MinFill;
        private static bool s_ai0Observed;

        private static bool s_rematchCheckedPreDealZero;

        static M1PlayModeVerification()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnEditorUpdate;
        }

        [MenuItem("FLIPORA/Tests/Run M1 PlayMode Verification")]
        public static void RunPlayModeVerification()
        {
            // Prevent FliporaMasterSetup from triggering an auto-rebuild into 02_MainMenu during PlayMode
            SessionState.SetBool("Flipora_AutoRebuild_V11_Done", true);

            ResetSessionState();
            SessionState.SetBool(KeyActive, true);
            SessionState.SetBool(KeyAllPassed, true);
            SessionState.SetInt(KeyPhase, 0);
            SessionState.SetFloat(KeyGlobalStartTime, (float)EditorApplication.timeSinceStartup);
            SessionState.SetFloat(KeyPhaseStartTime, (float)EditorApplication.timeSinceStartup);

            EditorSceneManager.OpenScene("Assets/Scenes/03_Gameplay.unity", OpenSceneMode.Single);

            // (a) EditMode defaults before PlayMode
            VerifyEditModeDefaults();

            Debug.Log("[M1PlayModeVerification] Entering PlayMode on 03_Gameplay.unity...");
            EditorApplication.EnterPlaymode();
        }

        private static void ResetSessionState()
        {
            SessionState.SetBool(KeyActive, false);
            SessionState.SetBool(KeyAllPassed, false);
            SessionState.SetInt(KeyPhase, 0);
            SessionState.SetInt(KeyPassCount, 0);
            SessionState.SetInt(KeyFailCount, 0);
            SessionState.SetString(KeyLogs, string.Empty);

            ResetDealTracking();
            s_humanStartFill = 0f;
            s_humanPrevFill = 1f;
            s_humanMinFill = 1f;
            s_ai0StartFill = 0f;
            s_ai0PrevFill = 1f;
            s_ai0MinFill = 1f;
            s_ai0Observed = false;
            s_rematchCheckedPreDealZero = false;
        }

        private static void ResetDealTracking()
        {
            s_checkedPreDealZero = false;
            for (int i = 0; i < 4; i++)
            {
                s_prevCounts[i] = 0;
                s_observedCounts[i].Clear();
            }
        }

        private static void RecordAssert(bool condition, string name, string details = "")
        {
            int pass = SessionState.GetInt(KeyPassCount, 0);
            int fail = SessionState.GetInt(KeyFailCount, 0);
            string logs = SessionState.GetString(KeyLogs, string.Empty);

            string line;
            if (condition)
            {
                pass++;
                line = $"[PASS] {name}";
                Debug.Log($"[M1PlayModeVerification] {line}");
            }
            else
            {
                fail++;
                SessionState.SetBool(KeyAllPassed, false);
                line = $"[FAIL] {name}: {details}";
                Debug.LogError($"[M1PlayModeVerification] {line}");
            }

            SessionState.SetInt(KeyPassCount, pass);
            SessionState.SetInt(KeyFailCount, fail);
            SessionState.SetString(KeyLogs, logs + line + "\n");
        }

        private static void VerifyEditModeDefaults()
        {
            var view = UnityEngine.Object.FindFirstObjectByType<GameplayScreenView>();
            RecordAssert(view != null, "EditMode: GameplayScreenView present in 03_Gameplay.unity");
            if (view == null) return;

            var hand = view._playerHand;
            RecordAssert(hand != null, "EditMode: PlayerHandView wired");
            if (hand != null)
            {
                int activeHandCards = CountActiveHandCards(hand);
                RecordAssert(activeHandCards == 0, "EditMode: Player_Hand has 0 active cards", $"Found {activeHandCards}");
            }

            RecordAssert(view._playerSeats != null && view._playerSeats.Length == 4, "EditMode: 4 PlayerSeatHUDViews wired");
            if (view._playerSeats != null)
            {
                for (int i = 0; i < view._playerSeats.Length; i++)
                {
                    var seat = view._playerSeats[i];
                    RecordAssert(seat != null, $"EditMode: Seat {i} exists");
                    if (seat == null) continue;

                    string expectedTxt = (i == 3) ? "0 Cards" : "0";
                    RecordAssert(seat._cardCountText != null && seat._cardCountText.text == expectedTxt,
                        $"EditMode: Seat {i} card count text is '{expectedTxt}'",
                        $"Got '{seat._cardCountText?.text}'");

                    var ring = seat._activeTurnGlow;
                    RecordAssert(ring != null && ring.type == Image.Type.Filled && ring.fillMethod == Image.FillMethod.Radial360,
                        $"EditMode: Seat {i} Turn_Glow_Ring is Filled + Radial360",
                        $"type={ring?.type}, method={ring?.fillMethod}");
                    RecordAssert(ring != null && !ring.gameObject.activeSelf,
                        $"EditMode: Seat {i} Turn_Glow_Ring is inactive before PlayMode");
                }
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(KeyActive, false)) return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                SessionState.SetFloat(KeyPhaseStartTime, (float)EditorApplication.timeSinceStartup);
                ResetDealTracking();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                bool allPassed = SessionState.GetBool(KeyAllPassed, false);
                int pass = SessionState.GetInt(KeyPassCount, 0);
                int fail = SessionState.GetInt(KeyFailCount, 0);
                string logs = SessionState.GetString(KeyLogs, string.Empty);

                WriteReport(allPassed, pass, fail, logs);

                SessionState.SetBool(KeyActive, false);
                Debug.Log($"[M1PlayModeVerification] FINISHED: {pass} PASSED, {fail} FAILED (AllPassed={allPassed}).");

                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(allPassed && fail == 0 ? 0 : 1);
                }
            }
        }

        private static void OnEditorUpdate()
        {
            if (!SessionState.GetBool(KeyActive, false) || !EditorApplication.isPlaying) return;

            float now = (float)EditorApplication.timeSinceStartup;
            float globalStart = SessionState.GetFloat(KeyGlobalStartTime, now);
            if (now - globalStart > 45f)
            {
                RecordAssert(false, "Watchdog: Verification completed within 45s", $"Timed out at phase {SessionState.GetInt(KeyPhase, 0)}");
                EditorApplication.isPlaying = false;
                return;
            }

            var gm = GameManager.Instance;
            var view = UnityEngine.Object.FindFirstObjectByType<GameplayScreenView>();
            if (gm == null || view == null) return;

            int phase = SessionState.GetInt(KeyPhase, 0);
            float phaseElapsed = now - SessionState.GetFloat(KeyPhaseStartTime, now);

            switch (phase)
            {
                case 0: // Wait for initial GamePhase.Dealing & verify pre-deal 0 counts
                    if (gm.CurrentPhase == GamePhase.Dealing)
                    {
                        if (!s_checkedPreDealZero)
                        {
                            s_checkedPreDealZero = true;
                            int activeHand = CountActiveHandCards(view._playerHand);
                            RecordAssert(activeHand == 0, "PlayMode R1: 0 active hand cards at deal start", $"Got {activeHand}");
                            RecordAssert(!gm.IsTimerRunning, "PlayMode R1: Turn timer not running during Dealing");
                            for (int i = 0; i < 4; i++)
                            {
                                int cnt = view._playerSeats[i].CardCount;
                                RecordAssert(cnt == 0, $"PlayMode R1: Seat {i} starts at 0 cards before first arrival", $"Got {cnt}");
                                RecordAssert(!view._playerSeats[i]._activeTurnGlow.gameObject.activeInHierarchy,
                                    $"PlayMode R2: Seat {i} ring inactive during Dealing");
                            }
                        }
                        AdvancePhase(1, now);
                    }
                    else if (gm.CurrentPhase == GamePhase.TurnActive && phaseElapsed > 1.0f)
                    {
                        RecordAssert(false, "PlayMode R1: GameManager entered Dealing phase before TurnActive", "Skipped Dealing phase!");
                        AdvancePhase(6, now);
                    }
                    break;

                case 1: // Monitor sequential dealing 0 -> ... -> 7
                    if (gm.CurrentPhase == GamePhase.Dealing)
                    {
                        var vsStartBtn = GameObject.Find("Btn_StartMatch")?.GetComponent<UnityEngine.UI.Button>();
                        if (vsStartBtn != null && vsStartBtn.gameObject.activeInHierarchy && vsStartBtn.interactable)
                        {
                            vsStartBtn.onClick.Invoke();
                        }
                        SampleDealingProgress(view);
                    }
                    else if (gm.CurrentPhase == GamePhase.TurnActive)
                    {
                        VerifyPostDeal(gm, view, "InitialDeal");
                        AdvancePhase(2, now);
                    }
                    break;

                case 2: // Single-click Card_Dynamic_6 test (no auto-play!)
                    VerifySingleClickCardDynamic6(gm, view);
                    // Initialize Seat 3 timer drain tracking
                    s_humanStartFill = view._playerSeats[3]._activeTurnGlow.fillAmount;
                    s_humanPrevFill = s_humanStartFill;
                    s_humanMinFill = s_humanStartFill;
                    RecordAssert(view._playerSeats[3]._activeTurnGlow.gameObject.activeInHierarchy,
                        "PlayMode R2: Seat 3 Turn_Glow_Ring active at turn start");
                    RecordAssert(s_humanStartFill >= 0.85f,
                        "PlayMode R2: Seat 3 Turn_Glow_Ring starts near 1.0", $"Got {s_humanStartFill:F3}");
                    for (int i = 0; i < 3; i++)
                    {
                        RecordAssert(!view._playerSeats[i]._activeTurnGlow.gameObject.activeInHierarchy,
                            $"PlayMode R2: AI Seat {i} ring inactive during Seat 3 turn");
                    }
                    AdvancePhase(3, now);
                    break;

                case 3: // Monitor Seat 3 timer drain for ~1.5s
                    if (gm.CurrentPlayer != null && gm.CurrentPlayer.SeatIndex == 3 && gm.IsTimerRunning)
                    {
                        float totalDur = gm.RuleConfig.TurnDurationSeconds > 0f ? gm.RuleConfig.TurnDurationSeconds : 15f;
                        float fill = view._playerSeats[3]._activeTurnGlow.fillAmount;
                        float expected = Mathf.Clamp01(gm.RemainingTurnTime / totalDur);

                        if (fill > s_humanPrevFill + 0.002f)
                        {
                            RecordAssert(false, "PlayMode R2: Seat 3 ring drains monotonically", $"Increased from {s_humanPrevFill:F4} to {fill:F4}");
                        }
                        if (Mathf.Abs(fill - expected) > 0.04f)
                        {
                            RecordAssert(false, "PlayMode R2: Seat 3 fillAmount matches RemainingTurnTime/TurnDurationSeconds", $"fill={fill:F3}, expected={expected:F3}");
                        }
                        s_humanPrevFill = fill;
                        if (fill < s_humanMinFill) s_humanMinFill = fill;

                        if (phaseElapsed >= 1.5f)
                        {
                            float drop = s_humanStartFill - s_humanMinFill;
                            RecordAssert(drop >= 0.05f, "PlayMode R2: Seat 3 ring drained >= 0.05 over ~1.5s", $"Drop={drop:F4} ({s_humanStartFill:F3} -> {s_humanMinFill:F3})");

                            // Transition turn to AI Seat 0 (triggers feedback banner too, testing unblocked AI ring drain!)
                            gm.HumanDrawCard();
                            if (gm.CurrentPlayer != null && gm.CurrentPlayer.IsHuman)
                            {
                                gm.HumanPassTurn();
                            }

                            RecordAssert(gm.CurrentPlayer != null && gm.CurrentPlayer.SeatIndex == 0,
                                "PlayMode R2: Turn transitioned from Seat 3 to Seat 0 (AI)",
                                $"CurrentSeat={gm.CurrentPlayer?.SeatIndex}");
                            RecordAssert(!view._playerSeats[3]._activeTurnGlow.gameObject.activeInHierarchy &&
                                         view._playerSeats[3]._activeTurnGlow.fillAmount <= 0.001f,
                                "PlayMode R2: Seat 3 ring cleared/inactive after turn transition",
                                $"active={view._playerSeats[3]._activeTurnGlow.gameObject.activeInHierarchy}, fill={view._playerSeats[3]._activeTurnGlow.fillAmount:F3}");

                            s_ai0Observed = false;
                            s_ai0StartFill = 0f;
                            s_ai0PrevFill = 1f;
                            s_ai0MinFill = 1f;
                            AdvancePhase(4, now);
                        }
                    }
                    break;

                case 4: // Monitor AI Seat 0 ring drain & transition reset onto next AI seat
                    if (gm.CurrentPlayer != null && gm.CurrentPlayer.SeatIndex == 0)
                    {
                        var ring0 = view._playerSeats[0]._activeTurnGlow;
                        if (!s_ai0Observed)
                        {
                            s_ai0Observed = true;
                            s_ai0StartFill = ring0.fillAmount;
                            s_ai0PrevFill = s_ai0StartFill;
                            s_ai0MinFill = s_ai0StartFill;
                            RecordAssert(ring0.gameObject.activeInHierarchy && ring0.type == Image.Type.Filled && ring0.fillMethod == Image.FillMethod.Radial360,
                                "PlayMode R2: Seat 0 (AI) ring active as Filled + Radial360");
                            RecordAssert(s_ai0StartFill >= 0.85f,
                                "PlayMode R2: Seat 0 (AI) ring activates near 1.0", $"Got {s_ai0StartFill:F3}");
                        }
                        else if (gm.IsTimerRunning)
                        {
                            float totalDur = gm.RuleConfig.TurnDurationSeconds > 0f ? gm.RuleConfig.TurnDurationSeconds : 15f;
                            float fill = ring0.fillAmount;
                            float expected = Mathf.Clamp01(gm.RemainingTurnTime / totalDur);
                            if (fill > s_ai0PrevFill + 0.002f)
                            {
                                RecordAssert(false, "PlayMode R2: Seat 0 (AI) ring drains monotonically", $"Increased from {s_ai0PrevFill:F4} to {fill:F4}");
                            }
                            if (Mathf.Abs(fill - expected) > 0.05f)
                            {
                                RecordAssert(false, "PlayMode R2: Seat 0 (AI) fillAmount matches timer", $"fill={fill:F3}, expected={expected:F3}");
                            }
                            s_ai0PrevFill = fill;
                            if (fill < s_ai0MinFill) s_ai0MinFill = fill;
                        }
                    }
                    else if (gm.CurrentPlayer != null && gm.CurrentPlayer.SeatIndex != 0)
                    {
                        float aiDrop = s_ai0StartFill - s_ai0MinFill;
                        RecordAssert(s_ai0Observed && aiDrop >= 0.03f,
                            "PlayMode R2: Seat 0 (AI) ring drained monotonically during AI turn (unblocked by feedback banner)",
                            $"Drop={aiDrop:F4} ({s_ai0StartFill:F3} -> {s_ai0MinFill:F3})");

                        RecordAssert(!view._playerSeats[0]._activeTurnGlow.gameObject.activeInHierarchy &&
                                     view._playerSeats[0]._activeTurnGlow.fillAmount <= 0.001f,
                            "PlayMode R2: Seat 0 ring cleared cleanly on transition",
                            $"active={view._playerSeats[0]._activeTurnGlow.gameObject.activeInHierarchy}, fill={view._playerSeats[0]._activeTurnGlow.fillAmount:F3}");

                        int nextSeat = gm.CurrentPlayer.SeatIndex;
                        RecordAssert(view._playerSeats[nextSeat]._activeTurnGlow.gameObject.activeInHierarchy &&
                                     view._playerSeats[nextSeat]._activeTurnGlow.fillAmount >= 0.80f,
                            $"PlayMode R2: Next Seat {nextSeat} ring reset & active near 1.0 on transition",
                            $"fill={view._playerSeats[nextSeat]._activeTurnGlow.fillAmount:F3}");

                        // Trigger Rematch (R1 rematch verification)
                        ResetDealTracking();
                        s_rematchCheckedPreDealZero = false;
                        gm.StartNewMatch();
                        AdvancePhase(5, now);
                    }
                    break;

                case 5: // Rematch Dealing Verification (0 -> 7 again, clean reset)
                    if (gm.CurrentPhase == GamePhase.Dealing)
                    {
                        if (!s_rematchCheckedPreDealZero)
                        {
                            s_rematchCheckedPreDealZero = true;
                            int activeHand = CountActiveHandCards(view._playerHand);
                            RecordAssert(activeHand == 0, "PlayMode R1 Rematch: Hand cleared to 0 active cards", $"Got {activeHand}");
                            RecordAssert(!gm.IsTimerRunning, "PlayMode R1 Rematch: Timer stopped during rematch deal");
                            for (int i = 0; i < 4; i++)
                            {
                                RecordAssert(view._playerSeats[i].CardCount == 0,
                                    $"PlayMode R1 Rematch: Seat {i} reset to 0", $"Got {view._playerSeats[i].CardCount}");
                                RecordAssert(!view._playerSeats[i]._activeTurnGlow.gameObject.activeInHierarchy,
                                    $"PlayMode R2 Rematch: Seat {i} ring cleared during rematch deal");
                            }
                        }
                        SampleDealingProgress(view);
                    }
                    else if (gm.CurrentPhase == GamePhase.TurnActive)
                    {
                        VerifyPostDeal(gm, view, "RematchDeal");
                        AdvancePhase(6, now);
                    }
                    break;

                case 6: // Complete & Exit PlayMode
                    EditorApplication.isPlaying = false;
                    AdvancePhase(7, now);
                    break;
            }
        }

        private static void AdvancePhase(int nextPhase, float now)
        {
            SessionState.SetInt(KeyPhase, nextPhase);
            SessionState.SetFloat(KeyPhaseStartTime, now);
        }

        private static int CountActiveHandCards(PlayerHandView hand)
        {
            if (hand == null || hand._cards == null) return 0;
            int active = 0;
            for (int i = 0; i < hand._cards.Count; i++)
            {
                if (hand._cards[i] != null && hand._cards[i].gameObject.activeSelf) active++;
            }
            return active;
        }

        private static void SampleDealingProgress(GameplayScreenView view)
        {
            for (int i = 0; i < 4; i++)
            {
                int cnt = (i == 3) ? CountActiveHandCards(view._playerHand) : view._playerSeats[i].CardCount;
                if (cnt < s_prevCounts[i])
                {
                    RecordAssert(false, $"PlayMode R1: Seat {i} count monotonic during deal", $"Decreased {s_prevCounts[i]} -> {cnt}");
                }
                s_prevCounts[i] = cnt;
                s_observedCounts[i].Add(cnt);

                if (i == 3)
                {
                    int seat3HudCount = view._playerSeats[3].CardCount;
                    if (seat3HudCount != cnt)
                    {
                        RecordAssert(false, "PlayMode R1: Seat 3 HUD count matches active hand count during deal", $"HUD={seat3HudCount}, Hand={cnt}");
                    }
                }
            }
        }

        private static void VerifyPostDeal(GameManager gm, GameplayScreenView view, string label)
        {
            int activeHand = CountActiveHandCards(view._playerHand);
            RecordAssert(activeHand == 7, $"PlayMode R1 ({label}): Local hand ends with 7 active cards", $"Got {activeHand}");
            RecordAssert(gm.IsTimerRunning && gm.CurrentPlayer != null && gm.CurrentPlayer.SeatIndex == 3,
                $"PlayMode R1 ({label}): TurnActive started on Seat 3 with timer running");

            for (int i = 0; i < 4; i++)
            {
                int cnt = view._playerSeats[i].CardCount;
                RecordAssert(cnt == 7, $"PlayMode R1 ({label}): Seat {i} ends with 7 cards", $"Got {cnt}");

                int intermediate = 0;
                foreach (int v in s_observedCounts[i])
                {
                    if (v > 0 && v < 7) intermediate++;
                }
                RecordAssert(intermediate >= 2,
                    $"PlayMode R1 ({label}): Seat {i} updated sequentially (observed intermediate counts between 0 and 7)",
                    $"Observed values: [{string.Join(",", s_observedCounts[i])}]");
            }
        }

        private static void VerifySingleClickCardDynamic6(GameManager gm, GameplayScreenView view)
        {
            var hand = view._playerHand;
            RecordAssert(hand._cards.Count >= 7, "PlayMode R1: Hand pool expanded to >= 7 cards", $"Count={hand._cards.Count}");
            if (hand._cards.Count < 7) return;

            var card6 = hand._cards[6];
            RecordAssert(card6 != null && card6.gameObject.name == "Card_Dynamic_6" && card6.gameObject.activeSelf,
                "PlayMode R1: Card_Dynamic_6 exists and is active", $"name={card6?.gameObject.name}");

            int preCount = gm.Players[3].CardCount;
            card6._cardButton.onClick.Invoke();

            RecordAssert(gm.Players[3].CardCount == preCount,
                "PlayMode R1: Single-clicking Card_Dynamic_6 does NOT auto-play it",
                $"Before={preCount}, After={gm.Players[3].CardCount}");
            RecordAssert(hand.SelectedCard == card6 && card6.IsSelected,
                "PlayMode R1: Single-clicking Card_Dynamic_6 selects it cleanly");

            hand.ClearSelection();
        }

        private static void WriteReport(bool allPassed, int passCount, int failCount, string logs)
        {
            Directory.CreateDirectory("Assets/Reports");
            string reportPath = "Assets/Reports/M1_PlayMode_Verification_Report.md";

            var sb = new StringBuilder();
            sb.AppendLine("# FLIPORA M1 PlayMode Verification Report");
            sb.AppendLine();
            sb.AppendLine($"- **Timestamp (UTC)**: {DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}");
            sb.AppendLine($"- **Status**: {(allPassed && failCount == 0 ? "PASS" : "FAIL")}");
            sb.AppendLine($"- **Passed Assertions**: {passCount}");
            sb.AppendLine($"- **Failed Assertions**: {failCount}");
            sb.AppendLine();
            sb.AppendLine("## Assertion Log");
            sb.AppendLine("```text");
            sb.Append(logs);
            sb.AppendLine("```");

            File.WriteAllText(reportPath, sb.ToString());
            Debug.Log($"[M1PlayModeVerification] Report written to {reportPath}");
        }
    }
}
