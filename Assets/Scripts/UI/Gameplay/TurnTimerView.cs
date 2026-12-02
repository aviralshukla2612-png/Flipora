#pragma warning disable 0649, 0169
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Turn timer display indicating active turn and remaining countdown.
    /// Handles normal (>5s), warning (<=5s), and critical (<=3s) color phases.
    /// </summary>
    public class TurnTimerView : MonoBehaviour
    {
        [Header("Timer UI References")]
        [SerializeField] internal Image _statusDot;
        [SerializeField] internal Image _timerRingFill;
        [SerializeField] internal TextMeshProUGUI _turnLabelText;

        public void SetTurn(string playerName, float remainingSeconds, bool isLocalPlayer, float totalDuration = 15f)
        {
            if (_turnLabelText != null)
            {
                int sec = Mathf.CeilToInt(remainingSeconds);
                _turnLabelText.text = isLocalPlayer 
                    ? $"YOUR TURN \u2022 {sec}s" 
                    : $"{playerName}'s Turn \u2022 {sec}s";
            }

            float denom = totalDuration > 0f ? totalDuration : 15f;

            // Smooth fill countdown
            if (_timerRingFill != null)
            {
                _timerRingFill.fillAmount = Mathf.Clamp01(remainingSeconds / denom);
            }

            // Color phases
            Color phaseColor = remainingSeconds switch
            {
                <= 3f => new Color(0.85f, 0.24f, 0.28f), // Red (#D83E48)
                <= 5f => new Color(0.90f, 0.73f, 0.17f), // Yellow (#E5BB2C)
                _ => new Color(0.11f, 0.61f, 0.33f)      // Green (#1D9B55)
            };

            if (_statusDot != null)
                _statusDot.color = phaseColor;

            if (_timerRingFill != null)
                _timerRingFill.color = phaseColor;
        }

        public void SetFeedback(string message, float remainingSeconds = -1f, float totalDuration = 15f)
        {
            if (_turnLabelText != null)
            {
                _turnLabelText.text = message ?? string.Empty;
            }

            if (remainingSeconds >= 0f)
            {
                float denom = totalDuration > 0f ? totalDuration : 15f;
                if (_timerRingFill != null)
                {
                    _timerRingFill.fillAmount = Mathf.Clamp01(remainingSeconds / denom);
                }

                Color phaseColor = remainingSeconds switch
                {
                    <= 3f => new Color(0.85f, 0.24f, 0.28f),
                    <= 5f => new Color(0.90f, 0.73f, 0.17f),
                    _ => new Color(0.11f, 0.61f, 0.33f)
                };

                if (_statusDot != null)
                    _statusDot.color = phaseColor;

                if (_timerRingFill != null)
                    _timerRingFill.color = phaseColor;
            }
        }
    }
}
