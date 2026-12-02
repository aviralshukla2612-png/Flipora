#pragma warning disable 0649, 0169
using UnityEngine;
using UnityEngine.UI;
using Flipora.Navigation;
using Flipora.Core;
using Flipora.UI.Gameplay;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace Flipora.UI.Home
{
    /// <summary>
    /// Master controller for the Main Home Screen view in FLIPORA.
    /// Coordinates all lobby buttons, mode selection (1v1 vs 4P), header utilities,
    /// store/friends/profile/private-room modals, and bottom navigation.
    /// </summary>
    public class HomeScreenView : BaseScreen
    {
        [Header("Home View Components")]
        [SerializeField] internal PlayerProfileHeaderView _headerView;
        [SerializeField] internal Button _quickMatchButton;
        [SerializeField] internal Button _weeklyTournamentButton;
        [SerializeField] internal Button _dailyQuestsButton;
        [SerializeField] internal TMPro.TextMeshProUGUI _dailyQuestsBadgeText;
        [SerializeField] internal GameModeCardView[] _gameModeCards;
        [SerializeField] internal DailyRewardBannerView _dailyRewardBanner;
        [SerializeField] internal BottomNavDockView _bottomNavDock;

        [Header("Audio")]
        [SerializeField] internal AudioClip _bgmClip;
        [SerializeField] internal AudioClip _buttonClickClip;

        private SettingsPopup _settingsPopup;

        protected override void OnInitialize()
        {
            base.OnInitialize();

            // Wire Quick Match & LiveOps Rail
            if (_quickMatchButton != null)
            {
                _quickMatchButton.onClick.AddListener(HandleQuickMatchClicked);
            }

            if (_weeklyTournamentButton != null)
            {
                _weeklyTournamentButton.onClick.AddListener(HandleWeeklyTournamentClicked);
            }

            if (_dailyQuestsButton != null)
            {
                _dailyQuestsButton.onClick.AddListener(HandleDailyQuestsClicked);
            }

            // Wire Game Mode Cards (1v1 Duel, Classic 4P, Private Room, Team 2v2)
            if (_gameModeCards != null)
            {
                foreach (var card in _gameModeCards)
                {
                    if (card != null)
                    {
                        card.OnModeSelected += HandleGameModeSelected;
                    }
                }
            }

            // Wire Header Utilities (Avatar, Coins+, Gems+, Notification, Settings)
            if (_headerView != null)
            {
                _headerView.OnAvatarClicked += HandleAvatarOrProfileClicked;
                _headerView.OnNotificationClicked += HandleNotificationClicked;
                _headerView.OnSettingsClicked += HandleSettingsClicked;

                if (_headerView.GoldPill != null && _headerView.GoldPill.BuyButton != null)
                {
                    _headerView.GoldPill.BuyButton.onClick.AddListener(HandleOpenShop);
                }
                if (_headerView.GemsPill != null && _headerView.GemsPill.BuyButton != null)
                {
                    _headerView.GemsPill.BuyButton.onClick.AddListener(HandleOpenShop);
                }
            }

            // Wire Daily Reward
            if (_dailyRewardBanner != null)
            {
                _dailyRewardBanner.OnClaimClicked += HandleDailyRewardClaimed;
            }

            // Wire Bottom Navigation
            if (_bottomNavDock != null)
            {
                _bottomNavDock.OnTabSelected += HandleTabSelected;
            }

            PopulateDefaultData();
        }

        protected override void OnShow(object args)
        {
            base.OnShow(args);
            PopulateDefaultData();
            _bottomNavDock?.SelectTab("Tab_Home");

            if (_bgmClip != null && Flipora.Audio.AudioManager.Instance != null)
            {
                Flipora.Audio.AudioManager.Instance.PlayMusic(_bgmClip, loop: true);
            }
        }

        private void Start()
        {
            PopulateDefaultData();
            if (_bgmClip != null && Flipora.Audio.AudioManager.Instance != null)
            {
                Flipora.Audio.AudioManager.Instance.PlayMusic(_bgmClip, loop: true);
            }
        }

        private void OnEnable()
        {
            if (_headerView != null)
            {
                PopulateDefaultData();
            }
        }

        public void PopulateDefaultData()
        {
            if (_headerView != null)
            {
                float xpRatio = GameModeContext.XP / (float)Mathf.Max(1, GameModeContext.XPRequired);
                _headerView.SetPlayerData(
                    GameModeContext.Username,
                    GameModeContext.Level,
                    xpRatio,
                    GameModeContext.Coins,
                    GameModeContext.Gems,
                    GameModeContext.HasUnreadNotifications);
            }

            if (_dailyRewardBanner != null)
            {
                bool claimed = GameModeContext.IsDailyRewardClaimed;
                var tier = GameModeContext.GetTodayRewardTier();
                _dailyRewardBanner.Configure(tier.Day, tier.ShortLabel, !claimed, claimed ? "CLAIMED" : "CLAIM");
            }

            if (_dailyQuestsBadgeText != null)
            {
                int done = GameModeContext.CompletedDailyQuestCount;
                _dailyQuestsBadgeText.text = GameModeContext.IsDailyQuestBonusClaimed ? "3/3 Done" : $"{done}/3 Ready";
            }
        }

        private Transform GetModalRoot()
        {
            if (PopupManager.Instance != null)
            {
                Transform pr = PopupManager.Instance.PopupRoot;
                if (pr != null)
                {
                    if (!pr.gameObject.activeSelf) pr.gameObject.SetActive(true);
                    return pr;
                }
                return PopupManager.Instance.transform;
            }
            Transform root = transform.root.Find("[UI_Canvas]/PopupRoot");
            if (root != null && !root.gameObject.activeSelf) root.gameObject.SetActive(true);
            return root != null ? root : transform;
        }

        private AudioClip _coinCascadeClip;

        private void PlayClickSound()
        {
            if (_buttonClickClip == null) _buttonClickClip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (_buttonClickClip != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_buttonClickClip);
        }

        private void PlayCoinCascadeSound()
        {
            if (_coinCascadeClip == null) _coinCascadeClip = Resources.Load<AudioClip>("Audio/SFX_Coin_Cascade");
            if (_coinCascadeClip != null) Flipora.Audio.AudioManager.Instance?.PlayUI(_coinCascadeClip);
        }

        private void LaunchGameplayScene()
        {
            HomeLobbyModals.CloseActiveModal();
            if (SceneLoader.Instance != null && !SceneLoader.Instance.IsLoading)
            {
                SceneLoader.Instance.LoadScene(SceneNames.Gameplay);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Gameplay);
            }
        }

        private void HandleQuickMatchClicked()
        {
            PlayClickSound();
            HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.QuickMatch, PopulateDefaultData, LaunchGameplayScene);
        }

        private void HandleGameModeSelected(string modeId)
        {
            PlayClickSound();
            Debug.Log($"[HomeScreenView] Game mode selected: {modeId}");

            switch (modeId)
            {
                case "Duel_1v1":
                    HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.Duel1v1, PopulateDefaultData, LaunchGameplayScene);
                    break;

                case "Classic_4P":
                    HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.Classic4P, PopulateDefaultData, LaunchGameplayScene);
                    break;

                case "Private_Room":
                    HomeLobbyModals.ShowPrivateRoomDialog(GetModalRoot(), (code, playerCount) =>
                    {
                        PopulateDefaultData();
                        LaunchGameplayScene();
                    });
                    break;

                case "Team_2v2":
                    HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.Team2v2, PopulateDefaultData, LaunchGameplayScene);
                    break;
            }
        }

        private void HandleDailyRewardClaimed()
        {
            PlayClickSound();
            if (GameModeContext.ClaimDailyReward(out int coins, out int gems))
            {
                PlayCoinCascadeSound();
                PopulateDefaultData();
                string gPart = gems > 0 ? $" & +{gems} Gems" : "";
                HomeLobbyPages.ShowRewardsPage(GetModalRoot(), PopulateDefaultData, $"Collected +{coins:N0} Coins{gPart} on Day {GameModeContext.CurrentStreakDay}!");
                return;
            }
            HomeLobbyPages.ShowRewardsPage(GetModalRoot(), PopulateDefaultData);
        }

        private void HandleSettingsClicked()
        {
            PlayClickSound();
            HomeLobbyPages.ShowSettingsPage(GetModalRoot(), null, PopulateDefaultData);
        }

        private void HandleNotificationClicked()
        {
            PlayClickSound();
            HomeLobbyPages.ShowNotificationsPage(GetModalRoot(), () =>
            {
                _headerView?.SetNotificationUnread(false);
            }, PopulateDefaultData);
        }

        private void HandleOpenShop()
        {
            PlayClickSound();
            HomeLobbyPages.ShowShopPage(GetModalRoot(), PopulateDefaultData);
        }

        private void HandleAvatarOrProfileClicked()
        {
            PlayClickSound();
            HomeLobbyPages.ShowProfilePage(GetModalRoot(), HandleSettingsClicked, PopulateDefaultData);
        }

        private void HandleWeeklyTournamentClicked()
        {
            PlayClickSound();
            HomeLobbyPages.ShowTournamentPage(GetModalRoot(), LaunchGameplayScene, PopulateDefaultData);
        }

        private void HandleDailyQuestsClicked()
        {
            PlayClickSound();
            HomeLobbyPages.ShowRewardsPage(GetModalRoot(), PopulateDefaultData);
        }

        private void HandleTabSelected(string tabId)
        {
            PlayClickSound();
            Debug.Log($"[HomeScreenView] Navigation tab selected: {tabId}");

            switch (tabId)
            {
                case "Tab_Home":
                    HomeLobbyModals.CloseActiveModal();
                    break;

                case "Tab_Friends":
                    HomeLobbyPages.ShowFriendsPage(
                        GetModalRoot(),
                        PopulateDefaultData,
                        () => HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.Duel1v1, PopulateDefaultData, LaunchGameplayScene),
                        () => HomeLobbyModals.ShowOnlineMatchDialog(GetModalRoot(), this, MatchModeType.Team2v2, PopulateDefaultData, LaunchGameplayScene));
                    break;

                case "Tab_Rewards":
                    HomeLobbyPages.ShowRewardsPage(GetModalRoot(), PopulateDefaultData);
                    break;

                case "Tab_Shop":
                    HandleOpenShop();
                    break;

                case "Tab_Profile":
                    HandleAvatarOrProfileClicked();
                    break;
            }
        }
    }
}
