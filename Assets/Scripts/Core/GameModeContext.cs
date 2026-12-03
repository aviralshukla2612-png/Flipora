using System;
using System.Collections.Generic;
using UnityEngine;

namespace Flipora.Core
{
    public enum MatchModeType
    {
        Duel1v1,
        Classic4P,
        Team2v2,
        QuickMatch,
        PrivateRoom
    }

    public enum TableThemeType
    {
        Auto = 0,
        CrimsonRoyal = 1,
        EmeraldClassic = 2,
        WinterSapphire = 3,
        VegasGold = 4,
        MonteCarloVelvet = 5
    }

    public struct DailyStreakTier
    {
        public int Day;
        public int Coins;
        public int Gems;
        public string ShortLabel;
    }

    public struct FriendEntry
    {
        public string Name;
        public int Level;
        public string RankTitle;
        public string AvatarPath;
        public bool Online;
    }

    public struct DailyQuestInfo
    {
        public int Index;
        public string Title;
        public int Current;
        public int Target;
        public int RewardCoins;
        public int RewardGems;
        public bool Claimed;
    }

    public struct BotProfile
    {
        public string Name;
        public int Level;
        public string RankTitle;
        public string AvatarPath;
    }

    /// <summary>
    /// Shared cross-scene match configuration and persistent local player wallet/profile/streak/quest state.
    /// Bridges 02_MainMenu dynamic pages with 03_Gameplay setup and live rewards.
    /// </summary>
    public static class GameModeContext
    {
        public static readonly BotProfile[] FemaleRoster = new BotProfile[]
        {
            new BotProfile { Name = "Aanya",  Level = 19, RankTitle = "Mumbai Queen",   AvatarPath = "UI/Avatars/Avatar_Aanya" },
            new BotProfile { Name = "Kiara",  Level = 17, RankTitle = "Velvet Ace",     AvatarPath = "UI/Avatars/Avatar_Kiara" },
            new BotProfile { Name = "Meera",  Level = 16, RankTitle = "Royal Diamond",  AvatarPath = "UI/Avatars/Avatar_Meera" },
            new BotProfile { Name = "Riya",   Level = 15, RankTitle = "Emerald Diva",   AvatarPath = "UI/Avatars/Avatar_Riya" },
            new BotProfile { Name = "Ananya", Level = 18, RankTitle = "Grandmaster",    AvatarPath = "UI/Avatars/Avatar_Ananya" },
            new BotProfile { Name = "Diya",   Level = 14, RankTitle = "Midnight Charm", AvatarPath = "UI/Avatars/Avatar_Diya" },
            new BotProfile { Name = "Sana",   Level = 16, RankTitle = "Lucknow Pearl",  AvatarPath = "UI/Avatars/Avatar_Sana" },
            new BotProfile { Name = "Kavya",  Level = 13, RankTitle = "High Roller",    AvatarPath = "UI/Avatars/Avatar_Kavya" },
            new BotProfile { Name = "Tara",   Level = 15, RankTitle = "Golden Muse",    AvatarPath = "UI/Avatars/Avatar_Tara" },
            new BotProfile { Name = "Ishita", Level = 17, RankTitle = "Royal Ace",      AvatarPath = "UI/Avatars/Avatar_Ishita" }
        };

        private const string PrefUsername = "Flipora_Username";
        private const string PrefCoins = "Flipora_Coins";
        private const string PrefGems = "Flipora_Gems";
        private const string PrefXP = "Flipora_XP";
        private const string PrefLevel = "Flipora_Level";
        private const string PrefPlayed = "Flipora_MatchesPlayed";
        private const string PrefWon = "Flipora_MatchesWon";
        private const string PrefDailyDay = "Flipora_DailyClaimedDay";
        private const string PrefStreakDay = "Flipora_StreakCurrentDay";
        private const string PrefLastDailyDate = "Flipora_LastDailyClaimDate";
        private const string PrefNotifRead = "Flipora_NotifRead";
        private const string PrefQuestBonus = "Flipora_DailyQuestBonus";
        private const string PrefQuestClaimPrefix = "Flipora_QuestClaim_";
        private const string PrefLastHourlyTicks = "Flipora_LastHourlyTicks";
        private const string PrefTourneyPts = "Flipora_TournamentPts";
        private const string PrefFriendsList = "Flipora_FriendsList_V2";
        private const string PrefChatsSent = "Flipora_ChatsSent";
        private const string PrefTableTheme = "Flipora_SelectedTableTheme_V1";
        private const string PrefPlayerId = "Flipora_PlayerId_V1";
        private const string PrefInboxSeasonClaimed = "Flipora_Inbox_SeasonClaimed_V1";
        private const string PrefInboxStreakClaimed = "Flipora_Inbox_StreakClaimed_V1";
        private const string PrefSrajan100kGrant = "Flipora_Srajan_100K_Grant_V1";

