using UnityEngine;

namespace Flipora.Gameplay
{
    public enum TimeoutActionType
    {
        DrawAndPass = 0,
        AutoPlayLowest = 1
    }

    /// <summary>
    /// Central configuration for gameplay rules, timers, and challenge parameters.
    /// Provides data-driven parameters instead of hardcoded UI values.
    /// </summary>
    [CreateAssetMenu(fileName = "MatchRuleConfig", menuName = "FLIPORA/Rules/MatchRuleConfig")]
    public class MatchRuleConfig : ScriptableObject
    {
        [Header("Starting Parameters")]
        public int StartingHandSize = 7;
        public int TotalDeckSize = 108;

        [Header("Timer Parameters")]
        public float TurnDurationSeconds = 15f;
        public float WarningThresholdSeconds = 5f;
        public float CriticalThresholdSeconds = 3f;
        public TimeoutActionType TimeoutAction = TimeoutActionType.DrawAndPass;

        [Header("FLIP! Rules")]
        public float UnoChallengeWindowSeconds = 5.0f;
        public int UnoChallengePenaltyCards = 2;
        public int FalseChallengePenaltyCards = 2;

        [Header("Special Card Rules")]
        public bool AllowWildDrawFourBluffChallenge = true;
        public bool StackingEnabled = false; // Disabled by default per official rules
        public bool JumpInEnabled = false;    // Disabled by default
    }
}
