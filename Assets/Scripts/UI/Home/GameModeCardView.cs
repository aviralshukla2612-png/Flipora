#pragma warning disable 0649, 0169
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Interactive card for selecting game modes (1v1 Duel, 4-Player Classic, Private Rooms, 2v2 Team).
    /// Supports dynamic online counts and locked/coming-soon states.
    /// </summary>
    public class GameModeCardView : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] internal string _modeId = "Duel_1v1";

        [Header("UI References")]
        [SerializeField] internal TextMeshProUGUI _titleText;
        [SerializeField] internal TextMeshProUGUI _subtitleText;
        [SerializeField] internal TextMeshProUGUI _activeCountText;
        [SerializeField] internal Button _playButton;
        [SerializeField] internal Image _accentStripe;
        [SerializeField] internal GameObject _lockedOverlay;

        public string ModeId => _modeId;
        public event Action<string> OnModeSelected;

        private void Awake()
        {
            if (_playButton == null)
            {
                _playButton = GetComponent<Button>();
            }
            if (_playButton != null)
            {
                _playButton.onClick.AddListener(() => OnModeSelected?.Invoke(_modeId));
            }
        }

        public void Configure(string title, string subtitle, string onlineCount, bool isLocked, Color accentColor)
        {
            if (_titleText != null) _titleText.text = title;
            if (_subtitleText != null) _subtitleText.text = subtitle;
            if (_activeCountText != null) _activeCountText.text = onlineCount;
            if (_accentStripe != null) _accentStripe.color = accentColor;

            if (_lockedOverlay != null)
            {
                _lockedOverlay.SetActive(isLocked);
            }

            if (_playButton != null)
            {
                _playButton.interactable = true;
            }
        }

        public void SetOnlineCount(string text)
        {
            if (_activeCountText != null)
            {
                _activeCountText.text = text;
            }
        }
    }
}