        public static TableThemeType SelectedTableTheme
        {
            get => (TableThemeType)Mathf.Clamp(PlayerPrefs.GetInt(PrefTableTheme, 0), 0, 5);
            set
            {
                PlayerPrefs.SetInt(PrefTableTheme, Mathf.Clamp((int)value, 0, 5));
                PlayerPrefs.Save();
                OnTableThemeChanged?.Invoke();
            }
        }

        public static event Action OnTableThemeChanged;

        public static TableThemeType ResolveEffectiveTableTheme()
        {
            if (SelectedTableTheme != TableThemeType.Auto)
                return SelectedTableTheme;

            string label = (ModeDisplayName ?? string.Empty).ToLowerInvariant();
            if (label.Contains("monte carlo") || EntryFee >= 100000) return TableThemeType.MonteCarloVelvet;
            if (label.Contains("vegas") || label.Contains("dubai") || EntryFee >= 25000) return TableThemeType.VegasGold;
            if (label.Contains("paris") || ActiveMode == MatchModeType.QuickMatch || ActiveMode == MatchModeType.PrivateRoom) return TableThemeType.EmeraldClassic;
            if (label.Contains("practice") || label.Contains("casual") || label.Contains("open") || ActiveMode == MatchModeType.Team2v2) return TableThemeType.WinterSapphire;
            return TableThemeType.CrimsonRoyal;
        }

        public static string GetTableThemeResourcePath(TableThemeType theme)
        {
            return theme switch
            {
                TableThemeType.EmeraldClassic => "UI/Arena/Table_Theme_Emerald",
                TableThemeType.WinterSapphire => "UI/Arena/Table_Theme_Winter",
                TableThemeType.VegasGold => "UI/Arena/Table_Theme_VegasGold",
                TableThemeType.MonteCarloVelvet => "UI/Arena/Table_Theme_MonteCarlo",
                _ => "UI/Arena/Table_Theme_Crimson"
            };
        }

        public static string GetArenaBackdropResourcePath(TableThemeType theme)
        {
            return theme switch
            {
                TableThemeType.EmeraldClassic => "UI/Arena/Arena_Bg_Emerald",
                TableThemeType.WinterSapphire => "UI/Arena/Arena_Bg_Winter",
                TableThemeType.VegasGold => "UI/Arena/Arena_Bg_VegasGold",
                TableThemeType.MonteCarloVelvet => "UI/Arena/Arena_Bg_MonteCarlo",
                _ => "UI/Arena/Arena_Bg_Crimson"
            };
        }

        public static string GetTableThemeDisplayName(TableThemeType theme)
        {
            return theme switch
            {
                TableThemeType.Auto => "AUTO (CITY)",
                TableThemeType.CrimsonRoyal => "CRIMSON",
                TableThemeType.EmeraldClassic => "EMERALD",
                TableThemeType.WinterSapphire => "WINTER",
                TableThemeType.VegasGold => "VEGAS GOLD",
                TableThemeType.MonteCarloVelvet => "MONTE CARLO",
                _ => "CRIMSON"
            };
        }

        public static readonly DailyStreakTier[] DailyStreakTiers = new DailyStreakTier[]
        {
            new DailyStreakTier { Day = 1, Coins = 200,  Gems = 0,  ShortLabel = "200" },
            new DailyStreakTier { Day = 2, Coins = 350,  Gems = 5,  ShortLabel = "350" },
            new DailyStreakTier { Day = 3, Coins = 500,  Gems = 10, ShortLabel = "500" },
            new DailyStreakTier { Day = 4, Coins = 750,  Gems = 15, ShortLabel = "750" },
            new DailyStreakTier { Day = 5, Coins = 1200, Gems = 25, ShortLabel = "1.2K" },
            new DailyStreakTier { Day = 6, Coins = 2500, Gems = 35, ShortLabel = "2.5K" },
            new DailyStreakTier { Day = 7, Coins = 5000, Gems = 75, ShortLabel = "5K+75G" }
        };

        public static MatchModeType ActiveMode { get; private set; } = MatchModeType.Classic4P;
        public static int SelectedPlayerCount { get; private set; } = 4;
        public static string ModeDisplayName { get; private set; } = "Classic (4P)";
        public static int EntryFee { get; private set; } = 0;
        public static string PrivateRoomCode { get; private set; } = string.Empty;
        public static string Selected1v1OpponentName { get; private set; } = string.Empty;

        public static bool IsOnlineMatch { get; private set; } = false;
        public static string OnlineRoomId { get; private set; } = string.Empty;
        public static Flipora.Network.OnlineMatchStartMsg PendingOnlineMatch { get; private set; }

