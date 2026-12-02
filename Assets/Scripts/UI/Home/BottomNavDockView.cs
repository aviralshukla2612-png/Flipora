#pragma warning disable 0649, 0169
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Floating 5-tab navigation dock for the main FLIPORA lobby.
    /// Manages tab selection, active glow states, and unread notification pips.
    /// </summary>
    public class BottomNavDockView : MonoBehaviour
    {
        [Header("Tab Buttons")]
        [SerializeField] internal Button _homeTabBtn;
        [SerializeField] internal Button _friendsTabBtn;
        [SerializeField] internal Button _rewardsTabBtn;
        [SerializeField] internal Button _shopTabBtn;
        [SerializeField] internal Button _profileTabBtn;

        [Header("Active Indicators")]
        [SerializeField] internal RectTransform _activeIndicatorDot;
        [SerializeField] internal GameObject _friendsBadge;
        [SerializeField] internal GameObject _rewardsBadge;

        public event Action<string> OnTabSelected;

        private string _activeTabId = "Tab_Home";

        private void Awake()
        {
            if (_activeIndicatorDot != null)
            {
                LayoutElement le = _activeIndicatorDot.GetComponent<LayoutElement>();
                if (le == null) le = _activeIndicatorDot.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
            }

            _homeTabBtn?.onClick.AddListener(() => SelectTab("Tab_Home"));
            _friendsTabBtn?.onClick.AddListener(() => SelectTab("Tab_Friends"));
            _rewardsTabBtn?.onClick.AddListener(() => SelectTab("Tab_Rewards"));
            _shopTabBtn?.onClick.AddListener(() => SelectTab("Tab_Shop"));
            _profileTabBtn?.onClick.AddListener(() => SelectTab("Tab_Profile"));
        }

        private void Start()
        {
            UpdateIndicator(_activeTabId);
        }

        private void LateUpdate()
        {
            // Keep glow locked strictly behind active tab even across safe-area or screen rotation relayouts
            UpdateIndicator(_activeTabId);
        }

        public void SelectTab(string tabId)
        {
            _activeTabId = string.IsNullOrEmpty(tabId) ? "Tab_Home" : tabId;
            OnTabSelected?.Invoke(_activeTabId);
            UpdateIndicator(_activeTabId);
        }

        public void SetBadges(bool friendsHasBadge, bool rewardsHasBadge)
        {
            if (_friendsBadge != null) _friendsBadge.SetActive(friendsHasBadge);
            if (_rewardsBadge != null) _rewardsBadge.SetActive(rewardsHasBadge);
        }

        private void UpdateIndicator(string tabId)
        {
            if (_activeIndicatorDot == null) return;

            Button targetBtn = tabId switch
            {
                "Tab_Home" => _homeTabBtn,
                "Tab_Friends" => _friendsTabBtn,
                "Tab_Rewards" => _rewardsTabBtn,
                "Tab_Shop" => _shopTabBtn,
                "Tab_Profile" => _profileTabBtn,
                _ => _homeTabBtn
            };

            if (targetBtn != null)
            {
                Vector3 pos = _activeIndicatorDot.position;
                pos.x = targetBtn.transform.position.x;
                pos.y = targetBtn.transform.position.y;
                _activeIndicatorDot.position = pos;
            }
        }
    }
}