        public static int SelectedAvatarIndex
        {
            get => PlayerPrefs.GetInt("Flipora_AvatarIndex", 0);
            set
            {
                PlayerPrefs.SetInt("Flipora_AvatarIndex", Mathf.Clamp(value, 0, FemaleRoster.Length));
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnlineContextOnBoot()
        {
            IsOnlineMatch = false;
            OnlineRoomId = string.Empty;
            PendingOnlineMatch = null;
            Selected1v1OpponentName = string.Empty;
            EntryFee = 0;
            PrivateRoomCode = string.Empty;
        }

        public static void ClearOnlineMatch()
        {
            IsOnlineMatch = false;
            OnlineRoomId = string.Empty;
            PendingOnlineMatch = null;
        }

        /// <summary>
        /// Clears any stored EntryFee / PrivateRoomCode without modifying the coin balance.
        /// </summary>
        public static void ClearEntryFee()
        {
            EntryFee = 0;
            PrivateRoomCode = string.Empty;
        }

        /// <summary>
        /// Refunds the active table entry fee once (if any) and clears EntryFee/PrivateRoomCode
        /// so backing out from matchmaking or the VS screen never leaves stale wager state behind.
        /// </summary>
        public static void RefundAndClearEntryFee()
        {
            if (EntryFee > 0)
            {
                AddCoins(EntryFee);
            }
            ClearEntryFee();
        }

        public static void SetOnlineMatch(Flipora.Network.OnlineMatchStartMsg msg)
        {
            if (msg == null)
            {
                ClearOnlineMatch();
                return;
            }

            IsOnlineMatch = true;
            OnlineRoomId = msg.roomId ?? string.Empty;
            PendingOnlineMatch = msg;
            EntryFee = Mathf.Max(0, msg.entryCoins);
            int seatCount = msg.seats != null ? Mathf.Clamp(msg.seats.Length, 2, 20) : 2;
            SelectedPlayerCount = seatCount;
            PrivateRoomCode = !string.IsNullOrEmpty(msg.roomId) && msg.roomId.StartsWith("FLP-", StringComparison.OrdinalIgnoreCase)
                ? msg.roomId
                : string.Empty;

            if (Enum.TryParse(msg.mode, true, out MatchModeType parsedMode))
            {
                ActiveMode = parsedMode;
            }
            else if (msg.isTeamMode)
            {
                ActiveMode = MatchModeType.Team2v2;
            }
            else if (!string.IsNullOrEmpty(PrivateRoomCode))
            {
                ActiveMode = MatchModeType.PrivateRoom;
            }
            else
            {
                ActiveMode = seatCount == 2 ? MatchModeType.Duel1v1 : MatchModeType.Classic4P;
            }

            string cityTag = string.IsNullOrEmpty(msg.city) ? "Online" : msg.city;
            ModeDisplayName = EntryFee > 0
                ? $"LIVE {seatCount}P • {cityTag} ({FormatCompactCoins(EntryFee)})"
                : $"LIVE {seatCount}P • {cityTag}";

            if (ActiveMode == MatchModeType.Duel1v1 && msg.seats != null)
            {
                for (int i = 0; i < msg.seats.Length; i++)
                {
                    if (msg.seats[i] != null && msg.seats[i].seatIndex != msg.yourSeatIndex)
                    {
                        Selected1v1OpponentName = msg.seats[i].name;
                        break;
                    }
                }
            }
        }

        public static void SetSelected1v1Opponent(string opponentName)
        {
            Selected1v1OpponentName = string.IsNullOrWhiteSpace(opponentName) ? string.Empty : opponentName.Trim();
        }

        public static string GetOrPick1v1Opponent()
        {
            if (!string.IsNullOrEmpty(Selected1v1OpponentName))
                return Selected1v1OpponentName;
            int idx = UnityEngine.Random.Range(0, FemaleRoster.Length);
            Selected1v1OpponentName = FemaleRoster[idx].Name;
            return Selected1v1OpponentName;
        }

        public static Sprite LoadAvatarForPlayer(string playerName, int fallbackIdx = 0)
        {
            string low = string.IsNullOrEmpty(playerName) ? "" : playerName.ToLowerInvariant();
            string userLow = Username.ToLowerInvariant();
            if (low.Contains("you") || low.Contains("srajan") || (!string.IsNullOrEmpty(userLow) && low.Contains(userLow)))
                return Resources.Load<Sprite>("UI/Avatars/Avatar_Srajan");

            for (int i = 0; i < FemaleRoster.Length; i++)
            {
                if (low.Contains(FemaleRoster[i].Name.ToLowerInvariant()))
                {
                    Sprite sp = Resources.Load<Sprite>(FemaleRoster[i].AvatarPath);
                    if (sp != null) return sp;
                }
            }

            BotProfile fb = FemaleRoster[Mathf.Abs(fallbackIdx) % FemaleRoster.Length];
            return Resources.Load<Sprite>(fb.AvatarPath);
        }

        public static Sprite LoadAvatarByIndexOrName(int avatarIndex, string playerName)
        {
            if (avatarIndex == 0)
            {
                Sprite s = Resources.Load<Sprite>("UI/Avatars/Avatar_Srajan");
                if (s != null) return s;
            }
            else if (avatarIndex >= 1 && avatarIndex <= FemaleRoster.Length)
            {
                Sprite f = Resources.Load<Sprite>(FemaleRoster[avatarIndex - 1].AvatarPath);
                if (f != null) return f;
            }
            return LoadAvatarForPlayer(playerName, avatarIndex);
        }

        public static string Username => PlayerPrefs.GetString(PrefUsername, "Srajan");

        public static string PlayerTag
        {
            get
            {
                string tag = PlayerPrefs.GetString(PrefPlayerId, string.Empty);
                if (string.IsNullOrEmpty(tag))
                {
                    tag = $"#FLP-{UnityEngine.Random.Range(1000, 9999)}";
                    PlayerPrefs.SetString(PrefPlayerId, tag);
                    PlayerPrefs.Save();
                }
                return tag;
            }
        }

        public static void SetUsername(string newName)
        {
            if (string.IsNullOrWhiteSpace(newName)) return;
            PlayerPrefs.SetString(PrefUsername, newName.Trim());
            PlayerPrefs.Save();
            EnsureSrajan100kGranted();
        }

        public static string GetRankTitleForPlayer(string playerName, int level = 12)
        {
            if (!string.IsNullOrEmpty(playerName))
            {
                string low = playerName.ToLowerInvariant();
                for (int i = 0; i < FemaleRoster.Length; i++)
                {
                    if (low.Contains(FemaleRoster[i].Name.ToLowerInvariant()))
                        return FemaleRoster[i].RankTitle;
                }
            }
            if (level >= 18) return "Grandmaster";
            if (level >= 15) return "Royal Diamond";
            if (level >= 12) return "High Roller";
            return "Challenger";
        }

        public static int Level
        {
            get => PlayerPrefs.GetInt(PrefLevel, 1);
            private set => PlayerPrefs.SetInt(PrefLevel, Mathf.Max(1, value));
        }

        public static int XP
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(PrefXP, 0));
            private set => PlayerPrefs.SetInt(PrefXP, Mathf.Max(0, value));
        }

        public static int GetXPRequiredForLevel(int level)
        {
            return Mathf.Max(2000, 8000 + (level - 12) * 1000);
        }

        public static int XPRequired => GetXPRequiredForLevel(Level);

        public static void AddXP(int amount)
        {
            if (amount <= 0) return;
            int curLevel = Level;
            int totalXP = XP + amount;
            int req = GetXPRequiredForLevel(curLevel);
            while (totalXP >= req)
            {
                totalXP -= req;
                curLevel++;
                req = GetXPRequiredForLevel(curLevel);
            }
            Level = curLevel;
            XP = totalXP;
            PlayerPrefs.Save();
        }

        public static int GetMatchXPReward(bool humanWon, int humanRank = 1, int totalPlayers = 4, int entryFee = -1)
        {
            int fee = entryFee >= 0 ? entryFee : EntryFee;
            int rank = humanWon ? 1 : Mathf.Clamp(humanRank, 2, Mathf.Max(2, totalPlayers));
            int baseXp = rank switch
            {
                1 => 450,
                2 => 275,
                3 => 180,
                _ => 120
            };

            int stakeBonus = 0;
            if (fee >= 50000) stakeBonus = 250;
            else if (fee >= 25000) stakeBonus = 150;
            else if (fee >= 10000) stakeBonus = 100;
            else if (fee >= 2500) stakeBonus = 50;

            if (rank == 2) stakeBonus /= 2;
            else if (rank >= 3) stakeBonus /= 3;

            return baseXp + stakeBonus;
        }

        public static int Coins
        {
            get
            {
                EnsureSrajan100kGranted();
                return PlayerPrefs.GetInt(PrefCoins, 1500);
            }
            private set => PlayerPrefs.SetInt(PrefCoins, Mathf.Max(0, value));
        }

        private static void EnsureSrajan100kGranted()
        {
            if (PlayerPrefs.GetInt(PrefSrajan100kGrant, 0) >= 1) return;
            if (!string.Equals(Username.Trim(), "Srajan", StringComparison.OrdinalIgnoreCase)) return;

            int current = PlayerPrefs.GetInt(PrefCoins, 1500);
            PlayerPrefs.SetInt(PrefCoins, Mathf.Max(0, current) + 100000);
            PlayerPrefs.SetInt(PrefSrajan100kGrant, 1);
            PlayerPrefs.Save();
        }

        public static int Gems
        {
            get => PlayerPrefs.GetInt(PrefGems, 25);
            private set => PlayerPrefs.SetInt(PrefGems, Mathf.Max(0, value));
        }

        public static int MatchesPlayed
        {
            get => PlayerPrefs.GetInt(PrefPlayed, 0);
            private set => PlayerPrefs.SetInt(PrefPlayed, value);
        }

        public static int MatchesWon
        {
            get => PlayerPrefs.GetInt(PrefWon, 0);
            private set => PlayerPrefs.SetInt(PrefWon, value);
        }

        public static int TournamentPoints
        {
            get => PlayerPrefs.GetInt(PrefTourneyPts, 0);
            private set => PlayerPrefs.SetInt(PrefTourneyPts, Mathf.Max(0, value));
        }

        public static int ChatsSent
        {
            get => PlayerPrefs.GetInt(PrefChatsSent, 0);
            private set => PlayerPrefs.SetInt(PrefChatsSent, Mathf.Max(0, value));
        }

        public static void RecordChatSent()
        {
            ChatsSent = ChatsSent + 1;
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Current active streak day (1..7). Initializes at Day 4 cleanly,
        /// migrates any legacy stuck Day 4 state without a recorded date to Day 5 so the user can claim immediately,
        /// and automatically rolls over on each calendar day.
        /// </summary>
        public static int CurrentStreakDay
        {
            get
            {
                EnsureStreakMigrated();
                int day = PlayerPrefs.GetInt(PrefStreakDay, 1);
                return Mathf.Clamp(day, 1, 7);
            }
        }

        public static bool IsDailyRewardClaimed
        {
            get
            {
                EnsureStreakMigrated();
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                return PlayerPrefs.GetString(PrefLastDailyDate, string.Empty) == today;
            }
        }

        private static void EnsureStreakMigrated()
        {
            if (!PlayerPrefs.HasKey(PrefStreakDay))
            {
                int legacyDay = PlayerPrefs.GetInt(PrefDailyDay, 0);
                int initDay = legacyDay >= 1 ? Mathf.Clamp(legacyDay, 1, 7) : 1;
                PlayerPrefs.SetInt(PrefStreakDay, initDay);
                PlayerPrefs.SetString(PrefLastDailyDate, string.Empty);
                PlayerPrefs.Save();
                return;
            }

            string lastDate = PlayerPrefs.GetString(PrefLastDailyDate, string.Empty);
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (!string.IsNullOrEmpty(lastDate) && lastDate != today)
            {
                int cur = PlayerPrefs.GetInt(PrefStreakDay, 1);
                int lastAdvanced = PlayerPrefs.GetInt("Flipora_LastAdvancedDay", 0);
                if (lastAdvanced == cur)
                {
                    int next = cur >= 7 ? 1 : cur + 1;
                    PlayerPrefs.SetInt(PrefStreakDay, next);
                    PlayerPrefs.SetInt("Flipora_LastAdvancedDay", 0);
                    PlayerPrefs.Save();
                }
            }
        }

        public static bool IsInboxSeasonClaimed => PlayerPrefs.GetInt(PrefInboxSeasonClaimed, 0) >= 1;
        public static bool IsInboxStreakClaimed => PlayerPrefs.GetInt(PrefInboxStreakClaimed, 0) >= 1;

        public static int UnclaimedInboxRewardCount =>
            (IsInboxSeasonClaimed ? 0 : 1) + (IsInboxStreakClaimed ? 0 : 1);

        public static bool TryClaimInboxSeasonReward()
        {
            if (IsInboxSeasonClaimed) return false;
            PlayerPrefs.SetInt(PrefInboxSeasonClaimed, 1);
            AddCoins(5000);
            RefreshInboxNotificationFlag();
            return true;
        }

        public static bool TryClaimInboxStreakReward()
        {
            if (IsInboxStreakClaimed) return false;
            PlayerPrefs.SetInt(PrefInboxStreakClaimed, 1);
            AddGems(25);
            RefreshInboxNotificationFlag();
            return true;
        }

        public static bool TryClaimAllInboxRewards(out int coinsGranted, out int gemsGranted)
        {
            coinsGranted = 0;
            gemsGranted = 0;
            if (TryClaimInboxSeasonReward()) coinsGranted = 5000;
            if (TryClaimInboxStreakReward()) gemsGranted = 25;
            HasUnreadNotifications = false;
            return coinsGranted > 0 || gemsGranted > 0;
        }

        public static void RefreshInboxNotificationFlag()
        {
            if (UnclaimedInboxRewardCount <= 0)
            {
                HasUnreadNotifications = false;
            }
        }

        public static void ResetAllLocalData()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            ClearEntryFee();
            ClearOnlineMatch();
            SelectClassic4P(0);
        }

        public static DailyStreakTier GetTodayRewardTier()
        {
            int idx = Mathf.Clamp(CurrentStreakDay - 1, 0, DailyStreakTiers.Length - 1);
            return DailyStreakTiers[idx];
        }

        public static TimeSpan GetTimeUntilNextDailyReward()
        {
            DateTime now = DateTime.Now;
            DateTime nextMidnight = now.Date.AddDays(1);
            TimeSpan span = nextMidnight - now;
            return span.TotalSeconds > 0 ? span : TimeSpan.Zero;
        }

        public static bool HasUnreadNotifications
        {
            get => UnclaimedInboxRewardCount > 0 && PlayerPrefs.GetInt(PrefNotifRead, 0) == 0;
            set
            {
                PlayerPrefs.SetInt(PrefNotifRead, value ? 0 : 1);
                PlayerPrefs.Save();
            }
        }

        public static void SelectDuel1v1(int stakeCoins = 250, string cityName = null)
        {
            ClearOnlineMatch();
            ActiveMode = MatchModeType.Duel1v1;
            SelectedPlayerCount = 2;
            EntryFee = Mathf.Max(0, stakeCoins);
            if (!string.IsNullOrEmpty(cityName))
                ModeDisplayName = EntryFee > 0 ? $"1v1 • {cityName} ({FormatCompactCoins(EntryFee)})" : "1v1 Casual";
            else
                ModeDisplayName = EntryFee > 0 ? $"Online 1v1 ({FormatCompactCoins(EntryFee)})" : "1v1 Duel";
            PrivateRoomCode = string.Empty;
        }

        public static void SelectClassic4P(int stakeCoins = 250, string cityName = null)
        {
            ClearOnlineMatch();
            ActiveMode = MatchModeType.Classic4P;
            SelectedPlayerCount = 4;
            EntryFee = Mathf.Max(0, stakeCoins);
            if (!string.IsNullOrEmpty(cityName))
                ModeDisplayName = EntryFee > 0 ? $"4P • {cityName} ({FormatCompactCoins(EntryFee)})" : "4P Casual";
            else
                ModeDisplayName = EntryFee > 0 ? $"Online 4P ({FormatCompactCoins(EntryFee)})" : "Classic (4P)";
            PrivateRoomCode = string.Empty;
        }

        public static void SelectTeam2v2(int stakeCoins = 250, string cityName = null, int playerCount = 4)
        {
            ClearOnlineMatch();
            ActiveMode = MatchModeType.Team2v2;
            SelectedPlayerCount = Mathf.Clamp(playerCount, 4, 20);
            EntryFee = Mathf.Max(0, stakeCoins);
            string teamTag = SelectedPlayerCount > 4 ? $"{SelectedPlayerCount / 2}v{SelectedPlayerCount / 2}" : "2v2";
            if (!string.IsNullOrEmpty(cityName))
                ModeDisplayName = EntryFee > 0 ? $"{teamTag} • {cityName} ({FormatCompactCoins(EntryFee)})" : $"{teamTag} Casual";
            else
                ModeDisplayName = EntryFee > 0 ? $"Online {teamTag} ({FormatCompactCoins(EntryFee)})" : (SelectedPlayerCount > 4 ? $"Team {teamTag}" : "Team 2v2");
            PrivateRoomCode = string.Empty;
        }

        public static string FormatCompactCoins(int amount)
        {
            if (amount >= 100000) return $"{amount / 100000f:0.#}L";
            if (amount >= 1000) return $"{amount / 1000f:0.#}K";
            return amount.ToString();
        }

        public static string FormatIndianCoins(int amount)
        {
            if (amount >= 100000)
            {
                int lakhs = amount / 100000;
                int rem = amount % 100000;
                int thousands = rem / 1000;
                int hundreds = rem % 1000;
                return $"{lakhs},{thousands:00},{hundreds:000}";
            }
            return amount.ToString("N0");
        }

        public static void SelectQuickMatch(int stakeCoins = 250, string cityName = null)
        {
            ClearOnlineMatch();
            ActiveMode = MatchModeType.QuickMatch;
            SelectedPlayerCount = 4;
            EntryFee = Mathf.Max(0, stakeCoins);
            if (!string.IsNullOrEmpty(cityName))
                ModeDisplayName = EntryFee > 0 ? $"Quick • {cityName} ({FormatCompactCoins(EntryFee)})" : $"Quick • {cityName}";
            else
                ModeDisplayName = "Quick Match";
            PrivateRoomCode = string.Empty;
        }

        public static void SelectPrivateRoom(string roomCode, int playerCount = 4, int stakeCoins = 0)
        {
            ClearOnlineMatch();
            ActiveMode = MatchModeType.PrivateRoom;
            SelectedPlayerCount = Mathf.Clamp(playerCount, 2, 20);
            PrivateRoomCode = string.IsNullOrEmpty(roomCode) ? "FLP-404" : roomCode.Trim().ToUpperInvariant();
            ModeDisplayName = stakeCoins > 0
                ? $"Private ({SelectedPlayerCount}P • {FormatCompactCoins(stakeCoins)})"
                : $"Private ({SelectedPlayerCount}P)";
            EntryFee = Mathf.Max(0, stakeCoins);
        }

        public static bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Coins < amount) return false;
            Coins = Coins - amount;
            PlayerPrefs.Save();
            return true;
        }

        public static bool TrySpendGems(int amount)
        {
            if (amount <= 0) return true;
            if (Gems < amount) return false;
            Gems = Gems - amount;
            PlayerPrefs.Save();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins = Coins + amount;
            PlayerPrefs.Save();
        }

        public static void AddGems(int amount)
        {
            if (amount <= 0) return;
            Gems = Gems + amount;
            PlayerPrefs.Save();
        }

        public static bool ClaimDailyReward(out int coinsGranted, out int gemsGranted)
        {
            if (IsDailyRewardClaimed)
            {
                coinsGranted = 0;
                gemsGranted = 0;
                return false;
            }

            DailyStreakTier tier = GetTodayRewardTier();
            coinsGranted = tier.Coins;
            gemsGranted = tier.Gems;
            Coins = Coins + coinsGranted;
            Gems = Gems + gemsGranted;
            AddXP(100);

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            PlayerPrefs.SetString(PrefLastDailyDate, today);
            PlayerPrefs.SetInt(PrefDailyDay, tier.Day);
            PlayerPrefs.SetInt("Flipora_LastAdvancedDay", tier.Day);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// Hourly Free Coin Vault drop (every 15 minutes) so players always have a live collectible reward inside Rewards.
        /// </summary>
        public static bool CanClaimHourlyDrop(out TimeSpan remaining)
        {
            long ticks = 0;
            long.TryParse(PlayerPrefs.GetString(PrefLastHourlyTicks, "0"), out ticks);
            if (ticks <= 0)
            {
                remaining = TimeSpan.Zero;
                return true;
            }
            DateTime last = new DateTime(ticks, DateTimeKind.Utc);
            DateTime next = last.AddMinutes(15);
            if (DateTime.UtcNow >= next)
            {
                remaining = TimeSpan.Zero;
                return true;
            }
            remaining = next - DateTime.UtcNow;
            return false;
        }

        public static bool ClaimHourlyDrop(out int coinsGranted)
        {
            if (!CanClaimHourlyDrop(out _))
            {
                coinsGranted = 0;
                return false;
            }
            coinsGranted = 500;
            Coins = Coins + coinsGranted;
            AddXP(75);
            PlayerPrefs.SetString(PrefLastHourlyTicks, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
            return true;
        }

        public static List<DailyQuestInfo> GetDailyQuests()
        {
            int played = Mathf.Min(MatchesPlayed, 25);
            int won = Mathf.Min(MatchesWon, 12);
            int chats = Mathf.Min(ChatsSent, 1);

            return new List<DailyQuestInfo>
            {
                new DailyQuestInfo
                {
                    Index = 0,
                    Title = "Play Matches in Any Arena",
                    Current = Mathf.Min(played, 1),
                    Target = 1,
                    RewardCoins = 250,
                    RewardGems = 0,
                    Claimed = PlayerPrefs.GetInt(PrefQuestClaimPrefix + "0", 0) >= 1
                },
                new DailyQuestInfo
                {
                    Index = 1,
                    Title = "Achieve Royal Table Wins",
                    Current = Mathf.Min(won, 1),
                    Target = 1,
                    RewardCoins = 500,
                    RewardGems = 5,
                    Claimed = PlayerPrefs.GetInt(PrefQuestClaimPrefix + "1", 0) >= 1
                },
                new DailyQuestInfo
                {
                    Index = 2,
                    Title = "Send a Table Quick Chat",
                    Current = Mathf.Min(chats, 1),
                    Target = 1,
                    RewardCoins = 200,
                    RewardGems = 5,
                    Claimed = PlayerPrefs.GetInt(PrefQuestClaimPrefix + "2", 0) >= 1
                }
            };
        }

        public static int CompletedDailyQuestCount
        {
            get
            {
                var q = GetDailyQuests();
                int cnt = 0;
                for (int i = 0; i < q.Count; i++)
                {
                    if (q[i].Current >= q[i].Target) cnt++;
                }
                return cnt;
            }
        }

        public static bool ClaimDailyQuest(int questIndex, out int coinsGranted, out int gemsGranted)
        {
            var quests = GetDailyQuests();
            if (questIndex < 0 || questIndex >= quests.Count)
            {
                coinsGranted = 0;
                gemsGranted = 0;
                return false;
            }
            DailyQuestInfo q = quests[questIndex];
            if (q.Claimed || q.Current < q.Target)
            {
                coinsGranted = 0;
                gemsGranted = 0;
                return false;
            }

            coinsGranted = q.RewardCoins;
            gemsGranted = q.RewardGems;
            Coins = Coins + coinsGranted;
            Gems = Gems + gemsGranted;
            AddXP(150);
            PlayerPrefs.SetInt(PrefQuestClaimPrefix + questIndex, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool IsDailyQuestBonusClaimed => PlayerPrefs.GetInt(PrefQuestBonus, 0) >= 1;

        public static bool IsTeamHumanAlly(Flipora.Gameplay.PlayerData player)
        {
            if (player == null) return false;
            if (player.IsHuman) return true;
            if (ActiveMode != MatchModeType.Team2v2) return false;
            if (IsOnlineMatch && PendingOnlineMatch != null)
            {
                return (player.SeatIndex % 2) == (PendingOnlineMatch.yourSeatIndex % 2);
            }
            return SelectedPlayerCount > 4 ? (player.SeatIndex % 2 == 0) : (player.SeatIndex == 0);
        }

        public static int GetWinCoinPrize()
        {
            if (ActiveMode == MatchModeType.QuickMatch) return 1000;
            if (ActiveMode == MatchModeType.Team2v2) return EntryFee > 0 ? EntryFee * 2 : 500;
            if (ActiveMode == MatchModeType.Duel1v1) return EntryFee > 0 ? EntryFee * 2 : 200;
            if (ActiveMode == MatchModeType.Classic4P) return EntryFee > 0 ? EntryFee * 4 : 400;
            return EntryFee > 0 ? EntryFee * SelectedPlayerCount : Mathf.Max(200, SelectedPlayerCount * 100);
        }

        public static bool ClaimDailyQuestBonus(out int coinsGranted, out int gemsGranted)
        {
            if (IsDailyQuestBonusClaimed)
            {
                coinsGranted = 0;
                gemsGranted = 0;
                return false;
            }

            coinsGranted = 300;
            gemsGranted = 5;
            Coins = Coins + coinsGranted;
            Gems = Gems + gemsGranted;
            AddXP(250);
            PlayerPrefs.SetInt(PrefQuestBonus, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static List<FriendEntry> GetFriends()
        {
            string defaultRaw = BuildDefaultFriendsString();
            string raw = PlayerPrefs.GetString(PrefFriendsList, defaultRaw);

            var list = new List<FriendEntry>();
            if (string.IsNullOrEmpty(raw)) return list;

            string[] entries = raw.Split(';');
            for (int i = 0; i < entries.Length; i++)
            {
                string item = entries[i].Trim();
                if (string.IsNullOrEmpty(item)) continue;
                string[] parts = item.Split('|');
                if (parts.Length < 4) continue;
                int.TryParse(parts[1], out int lvl);
                list.Add(new FriendEntry
                {
                    Name = parts[0],
                    Level = lvl > 0 ? lvl : 10,
                    RankTitle = parts[2],
                    AvatarPath = parts[3],
                    Online = parts.Length < 5 || parts[4] == "1"
                });
            }
            return list;
        }

        private static string BuildDefaultFriendsString()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < FemaleRoster.Length; i++)
            {
                if (i > 0) sb.Append(';');
                BotProfile p = FemaleRoster[i];
                sb.Append($"{p.Name}|{p.Level}|{p.RankTitle}|{p.AvatarPath}|1");
            }
            return sb.ToString();
        }

        public static bool AddFriend(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            string clean = name.Replace("|", "").Replace(";", "").Trim();
            if (string.IsNullOrEmpty(clean)) return false;

            var list = GetFriends();
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Name, clean, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            BotProfile p = FemaleRoster[list.Count % FemaleRoster.Length];
            list.Add(new FriendEntry
            {
                Name = clean,
                Level = UnityEngine.Random.Range(8, 22),
                RankTitle = "Royal Challenger",
                AvatarPath = p.AvatarPath,
                Online = true
            });
            SaveFriends(list);
            return true;
        }

        public static void RemoveFriend(string name)
        {
            var list = GetFriends();
            list.RemoveAll(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
            SaveFriends(list);
        }

        private static void SaveFriends(List<FriendEntry> list)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                if (i > 0) sb.Append(';');
                sb.Append($"{f.Name}|{f.Level}|{f.RankTitle}|{f.AvatarPath}|{(f.Online ? "1" : "0")}");
            }
            PlayerPrefs.SetString(PrefFriendsList, sb.ToString());
            PlayerPrefs.Save();
        }

        public static void RecordMatchResult(bool humanWon, int humanRank = 1, int totalPlayers = 4)
        {
            MatchesPlayed = MatchesPlayed + 1;
            int earnedXP = GetMatchXPReward(humanWon, humanRank, totalPlayers, EntryFee);
            TournamentPoints = TournamentPoints + earnedXP;
            if (humanWon)
            {
                MatchesWon = MatchesWon + 1;
                Coins = Coins + GetWinCoinPrize();
            }

            AddXP(earnedXP);
        }
    }
}
