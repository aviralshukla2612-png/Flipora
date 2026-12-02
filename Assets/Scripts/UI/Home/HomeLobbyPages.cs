#pragma warning disable 0649
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Audio;
using Flipora.Core;
using Flipora.Network;

namespace Flipora.UI.Home
{
    internal class DynamicPageTicker : MonoBehaviour
    {
        public Action OnTick;
        private float _accum;

        private void Update()
        {
            _accum += Time.unscaledDeltaTime;
            if (_accum >= 0.5f)
            {
                _accum = 0f;
                OnTick?.Invoke();
            }
        }
    }

    internal class DestroyCallbackHook : MonoBehaviour
    {
        public Action OnDestroyed;
        private void OnDestroy() => OnDestroyed?.Invoke();
    }

    /// <summary>
    /// All 16:9 Landscape AAA Royal Sapphire &amp; Brushed-Gold Lobby Pages:
    /// Store &amp; Checkout, Rewards &amp; Quests, Royal Profile, Private Room,
    /// Championship &amp; Friends, Royal Inbox, and Settings &amp; 5-Table Felt Vault.
    /// </summary>
    public static class HomeLobbyPages
    {
        private static readonly Color GoldBright = new Color(1f, 0.86f, 0.34f, 1f);
        private static readonly Color GoldSoft = new Color(0.96f, 0.88f, 0.62f, 0.96f);
        private static readonly Color EmeraldGlow = new Color(0.24f, 0.94f, 0.56f, 1f);
        private static readonly Color CyanAccent = new Color(0.36f, 0.88f, 1f, 1f);
        private static readonly Color SlateText = new Color(0.76f, 0.85f, 0.98f, 0.96f);

        private struct StoreIapOffer
        {
            public string Title;
            public string Ribbon;
            public int Coins;
            public int Gems;
            public string PriceInr;
            public string PriceUsd;
            public string ArtPath;
            public FliporaPremiumSkin.BtnStyle ButtonStyle;
            public FliporaPremiumSkin.CardStyle CardStyle;
            public Color AccentColor;
        }

        // =====================================================================
        // 1. TREASURE VAULT / STORE (2-Column: 5X Emperor Vault Left + 2x2 Grid Right)
        // =====================================================================

        public static void ShowShopPage(Transform parent, Action onWalletChanged, Action onClosed = null, string initialToast = null)
        {
            if (parent == null) return;

            TextMeshProUGUI headerCoinsTxt = null;
            TextMeshProUGUI headerGemsTxt = null;
            TextMeshProUGUI toastTxt = null;

            GameObject root = CreateLandscapeShell(
                parent,
                "TREASURE VAULT",
                out Transform stage,
                out headerCoinsTxt,
                out headerGemsTxt,
                onBack: () =>
                {
                    HomeLobbyModals.CloseActiveModal();
                    onClosed?.Invoke();
                },
                onCoinsPlus: null,
                onGemsPlus: null,
                showGems: true,
                onSettings: () => ShowSettingsPage(parent, () => ShowShopPage(parent, onWalletChanged, onClosed, initialToast), onWalletChanged));

            void RefreshBalances()
            {
                if (headerCoinsTxt != null) headerCoinsTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
                if (headerGemsTxt != null) headerGemsTxt.text = $"{GameModeContext.Gems:N0}";
                onWalletChanged?.Invoke();
            }

            void LaunchCheckout(StoreIapOffer offer)
            {
                PlayClickSound();
                ShowPackComingSoonPage(parent, offer, onWalletChanged, onClosed);
            }

            CreateTwoColumnContainers(stage, 0.43f, out Transform leftCol, out Transform rightCol);

            // Left Column: Emperor Vault Hero Card
            GameObject hero = CreateCard(leftCol, "Emperor_Vault_Hero", FliporaPremiumSkin.CardStyle.NavyGold);
            Stretch(hero.GetComponent<RectTransform>(), 0f, 0f);

            AddSpotlight(hero.transform, new Vector2(0.5f, 0.59f), new Vector2(680f, 620f), new Color(1f, 0.84f, 0.32f, 0.38f));

            // Top Royal Value Badge (cleanly inset inside rounded card border)
            GameObject empBanner = CreateCard(hero.transform, "Emp_TopBadge", FliporaPremiumSkin.CardStyle.Crimson);
            SetRect(empBanner.GetComponent<RectTransform>(), 0.14f, 1f, 0.86f, 1f, 0f, -66f, 0f, -18f);
            var empBanTxt = CreateLabel(empBanner.transform, "5X VALUE  •  EMPEROR VAULT", 20f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(empBanTxt.rectTransform, 12f, 4f);

            Sprite coinSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");
            Sprite gemSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Sprite_Gem");
            Sprite empArt = FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Hero_Emperor") ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Coins_Chest");
            if (empArt != null)
            {
                GameObject art = new GameObject("Hero_Chest_Art", typeof(RectTransform), typeof(Image));
                art.layer = 5;
                art.transform.SetParent(hero.transform, false);
                RectTransform aRt = art.GetComponent<RectTransform>();
                aRt.anchorMin = new Vector2(0.5f, 0.59f);
                aRt.anchorMax = new Vector2(0.5f, 0.59f);
                aRt.sizeDelta = new Vector2(540f, 460f);
                Image aImg = art.GetComponent<Image>();
                aImg.sprite = empArt;
                aImg.preserveAspect = true;
                aImg.raycastTarget = false;
            }

            // Reward Breakdown Strip inside Emperor Hero
            GameObject empRewards = CreateCard(hero.transform, "Emp_RewardBox", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(empRewards.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 22f, 118f, -22f, 224f);

            var empTitle = CreateLabel(empRewards.transform, "+1,00,000 COINS  •  +500 GEMS", 26f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(empTitle.rectTransform, 0f, 0.44f, 1f, 0.94f, 14f, 0f, -14f, 0f);

            var empSub = CreateLabel(empRewards.transform, "INSTANT MONTE CARLO 1L ARENA ACCESS", 16f, CyanAccent, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(empSub.rectTransform, 0f, 0.06f, 1f, 0.44f, 14f, 4f, -14f, 0f);

            var empOffer = new StoreIapOffer
            {
                Title = "Emperor Vault",
                Ribbon = "5X VALUE",
                Coins = 100000,
                Gems = 500,
                PriceInr = "INR 799",
                PriceUsd = "$9.59",
                ArtPath = "UI/Store/Store_Hero_Emperor",
                ButtonStyle = FliporaPremiumSkin.BtnStyle.Emerald,
                CardStyle = FliporaPremiumSkin.CardStyle.AmberGold,
                AccentColor = GoldBright
            };

            // Bottom Action Row: Real-money Coming Soon + Active Gem-Swap Button
            Button empBuy = FliporaPremiumSkin.CreateBeveledButton(
                hero.transform, "COMING SOON", FliporaPremiumSkin.BtnStyle.DarkSlate, 360f, 76f, 21f, () => LaunchCheckout(empOffer)).GetComponent<Button>();
            SetRect(empBuy.GetComponent<RectTransform>(), 0f, 0f, 0.56f, 0f, 22f, 24f, -6f, 100f);

            Button swapBtn = FliporaPremiumSkin.CreateBeveledButton(
                hero.transform, "SWAP 50 GEMS", FliporaPremiumSkin.BtnStyle.Blue, 280f, 76f, 20f, () =>
                {
                    if (GameModeContext.TrySpendGems(50))
                    {
                        GameModeContext.AddCoins(100000);
                        PlayCoinCascade();
                        RefreshBalances();
                        ShowToast(toastTxt, "+1,00,000 Coins credited via Gem Exchange!", EmeraldGlow);
                    }
                    else
                    {
                        PlayClickSound();
                        ShowToast(toastTxt, "Need 50 Gems for instant 1 Lakh exchange.", GoldBright);
                    }
                }).GetComponent<Button>();
            SetRect(swapBtn.GetComponent<RectTransform>(), 0.56f, 0f, 1f, 0f, 6f, 24f, -22f, 100f);

            // Right Column: Spacious 2x2 Coin/Gem Pack Grid + Clean Bottom Bonus Strip
            GameObject gridHost = new GameObject("PackGrid_2x2", typeof(RectTransform), typeof(VerticalLayoutGroup));
            gridHost.layer = 5;
            gridHost.transform.SetParent(rightCol, false);
            SetRect(gridHost.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 92f, 0f, 0f);
            VerticalLayoutGroup gVlg = gridHost.GetComponent<VerticalLayoutGroup>();
            gVlg.spacing = 16f;
            gVlg.childControlWidth = true; gVlg.childControlHeight = true;
            gVlg.childForceExpandWidth = true; gVlg.childForceExpandHeight = true;

            var offers = new StoreIapOffer[]
            {
                new StoreIapOffer { Title = "25,000 COINS", Ribbon = "STARTER PACK", Coins = 25000, Gems = 0, PriceInr = "INR 49", PriceUsd = "$0.59", ArtPath = "UI/Store/Store_Coins_Pile", ButtonStyle = FliporaPremiumSkin.BtnStyle.Gold, CardStyle = FliporaPremiumSkin.CardStyle.TealCyan },
                new StoreIapOffer { Title = "120 GEMS", Ribbon = "GEM BUNDLE", Coins = 0, Gems = 120, PriceInr = "INR 99", PriceUsd = "$1.19", ArtPath = "UI/Store/Store_Gems_Cluster", ButtonStyle = FliporaPremiumSkin.BtnStyle.Gold, CardStyle = FliporaPremiumSkin.CardStyle.RoyalPurple },
                new StoreIapOffer { Title = "60,000 COINS", Ribbon = "MOST POPULAR", Coins = 60000, Gems = 0, PriceInr = "INR 199", PriceUsd = "$2.39", ArtPath = "UI/Store/Store_Coins_Chest", ButtonStyle = FliporaPremiumSkin.BtnStyle.Gold, CardStyle = FliporaPremiumSkin.CardStyle.NavyGold },
                new StoreIapOffer { Title = "500 GEMS + 25K", Ribbon = "BEST VALUE", Coins = 25000, Gems = 500, PriceInr = "INR 499", PriceUsd = "$5.99", ArtPath = "UI/Store/Store_Gems_Chest", ButtonStyle = FliporaPremiumSkin.BtnStyle.Emerald, CardStyle = FliporaPremiumSkin.CardStyle.CobaltBlue }
            };

            CreateStoreHorizontalRow(gridHost.transform, offers[0], offers[1], coinSp, gemSp, LaunchCheckout);
            CreateStoreHorizontalRow(gridHost.transform, offers[2], offers[3], coinSp, gemSp, LaunchCheckout);

            // Clean Tall Bottom Drop Strip on Right (Cooldown-Gated Bonus Drop — zero test coin cheats)
            GameObject dropBar = CreateCard(rightCol, "Free_Drops_Bar", FliporaPremiumSkin.CardStyle.GlassSapphire);
            SetRect(dropBar.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 0f, 0f, 0f, 78f);

            string msg = !string.IsNullOrEmpty(initialToast) ? initialToast : BuildShopNextArenaSummary(GameModeContext.Coins);
            toastTxt = CreateLabel(dropBar.transform, msg, 18f, !string.IsNullOrEmpty(initialToast) ? EmeraldGlow : GoldSoft, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            toastTxt.enableAutoSizing = true; toastTxt.fontSizeMin = 13f; toastTxt.fontSizeMax = 19f;
            SetRect(toastTxt.rectTransform, 0f, 0f, 1f, 1f, 20f, 4f, -304f, -4f);

            Button freeCoinsBtn = null;
            TextMeshProUGUI freeCoinsTxt = null;
            void RefreshFreeDropButton()
            {
                if (freeCoinsBtn == null) return;
                bool ready = GameModeContext.CanClaimHourlyDrop(out TimeSpan rem);
                freeCoinsBtn.interactable = ready;
                freeCoinsBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                    ready ? FliporaPremiumSkin.BtnStyle.Emerald : FliporaPremiumSkin.BtnStyle.DarkSlate);
                if (freeCoinsTxt != null)
                {
                    freeCoinsTxt.text = ready ? "CLAIM +500" : $"NEXT IN {Mathf.Max(1, Mathf.CeilToInt((float)rem.TotalMinutes))}m";
                }
            }

            freeCoinsBtn = FliporaPremiumSkin.CreateBeveledButton(
                dropBar.transform, "CLAIM +500", FliporaPremiumSkin.BtnStyle.Emerald, 260f, 54f, 18f, () =>
                {
                    if (GameModeContext.ClaimHourlyDrop(out int granted))
                    {
                        PlayCoinCascade();
                        RefreshBalances();
                        RefreshFreeDropButton();
                        ShowToast(toastTxt, $"+{granted:N0} Free Bonus Coins claimed!", EmeraldGlow);
                    }
                    else
                    {
                        PlayClickSound();
                        RefreshFreeDropButton();
                    }
                }).GetComponent<Button>();
            freeCoinsTxt = freeCoinsBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform fcRt = freeCoinsBtn.GetComponent<RectTransform>();
            fcRt.anchorMin = fcRt.anchorMax = new Vector2(1f, 0.5f);
            fcRt.pivot = new Vector2(1f, 0.5f);
            fcRt.anchoredPosition = new Vector2(-18f, 0f);
            RefreshFreeDropButton();

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static void CreateStoreHorizontalRow(Transform parent, StoreIapOffer a, StoreIapOffer b, Sprite coinSp, Sprite gemSp, Action<StoreIapOffer> onBuy)
        {
            GameObject row = new GameObject("PackRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = 5; row.transform.SetParent(parent, false);
            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            CreatePackTile(row.transform, a, coinSp, gemSp, onBuy);
            CreatePackTile(row.transform, b, coinSp, gemSp, onBuy);
        }

        private static void CreatePackTile(Transform parent, StoreIapOffer offer, Sprite coinSp, Sprite gemSp, Action<StoreIapOffer> onBuy)
        {
            GameObject card = CreateCard(parent, $"Pack_{offer.Title}", offer.CardStyle);
            AddSpotlight(card.transform, new Vector2(0.5f, 0.58f), new Vector2(360f, 300f), new Color(1f, 0.92f, 0.65f, 0.30f));

            if (!string.IsNullOrEmpty(offer.Ribbon))
            {
                GameObject tag = CreateCard(card.transform, "PackTag", FliporaPremiumSkin.CardStyle.RecessedWell);
                SetRect(tag.GetComponent<RectTransform>(), 0.14f, 1f, 0.86f, 1f, 0f, -40f, 0f, -8f);
                var tagTxt = CreateLabel(tag.transform, offer.Ribbon, 14f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(tagTxt.rectTransform, 8f, 2f);
            }

            Sprite art = FliporaPremiumSkin.LoadSpriteSafe(offer.ArtPath);
            if (art != null)
            {
                GameObject pic = new GameObject("Art", typeof(RectTransform), typeof(Image));
                pic.layer = 5; pic.transform.SetParent(card.transform, false);
                RectTransform rt = pic.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.62f);
                rt.anchorMax = new Vector2(0.5f, 0.62f);
                rt.sizeDelta = new Vector2(256f, 196f);
                Image img = pic.GetComponent<Image>();
                img.sprite = art; img.preserveAspect = true; img.raycastTarget = false;
            }

            GameObject titleBar = CreateCard(card.transform, "PackTitleBar", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(titleBar.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 16f, 94f, -16f, 142f);

            Sprite miniIco = offer.Gems > 0 && offer.Coins == 0 ? gemSp : coinSp;
            if (miniIco != null)
            {
                GameObject mi = new GameObject("MiniIcon", typeof(RectTransform), typeof(Image));
                mi.layer = 5; mi.transform.SetParent(titleBar.transform, false);
                RectTransform mRt = mi.GetComponent<RectTransform>();
                mRt.anchorMin = mRt.anchorMax = new Vector2(0f, 0.5f);
                mRt.anchoredPosition = new Vector2(28f, 0f);
                mRt.sizeDelta = new Vector2(30f, 30f);
                Image miImg = mi.GetComponent<Image>();
                miImg.sprite = miniIco; miImg.preserveAspect = true; miImg.raycastTarget = false;
            }

            var tLbl = CreateLabel(titleBar.transform, offer.Title, 24f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(tLbl.rectTransform, 0f, 0f, 1f, 1f, miniIco != null ? 44f : 10f, 2f, -10f, -2f);

            Button buyBtn = FliporaPremiumSkin.CreateBeveledButton(
                card.transform, "COMING SOON", FliporaPremiumSkin.BtnStyle.DarkSlate, 286f, 68f, 21f, () => onBuy?.Invoke(offer)).GetComponent<Button>();
            RectTransform bRt = buyBtn.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 14f);
        }

        private static void ShowPackComingSoonPage(Transform parent, StoreIapOffer offer, Action onWalletChanged, Action onShopClosed)
        {
            if (parent == null) return;

            GameObject root = CreateLandscapeShell(
                parent,
                "COMING SOON",
                out Transform stage,
                out _,
                out _,
                onBack: () => ShowShopPage(parent, onWalletChanged, onShopClosed),
                onCoinsPlus: null,
                onGemsPlus: null,
                showGems: true);

            CreateTwoColumnContainers(stage, 0.44f, out Transform leftCol, out Transform rightCol);

            // Left: Pack Spotlight
            GameObject preview = CreateCard(leftCol, "Pack_Preview", offer.CardStyle);
            Stretch(preview.GetComponent<RectTransform>(), 0f, 0f);
            AddSpotlight(preview.transform, new Vector2(0.5f, 0.6f), new Vector2(460f, 460f), new Color(1f, 0.86f, 0.36f, 0.25f));
            Sprite art = FliporaPremiumSkin.LoadSpriteSafe(offer.ArtPath);
            if (art != null)
            {
                GameObject pic = new GameObject("Pic", typeof(RectTransform), typeof(Image));
                pic.layer = 5; pic.transform.SetParent(preview.transform, false);
                RectTransform pRt = pic.GetComponent<RectTransform>();
                pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.64f);
                pRt.sizeDelta = new Vector2(300f, 300f);
                Image img = pic.GetComponent<Image>();
                img.sprite = art; img.preserveAspect = true; img.raycastTarget = false;
            }
            var pTitle = CreateLabel(preview.transform, offer.Title.ToUpperInvariant(), 36f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(pTitle.rectTransform, 0f, 0f, 1f, 0f, 20f, 140f, -20f, 198f);

            string itemsLine = offer.Coins > 0 && offer.Gems > 0
                ? $"+{GameModeContext.FormatIndianCoins(offer.Coins)} Coins  &  +{offer.Gems:N0} Gems"
                : (offer.Coins > 0 ? $"+{GameModeContext.FormatIndianCoins(offer.Coins)} Gold Coins" : $"+{offer.Gems:N0} Royal Gems");
            var pItems = CreateLabel(preview.transform, itemsLine, 24f, EmeraldGlow, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(pItems.rectTransform, 0f, 0f, 1f, 0f, 20f, 76f, -20f, 130f);

            // Right: Coming Soon Info Card + Working Rewards / Back Actions
            GameObject infoCard = CreateCard(rightCol, "ComingSoon_Card", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(infoCard.GetComponent<RectTransform>(), 0f, 0f);

            GameObject csBadge = CreateCard(infoCard.transform, "ComingSoon_Badge", FliporaPremiumSkin.CardStyle.AmberGold);
            SetRect(csBadge.GetComponent<RectTransform>(), 0.15f, 1f, 0.85f, 1f, 0f, -112f, 0f, -38f);
            var csBadgeTxt = CreateLabel(csBadge.transform, "REAL-MONEY STORE • COMING SOON", 24f, new Color(0.16f, 0.08f, 0.01f), FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(csBadgeTxt.rectTransform, 14f, 4f);

            var descBox = CreateCard(infoCard.transform, "ComingSoon_DescBox", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(descBox.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 36f, 160f, -36f, -150f);

            var descTxt = CreateLabel(
                descBox.transform,
                "In-App Purchases for real-money Coin and Gem bundles are coming soon in an upcoming update!\n\n" +
                "In the meantime, you can earn free Coins & Gems by:\n" +
                "• Winning Arena matches & Daily Quests\n" +
                "• Claiming the 7-Day Royal Trail & Free Coin Drops\n" +
                "• Swapping Gems for Coins inside the Treasure Vault",
                23f, new Color(0.92f, 0.96f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            descTxt.textWrappingMode = TextWrappingModes.Normal;
            descTxt.fontSizeMin = 17f;
            descTxt.lineSpacing = 12f;
            Stretch(descTxt.rectTransform, 32f, 24f);

            Button backBtn = FliporaPremiumSkin.CreateBeveledButton(
                infoCard.transform, "BACK TO VAULT", FliporaPremiumSkin.BtnStyle.Blue, 320f, 88f, 22f, () =>
                {
                    PlayClickSound();
                    ShowShopPage(parent, onWalletChanged, onShopClosed);
                }).GetComponent<Button>();
            RectTransform cbRt = backBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = cbRt.anchorMax = new Vector2(0f, 0f);
            cbRt.pivot = new Vector2(0f, 0f);
            cbRt.anchoredPosition = new Vector2(36f, 36f);

            Button rewardsBtn = FliporaPremiumSkin.CreateBeveledButton(
                infoCard.transform, "GO TO REWARDS", FliporaPremiumSkin.BtnStyle.Emerald, 360f, 88f, 22f, () =>
                {
                    PlayClickSound();
                    ShowRewardsPage(parent, onWalletChanged);
                }).GetComponent<Button>();
            RectTransform rwRt = rewardsBtn.GetComponent<RectTransform>();
            rwRt.anchorMin = rwRt.anchorMax = new Vector2(1f, 0f);
            rwRt.pivot = new Vector2(1f, 0f);
            rwRt.anchoredPosition = new Vector2(-36f, 36f);

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        // =====================================================================
        // 2. ROYAL REWARDS & QUESTS (7-Day Trail Left + 3 Daily Quests Right)
        // =====================================================================

        public static void ShowRewardsPage(Transform parent, Action onWalletUpdated, string initialNotice = null)
        {
            if (parent == null) return;

            TextMeshProUGUI headerCoinsTxt = null;
            TextMeshProUGUI headerGemsTxt = null;
            TextMeshProUGUI toastTxt = null;
            TextMeshProUGUI hourlyTxt = null;
            Button hourlyBtn = null;
            TextMeshProUGUI hourlyBtnTxt = null;

            GameObject root = CreateLandscapeShell(
                parent,
                "ROYAL REWARDS & QUESTS",
                out Transform stage,
                out headerCoinsTxt,
                out headerGemsTxt,
                onBack: () => HomeLobbyModals.CloseActiveModal(),
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowRewardsPage(parent, onWalletUpdated, initialNotice)),
                onGemsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowRewardsPage(parent, onWalletUpdated, initialNotice)),
                showGems: true,
                onSettings: () => ShowSettingsPage(parent, () => ShowRewardsPage(parent, onWalletUpdated, initialNotice), onWalletUpdated));

            void SyncHeader()
            {
                if (headerCoinsTxt != null) headerCoinsTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
                if (headerGemsTxt != null) headerGemsTxt.text = $"{GameModeContext.Gems:N0}";
                onWalletUpdated?.Invoke();
            }

            CreateTwoColumnContainers(stage, 0.45f, out Transform leftCol, out Transform rightCol);

            // LEFT COLUMN: 7-Day Royal Trail + Milestone Chest + Daily Streak Claim
            GameObject trailCard = CreateCard(leftCol, "RoyalTrail_Card", FliporaPremiumSkin.CardStyle.NavyGold);
            Stretch(trailCard.GetComponent<RectTransform>(), 0f, 0f);

            var tHdr = CreateLabel(trailCard.transform, "7-DAY ROYAL TRAIL", 27f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(tHdr.rectTransform, 0f, 1f, 1f, 1f, 20f, -54f, -20f, -12f);

            int curDay = GameModeContext.CurrentStreakDay;
            bool claimedToday = GameModeContext.IsDailyRewardClaimed;
            var tiers = GameModeContext.DailyStreakTiers;

            var streakSub = CreateLabel(
                trailCard.transform,
                $"STREAK PROGRESS: DAY {curDay} OF 7  •  DAILY COINS & GEMS",
                14f, new Color(0.72f, 0.86f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(streakSub.rectTransform, 0f, 1f, 1f, 1f, 20f, -84f, -20f, -56f);

            Sprite checkIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Check_Green");
            Sprite coinIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");
            Sprite gemIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Sprite_Gem");
            Sprite trophyIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Trophy_Gold");
            Sprite coinsPileSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Coins_Pile") ?? coinIco;
            Sprite coinsChestSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Coins_Chest") ?? coinsPileSp;
            Sprite gemsClusterSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Gems_Cluster") ?? gemIco;
            Sprite chestStackIco = coinsPileSp ?? coinIco;

            // Middle Showcase Stage (Left: 2x3 Days 1..6 Card Grid; Right: Tall Day 7 Mega Chest Card)
            GameObject daysGrid = new GameObject("Days_GridPanel", typeof(RectTransform));
            daysGrid.layer = 5; daysGrid.transform.SetParent(trailCard.transform, false);
            SetRect(daysGrid.GetComponent<RectTransform>(), 0f, 0f, 0.63f, 1f, 22f, 198f, -6f, -94f);

            var dayCardImgs = new List<Image>();
            var dayChecks = new List<GameObject>();

            for (int i = 0; i < 6 && i < tiers.Length; i++)
            {
                var tier = tiers[i];
                bool isPast = tier.Day < curDay;
                bool isToday = tier.Day == curDay;
                bool done = isPast || (isToday && claimedToday);
                bool todayReady = isToday && !claimedToday;

                int col = i % 3;
                int row = i / 3; // 0 = top row (Days 1..3), 1 = bottom row (Days 4..6)
                float x0 = col / 3f;
                float x1 = (col + 1) / 3f;
                float y0 = row == 0 ? 0.51f : 0f;
                float y1 = row == 0 ? 1f : 0.49f;

                var cStyle = todayReady
                    ? FliporaPremiumSkin.CardStyle.ActiveGold
                    : (done ? FliporaPremiumSkin.CardStyle.SlateDone : FliporaPremiumSkin.CardStyle.RecessedWell);
                GameObject dc = CreateCard(daysGrid.transform, $"DayCard_{tier.Day}", cStyle);
                SetRect(dc.GetComponent<RectTransform>(), x0, y0, x1, y1, 5f, 5f, -5f, -5f);
                dayCardImgs.Add(dc.GetComponent<Image>());

                AddSpotlight(dc.transform, new Vector2(0.5f, 0.50f), new Vector2(180f, 180f),
                    todayReady ? new Color(1f, 0.86f, 0.30f, 0.34f) : new Color(0.28f, 0.62f, 1f, 0.18f));

                GameObject hdrStrip = CreateCard(dc.transform, "DayHdr",
                    todayReady ? FliporaPremiumSkin.CardStyle.AmberGold : FliporaPremiumSkin.CardStyle.HeaderBar);
                SetRect(hdrStrip.GetComponent<RectTransform>(), 0f, 0.78f, 1f, 1f, 6f, 0f, -6f, -6f);

                var dLbl = CreateLabel(hdrStrip.transform, $"DAY {tier.Day}", 16f,
                    todayReady ? new Color(0.14f, 0.08f, 0f) : (done ? EmeraldGlow : Color.white),
                    FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(dLbl.rectTransform, 4f, 2f);

                // Escalating Rich 3D Coin / Chest / Gem Cluster Artwork filling the card center cleanly
                Sprite mainArt = (i >= 4) ? coinsChestSp : coinsPileSp;
                float mainSz = i >= 4 ? 132f : (i >= 2 ? 124f : 114f);
                if (mainArt != null)
                {
                    GameObject ic = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                    ic.layer = 5; ic.transform.SetParent(dc.transform, false);
                    RectTransform iRt = ic.GetComponent<RectTransform>();
                    iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.50f);
                    iRt.anchoredPosition = tier.Gems > 0 && gemsClusterSp != null ? new Vector2(-12f, 2f) : new Vector2(0f, 2f);
                    iRt.sizeDelta = new Vector2(mainSz, mainSz);
                    Image icImg = ic.GetComponent<Image>();
                    icImg.sprite = mainArt; icImg.preserveAspect = true; icImg.raycastTarget = false;
                }
                if (tier.Gems > 0 && gemsClusterSp != null)
                {
                    Sprite gemOverlaySp = i >= 2 ? gemsClusterSp : gemIco;
                    float gSz = i >= 2 ? 78f : 52f;
                    GameObject gic = new GameObject("GemIco", typeof(RectTransform), typeof(Image));
                    gic.layer = 5; gic.transform.SetParent(dc.transform, false);
                    RectTransform gRt = gic.GetComponent<RectTransform>();
                    gRt.anchorMin = gRt.anchorMax = new Vector2(0.5f, 0.50f);
                    gRt.anchoredPosition = new Vector2(36f, -16f);
                    gRt.sizeDelta = new Vector2(gSz, gSz);
                    Image giImg = gic.GetComponent<Image>();
                    giImg.sprite = gemOverlaySp; giImg.preserveAspect = true; giImg.raycastTarget = false;
                }

                GameObject footPill = CreateCard(dc.transform, "RewardFooter", FliporaPremiumSkin.CardStyle.RecessedWell);
                SetRect(footPill.GetComponent<RectTransform>(), 0.05f, 0.04f, 0.95f, 0.24f, 0f, 0f, 0f, 0f);

                string rwStr = tier.Gems > 0 ? $"+{tier.ShortLabel} • +{tier.Gems}G" : $"+{tier.ShortLabel}";
                var rwTxt = CreateLabel(footPill.transform, rwStr, 15f,
                    todayReady ? GoldBright : (done ? new Color(0.68f, 0.96f, 0.78f) : Color.white),
                    FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(rwTxt.rectTransform, 6f, 2f);

                if (checkIco != null)
                {
                    GameObject chk = new GameObject("DoneCheck", typeof(RectTransform), typeof(Image));
                    chk.layer = 5; chk.transform.SetParent(dc.transform, false);
                    RectTransform chkRt = chk.GetComponent<RectTransform>();
                    chkRt.anchorMin = chkRt.anchorMax = new Vector2(1f, 1f);
                    chkRt.pivot = new Vector2(1f, 1f);
                    chkRt.anchoredPosition = new Vector2(-6f, -6f);
                    chkRt.sizeDelta = new Vector2(26f, 26f);
                    Image chkImg = chk.GetComponent<Image>();
                    chkImg.sprite = checkIco; chkImg.preserveAspect = true; chkImg.raycastTarget = false;
                    chk.SetActive(done);
                    dayChecks.Add(chk);
                }
            }

            // Right Showcase Pedestal Card inside Left Column: GRAND DAY 7 TREASURE HOARD
            bool day7Today = curDay >= 7 && !claimedToday;
            GameObject d7Card = CreateCard(trailCard.transform, "Day7_MegaChestCard",
                day7Today ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.RoyalPurple);
            SetRect(d7Card.GetComponent<RectTransform>(), 0.63f, 0f, 1f, 1f, 6f, 203f, -22f, -99f);
            AddSpotlight(d7Card.transform, new Vector2(0.5f, 0.52f), new Vector2(360f, 380f), new Color(1f, 0.88f, 0.36f, 0.58f));

            GameObject d7Badge = CreateCard(d7Card.transform, "D7Badge", FliporaPremiumSkin.CardStyle.AmberGold);
            SetRect(d7Badge.GetComponent<RectTransform>(), 0.06f, 1f, 0.94f, 1f, 0f, -52f, 0f, -10f);
            var d7Hdr = CreateLabel(d7Badge.transform, "DAY 7 FINALE", 17f, new Color(0.14f, 0.08f, 0f), FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(d7Hdr.rectTransform, 6f, 2f);

            GameObject d7SubPill = CreateCard(d7Card.transform, "D7JackpotPill", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(d7SubPill.GetComponent<RectTransform>(), 0.08f, 1f, 0.92f, 1f, 0f, -92f, 0f, -58f);
            var d7SubTxt = CreateLabel(d7SubPill.transform, "GRAND JACKPOT", 14f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(d7SubTxt.rectTransform, 6f, 2f);

            // Layered Coin Hoard + Gem Cluster + Huge Centerpiece Jeweled Chest (eliminates blank space!)
            if (coinsPileSp != null)
            {
                GameObject bgCoins = new GameObject("Hoard_CoinsPile", typeof(RectTransform), typeof(Image));
                bgCoins.layer = 5; bgCoins.transform.SetParent(d7Card.transform, false);
                RectTransform bcRt = bgCoins.GetComponent<RectTransform>();
                bcRt.anchorMin = bcRt.anchorMax = new Vector2(0.5f, 0.42f);
                bcRt.anchoredPosition = new Vector2(-54f, -44f);
                bcRt.sizeDelta = new Vector2(168f, 168f);
                Image bcImg = bgCoins.GetComponent<Image>();
                bcImg.sprite = coinsPileSp; bcImg.preserveAspect = true; bcImg.raycastTarget = false;
            }
            if (gemsClusterSp != null)
            {
                GameObject bgGems = new GameObject("Hoard_GemsCluster", typeof(RectTransform), typeof(Image));
                bgGems.layer = 5; bgGems.transform.SetParent(d7Card.transform, false);
                RectTransform bgRt = bgGems.GetComponent<RectTransform>();
                bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.42f);
                bgRt.anchoredPosition = new Vector2(60f, -42f);
                bgRt.sizeDelta = new Vector2(154f, 154f);
                Image bgImg = bgGems.GetComponent<Image>();
                bgImg.sprite = gemsClusterSp; bgImg.preserveAspect = true; bgImg.raycastTarget = false;
            }

            Sprite chestArt = FliporaPremiumSkin.LoadSpriteSafe("UI/Premium/Chest_Milestone_Jeweled")
                              ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Hero_Emperor")
                              ?? coinsChestSp;
            if (chestArt != null)
            {
                GameObject d7 = new GameObject("Day7_MegaChest", typeof(RectTransform), typeof(Image));
                d7.layer = 5; d7.transform.SetParent(d7Card.transform, false);
                RectTransform d7Rt = d7.GetComponent<RectTransform>();
                d7Rt.anchorMin = d7Rt.anchorMax = new Vector2(0.5f, 0.54f);
                d7Rt.anchoredPosition = new Vector2(0f, 12f);
                d7Rt.sizeDelta = new Vector2(258f, 266f);
                Image d7Img = d7.GetComponent<Image>();
                d7Img.sprite = chestArt; d7Img.preserveAspect = true; d7Img.raycastTarget = false;
            }

            // Floating gold coins flanking upper corners of the mega chest
            if (coinIco != null)
            {
                Vector2[] floatPos = { new Vector2(-92f, 84f), new Vector2(92f, 94f), new Vector2(-78f, -118f), new Vector2(82f, -116f) };
                float[] floatSz = { 46f, 40f, 42f, 38f };
                float[] floatRot = { 18f, -22f, -15f, 24f };
                for (int c = 0; c < floatPos.Length; c++)
                {
                    GameObject fc = new GameObject($"FloatCoin_{c}", typeof(RectTransform), typeof(Image));
                    fc.layer = 5; fc.transform.SetParent(d7Card.transform, false);
                    RectTransform fcRt = fc.GetComponent<RectTransform>();
                    fcRt.anchorMin = fcRt.anchorMax = new Vector2(0.5f, 0.52f);
                    fcRt.anchoredPosition = floatPos[c];
                    fcRt.sizeDelta = new Vector2(floatSz[c], floatSz[c]);
                    fcRt.localRotation = Quaternion.Euler(0f, 0f, floatRot[c]);
                    Image fcImg = fc.GetComponent<Image>();
                    fcImg.sprite = (c % 2 == 1 && gemIco != null) ? gemIco : coinIco;
                    fcImg.preserveAspect = true; fcImg.raycastTarget = false;
                }
            }

            GameObject d7Foot = CreateCard(d7Card.transform, "D7Foot", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(d7Foot.GetComponent<RectTransform>(), 0.06f, 0f, 0.94f, 0f, 0f, 12f, 0f, 94f);
            var d7Lbl = CreateLabel(d7Foot.transform, "MEGA CHEST\n+5,000  •  +75 GEMS", 16f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(d7Lbl.rectTransform, 8f, 6f);

            // Milestone Progress Card + Open Chest CTA at y = 108..184
            int doneQuests = GameModeContext.CompletedDailyQuestCount;
            GameObject mileStrip = CreateCard(trailCard.transform, "Milestone_Well", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(mileStrip.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 22f, 108f, -22f, 184f);

            if (trophyIco != null)
            {
                GameObject mIco = new GameObject("MileIco", typeof(RectTransform), typeof(Image));
                mIco.layer = 5; mIco.transform.SetParent(mileStrip.transform, false);
                RectTransform miRt = mIco.GetComponent<RectTransform>();
                miRt.anchorMin = miRt.anchorMax = new Vector2(0f, 0.5f);
                miRt.anchoredPosition = new Vector2(36f, 0f);
                miRt.sizeDelta = new Vector2(40f, 40f);
                Image miImg = mIco.GetComponent<Image>();
                miImg.sprite = trophyIco; miImg.preserveAspect = true; miImg.raycastTarget = false;
            }

            CreateProgressMeter(mileStrip.transform, Mathf.Clamp01(doneQuests / 3f), $"QUEST MILESTONE: {doneQuests}/3", 68f, 16f, -214f, 44f, Color.white);

            bool bonusClaimed = GameModeContext.IsDailyQuestBonusClaimed;
            Button chestBtn = FliporaPremiumSkin.CreateBeveledButton(
                mileStrip.transform, bonusClaimed ? "CLAIMED" : "OPEN CHEST",
                bonusClaimed ? FliporaPremiumSkin.BtnStyle.DarkSlate : FliporaPremiumSkin.BtnStyle.Gold, 186f, 52f, 17f, null).GetComponent<Button>();
            RectTransform cbRt = chestBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = cbRt.anchorMax = new Vector2(1f, 0.5f);
            cbRt.pivot = new Vector2(1f, 0.5f);
            cbRt.anchoredPosition = new Vector2(-12f, 0f);
            chestBtn.interactable = !bonusClaimed;
            chestBtn.onClick.AddListener(() =>
            {
                if (GameModeContext.ClaimDailyQuestBonus(out int bc, out int bg))
                {
                    PlayCoinCascade();
                    chestBtn.interactable = false;
                    chestBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                    var bTmp = chestBtn.GetComponentInChildren<TextMeshProUGUI>();
                    if (bTmp != null) { bTmp.text = "CLAIMED"; bTmp.color = Color.white; }
                    ShowToast(toastTxt, $"Milestone Chest Opened! +{bc} Coins, +{bg} Gems & +250 XP!", EmeraldGlow);
                    SyncHeader();
                }
            });

            var todayTier = GameModeContext.GetTodayRewardTier();
            Button streakBtn = FliporaPremiumSkin.CreateBeveledButton(
                trailCard.transform,
                claimedToday ? $"DAY {curDay} REWARD CLAIMED" : $"CLAIM DAY {curDay} (+{todayTier.Coins:N0})",
                claimedToday ? FliporaPremiumSkin.BtnStyle.DarkSlate : FliporaPremiumSkin.BtnStyle.Emerald,
                740f, 70f, 24f, null).GetComponent<Button>();
            RectTransform sbRt = streakBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 0f); sbRt.anchorMax = new Vector2(1f, 0f);
            sbRt.pivot = new Vector2(0.5f, 0f);
            sbRt.offsetMin = new Vector2(22f, 22f); sbRt.offsetMax = new Vector2(-22f, 94f);
            streakBtn.interactable = !claimedToday;
            streakBtn.onClick.AddListener(() =>
            {
                if (GameModeContext.ClaimDailyReward(out int c, out int g))
                {
                    PlayCoinCascade();
                    streakBtn.interactable = false;
                    streakBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                    streakBtn.GetComponentInChildren<TextMeshProUGUI>().text = $"DAY {curDay} REWARD CLAIMED";
                    int idx = curDay - 1;
                    if (idx >= 0 && idx < dayCardImgs.Count)
                        dayCardImgs[idx].sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.SlateDone);
                    if (idx >= 0 && idx < dayChecks.Count && dayChecks[idx] != null)
                        dayChecks[idx].SetActive(true);
                    ShowToast(toastTxt, $"Collected +{c:N0} Coins, +{g} Gems & +100 XP for Day {curDay}!", EmeraldGlow);
                    SyncHeader();
                }
            });

            // RIGHT COLUMN: Daily Quests (3 Structured Cards) + Timed Vault Drop Strip
            GameObject qPanel = CreateCard(rightCol, "DailyQuests_Panel", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(qPanel.GetComponent<RectTransform>(), 0f, 0f);

            var qHdr = CreateLabel(qPanel.transform, "DAILY QUESTS", 27f, GoldBright, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(qHdr.rectTransform, 0f, 1f, 0.65f, 1f, 26f, -58f, 0f, -12f);

            GameObject qCountPill = CreateCard(qPanel.transform, "QuestsDone_Pill", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(qCountPill.GetComponent<RectTransform>(), 0.68f, 1f, 1f, 1f, 0f, -56f, -24f, -14f);
            var qCountTxt = CreateLabel(qCountPill.transform, $"{doneQuests} / 3 COMPLETE", 16f,
                doneQuests >= 3 ? EmeraldGlow : CyanAccent, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(qCountTxt.rectTransform, 8f, 2f);

            GameObject qStack = new GameObject("Quests_Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            qStack.layer = 5; qStack.transform.SetParent(qPanel.transform, false);
            SetRect(qStack.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 22f, 152f, -22f, -70f);
            VerticalLayoutGroup qVlg = qStack.GetComponent<VerticalLayoutGroup>();
            qVlg.spacing = 14f;
            qVlg.childControlWidth = true; qVlg.childControlHeight = true;
            qVlg.childForceExpandWidth = true; qVlg.childForceExpandHeight = true;

            var quests = GameModeContext.GetDailyQuests();
            string[] qIcons = { "UI/Icons/Icon_Swords_1v1", "UI/Icons/Icon_Cards_Arcade", "UI/Icons/Icon_Chat" };
            string[] qSubs =
            {
                "Play matches across any World Tour city table",
                "Win a match at any Royal table to claim",
                "Send a quick chat or message during a match"
            };
            for (int i = 0; i < quests.Count; i++)
            {
                DailyQuestInfo q = quests[i];
                string ico = i < qIcons.Length ? qIcons[i] : "UI/Icons/Icon_Trophy_Gold";
                string sub = i < qSubs.Length ? qSubs[i] : "Complete this objective to earn rewards";
                CreateQuestHorizontalCard(qStack.transform, q, ico, sub, coinIco, gemIco, () =>
                {
                    if (GameModeContext.ClaimDailyQuest(q.Index, out int qc, out int qg))
                    {
                        PlayCoinCascade();
                        SyncHeader();
                        ShowToast(toastTxt, $"Quest Claimed! +{qc} Coins{(qg > 0 ? $", +{qg} Gems" : "")} & +150 XP!", EmeraldGlow);
                        return true;
                    }
                    return false;
                });
            }

            // Timed Vault Drop Card + Toast Footer in Right Panel
            GameObject dropStrip = CreateCard(qPanel.transform, "VaultDrop_Strip", FliporaPremiumSkin.CardStyle.RoyalPurple);
            Image dropStripBg = dropStrip.GetComponent<Image>();
            SetRect(dropStrip.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 22f, 58f, -22f, 136f);

            if (chestStackIco != null)
            {
                GameObject dvIco = new GameObject("VaultIco", typeof(RectTransform), typeof(Image));
                dvIco.layer = 5; dvIco.transform.SetParent(dropStrip.transform, false);
                RectTransform dvRt = dvIco.GetComponent<RectTransform>();
                dvRt.anchorMin = dvRt.anchorMax = new Vector2(0f, 0.5f);
                dvRt.anchoredPosition = new Vector2(42f, 0f);
                dvRt.sizeDelta = new Vector2(48f, 48f);
                Image dvi = dvIco.GetComponent<Image>();
                dvi.sprite = chestStackIco; dvi.preserveAspect = true; dvi.raycastTarget = false;
            }

            hourlyTxt = CreateLabel(dropStrip.transform, "TIMED VAULT DROP READY  •  +500 COINS", 20f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(hourlyTxt.rectTransform, 0f, 0f, 1f, 1f, 80f, 4f, -230f, -4f);
            hourlyBtn = FliporaPremiumSkin.CreateBeveledButton(
                dropStrip.transform, "CLAIM +500", FliporaPremiumSkin.BtnStyle.Gold, 198f, 54f, 18f, () =>
                {
                    if (GameModeContext.ClaimHourlyDrop(out int dropCoins))
                    {
                        PlayCoinCascade();
                        SyncHeader();
                        ShowToast(toastTxt, $"Vault Drop Collected! +{dropCoins} Coins & +75 XP!", EmeraldGlow);
                    }
                }).GetComponent<Button>();
            hourlyBtnTxt = hourlyBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform hbRt = hourlyBtn.GetComponent<RectTransform>();
            hbRt.anchorMin = hbRt.anchorMax = new Vector2(1f, 0.5f);
            hbRt.pivot = new Vector2(1f, 0.5f);
            hbRt.anchoredPosition = new Vector2(-16f, 0f);

            string startNotice = !string.IsNullOrEmpty(initialNotice)
                ? initialNotice
                : (claimedToday ? "Complete Daily Quests & collect Timed Vault Drops!" : $"Day {curDay} Royal Reward ready to claim!");
            toastTxt = CreateLabel(qPanel.transform, startNotice, 16f, GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(toastTxt.rectTransform, 0f, 0f, 1f, 0f, 24f, 12f, -24f, 52f);

            var ticker = root.AddComponent<DynamicPageTicker>();
            void UpdateTimers()
            {
                bool ready = GameModeContext.CanClaimHourlyDrop(out TimeSpan rem);
                if (dropStripBg != null)
                {
                    dropStripBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                        ready ? FliporaPremiumSkin.CardStyle.RoyalPurple : FliporaPremiumSkin.CardStyle.NavyGold);
                }
                if (hourlyTxt != null) hourlyTxt.text = ready ? "TIMED VAULT DROP READY  •  +500 FREE COINS" : $"TIMED VAULT RECHARGING ({rem.Minutes:D2}:{rem.Seconds:D2})";
                if (hourlyBtn != null)
                {
                    hourlyBtn.interactable = ready;
                    hourlyBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(ready ? FliporaPremiumSkin.BtnStyle.Gold : FliporaPremiumSkin.BtnStyle.DarkSlate);
                }
                if (hourlyBtnTxt != null)
                {
                    hourlyBtnTxt.text = ready ? "CLAIM +500" : $"{rem.Minutes:D2}:{rem.Seconds:D2}";
                    hourlyBtnTxt.color = ready ? new Color(0.16f, 0.08f, 0.01f) : Color.white;
                }
            }
            UpdateTimers();
            ticker.OnTick = UpdateTimers;

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static void CreateQuestHorizontalCard(
            Transform parent,
            DailyQuestInfo q,
            string iconPath,
            string subtitle,
            Sprite coinIco,
            Sprite gemIco,
            Func<bool> onClaim)
        {
            bool complete = q.Current >= q.Target;
            var style = (complete && !q.Claimed)
                ? FliporaPremiumSkin.CardStyle.ActiveGold
                : (q.Claimed ? FliporaPremiumSkin.CardStyle.SlateDone : FliporaPremiumSkin.CardStyle.NavyGold);
            GameObject card = CreateCard(parent, $"Quest_{q.Index}", style);
            Image cardBg = card.GetComponent<Image>();

            // 1. Sculpted Left Icon Medallion
            GameObject med = CreateCard(card.transform, "IconMedallion", FliporaPremiumSkin.CardStyle.RecessedWell);
            RectTransform medRt = med.GetComponent<RectTransform>();
            medRt.anchorMin = medRt.anchorMax = new Vector2(0f, 0.5f);
            medRt.pivot = new Vector2(0f, 0.5f);
            medRt.anchoredPosition = new Vector2(20f, 0f);
            medRt.sizeDelta = new Vector2(112f, 112f);

            Sprite ico = FliporaPremiumSkin.LoadSpriteSafe(iconPath);
            if (ico != null)
            {
                GameObject ig = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                ig.layer = 5; ig.transform.SetParent(med.transform, false);
                RectTransform ir = ig.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.sizeDelta = new Vector2(72f, 72f);
                Image im = ig.GetComponent<Image>();
                im.sprite = ico; im.preserveAspect = true; im.raycastTarget = false;
            }

            // 2. Center Stack: Bold Title + Descriptive Goal Subtitle + Sleek Progress Meter
            var tTmp = CreateLabel(card.transform, q.Title.ToUpperInvariant(), 23f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(tTmp.rectTransform, 0f, 0.60f, 1f, 0.92f, 152f, 0f, -334f, 0f);

            var subTmp = CreateLabel(card.transform, subtitle, 16f, new Color(0.74f, 0.88f, 1f), FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            SetRect(subTmp.rectTransform, 0f, 0.39f, 1f, 0.62f, 152f, 0f, -334f, 0f);

            string progStr = q.Claimed ? "CLAIMED" : (complete ? "READY TO CLAIM!" : $"{q.Current} / {q.Target}");
            CreateProgressMeter(card.transform, q.Target > 0 ? Mathf.Clamp01((float)q.Current / q.Target) : 1f, progStr, 152f, 20f, -334f, 36f, Color.white);

            // 3. Dedicated Recessed Reward Badge (Coin or Gem Art + Amount)
            GameObject rwBox = CreateCard(card.transform, "Reward_Pill", FliporaPremiumSkin.CardStyle.RecessedWell);
            RectTransform rwRt = rwBox.GetComponent<RectTransform>();
            rwRt.anchorMin = rwRt.anchorMax = new Vector2(1f, 0.5f);
            rwRt.pivot = new Vector2(1f, 0.5f);
            rwRt.anchoredPosition = new Vector2(-196f, 0f);
            rwRt.sizeDelta = new Vector2(118f, 108f);

            Sprite rwIcon = q.RewardGems > 0 ? gemIco : coinIco;
            if (rwIcon != null)
            {
                GameObject ri = new GameObject("RwIcon", typeof(RectTransform), typeof(Image));
                ri.layer = 5; ri.transform.SetParent(rwBox.transform, false);
                RectTransform rir = ri.GetComponent<RectTransform>();
                rir.anchorMin = rir.anchorMax = new Vector2(0.5f, 0.64f);
                rir.sizeDelta = new Vector2(44f, 44f);
                Image rim = ri.GetComponent<Image>();
                rim.sprite = rwIcon; rim.preserveAspect = true; rim.raycastTarget = false;
            }

            string rw = q.RewardGems > 0 ? $"+{q.RewardGems} GEMS" : $"+{q.RewardCoins:N0}";
            var rwLbl = CreateLabel(rwBox.transform, rw, 17f, q.RewardGems > 0 ? CyanAccent : GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(rwLbl.rectTransform, 0f, 0f, 1f, 0.42f, 6f, 6f, -6f, -2f);

            // 4. Right Action Button
            Button btn = FliporaPremiumSkin.CreateBeveledButton(
                card.transform, q.Claimed ? "CLAIMED" : (complete ? "CLAIM" : "ACTIVE"),
                q.Claimed || !complete ? FliporaPremiumSkin.BtnStyle.DarkSlate : FliporaPremiumSkin.BtnStyle.Emerald,
                160f, 68f, 20f, null).GetComponent<Button>();
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.pivot = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-20f, 0f);
            btn.interactable = complete && !q.Claimed;
            btn.onClick.AddListener(() =>
            {
                if (onClaim != null && onClaim())
                {
                    btn.interactable = false;
                    btn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                    btn.GetComponentInChildren<TextMeshProUGUI>().text = "CLAIMED";
                    if (cardBg != null) cardBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.SlateDone);
                }
            });
        }

        // =====================================================================
        // 3. ROYAL PROFILE (Left Grand Emperor Crest + Right 3x2 City Stamps)
        // =====================================================================

        public static void ShowProfilePage(Transform parent, Action onOpenSettings = null, Action onWalletUpdated = null)
        {
            if (parent == null) return;

            TextMeshProUGUI toastTxt = null;
            TextMeshProUGUI heroNameTxt = null;

            GameObject root = CreateLandscapeShell(
                parent,
                "ROYAL PROFILE",
                out Transform stage,
                out _,
                out _,
                onBack: () => HomeLobbyModals.CloseActiveModal(),
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowProfilePage(parent, onOpenSettings, onWalletUpdated)),
                onGemsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowProfilePage(parent, onOpenSettings, onWalletUpdated)),
                showGems: true,
                onSettings: onOpenSettings);

            CreateTwoColumnContainers(stage, 0.44f, out Transform leftCol, out Transform rightCol);

            // LEFT: Emperor Winged Crest + Stats + Inline Rename
            GameObject pCard = CreateCard(leftCol, "Profile_Hero_Card", FliporaPremiumSkin.CardStyle.NavyGold);
            Stretch(pCard.GetComponent<RectTransform>(), 0f, 0f);
            AddSpotlight(pCard.transform, new Vector2(0.5f, 0.68f), new Vector2(560f, 440f), new Color(1f, 0.82f, 0.28f, 0.25f));

            Sprite shieldFrame = FliporaPremiumSkin.LoadSpriteSafe("UI/Premium/Icon_League_Shield_Winged");
            Image avRing = FliporaLandscapeKit.CreateCircularPortrait(
                pCard.transform, "Avatar_Hero", FliporaLandscapeKit.LoadAvatarByIndex(0), 178f);
            RectTransform avRt = avRing.GetComponent<RectTransform>();
            avRt.anchorMin = avRt.anchorMax = new Vector2(0.5f, 0.72f);
            avRt.anchoredPosition = Vector2.zero;

            if (shieldFrame != null)
            {
                GameObject sh = new GameObject("WingedFrame", typeof(RectTransform), typeof(Image));
                sh.layer = 5; sh.transform.SetParent(pCard.transform, false);
                RectTransform sRt = sh.GetComponent<RectTransform>();
                sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.72f);
                sRt.sizeDelta = new Vector2(360f, 290f);
                Image shImg = sh.GetComponent<Image>();
                shImg.sprite = shieldFrame; shImg.preserveAspect = true; shImg.raycastTarget = false;
            }

            heroNameTxt = CreateLabel(pCard.transform, $"{GameModeContext.Username.ToUpperInvariant()} • LVL {GameModeContext.Level}", 34f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(heroNameTxt.rectTransform, 0f, 0f, 1f, 0f, 24f, 344f, -24f, 396f);

            float xpRatio = GameModeContext.XPRequired > 0 ? Mathf.Clamp01((float)GameModeContext.XP / GameModeContext.XPRequired) : 0.6f;
            CreateProgressMeter(pCard.transform, xpRatio, $"XP {GameModeContext.XP:N0} / {GameModeContext.XPRequired:N0}", 44f, 286f, -44f, 44f, Color.white);

            int played = GameModeContext.MatchesPlayed;
            int won = GameModeContext.MatchesWon;
            int winRate = played > 0 ? Mathf.RoundToInt(100f * won / played) : 0;

            GameObject statRow = new GameObject("StatRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            statRow.layer = 5; statRow.transform.SetParent(pCard.transform, false);
            SetRect(statRow.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 32f, 152f, -32f, 266f);
            HorizontalLayoutGroup sHlg = statRow.GetComponent<HorizontalLayoutGroup>();
            sHlg.spacing = 16f; sHlg.childControlWidth = true; sHlg.childControlHeight = true;
            sHlg.childForceExpandWidth = true; sHlg.childForceExpandHeight = true;

            CreateStatMedallion(statRow.transform, $"{won}", "TROPHIES", "UI/Icons/Icon_Trophy_Gold");
            CreateStatMedallion(statRow.transform, $"{winRate}%", "WIN RATE", "UI/Crown_Gold");

            // Inline Rename Bar + Copy ID
            TMP_InputField nameInput = CreateInputField(pCard.transform, GameModeContext.Username, "Display name...", 22f, TextAlignmentOptions.MidlineLeft);
            SetRect(nameInput.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 32f, 56f, -238f, 126f);

            Button saveBtn = FliporaPremiumSkin.CreateBeveledButton(
                pCard.transform, "SAVE NAME", FliporaPremiumSkin.BtnStyle.Blue, 186f, 68f, 20f, () =>
                {
                    PlayClickSound();
                    string entered = nameInput.text != null ? nameInput.text.Trim() : string.Empty;
                    if (string.IsNullOrEmpty(entered)) return;
                    GameModeContext.SetUsername(entered);
                    heroNameTxt.text = $"{GameModeContext.Username.ToUpperInvariant()} • LVL {GameModeContext.Level}";
                    onWalletUpdated?.Invoke();
                    ShowToast(toastTxt, $"Updated player name to {GameModeContext.Username}!", EmeraldGlow);
                }).GetComponent<Button>();
            RectTransform snRt = saveBtn.GetComponent<RectTransform>();
            snRt.anchorMin = snRt.anchorMax = new Vector2(1f, 0f);
            snRt.pivot = new Vector2(1f, 0f);
            snRt.anchoredPosition = new Vector2(-32f, 56f);

            toastTxt = CreateLabel(pCard.transform, $"ID: {GameModeContext.PlayerTag}  •  Earn Coins to unlock all 6 World Tour Stamps", 16f, GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(toastTxt.rectTransform, 0f, 0f, 1f, 0f, 24f, 12f, -24f, 46f);

            // RIGHT: 3x2 World Tour City Stamps
            GameObject rCard = CreateCard(rightCol, "WorldTour_Stamps", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(rCard.GetComponent<RectTransform>(), 0f, 0f);

            (string city, int fee, string art)[] cities = {
                ("DELHI", 500, "UI/Cities/City_Delhi"),
                ("LONDON", 2500, "UI/Cities/City_London"),
                ("PARIS", 10000, "UI/Cities/City_Paris"),
                ("DUBAI", 25000, "UI/Cities/City_Dubai"),
                ("VEGAS", 50000, "UI/Cities/City_Vegas"),
                ("MONTE CARLO", 100000, "UI/Cities/City_MonteCarlo")
            };
            int unlockedCount = 0;
            foreach (var c in cities) if (GameModeContext.Coins >= c.fee) unlockedCount++;

            var stHdr = CreateLabel(rCard.transform, $"WORLD TOUR STAMPS • {unlockedCount}/6 UNLOCKED", 26f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(stHdr.rectTransform, 0f, 1f, 1f, 1f, 24f, -66f, -24f, -14f);

            GameObject grid = new GameObject("Stamps_Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            grid.layer = 5; grid.transform.SetParent(rCard.transform, false);
            SetRect(grid.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 36f, 28f, -36f, -84f);
            GridLayoutGroup glg = grid.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(276f, 360f);
            glg.spacing = new Vector2(26f, 26f);
            glg.childAlignment = TextAnchor.MiddleCenter;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;

            for (int i = 0; i < cities.Length; i++)
            {
                bool unlocked = GameModeContext.Coins >= cities[i].fee;
                CreateCityStampMedallion(grid.transform, cities[i].city, cities[i].art, unlocked);
            }

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static void CreateStatMedallion(Transform parent, string value, string label, string iconPath)
        {
            GameObject card = CreateCard(parent, $"Stat_{label}", FliporaPremiumSkin.CardStyle.RecessedWell);
            Sprite ico = FliporaPremiumSkin.LoadSpriteSafe(iconPath);
            if (ico != null)
            {
                GameObject g = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                g.layer = 5; g.transform.SetParent(card.transform, false);
                RectTransform ir = g.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(54f, 0f);
                ir.sizeDelta = new Vector2(68f, 68f);
                Image im = g.GetComponent<Image>();
                im.sprite = ico; im.preserveAspect = true; im.raycastTarget = false;
            }
            var v = CreateLabel(card.transform, value, 34f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(v.rectTransform, 0f, 0.42f, 1f, 0.94f, 94f, 0f, -14f, 0f);
            var l = CreateLabel(card.transform, label, 18f, GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(l.rectTransform, 0f, 0.08f, 1f, 0.44f, 94f, 0f, -14f, 0f);
        }

        private static void CreateCityStampMedallion(Transform parent, string city, string artPath, bool unlocked)
        {
            GameObject slot = new GameObject($"Stamp_{city}", typeof(RectTransform));
            slot.layer = 5; slot.transform.SetParent(parent, false);

            Sprite art = FliporaPremiumSkin.LoadSpriteSafe(artPath);
            Image circleImg = FliporaLandscapeKit.CreateCircularPortrait(
                slot.transform, "Medal", art, 256f, unlocked ? FliporaLandscapeKit.GoldAccent : new Color(0.45f, 0.52f, 0.66f, 0.7f));
            RectTransform cRt = circleImg.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.58f);
            cRt.anchoredPosition = Vector2.zero;

            if (!unlocked)
            {
                Transform p = circleImg.transform.Find("Mask/Portrait");
                if (p != null && p.GetComponent<Image>() != null)
                    p.GetComponent<Image>().color = new Color(0.32f, 0.36f, 0.48f, 0.65f);
            }

            GameObject pill = CreateCard(slot.transform, "LabelPill", FliporaPremiumSkin.CardStyle.NavyGold);
            SetRect(pill.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, -124f, 6f, 124f, 58f);
            var lbl = CreateLabel(pill.transform, unlocked ? city : $"{city} (LOCKED)", 20f, unlocked ? Color.white : GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(lbl.rectTransform, 10f, 2f);
        }

        // =====================================================================
        // 4. PRIVATE ROOM (Interactive Card Table Left + Entry Coins & Code Right)
        // =====================================================================

        public static void ShowPrivateRoomPage(Transform parent, Action<string, int> onLaunchMatch, Action onWalletUpdated = null)
        {
            if (parent == null) return;

            int selectedPlayers = 4;
            bool isTeamFormat = false;
            int selectedStake = 0;
            bool inLiveRoom = false;
            OnlineRoomStateMsg liveRoomState = null;

            TextMeshProUGUI countNumTxt = null;
            TextMeshProUGUI playersModeHint = null;
            TextMeshProUGUI toastTxt = null;
            RectTransform previewTableRt = null;
            Button joinBtn = null;
            Button hostBtn = null;
            TextMeshProUGUI joinBtnTxt = null;
            TextMeshProUGUI hostBtnTxt = null;
            TMP_InputField codeInput = null;
            Button minusBtn = null;
            Button plusBtn = null;
            Button formatBtn = null;

            GameObject root = CreateLandscapeShell(
                parent,
                "PRIVATE ROOM",
                out Transform stage,
                out _,
                out _,
                onBack: () =>
                {
                    if (inLiveRoom) FliporaOnlineClient.Instance?.LeaveRoom();
                    HomeLobbyModals.CloseActiveModal();
                },
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowPrivateRoomPage(parent, onLaunchMatch, onWalletUpdated)),
                onGemsPlus: null,
                showGems: false,
                onSettings: () => ShowSettingsPage(parent, () => ShowPrivateRoomPage(parent, onLaunchMatch, onWalletUpdated), onWalletUpdated));

            CreateTwoColumnContainers(stage, 0.52f, out Transform leftCol, out Transform rightCol);

            // LEFT STAGE: Interactive Card Table + Dynamic 2-20 Player Seats + Player Stepper
            ThemeTableStage(
                leftCol,
                selectedPlayers,
                out previewTableRt,
                out Transform seatsRoot,
                out countNumTxt,
                out playersModeHint,
                out minusBtn,
                out plusBtn,
                out formatBtn);

            // RIGHT GLASS PANEL: ENTRY COINS + TABLE FELT + GOLD TICKET + JOIN / HOST
            GameObject rPanel = CreateCard(rightCol, "Room_Config_Panel", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(rPanel.GetComponent<RectTransform>(), 0f, 0f);

            var entryHdr = CreateLabel(rPanel.transform, "ENTRY COINS", 24f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(entryHdr.rectTransform, 0f, 1f, 1f, 1f, 24f, -58f, -24f, -18f);

            GameObject coinsRow = new GameObject("EntryCoins_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            coinsRow.layer = 5; coinsRow.transform.SetParent(rPanel.transform, false);
            SetRect(coinsRow.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 24f, -248f, -24f, -66f);
            HorizontalLayoutGroup cHlg = coinsRow.GetComponent<HorizontalLayoutGroup>();
            cHlg.spacing = 12f; cHlg.childControlWidth = true; cHlg.childControlHeight = true;
            cHlg.childForceExpandWidth = true; cHlg.childForceExpandHeight = true;

            (string lbl, int val, string ico)[] coinTiers =
            {
                ("FREE", 0, "UI/Icons/Icon_Gift_Box"),
                ("500", 500, "UI/Sprite_Coin"),
                ("2.5K", 2500, "UI/Icons/Icon_Coin_Stack"),
                ("10K", 10000, "UI/Store/Store_Coins_Pile"),
                ("25K", 25000, "UI/Store/Store_Coins_Chest")
            };
            var coinCards = new List<Image>();
            var feltCards = new List<Image>();
            var feltChecks = new List<GameObject>();

            // TABLE FELT 5 Mini Oval Tables
            var feltHdr = CreateLabel(rPanel.transform, "TABLE FELT", 24f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(feltHdr.rectTransform, 0f, 1f, 1f, 1f, 24f, -306f, -24f, -266f);

            TableThemeType[] felts =
            {
                TableThemeType.VegasGold,
                TableThemeType.CrimsonRoyal,
                TableThemeType.MonteCarloVelvet,
                TableThemeType.EmeraldClassic,
                TableThemeType.WinterSapphire
            };

            GameObject feltRow = new GameObject("TableFelt_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            feltRow.layer = 5; feltRow.transform.SetParent(rPanel.transform, false);
            SetRect(feltRow.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 24f, -520f, -24f, -314f);
            HorizontalLayoutGroup fHlg = feltRow.GetComponent<HorizontalLayoutGroup>();
            fHlg.spacing = 12f; fHlg.childControlWidth = true; fHlg.childControlHeight = true;
            fHlg.childForceExpandWidth = true; fHlg.childForceExpandHeight = true;

            // ROOM CODE Gold Ticket Card
            string initialCode = $"FLP-{UnityEngine.Random.Range(1000, 9999)}";
            GameObject ticket = CreateCard(rPanel.transform, "RoomTicket_Bar", FliporaPremiumSkin.CardStyle.AmberGold);
            SetRect(ticket.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 24f, 192f, -24f, 376f);

            var ticketHdr = CreateLabel(ticket.transform, "PRIVATE ROOM CODE  •  TAP NEW OR COPY TO SHARE", 17f, new Color(0.18f, 0.08f, 0.01f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            ticketHdr.outlineWidth = 0f;
            SetRect(ticketHdr.rectTransform, 0f, 1f, 1f, 1f, 16f, -46f, -16f, -12f);

            codeInput = CreateInputField(ticket.transform, initialCode, "FLP-XXXX", 34f, TextAlignmentOptions.Center);
            SetRect(codeInput.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 22f, 22f, -254f, 122f);

            Button newBtn = FliporaPremiumSkin.CreateBeveledButton(
                ticket.transform, "NEW", FliporaPremiumSkin.BtnStyle.Blue, 104f, 90f, 20f, () =>
                {
                    PlayClickSound();
                    if (inLiveRoom) { ShowToast(toastTxt, "Leave current room before changing code!", GoldBright); return; }
                    codeInput.text = $"FLP-{UnityEngine.Random.Range(1000, 9999)}";
                    ShowToast(toastTxt, $"Generated new code: {codeInput.text}", CyanAccent);
                }).GetComponent<Button>();
            RectTransform nRt = newBtn.GetComponent<RectTransform>();
            nRt.anchorMin = nRt.anchorMax = new Vector2(1f, 0f);
            nRt.pivot = new Vector2(1f, 0f);
            nRt.anchoredPosition = new Vector2(-136f, 26f);

            Button copyBtn = FliporaPremiumSkin.CreateBeveledButton(
                ticket.transform, "COPY", FliporaPremiumSkin.BtnStyle.Gold, 108f, 90f, 20f, () =>
                {
                    PlayClickSound();
                    string code = string.IsNullOrWhiteSpace(codeInput.text) ? initialCode : codeInput.text.Trim().ToUpperInvariant();
                    GUIUtility.systemCopyBuffer = code;
                    ShowToast(toastTxt, $"Copied room code {code}! Share it so real friends can join.", EmeraldGlow);
                }).GetComponent<Button>();
            RectTransform cpRt = copyBtn.GetComponent<RectTransform>();
            cpRt.anchorMin = cpRt.anchorMax = new Vector2(1f, 0f);
            cpRt.pivot = new Vector2(1f, 0f);
            cpRt.anchoredPosition = new Vector2(-18f, 26f);

            toastTxt = CreateLabel(rPanel.transform, "Connecting to Online Server...", 18f, GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(toastTxt.rectTransform, 0f, 0f, 1f, 0f, 24f, 136f, -24f, 182f);

            void RefreshState()
            {
                if (inLiveRoom && liveRoomState != null)
                {
                    selectedPlayers = Mathf.Clamp(liveRoomState.maxPlayers, 2, 20);
                    isTeamFormat = liveRoomState.isTeamMode;
                    selectedStake = liveRoomState.entryCoins;
                    if (!string.IsNullOrEmpty(liveRoomState.code) && codeInput != null)
                        codeInput.text = liveRoomState.code;
                }

                selectedPlayers = Mathf.Clamp(selectedPlayers, 2, 20);
                if (isTeamFormat && selectedPlayers < 4) isTeamFormat = false;
                if (isTeamFormat && selectedPlayers % 2 != 0) selectedPlayers = Mathf.Min(20, selectedPlayers + 1);

                if (countNumTxt != null) countNumTxt.text = selectedPlayers.ToString();
                if (playersModeHint != null)
                {
                    int joinedCnt = (inLiveRoom && liveRoomState != null && liveRoomState.members != null) ? liveRoomState.members.Length : 1;
                    playersModeHint.text = isTeamFormat
                        ? $"LIVE ROOM: {joinedCnt}/{selectedPlayers} JOINED • {selectedPlayers / 2}v{selectedPlayers / 2} CO-OP"
                        : $"LIVE ROOM: {joinedCnt}/{selectedPlayers} JOINED • FREE-FOR-ALL";
                }
                if (formatBtn != null)
                {
                    formatBtn.GetComponentInChildren<TextMeshProUGUI>().text = isTeamFormat ? "TEAM CO-OP" : "FREE-FOR-ALL";
                    formatBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                        isTeamFormat ? FliporaPremiumSkin.BtnStyle.Blue : FliporaPremiumSkin.BtnStyle.DarkSlate);
                }

                if (previewTableRt != null)
                {
                    float tw = selectedPlayers <= 4 ? 570f : (selectedPlayers <= 8 ? 640f : 680f);
                    float th = selectedPlayers <= 4 ? 238f : (selectedPlayers <= 8 ? 256f : 272f);
                    previewTableRt.sizeDelta = new Vector2(tw, th);
                }
                RebuildDynamicTableSeats(seatsRoot, selectedPlayers, isTeamFormat, () =>
                {
                    PlayClickSound();
                    string code = string.IsNullOrWhiteSpace(codeInput.text) ? initialCode : codeInput.text.Trim().ToUpperInvariant();
                    GUIUtility.systemCopyBuffer = code;
                    ShowToast(toastTxt, $"Invite ready! Copied code {code} to clipboard.", GoldBright);
                }, liveRoomState != null ? liveRoomState.members : null);

                for (int i = 0; i < coinCards.Count; i++)
                {
                    bool act = coinTiers[i].val == selectedStake;
                    coinCards[i].sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                        act ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.NavyGold);
                }

                TableThemeType activeFelt = GameModeContext.ResolveEffectiveTableTheme();
                FliporaLandscapeKit.UpdateOvalTableTheme(previewTableRt, activeFelt, showTableOverlay: false);

                TableThemeType rawFelt = GameModeContext.SelectedTableTheme;
                for (int i = 0; i < feltCards.Count; i++)
                {
                    bool act = felts[i] == rawFelt;
                    feltCards[i].sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                        act ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.RecessedWell);
                    if (feltChecks[i] != null) feltChecks[i].SetActive(act);
                }

                if (codeInput != null) codeInput.interactable = !inLiveRoom;
                if (joinBtn != null && joinBtnTxt != null && hostBtn != null && hostBtnTxt != null)
                {
                    if (!inLiveRoom)
                    {
                        joinBtnTxt.text = "JOIN CODE";
                        joinBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Blue);
                        hostBtnTxt.text = "HOST TABLE";
                        hostBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
                    }
                    else
                    {
                        joinBtnTxt.text = "LEAVE ROOM";
                        joinBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                        int memCount = liveRoomState != null && liveRoomState.members != null ? liveRoomState.members.Length : 1;
                        if (liveRoomState != null && liveRoomState.isHost)
                        {
                            hostBtnTxt.text = memCount >= 2 ? $"START MATCH ({memCount})" : "START MATCH";
                            hostBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
                        }
                        else
                        {
                            hostBtnTxt.text = "WAITING HOST...";
                            hostBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                        }
                    }
                }
            }

            void SyncHostRoomSettings()
            {
                if (inLiveRoom && liveRoomState != null && liveRoomState.isHost)
                {
                    FliporaOnlineClient.Instance?.UpdateRoom(
                        selectedPlayers, isTeamFormat, selectedStake, GameModeContext.SelectedTableTheme.ToString());
                }
            }

            minusBtn.onClick.AddListener(() =>
            {
                PlayClickSound();
                selectedPlayers = Mathf.Max(isTeamFormat ? 4 : 2, selectedPlayers - (isTeamFormat ? 2 : 1));
                RefreshState();
                SyncHostRoomSettings();
            });
            plusBtn.onClick.AddListener(() =>
            {
                PlayClickSound();
                selectedPlayers = Mathf.Min(20, selectedPlayers + (isTeamFormat ? 2 : 1));
                RefreshState();
                SyncHostRoomSettings();
            });
            formatBtn.onClick.AddListener(() =>
            {
                PlayClickSound();
                isTeamFormat = !isTeamFormat;
                if (isTeamFormat && selectedPlayers < 4) selectedPlayers = 4;
                if (isTeamFormat && selectedPlayers % 2 != 0) selectedPlayers = Mathf.Min(20, selectedPlayers + 1);
                RefreshState();
                SyncHostRoomSettings();
            });

            for (int i = 0; i < coinTiers.Length; i++)
            {
                int val = coinTiers[i].val;
                GameObject tile = CreateCard(coinsRow.transform, $"EntryCoin_{coinTiers[i].lbl}", FliporaPremiumSkin.CardStyle.NavyGold);
                tile.AddComponent<Button>().onClick.AddListener(() =>
                {
                    PlayClickSound();
                    selectedStake = val;
                    RefreshState();
                    SyncHostRoomSettings();
                });
                coinCards.Add(tile.GetComponent<Image>());

                Sprite sp = FliporaPremiumSkin.LoadSpriteSafe(coinTiers[i].ico);
                if (sp != null)
                {
                    GameObject ic = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                    ic.layer = 5; ic.transform.SetParent(tile.transform, false);
                    RectTransform ir = ic.GetComponent<RectTransform>();
                    ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.64f);
                    ir.sizeDelta = new Vector2(78f, 78f);
                    Image im = ic.GetComponent<Image>();
                    im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
                }
                var t = CreateLabel(tile.transform, coinTiers[i].lbl, 22f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                SetRect(t.rectTransform, 0f, 0f, 1f, 0f, 4f, 12f, -4f, 48f);
            }

            Sprite checkIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Check_Green");
            for (int i = 0; i < felts.Length; i++)
            {
                TableThemeType ft = felts[i];
                GameObject slot = CreateCard(feltRow.transform, $"FeltSlot_{ft}", FliporaPremiumSkin.CardStyle.RecessedWell);
                slot.AddComponent<Button>().onClick.AddListener(() =>
                {
                    PlayClickSound();
                    GameModeContext.SelectedTableTheme = ft;
                    ShowToast(toastTxt, $"Equipped Arena Theme: {FliporaLandscapeKit.GetTableShortLabel(ft)}", CyanAccent);
                    RefreshState();
                    SyncHostRoomSettings();
                });
                feltCards.Add(slot.GetComponent<Image>());

                Sprite roomThumb = FliporaPremiumSkin.LoadSpriteSafe(GameModeContext.GetArenaBackdropResourcePath(ft));
                if (roomThumb != null)
                {
                    GameObject thumbGo = new GameObject("RoomThumb", typeof(RectTransform), typeof(Image));
                    thumbGo.layer = 5; thumbGo.transform.SetParent(slot.transform, false);
                    SetRect(thumbGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 8f, 44f, -8f, -8f);
                    Image thImg = thumbGo.GetComponent<Image>();
                    thImg.sprite = roomThumb; thImg.preserveAspect = false; thImg.color = new Color(0.95f, 0.97f, 1f, 0.92f); thImg.raycastTarget = false;
                }

                RectTransform oval = FliporaLandscapeKit.CreateOvalTableComposite(
                    slot.transform, $"MiniOval_{ft}", ft, new Vector2(126f, 72f), showMiniCardAccent: true);
                oval.anchorMin = oval.anchorMax = new Vector2(0.5f, 0.62f);
                oval.anchoredPosition = Vector2.zero;
                FliporaLandscapeKit.UpdateOvalTableTheme(oval, ft, showTableOverlay: false);

                var lbl = CreateLabel(slot.transform, FliporaLandscapeKit.GetTableShortLabel(ft), 16f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                lbl.enableAutoSizing = true; lbl.fontSizeMin = 12f; lbl.fontSizeMax = 17f;
                SetRect(lbl.rectTransform, 0f, 0f, 1f, 0f, 4f, 12f, -4f, 46f);

                GameObject chk = new GameObject("Check", typeof(RectTransform), typeof(Image));
                chk.layer = 5; chk.transform.SetParent(slot.transform, false);
                RectTransform cr = chk.GetComponent<RectTransform>();
                cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
                cr.anchoredPosition = new Vector2(-14f, -14f);
                cr.sizeDelta = new Vector2(26f, 26f);
                Image ci = chk.GetComponent<Image>();
                if (checkIco != null) { ci.sprite = checkIco; ci.preserveAspect = true; }
                ci.raycastTarget = false;
                feltChecks.Add(chk);
            }

            void LaunchOfflinePracticeFallback()
            {
                string code = codeInput.text != null ? codeInput.text.Trim().ToUpperInvariant() : initialCode;
                if (string.IsNullOrEmpty(code)) code = initialCode;
                if (selectedStake > 0 && !GameModeContext.TrySpendCoins(selectedStake))
                {
                    ShowToast(toastTxt, $"Need {GameModeContext.FormatIndianCoins(selectedStake)} Coins for this table!", GoldBright);
                    return;
                }
                onWalletUpdated?.Invoke();
                int actualPlayers = Mathf.Clamp(selectedPlayers, 2, 20);
                if (isTeamFormat) GameModeContext.SelectTeam2v2(selectedStake, $"Private {code}", actualPlayers);
                else GameModeContext.SelectPrivateRoom(code, actualPlayers, selectedStake);
                HomeLobbyModals.CloseActiveModal();
                onLaunchMatch?.Invoke(code, actualPlayers);
            }

            void HandleJoinOrLeaveClick()
            {
                PlayClickSound();
                var client = FliporaOnlineClient.Instance;
                if (inLiveRoom)
                {
                    client?.LeaveRoom();
                    inLiveRoom = false;
                    liveRoomState = null;
                    ShowToast(toastTxt, "Left private room.", GoldSoft);
                    RefreshState();
                    return;
                }

                string code = codeInput.text != null ? codeInput.text.Trim().ToUpperInvariant() : string.Empty;
                if (string.IsNullOrEmpty(code))
                {
                    ShowToast(toastTxt, "Type or paste a room code first!", GoldBright);
                    return;
                }
                if (client == null)
                {
                    ShowToast(toastTxt, "Online client unavailable.", GoldBright);
                    return;
                }
                ShowToast(toastTxt, $"Joining online room {code}...", CyanAccent);
                client.JoinRoom(code);
            }

            void HandleHostOrStartClick()
            {
                PlayClickSound();
                var client = FliporaOnlineClient.Instance;
                if (inLiveRoom && liveRoomState != null)
                {
                    if (!liveRoomState.isHost)
                    {
                        ShowToast(toastTxt, "Waiting for room host to start the match...", GoldBright);
                        return;
                    }
                    int joinedCnt = liveRoomState.members != null ? liveRoomState.members.Length : 1;
                    bool needBots = joinedCnt < 2;
                    ShowToast(toastTxt, "Seating players & starting match...", EmeraldGlow);
                    client?.StartRoom(fillBots: needBots);
                    return;
                }

                string code = codeInput.text != null ? codeInput.text.Trim().ToUpperInvariant() : string.Empty;
                if (string.IsNullOrEmpty(code)) code = initialCode;

                if (selectedStake > 0 && GameModeContext.Coins < selectedStake)
                {
                    ShowToast(toastTxt, $"Need {GameModeContext.FormatIndianCoins(selectedStake)} Coins for this table!", GoldBright);
                    return;
                }

                if (client == null || !client.IsConnected)
                {
                    ShowToast(toastTxt, "Table ready — launching arena!", EmeraldGlow);
                    LaunchOfflinePracticeFallback();
                    return;
                }

                ShowToast(toastTxt, $"Creating online room {code}...", CyanAccent);
                client.CreateRoom(code, selectedPlayers, isTeamFormat, selectedStake, GameModeContext.SelectedTableTheme.ToString());
            }

            joinBtn = FliporaPremiumSkin.CreateBeveledButton(
                rPanel.transform, "JOIN CODE", FliporaPremiumSkin.BtnStyle.Blue, 368f, 96f, 26f, HandleJoinOrLeaveClick).GetComponent<Button>();
            joinBtnTxt = joinBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform jRt = joinBtn.GetComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0f, 0f); jRt.anchorMax = new Vector2(0.49f, 0f);
            jRt.pivot = new Vector2(0.5f, 0f);
            jRt.offsetMin = new Vector2(24f, 22f); jRt.offsetMax = new Vector2(-8f, 118f);

            hostBtn = FliporaPremiumSkin.CreateBeveledButton(
                rPanel.transform, "HOST TABLE", FliporaPremiumSkin.BtnStyle.Emerald, 396f, 96f, 26f, HandleHostOrStartClick).GetComponent<Button>();
            hostBtnTxt = hostBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform hRt = hostBtn.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.51f, 0f); hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.offsetMin = new Vector2(8f, 22f); hRt.offsetMax = new Vector2(-24f, 118f);

            Sprite playArrow = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_PlayArrow");
            if (playArrow != null)
            {
                GameObject pa = new GameObject("PlayArrow", typeof(RectTransform), typeof(Image));
                pa.layer = 5; pa.transform.SetParent(hostBtn.transform, false);
                RectTransform paRt = pa.GetComponent<RectTransform>();
                paRt.anchorMin = paRt.anchorMax = new Vector2(0f, 0.5f);
                paRt.anchoredPosition = new Vector2(46f, 0f);
                paRt.sizeDelta = new Vector2(28f, 28f);
                Image paImg = pa.GetComponent<Image>(); paImg.sprite = playArrow; paImg.preserveAspect = true; paImg.raycastTarget = false;
            }

            // Subscribe live online room updates safely with automatic cleanup on Destroy
            Action<OnlineRoomStateMsg> onRoomState = msg =>
            {
                if (root == null || msg == null) return;
                if (msg.type == "room_left" || msg.status == "left")
                {
                    inLiveRoom = false;
                    liveRoomState = null;
                    RefreshState();
                    return;
                }
                inLiveRoom = true;
                liveRoomState = msg;
                int memCount = msg.members != null ? msg.members.Length : 1;
                string hostMsg = msg.isHost
                    ? $"LIVE ROOM {msg.code} ({memCount}/{msg.maxPlayers} Players) • Share code to invite!"
                    : $"JOINED ROOM {msg.code} ({memCount}/{msg.maxPlayers} Players) • Waiting for host...";
                ShowToast(toastTxt, hostMsg, EmeraldGlow);
                RefreshState();
            };

            Action<string> onRoomErr = err =>
            {
                if (root == null) return;
                ShowToast(toastTxt, err, new Color(1f, 0.62f, 0.35f));
            };

            Action<OnlineMatchStartMsg> onMatchStart = msg =>
            {
                if (root == null || msg == null) return;
                if (msg.entryCoins > 0)
                {
                    GameModeContext.TrySpendCoins(msg.entryCoins);
                    onWalletUpdated?.Invoke();
                }
                inLiveRoom = false;
                HomeLobbyModals.CloseActiveModal();
                onLaunchMatch?.Invoke(msg.roomId, msg.seats != null ? msg.seats.Length : selectedPlayers);
            };

            Action<int, int, int> onStats = (online, _, _) =>
            {
                if (root == null || inLiveRoom) return;
                ShowToast(toastTxt, $"ONLINE SERVER CONNECTED ({online} Online) • Enter code to JOIN or tap HOST TABLE!", EmeraldGlow);
            };

            Action<bool, string> onConn = (ok, err) =>
            {
                if (root == null || inLiveRoom) return;
                if (ok)
                {
                    int on = FliporaOnlineClient.Instance != null ? Mathf.Max(1, FliporaOnlineClient.Instance.OnlinePlayersCount) : 1;
                    ShowToast(toastTxt, $"ONLINE SERVER READY ({on} Online) • HOST TABLE or JOIN CODE!", EmeraldGlow);
                }
                else
                {
                    ShowToast(toastTxt, "Enter a code to JOIN or tap HOST TABLE to start.", GoldSoft);
                }
            };

            var onlineClient = FliporaOnlineClient.Instance;
            if (onlineClient != null)
            {
                onlineClient.OnRoomStateChanged += onRoomState;
                onlineClient.OnRoomError += onRoomErr;
                onlineClient.OnMatchStarted += onMatchStart;
                onlineClient.OnStatsUpdated += onStats;
                onlineClient.OnConnectionChanged += onConn;

                if (onlineClient.IsConnected)
                {
                    onlineClient.SendHello();
                    onlineClient.RequestStats();
                    onStats(Mathf.Max(1, onlineClient.OnlinePlayersCount), 0, 0);
                }
                else
                {
                    onlineClient.EnsureConnected(onConn, 3.0f);
                }
            }
            else
            {
                ShowToast(toastTxt, "Enter a code to JOIN or tap HOST TABLE to start.", GoldSoft);
            }

            var destroyHook = root.AddComponent<DestroyCallbackHook>();
            destroyHook.OnDestroyed = () =>
            {
                if (onlineClient != null)
                {
                    onlineClient.OnRoomStateChanged -= onRoomState;
                    onlineClient.OnRoomError -= onRoomErr;
                    onlineClient.OnMatchStarted -= onMatchStart;
                    onlineClient.OnStatsUpdated -= onStats;
                    onlineClient.OnConnectionChanged -= onConn;
                }
            };

            RefreshState();
            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static void ThemeTableStage(
            Transform leftCol,
            int initialCount,
            out RectTransform tableRt,
            out Transform seatsRoot,
            out TextMeshProUGUI numTxt,
            out TextMeshProUGUI hintTxt,
            out Button minusBtn,
            out Button plusBtn,
            out Button formatBtn)
        {
            // Center Arena Stage Preview with floating cards
            TableThemeType initTheme = GameModeContext.ResolveEffectiveTableTheme();
            tableRt = FliporaLandscapeKit.CreateOvalTableComposite(
                leftCol, "Private_Preview_Table", initTheme,
                new Vector2(640f, 256f), showMiniCardAccent: true);
            tableRt.anchorMin = tableRt.anchorMax = new Vector2(0.5f, 0.57f);
            tableRt.anchoredPosition = Vector2.zero;
            GameObject roomBack = new GameObject("Room_Backdrop", typeof(RectTransform), typeof(Image));
            roomBack.layer = 5;
            roomBack.transform.SetParent(tableRt, false);
            roomBack.transform.SetAsFirstSibling();
            SetRect(roomBack.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            Image rbImg = roomBack.GetComponent<Image>();
            rbImg.sprite = FliporaPremiumSkin.LoadSpriteSafe(GameModeContext.GetArenaBackdropResourcePath(initTheme));
            rbImg.preserveAspect = false;
            rbImg.raycastTarget = false;
            Outline rbOl = roomBack.AddComponent<Outline>();
            rbOl.effectColor = new Color(0.96f, 0.78f, 0.26f, 0.85f);
            rbOl.effectDistance = new Vector2(2f, -2f);
            FliporaLandscapeKit.UpdateOvalTableTheme(tableRt, initTheme, showTableOverlay: false);

            // Dynamic seats overlay centered over table stage
            GameObject seatsGo = new GameObject("Dynamic_Seats_Layer", typeof(RectTransform));
            seatsGo.layer = 5; seatsGo.transform.SetParent(leftCol, false);
            RectTransform sRt = seatsGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.57f);
            sRt.anchoredPosition = Vector2.zero;
            sRt.sizeDelta = new Vector2(860f, 520f);
            seatsRoot = seatsGo.transform;

            // Format Switcher Top-Left
            formatBtn = FliporaPremiumSkin.CreateBeveledButton(
                leftCol, "FREE-FOR-ALL", FliporaPremiumSkin.BtnStyle.DarkSlate, 210f, 44f, 16f, null).GetComponent<Button>();
            RectTransform fRt = formatBtn.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = new Vector2(0f, 1f);
            fRt.pivot = new Vector2(0f, 1f);
            fRt.anchoredPosition = new Vector2(10f, -10f);

            // Bottom Player Count Pedestal ( -  N  + )
            GameObject ped = CreateCard(leftCol, "Players_Pedestal", FliporaPremiumSkin.CardStyle.NavyGold);
            SetRect(ped.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, -206f, 22f, 206f, 146f);

            var hdr = CreateLabel(ped.transform, "PLAYERS", 18f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(hdr.rectTransform, 0f, 1f, 1f, 1f, 8f, -32f, -8f, -4f);

            minusBtn = FliporaPremiumSkin.CreateBeveledButton(ped.transform, "-", FliporaPremiumSkin.BtnStyle.Gold, 64f, 64f, 34f, null).GetComponent<Button>();
            RectTransform mRt = minusBtn.GetComponent<RectTransform>();
            mRt.anchorMin = mRt.anchorMax = new Vector2(0f, 0.5f);
            mRt.pivot = new Vector2(0f, 0.5f);
            mRt.anchoredPosition = new Vector2(28f, -2f);

            numTxt = CreateLabel(ped.transform, initialCount.ToString(), 44f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(numTxt.rectTransform, 0.25f, 0.16f, 0.75f, 0.84f, 0f, 0f, 0f, 0f);

            plusBtn = FliporaPremiumSkin.CreateBeveledButton(ped.transform, "+", FliporaPremiumSkin.BtnStyle.Gold, 64f, 64f, 34f, null).GetComponent<Button>();
            RectTransform pRt = plusBtn.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0.5f);
            pRt.pivot = new Vector2(1f, 0.5f);
            pRt.anchoredPosition = new Vector2(-28f, -2f);

            hintTxt = CreateLabel(ped.transform, "2-20 PLAYERS • FREE-FOR-ALL", 14f, SlateText, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(hintTxt.rectTransform, 0f, 0f, 1f, 0f, 8f, 4f, -8f, 28f);
        }

        private static void RebuildDynamicTableSeats(Transform seatsRoot, int totalPlayers, bool isTeamFormat, Action onInviteSeatClicked, OnlineRoomMemberDto[] liveMembers = null)
        {
            if (seatsRoot == null) return;
            for (int i = seatsRoot.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(seatsRoot.GetChild(i).gameObject);
            }

            int count = Mathf.Clamp(totalPlayers, 2, 20);
            float avatarSize = count <= 4 ? 104f : (count <= 8 ? 80f : (count <= 12 ? 62f : 48f));
            float rx = count <= 4 ? 330f : (count <= 8 ? 355f : (count <= 12 ? 375f : 395f));
            float ry = count <= 4 ? 176f : (count <= 8 ? 190f : (count <= 12 ? 202f : 214f));
            bool compactMode = count > 8;

            bool hasLiveList = liveMembers != null && liveMembers.Length > 0;
            int filledSeats = hasLiveList ? Mathf.Min(count, liveMembers.Length) : 1;
            Sprite circleSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            Sprite crownSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Crown_Gold");

            for (int i = 0; i < count; i++)
            {
                // Seat 0 sits bottom-center (-90 deg); others orbit clockwise smoothly
                float angleDeg = -90f - (360f * i / count);
                float rad = angleDeg * Mathf.Deg2Rad;
                float x = Mathf.Cos(rad) * rx;
                float y = Mathf.Sin(rad) * ry;

                Color? teamRingTint = isTeamFormat
                    ? (i % 2 == 0 ? CyanAccent : EmeraldGlow)
                    : (Color?)null;

                if (i < filledSeats)
                {
                    OnlineRoomMemberDto mem = hasLiveList ? liveMembers[i] : null;
                    string nm = mem != null ? mem.name : GameModeContext.Username;
                    bool isHostSeat = mem != null ? mem.isHost : (i == 0);
                    string myId = FliporaOnlineClient.Instance != null ? FliporaOnlineClient.Instance.ClientId : string.Empty;
                    bool isYouSeat = mem != null ? (!string.IsNullOrEmpty(myId) && mem.clientId == myId) : (i == 0);

                    string tag = isYouSeat
                        ? (isTeamFormat ? "YOU • T1" : (isHostSeat ? "YOU • HOST" : "YOU"))
                        : (isHostSeat ? "HOST" : (isTeamFormat ? $"ONLINE • T{(i % 2) + 1}" : "ONLINE • READY"));

                    GameObject seat = new GameObject($"Seat_{i}_{nm}", typeof(RectTransform));
                    seat.layer = 5; seat.transform.SetParent(seatsRoot, false);
                    RectTransform srt = seat.GetComponent<RectTransform>();
                    srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                    srt.anchoredPosition = new Vector2(x, y);
                    srt.sizeDelta = new Vector2(avatarSize + 38f, avatarSize + 34f);

                    Sprite avSp = mem != null
                        ? GameModeContext.LoadAvatarByIndexOrName(mem.avatarIndex, mem.name)
                        : GameModeContext.LoadAvatarByIndexOrName(GameModeContext.SelectedAvatarIndex, GameModeContext.Username);

                    Image p = FliporaLandscapeKit.CreateCircularPortrait(
                        seat.transform, "Pic", avSp, avatarSize, teamRingTint);
                    RectTransform pr = p.GetComponent<RectTransform>();
                    pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.62f);
                    pr.anchoredPosition = Vector2.zero;

                    if (isHostSeat && crownSprite != null && count <= 10)
                    {
                        GameObject cr = new GameObject("Crown", typeof(RectTransform), typeof(Image));
                        cr.layer = 5; cr.transform.SetParent(p.transform, false);
                        RectTransform crRt = cr.GetComponent<RectTransform>();
                        crRt.anchorMin = crRt.anchorMax = new Vector2(0.5f, 1f);
                        crRt.anchoredPosition = new Vector2(0f, avatarSize * 0.14f);
                        crRt.sizeDelta = new Vector2(avatarSize * 0.48f, avatarSize * 0.34f);
                        Image ci = cr.GetComponent<Image>();
                        ci.sprite = crownSprite; ci.preserveAspect = true; ci.raycastTarget = false;
                    }

                    GameObject tagPill = CreateCard(seat.transform, "Tag", isYouSeat ? FliporaPremiumSkin.CardStyle.NavyGold : FliporaPremiumSkin.CardStyle.Emerald);
                    float pillW = compactMode ? 96f : 138f;
                    float pillH = compactMode ? 24f : 38f;
                    SetRect(tagPill.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, -pillW * 0.5f, 2f, pillW * 0.5f, 2f + pillH);
                    var t = CreateLabel(tagPill.transform, compactMode ? nm : $"{nm}\n{tag}", compactMode ? 12f : 13f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                    t.lineSpacing = -7f;
                    t.enableAutoSizing = true; t.fontSizeMin = 9f; t.fontSizeMax = 14f;
                    Stretch(t.rectTransform, 4f, 1f);
                }
                else
                {
                    GameObject seat = new GameObject($"Seat_{i + 1}_Invite", typeof(RectTransform), typeof(Image), typeof(Button));
                    seat.layer = 5; seat.transform.SetParent(seatsRoot, false);
                    RectTransform srt = seat.GetComponent<RectTransform>();
                    srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                    srt.anchoredPosition = new Vector2(x, y);
                    float d = compactMode ? avatarSize + 6f : Mathf.Min(96f, avatarSize + 4f);
                    srt.sizeDelta = new Vector2(d, d);
                    Image bg = seat.GetComponent<Image>();
                    if (circleSprite != null) bg.sprite = circleSprite;
                    bg.color = new Color(0.05f, 0.13f, 0.32f, 0.92f);
                    Outline ol = seat.AddComponent<Outline>();
                    ol.effectColor = teamRingTint ?? FliporaLandscapeKit.GoldAccent;
                    ol.effectDistance = new Vector2(2f, -2f);
                    seat.GetComponent<Button>().onClick.AddListener(() => onInviteSeatClicked?.Invoke());

                    string invLbl = count <= 10 ? $"+ P{i + 1}\nINVITE" : $"P{i + 1}";
                    var lbl = CreateLabel(seat.transform, invLbl, count <= 8 ? 16f : 14f, FliporaLandscapeKit.GoldAccent, FontStyles.Bold, TextAlignmentOptions.Center);
                    lbl.enableAutoSizing = true; lbl.fontSizeMin = 11f; lbl.fontSizeMax = 17f;
                    Stretch(lbl.rectTransform, 4f, 4f);
                }
            }
        }

        // =====================================================================
        // 5. CHAMPIONSHIP & FRIENDS HUB (Grand Prix Podium Left + Online Friends Right)
        // =====================================================================

        public static void ShowFriendsPage(Transform parent, Action onWalletUpdated, Action onChallenge1v1, Action onChallenge2v2)
        {
            ShowChampionshipAndFriends(parent, onEnterTourney: onChallenge1v1, onChallenge1v1: onChallenge1v1, onChallenge2v2: onChallenge2v2, onWalletUpdated: onWalletUpdated);
        }

        public static void ShowTournamentPage(Transform parent, Action onEnterTournament, Action onWalletUpdated = null)
        {
            ShowChampionshipAndFriends(parent, onEnterTourney: onEnterTournament, onChallenge1v1: onEnterTournament, onChallenge2v2: onEnterTournament, onWalletUpdated: onWalletUpdated);
        }

        private static void ShowChampionshipAndFriends(
            Transform parent,
            Action onEnterTourney,
            Action onChallenge1v1,
            Action onChallenge2v2,
            Action onWalletUpdated)
        {
            if (parent == null) return;

            TextMeshProUGUI headerCoinsTxt = null;
            TextMeshProUGUI headerGemsTxt = null;
            TextMeshProUGUI toastTxt = null;

            GameObject root = CreateLandscapeShell(
                parent,
                "CHAMPIONSHIP & FRIENDS",
                out Transform stage,
                out headerCoinsTxt,
                out headerGemsTxt,
                onBack: () => HomeLobbyModals.CloseActiveModal(),
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowChampionshipAndFriends(parent, onEnterTourney, onChallenge1v1, onChallenge2v2, onWalletUpdated)),
                onGemsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowChampionshipAndFriends(parent, onEnterTourney, onChallenge1v1, onChallenge2v2, onWalletUpdated)),
                showGems: true,
                onSettings: () => ShowSettingsPage(parent, () => ShowChampionshipAndFriends(parent, onEnterTourney, onChallenge1v1, onChallenge2v2, onWalletUpdated), onWalletUpdated));

            CreateTwoColumnContainers(stage, 0.45f, out Transform leftCol, out Transform rightCol);

            // LEFT PANEL: GRAND PRIX PODIUM (#2 Aanya, #1 Srajan Crowned, #3 Kiara)
            GameObject gPanel = CreateCard(leftCol, "GrandPrix_Panel", FliporaPremiumSkin.CardStyle.NavyGold);
            Stretch(gPanel.GetComponent<RectTransform>(), 0f, 0f);
            AddSpotlight(gPanel.transform, new Vector2(0.5f, 0.62f), new Vector2(600f, 460f), new Color(1f, 0.84f, 0.30f, 0.28f));

            var gpTitle = CreateLabel(gPanel.transform, "GRAND PRIX • SEASON #12", 28f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(gpTitle.rectTransform, 0f, 1f, 1f, 1f, 20f, -68f, -44f, -16f);

            Sprite trophyIco = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Trophy_Gold");
            if (trophyIco != null)
            {
                GameObject trGo = new GameObject("Header_Trophy", typeof(RectTransform), typeof(Image));
                trGo.layer = 5; trGo.transform.SetParent(gPanel.transform, false);
                RectTransform tRt = trGo.GetComponent<RectTransform>();
                tRt.anchorMin = tRt.anchorMax = new Vector2(1f, 1f);
                tRt.pivot = new Vector2(1f, 1f);
                tRt.anchoredPosition = new Vector2(-42f, -18f);
                tRt.sizeDelta = new Vector2(44f, 44f);
                Image tImg = trGo.GetComponent<Image>();
                tImg.sprite = trophyIco; tImg.preserveAspect = true; tImg.raycastTarget = false;
            }

            // Connected 3-Tier Podium ranked dynamically against season scores along shared y=274 floor
            const float floorY = 274f;
            var podiumPool = new List<(string name, int avatarIdx, int pts)>
            {
                (GameModeContext.FemaleRoster[0].Name, 1, 1450),
                (GameModeContext.FemaleRoster[1].Name, 2, 1120),
                (GameModeContext.Username, 0, GameModeContext.TournamentPoints)
            };
            podiumPool.Sort((a, b) => b.pts.CompareTo(a.pts));
            BuildMiniPodiumColumn(gPanel.transform, "#2", podiumPool[1].name, podiumPool[1].avatarIdx, 0.21f, floorY, 122f, 146f, isWinner: false);
            BuildMiniPodiumColumn(gPanel.transform, "#3", podiumPool[2].name, podiumPool[2].avatarIdx, 0.79f, floorY, 118f, 122f, isWinner: false);
            BuildMiniPodiumColumn(gPanel.transform, "#1", podiumPool[0].name, podiumPool[0].avatarIdx, 0.50f, floorY, 152f, 204f, isWinner: true);

            Sprite coinIcon = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");

            GameObject p1Bar = CreateCard(gPanel.transform, "Prize1", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(p1Bar.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 34f, 198f, -34f, 252f);
            var p1Lbl = CreateLabel(p1Bar.transform, "#1 PRIZE: +50,000 COINS", 22f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(p1Lbl.rectTransform, 0f, 0f, 1f, 1f, 16f, 2f, -52f, -2f);
            if (coinIcon != null)
            {
                GameObject c1 = new GameObject("CoinIco", typeof(RectTransform), typeof(Image));
                c1.layer = 5; c1.transform.SetParent(p1Bar.transform, false);
                RectTransform c1Rt = c1.GetComponent<RectTransform>();
                c1Rt.anchorMin = c1Rt.anchorMax = new Vector2(1f, 0.5f);
                c1Rt.anchoredPosition = new Vector2(-34f, 0f);
                c1Rt.sizeDelta = new Vector2(34f, 34f);
                Image c1Img = c1.GetComponent<Image>(); c1Img.sprite = coinIcon; c1Img.preserveAspect = true; c1Img.raycastTarget = false;
            }

            GameObject p2Bar = CreateCard(gPanel.transform, "Prize2", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(p2Bar.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 34f, 132f, -34f, 184f);
            var p2Lbl = CreateLabel(p2Bar.transform, $"YOUR SCORE: {GameModeContext.TournamentPoints:N0} PTS  •  #2: +25,000 COINS", 18f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            p2Lbl.enableAutoSizing = true; p2Lbl.fontSizeMin = 14f; p2Lbl.fontSizeMax = 19f;
            SetRect(p2Lbl.rectTransform, 0f, 0f, 1f, 1f, 16f, 2f, -52f, -2f);
            if (coinIcon != null)
            {
                GameObject c2 = new GameObject("CoinIco", typeof(RectTransform), typeof(Image));
                c2.layer = 5; c2.transform.SetParent(p2Bar.transform, false);
                RectTransform c2Rt = c2.GetComponent<RectTransform>();
                c2Rt.anchorMin = c2Rt.anchorMax = new Vector2(1f, 0.5f);
                c2Rt.anchoredPosition = new Vector2(-34f, 0f);
                c2Rt.sizeDelta = new Vector2(30f, 30f);
                Image c2Img = c2.GetComponent<Image>(); c2Img.sprite = coinIcon; c2Img.preserveAspect = true; c2Img.raycastTarget = false;
            }

            Button enterBtn = FliporaPremiumSkin.CreateBeveledButton(
                gPanel.transform, "ENTER TOURNEY", FliporaPremiumSkin.BtnStyle.Emerald, 460f, 84f, 26f, () =>
                {
                    PlayClickSound();
                    GameModeContext.SelectQuickMatch();
                    HomeLobbyModals.CloseActiveModal();
                    onEnterTourney?.Invoke();
                }).GetComponent<Button>();
            RectTransform ebRt = enterBtn.GetComponent<RectTransform>();
            ebRt.anchorMin = ebRt.anchorMax = new Vector2(0.5f, 0f);
            ebRt.pivot = new Vector2(0.5f, 0f);
            ebRt.anchoredPosition = new Vector2(0f, 24f);

            Sprite playArrow = FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_PlayArrow");
            if (playArrow != null)
            {
                GameObject pa = new GameObject("PlayArrow", typeof(RectTransform), typeof(Image));
                pa.layer = 5; pa.transform.SetParent(enterBtn.transform, false);
                RectTransform paRt = pa.GetComponent<RectTransform>();
                paRt.anchorMin = paRt.anchorMax = new Vector2(0f, 0.5f);
                paRt.anchoredPosition = new Vector2(56f, 0f);
                paRt.sizeDelta = new Vector2(28f, 28f);
                Image paImg = pa.GetComponent<Image>(); paImg.sprite = playArrow; paImg.preserveAspect = true; paImg.raycastTarget = false;
            }

            // RIGHT PANEL: ONLINE FRIENDS • 1v1 DUEL / 2v2 TEAM / ADD / INVITE +500
            GameObject fPanel = CreateCard(rightCol, "Friends_Panel", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(fPanel.GetComponent<RectTransform>(), 0f, 0f);

            var fList = GameModeContext.GetFriends();
            var fHdr = CreateLabel(fPanel.transform, $"ONLINE FRIENDS  •  {fList.Count} READY", 26f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(fHdr.rectTransform, 0f, 1f, 1f, 1f, 24f, -66f, -24f, -14f);

            Sprite circleSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            Transform scrollContent = CreateScrollList(fPanel.transform, "Friends_Scroll", spacing: 18f, bottomOffset: 128f, topOffset: -74f);

            void RefreshFriends()
            {
                for (int i = scrollContent.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(scrollContent.GetChild(i).gameObject);

                var current = GameModeContext.GetFriends();
                fHdr.text = $"ONLINE FRIENDS  •  {current.Count} READY";

                foreach (var friend in current)
                {
                    GameObject row = CreateCard(scrollContent, $"Friend_{friend.Name}", FliporaPremiumSkin.CardStyle.NavyGold);
                    LayoutElement le = row.AddComponent<LayoutElement>();
                    le.preferredHeight = 148f; le.minHeight = 148f;

                    Image ring = FliporaLandscapeKit.CreateCircularPortrait(
                        row.transform, "Av", FliporaPremiumSkin.LoadSpriteSafe(friend.AvatarPath) ?? FliporaLandscapeKit.LoadAvatarByIndex(1), 98f);
                    RectTransform rRt = ring.GetComponent<RectTransform>();
                    rRt.anchorMin = rRt.anchorMax = new Vector2(0f, 0.5f);
                    rRt.pivot = new Vector2(0f, 0.5f);
                    rRt.anchoredPosition = new Vector2(22f, 0f);

                    // Green online dot on top-right edge of friend avatar ring
                    GameObject onlineDot = new GameObject("Online_Dot", typeof(RectTransform), typeof(Image), typeof(Outline));
                    onlineDot.layer = 5; onlineDot.transform.SetParent(ring.transform, false);
                    RectTransform odRt = onlineDot.GetComponent<RectTransform>();
                    odRt.anchorMin = odRt.anchorMax = new Vector2(1f, 1f);
                    odRt.anchoredPosition = new Vector2(-12f, -12f);
                    odRt.sizeDelta = new Vector2(20f, 20f);
                    Image odImg = onlineDot.GetComponent<Image>();
                    if (circleSprite != null) odImg.sprite = circleSprite;
                    odImg.color = EmeraldGlow;
                    odImg.raycastTarget = false;
                    Outline odOl = onlineDot.GetComponent<Outline>();
                    odOl.effectColor = new Color(0.03f, 0.08f, 0.20f, 1f);
                    odOl.effectDistance = new Vector2(2f, -2f);

                    var fn = CreateLabel(row.transform, friend.Name.ToUpperInvariant(), 29f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                    SetRect(fn.rectTransform, 0f, 0.5f, 1f, 1f, 140f, 0f, -340f, -14f);

                    // LV badge pill + Rank title
                    GameObject lvPill = CreateCard(row.transform, "LV_Pill", FliporaPremiumSkin.CardStyle.RecessedWell);
                    RectTransform lvpRt = lvPill.GetComponent<RectTransform>();
                    lvpRt.anchorMin = lvpRt.anchorMax = new Vector2(0f, 0.28f);
                    lvpRt.pivot = new Vector2(0f, 0.5f);
                    lvpRt.anchoredPosition = new Vector2(140f, 0f);
                    lvpRt.sizeDelta = new Vector2(88f, 32f);
                    var lvTxt = CreateLabel(lvPill.transform, $"LV {friend.Level}", 16f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
                    Stretch(lvTxt.rectTransform, 4f, 2f);

                    var fl = CreateLabel(row.transform, friend.RankTitle, 18f, EmeraldGlow, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                    SetRect(fl.rectTransform, 0f, 0.06f, 1f, 0.50f, 238f, 0f, -340f, 0f);

                    Button dBtn = FliporaPremiumSkin.CreateBeveledButton(
                        row.transform, "1v1\nDUEL", FliporaPremiumSkin.BtnStyle.Blue, 134f, 88f, 18f, () =>
                        {
                            PlayClickSound(); HomeLobbyModals.CloseActiveModal(); onChallenge1v1?.Invoke();
                        }).GetComponent<Button>();
                    RectTransform dRt = dBtn.GetComponent<RectTransform>();
                    dRt.anchorMin = dRt.anchorMax = new Vector2(1f, 0.5f);
                    dRt.pivot = new Vector2(1f, 0.5f);
                    dRt.anchoredPosition = new Vector2(-176f, 0f);

                    Button tBtn = FliporaPremiumSkin.CreateBeveledButton(
                        row.transform, "2v2\nTEAM", FliporaPremiumSkin.BtnStyle.Emerald, 134f, 88f, 18f, () =>
                        {
                            PlayClickSound(); HomeLobbyModals.CloseActiveModal(); onChallenge2v2?.Invoke();
                        }).GetComponent<Button>();
                    RectTransform tRt = tBtn.GetComponent<RectTransform>();
                    tRt.anchorMin = tRt.anchorMax = new Vector2(1f, 0.5f);
                    tRt.pivot = new Vector2(1f, 0.5f);
                    tRt.anchoredPosition = new Vector2(-30f, 0f);
                }
            }
            RefreshFriends();

            // Bottom Footer inside Right Panel: Quick Add Name + INVITE FRIENDS (+500 Coins!)
            TMP_InputField addInput = CreateInputField(fPanel.transform, "", "Add friend name...", 20f, TextAlignmentOptions.MidlineLeft);
            SetRect(addInput.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 24f, 48f, -496f, 112f);

            Button addBtn = FliporaPremiumSkin.CreateBeveledButton(
                fPanel.transform, "+ ADD", FliporaPremiumSkin.BtnStyle.Blue, 136f, 62f, 20f, () =>
                {
                    PlayClickSound();
                    string nm = addInput.text != null ? addInput.text.Trim() : "";
                    if (string.IsNullOrEmpty(nm)) return;
                    if (GameModeContext.AddFriend(nm))
                    {
                        addInput.text = "";
                        RefreshFriends();
                        ShowToast(toastTxt, $"Added {nm} to Online Friends!", EmeraldGlow);
                    }
                }).GetComponent<Button>();
            RectTransform adRt = addBtn.GetComponent<RectTransform>();
            adRt.anchorMin = adRt.anchorMax = new Vector2(1f, 0f);
            adRt.pivot = new Vector2(1f, 0f);
            adRt.anchoredPosition = new Vector2(-342f, 49f);

            Button invBtn = FliporaPremiumSkin.CreateBeveledButton(
                fPanel.transform, "+ INVITE FRIENDS", FliporaPremiumSkin.BtnStyle.Gold, 294f, 62f, 19f, () =>
                {
                    PlayCoinCascade();
                    GUIUtility.systemCopyBuffer = $"Join me in FLIPORA! ID: {GameModeContext.PlayerTag}";
                    if (PlayerPrefs.GetInt("Flipora_InviteBonus", 0) == 0)
                    {
                        PlayerPrefs.SetInt("Flipora_InviteBonus", 1);
                        GameModeContext.AddCoins(500);
                        PlayerPrefs.Save();
                        if (headerCoinsTxt != null) headerCoinsTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
                        onWalletUpdated?.Invoke();
                        ShowToast(toastTxt, "Invite copied! +500 Bonus Coins credited!", EmeraldGlow);
                    }
                    else
                    {
                        ShowToast(toastTxt, $"Copied Invite ID ({GameModeContext.PlayerTag}) to clipboard!", GoldBright);
                    }
                }).GetComponent<Button>();
            RectTransform inRt = invBtn.GetComponent<RectTransform>();
            inRt.anchorMin = inRt.anchorMax = new Vector2(1f, 0f);
            inRt.pivot = new Vector2(1f, 0f);
            inRt.anchoredPosition = new Vector2(-24f, 49f);

            toastTxt = CreateLabel(fPanel.transform, "Tap 1v1 or 2v2 on any online friend • +500 Coins on first invite!", 16f, GoldSoft, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(toastTxt.rectTransform, 0f, 0f, 1f, 0f, 24f, 10f, -24f, 42f);

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static void BuildMiniPodiumColumn(Transform parent, string rank, string name, int avatarIdx, float anchorX, float floorBottomY, float avatarSize, float blockH, bool isWinner)
        {
            var cardStyle = isWinner
                ? FliporaPremiumSkin.CardStyle.AmberGold
                : (rank == "#2" ? FliporaPremiumSkin.CardStyle.CobaltBlue : FliporaPremiumSkin.CardStyle.NavyGold);

            GameObject ped = CreateCard(parent, $"Podium_{rank}", cardStyle);
            RectTransform pRt = ped.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(anchorX, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0f, floorBottomY);
            pRt.sizeDelta = new Vector2(isWinner ? 196f : 178f, blockH);

            var n = CreateLabel(ped.transform, name, 25f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            n.outlineWidth = 0.25f;
            n.outlineColor = new Color32(8, 12, 24, 240);
            SetRect(n.rectTransform, 0f, 0.14f, 1f, 0.56f, 8f, 0f, -8f, 0f);

            Image av = FliporaLandscapeKit.CreateCircularPortrait(parent, $"PodiumAv_{rank}", FliporaLandscapeKit.LoadAvatarByIndex(avatarIdx), avatarSize);
            RectTransform aRt = av.GetComponent<RectTransform>();
            aRt.anchorMin = aRt.anchorMax = new Vector2(anchorX, 0f);
            aRt.pivot = new Vector2(0.5f, 0f);
            aRt.anchoredPosition = new Vector2(0f, floorBottomY + blockH - 12f);

            // Brushed-gold circular rank medallion straddling pedestal collar
            GameObject badge = CreateCard(parent, $"RankBadge_{rank}", FliporaPremiumSkin.CardStyle.RecessedWell);
            RectTransform bRt = badge.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(anchorX, 0f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(0f, floorBottomY + blockH - 16f);
            bRt.sizeDelta = new Vector2(56f, 44f);
            Outline bOl = badge.AddComponent<Outline>();
            bOl.effectColor = new Color(0.98f, 0.82f, 0.30f, 1f);
            bOl.effectDistance = new Vector2(2f, -2f);
            var rTxt = CreateLabel(badge.transform, rank, 22f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(rTxt.rectTransform, 2f, 2f);

            if (isWinner)
            {
                Sprite crown = FliporaPremiumSkin.LoadSpriteSafe("UI/Crown_Gold");
                if (crown != null)
                {
                    GameObject cr = new GameObject("Crown", typeof(RectTransform), typeof(Image));
                    cr.layer = 5; cr.transform.SetParent(av.transform, false);
                    RectTransform crRt = cr.GetComponent<RectTransform>();
                    crRt.anchorMin = crRt.anchorMax = new Vector2(0.5f, 1f);
                    crRt.anchoredPosition = new Vector2(0f, 22f);
                    crRt.sizeDelta = new Vector2(82f, 58f);
                    Image ci = cr.GetComponent<Image>();
                    ci.sprite = crown; ci.preserveAspect = true; ci.raycastTarget = false;
                }
            }
        }

        // =====================================================================
        // 6. ROYAL INBOX (Full-Width 4-Row Action Frame + Floating CLAIM ALL)
        // =====================================================================

        public static void ShowNotificationsPage(Transform parent, Action onMarkedRead, Action onWalletUpdated = null)
        {
            if (parent == null) return;

            TextMeshProUGUI coinsTxt = null;
            TextMeshProUGUI gemsTxt = null;
            int initialUnclaimed = GameModeContext.UnclaimedInboxRewardCount;
            string inboxTitle = initialUnclaimed > 0
                ? $"ROYAL INBOX • {initialUnclaimed} NEW"
                : "ROYAL INBOX • UP TO DATE";

            GameObject root = CreateLandscapeShell(
                parent,
                inboxTitle,
                out Transform stage,
                out coinsTxt,
                out gemsTxt,
                onBack: () => HomeLobbyModals.CloseActiveModal(),
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowNotificationsPage(parent, onMarkedRead, onWalletUpdated)),
                onGemsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowNotificationsPage(parent, onMarkedRead, onWalletUpdated)),
                showGems: true);

            GameObject vault = CreateCard(stage, "Inbox_Vault", FliporaPremiumSkin.CardStyle.GlassSapphire);
            SetRect(vault.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 10f, 0f, -56f);

            var actionBtns = new List<Button>();
            Button claimAllBtn = FliporaPremiumSkin.CreateBeveledButton(
                stage, initialUnclaimed > 0 ? "CLAIM ALL" : "ALL CLAIMED",
                initialUnclaimed > 0 ? FliporaPremiumSkin.BtnStyle.Emerald : FliporaPremiumSkin.BtnStyle.DarkSlate,
                240f, 60f, 22f, null).GetComponent<Button>();
            claimAllBtn.interactable = initialUnclaimed > 0;
            RectTransform caRt = claimAllBtn.GetComponent<RectTransform>();
            caRt.anchorMin = caRt.anchorMax = new Vector2(1f, 1f);
            caRt.pivot = new Vector2(1f, 1f);
            caRt.anchoredPosition = new Vector2(-10f, 14f);

            GameObject rowsStack = new GameObject("Inbox_Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
            rowsStack.layer = 5; rowsStack.transform.SetParent(vault.transform, false);
            Stretch(rowsStack.GetComponent<RectTransform>(), 28f, 28f);
            VerticalLayoutGroup vlg = rowsStack.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 20f; vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

            void MarkClaimedVisual(Button targetBtn)
            {
                if (targetBtn == null) return;
                targetBtn.interactable = false;
                targetBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                var t = targetBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null) t.text = "CLAIMED";
            }

            void RefreshClaimAllVisual()
            {
                if (GameModeContext.UnclaimedInboxRewardCount > 0) return;
                claimAllBtn.interactable = false;
                claimAllBtn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                var ct = claimAllBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (ct != null) ct.text = "ALL CLAIMED";
            }

            bool seasonClaimed = GameModeContext.IsInboxSeasonClaimed;
            Button b1 = CreateInboxActionRow(
                rowsStack.transform,
                "SEASON REWARD • +5,000 COINS",
                "Weekly Welcome Bonus",
                seasonClaimed ? "CLAIMED" : "CLAIM",
                seasonClaimed ? FliporaPremiumSkin.BtnStyle.DarkSlate : FliporaPremiumSkin.BtnStyle.Emerald,
                "UI/Icons/Icon_Gift_Box",
                () =>
                {
                    if (GameModeContext.TryClaimInboxSeasonReward())
                    {
                        PlayCoinCascade();
                        if (coinsTxt != null) coinsTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
                        onWalletUpdated?.Invoke();
                    }
                    RefreshClaimAllVisual();
                    onMarkedRead?.Invoke();
                });
            if (seasonClaimed) MarkClaimedVisual(b1);

            Button b2 = CreateInboxActionRow(rowsStack.transform, "AANYA • 1v1 DUEL INVITE", "Monte Carlo Table • Ready Anytime", "JOIN", FliporaPremiumSkin.BtnStyle.Blue, "UI/Avatars/Avatar_Aanya", () =>
            {
                GameModeContext.HasUnreadNotifications = false;
                onMarkedRead?.Invoke();
                ShowTournamentPage(parent, null, onWalletUpdated);
            });
            Button b3 = CreateInboxActionRow(rowsStack.transform, "MONTE CARLO ARENA", "High Stakes 1,00,000 Coin Table", "PLAY", FliporaPremiumSkin.BtnStyle.Gold, "UI/GameUI/Sprite_Gold_Ticket", () =>
            {
                GameModeContext.HasUnreadNotifications = false;
                onMarkedRead?.Invoke();
                HomeLobbyModals.CloseActiveModal();
            });

            bool streakClaimed = GameModeContext.IsInboxStreakClaimed;
            Button b4 = CreateInboxActionRow(
                rowsStack.transform,
                "WELCOME BONUS • +25 GEMS",
                "Royal Vault Starter Gift",
                streakClaimed ? "CLAIMED" : "CLAIM",
                streakClaimed ? FliporaPremiumSkin.BtnStyle.DarkSlate : FliporaPremiumSkin.BtnStyle.Emerald,
                "UI/Icons/Sprite_Gem",
                () =>
                {
                    if (GameModeContext.TryClaimInboxStreakReward())
                    {
                        PlayCoinCascade();
                        if (gemsTxt != null) gemsTxt.text = $"{GameModeContext.Gems:N0}";
                        onWalletUpdated?.Invoke();
                    }
                    RefreshClaimAllVisual();
                    onMarkedRead?.Invoke();
                });
            if (streakClaimed) MarkClaimedVisual(b4);

            actionBtns.Add(b1); actionBtns.Add(b4);
            claimAllBtn.onClick.AddListener(() =>
            {
                if (GameModeContext.TryClaimAllInboxRewards(out _, out _))
                {
                    PlayCoinCascade();
                }
                if (coinsTxt != null) coinsTxt.text = GameModeContext.FormatIndianCoins(GameModeContext.Coins);
                if (gemsTxt != null) gemsTxt.text = $"{GameModeContext.Gems:N0}";
                foreach (var ab in actionBtns)
                {
                    MarkClaimedVisual(ab);
                }
                RefreshClaimAllVisual();
                onWalletUpdated?.Invoke();
                onMarkedRead?.Invoke();
            });

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        private static Button CreateInboxActionRow(Transform parent, string title, string sub, string btnText, FliporaPremiumSkin.BtnStyle style, string iconPath, Action onClick)
        {
            GameObject row = CreateCard(parent, $"Row_{btnText}", FliporaPremiumSkin.CardStyle.NavyGold);
            Sprite ico = FliporaPremiumSkin.LoadSpriteSafe(iconPath);
            if (ico != null)
            {
                GameObject g = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                g.layer = 5; g.transform.SetParent(row.transform, false);
                RectTransform ir = g.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(78f, 0f);
                ir.sizeDelta = new Vector2(96f, 96f);
                Image im = g.GetComponent<Image>();
                im.sprite = ico; im.preserveAspect = true; im.raycastTarget = false;
            }

            var t = CreateLabel(row.transform, title, 30f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(t.rectTransform, 0f, 0.5f, 1f, 1f, 152f, 2f, -310f, -14f);
            var s = CreateLabel(row.transform, sub, 21f, SlateText, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            SetRect(s.rectTransform, 0f, 0f, 1f, 0.5f, 152f, 14f, -310f, 0f);

            Button btn = FliporaPremiumSkin.CreateBeveledButton(row.transform, btnText, style, 236f, 76f, 24f, null).GetComponent<Button>();
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.pivot = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-32f, 0f);
            btn.onClick.AddListener(() =>
            {
                PlayClickSound();
                onClick?.Invoke();
                if (btnText == "CLAIM")
                {
                    btn.interactable = false;
                    btn.GetComponent<Image>().sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
                    btn.GetComponentInChildren<TextMeshProUGUI>().text = "CLAIMED";
                }
            });
            return btn;
        }

        // =====================================================================
        // 7. SETTINGS & 5-TABLE FELT VAULT (Sliders Left + 2-1-2 Tables Right)
        // =====================================================================

        public static void ShowSettingsPage(Transform parent, Action onBackOverride = null, Action onWalletUpdated = null)
        {
            if (parent == null) return;

            AudioManager audio = AudioManager.Instance;
            float musicVol = audio != null ? audio.MusicVolume : 0.7f;
            float sfxVol = audio != null ? audio.SFXVolume : 0.8f;
            bool isMuted = audio != null && audio.IsMuted;

            GameObject root = CreateLandscapeShell(
                parent,
                "GAME SETTINGS",
                out Transform stage,
                out _,
                out _,
                onBack: () =>
                {
                    AudioManager.Instance?.SavePreferences();
                    HomeLobbyModals.CloseActiveModal();
                    onBackOverride?.Invoke();
                },
                onCoinsPlus: () => ShowShopPage(parent, onWalletUpdated, () => ShowSettingsPage(parent, onBackOverride, onWalletUpdated)),
                onGemsPlus: null,
                showGems: true);

            CreateTwoColumnContainers(stage, 0.45f, out Transform leftCol, out Transform rightCol);

            // LEFT PANEL: Audio Sliders + Toggles + Player Status Summary + Actions
            GameObject aPanel = CreateCard(leftCol, "Audio_Preferences", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(aPanel.GetComponent<RectTransform>(), 0f, 0f);

            var aHdr = CreateLabel(aPanel.transform, "AUDIO & GAME PREFERENCES", 26f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(aHdr.rectTransform, 0f, 1f, 1f, 1f, 24f, -64f, -24f, -12f);

            CreateSliderRow(aPanel.transform, "MUSIC", musicVol, -72f, v => AudioManager.Instance?.SetMusicVolume(v), 94f);
            CreateSliderRow(aPanel.transform, "SOUND FX", sfxVol, -176f, v => AudioManager.Instance?.SetSFXVolume(v), 94f);

            // Toggle Rows
            CreateSettingToggleRow(aPanel.transform, "SOUND OUTPUT", !isMuted, -280f, val => AudioManager.Instance?.SetMuted(!val), 80f);
            CreateSettingToggleRow(aPanel.transform, "VIBRATION", PlayerPrefs.GetInt("Flipora_Vib", 1) == 1, -368f, val => PlayerPrefs.SetInt("Flipora_Vib", val ? 1 : 0), 80f);
            CreateSettingToggleRow(aPanel.transform, "QUICK EMOTES", PlayerPrefs.GetInt("Flipora_Emotes", 1) == 1, -456f, val => PlayerPrefs.SetInt("Flipora_Emotes", val ? 1 : 0), 80f);

            // Clean Player Card & Matchmaking Status Summary (no raw server URL or API key fields)
            GameObject profileRow = CreateCard(aPanel.transform, "Player_Settings_Card", FliporaPremiumSkin.CardStyle.NavyGold);
            RectTransform prRt = profileRow.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0f, 1f); prRt.anchorMax = new Vector2(1f, 1f);
            prRt.pivot = new Vector2(0.5f, 1f);
            prRt.anchoredPosition = new Vector2(0f, -552f);
            prRt.sizeDelta = new Vector2(-52f, 144f);

            Image setAv = FliporaLandscapeKit.CreateCircularPortrait(
                profileRow.transform, "Av", GameModeContext.LoadAvatarByIndexOrName(GameModeContext.SelectedAvatarIndex, GameModeContext.Username), 92f);
            RectTransform saRt = setAv.GetComponent<RectTransform>();
            saRt.anchorMin = saRt.anchorMax = new Vector2(0f, 0.5f);
            saRt.anchoredPosition = new Vector2(68f, 0f);

            var pNameLbl = CreateLabel(profileRow.transform, $"{GameModeContext.Username.ToUpperInvariant()}  •  LEVEL {GameModeContext.Level}", 22f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(pNameLbl.rectTransform, 0f, 0.50f, 1f, 0.88f, 134f, 0f, -18f, 0f);

            bool onlineConnected = FliporaOnlineClient.Instance != null && FliporaOnlineClient.Instance.IsConnected;
            int onlinePlayers = FliporaOnlineClient.Instance != null ? Mathf.Max(1, FliporaOnlineClient.Instance.OnlinePlayersCount) : 0;
            string statusLine = onlineConnected
                ? $"MULTIPLAYER LIVE  •  {onlinePlayers} PLAYERS ONLINE"
                : "GLOBAL MATCHMAKING READY";
            Color statusCol = onlineConnected ? EmeraldGlow : CyanAccent;
            var pStatLbl = CreateLabel(profileRow.transform, statusLine, 16f, statusCol, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(pStatLbl.rectTransform, 0f, 0.14f, 1f, 0.52f, 134f, 0f, -18f, 0f);

            Button legalBtn = FliporaPremiumSkin.CreateBeveledButton(
                aPanel.transform, "TERMS & PRIVACY", FliporaPremiumSkin.BtnStyle.Blue, 324f, 64f, 18f, () =>
                {
                    PlayClickSound();
                    Flipora.UI.Auth.AuthFlowController.ShowLegalDialog(root.transform, startWithPrivacy: true);
                }).GetComponent<Button>();
            RectTransform lgBtnRt = legalBtn.GetComponent<RectTransform>();
            lgBtnRt.anchorMin = lgBtnRt.anchorMax = new Vector2(0f, 0f);
            lgBtnRt.pivot = new Vector2(0f, 0f);
            lgBtnRt.anchoredPosition = new Vector2(30f, 124f);

            bool confirmResetData = false;
            Button resetBtn = null;
            TextMeshProUGUI resetLbl = null;
            resetBtn = FliporaPremiumSkin.CreateBeveledButton(
                aPanel.transform, "RESET LOCAL DATA", FliporaPremiumSkin.BtnStyle.Red, 344f, 64f, 18f, () =>
                {
                    PlayClickSound();
                    if (!confirmResetData)
                    {
                        confirmResetData = true;
                        if (resetLbl != null) resetLbl.text = "TAP AGAIN TO RESET";
                        return;
                    }
                    GameModeContext.ResetAllLocalData();
                    onWalletUpdated?.Invoke();
                    ShowSettingsPage(parent, onBackOverride, onWalletUpdated);
                }).GetComponent<Button>();
            resetLbl = resetBtn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform rstRt = resetBtn.GetComponent<RectTransform>();
            rstRt.anchorMin = rstRt.anchorMax = new Vector2(1f, 0f);
            rstRt.pivot = new Vector2(1f, 0f);
            rstRt.anchoredPosition = new Vector2(-30f, 124f);

            Button testBtn = FliporaPremiumSkin.CreateBeveledButton(
                aPanel.transform, "EDIT PROFILE", FliporaPremiumSkin.BtnStyle.Gold, 324f, 82f, 22f, () =>
                {
                    PlayClickSound();
                    ShowProfilePage(parent, () => ShowSettingsPage(parent, onBackOverride, onWalletUpdated), onWalletUpdated);
                }).GetComponent<Button>();
            RectTransform tbRt = testBtn.GetComponent<RectTransform>();
            tbRt.anchorMin = tbRt.anchorMax = new Vector2(0f, 0f);
            tbRt.pivot = new Vector2(0f, 0f);
            tbRt.anchoredPosition = new Vector2(30f, 30f);

            Button saveBtn = FliporaPremiumSkin.CreateBeveledButton(
                aPanel.transform, "SAVE & CLOSE", FliporaPremiumSkin.BtnStyle.Emerald, 344f, 82f, 22f, () =>
                {
                    PlayClickSound();
                    AudioManager.Instance?.SavePreferences();
                    HomeLobbyModals.CloseActiveModal();
                    onBackOverride?.Invoke();
                }).GetComponent<Button>();
            RectTransform svRt = saveBtn.GetComponent<RectTransform>();
            svRt.anchorMin = svRt.anchorMax = new Vector2(1f, 0f);
            svRt.pivot = new Vector2(1f, 0f);
            svRt.anchoredPosition = new Vector2(-30f, 30f);

            // RIGHT PANEL: 2-1-2 SELECT TABLE FELT • 5 UNLOCKED
            BuildLuxury212TableVault(rightCol);

            HomeLobbyModals.RegisterExternalActiveModal(root);
        }

        public static void BuildLuxury212TableVault(Transform parent, Action onThemePicked = null)
        {
            GameObject rPanel = CreateCard(parent, "TableFelt_Vault", FliporaPremiumSkin.CardStyle.GlassSapphire);
            Stretch(rPanel.GetComponent<RectTransform>(), 0f, 0f);

            var rHdr = CreateLabel(rPanel.transform, "SELECT ARENA THEME • 5 UNLOCKED", 25f, GoldBright, FontStyles.Bold, TextAlignmentOptions.Center);
            SetRect(rHdr.rectTransform, 0f, 1f, 0.80f, 1f, 20f, -66f, 0f, -14f);

            TableThemeType[] felts =
            {
                TableThemeType.VegasGold,
                TableThemeType.CrimsonRoyal,
                TableThemeType.MonteCarloVelvet,
                TableThemeType.EmeraldClassic,
                TableThemeType.WinterSapphire
            };

            Vector2[] positions =
            {
                new Vector2(0.28f, 0.72f),
                new Vector2(0.72f, 0.72f),
                new Vector2(0.50f, 0.44f),
                new Vector2(0.28f, 0.16f),
                new Vector2(0.72f, 0.16f)
            };

            var slotImgs = new List<Image>();
            var equippedBadges = new List<GameObject>();
            Image autoBg = null;
            TextMeshProUGUI autoTxt = null;

            void RefreshTableSelection()
            {
                TableThemeType cur = GameModeContext.SelectedTableTheme;
                bool isAuto = cur == TableThemeType.Auto;

                if (autoBg != null)
                {
                    autoBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(isAuto ? FliporaPremiumSkin.BtnStyle.Gold : FliporaPremiumSkin.BtnStyle.DarkSlate);
                    if (autoTxt != null) autoTxt.color = isAuto ? new Color(0.16f, 0.08f, 0.01f) : Color.white;
                }

                for (int i = 0; i < felts.Length; i++)
                {
                    bool act = felts[i] == cur;
                    if (slotImgs[i] != null)
                    {
                        slotImgs[i].sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                            act ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.NavyGold);
                    }
                    if (equippedBadges[i] != null)
                    {
                        equippedBadges[i].SetActive(act);
                    }
                }
            }

            GameObject autoBtn = FliporaPremiumSkin.CreateBeveledButton(
                rPanel.transform, "AUTO", FliporaPremiumSkin.BtnStyle.DarkSlate, 114f, 40f, 16f, () =>
                {
                    PlayClickSound();
                    GameModeContext.SelectedTableTheme = TableThemeType.Auto;
                    RefreshTableSelection();
                    onThemePicked?.Invoke();
                });
            RectTransform aRt = autoBtn.GetComponent<RectTransform>();
            aRt.anchorMin = aRt.anchorMax = new Vector2(1f, 1f);
            aRt.pivot = new Vector2(1f, 1f);
            aRt.anchoredPosition = new Vector2(-24f, -18f);
            autoBg = autoBtn.GetComponent<Image>();
            autoTxt = autoBtn.GetComponentInChildren<TextMeshProUGUI>();

            for (int i = 0; i < felts.Length; i++)
            {
                TableThemeType t = felts[i];
                GameObject tile = CreateCard(rPanel.transform, $"VaultTable_{t}", FliporaPremiumSkin.CardStyle.NavyGold);
                RectTransform tRt = tile.GetComponent<RectTransform>();
                tRt.anchorMin = tRt.anchorMax = positions[i];
                tRt.sizeDelta = new Vector2(360f, 224f);
                slotImgs.Add(tile.GetComponent<Image>());

                tile.AddComponent<Button>().onClick.AddListener(() =>
                {
                    PlayClickSound();
                    GameModeContext.SelectedTableTheme = t;
                    RefreshTableSelection();
                    onThemePicked?.Invoke();
                });

                Sprite roomThumb = FliporaPremiumSkin.LoadSpriteSafe(GameModeContext.GetArenaBackdropResourcePath(t));
                if (roomThumb != null)
                {
                    GameObject thumbGo = new GameObject("RoomThumb", typeof(RectTransform), typeof(Image));
                    thumbGo.layer = 5; thumbGo.transform.SetParent(tile.transform, false);
                    SetRect(thumbGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 10f, 44f, -10f, -10f);
                    Image thImg = thumbGo.GetComponent<Image>();
                    thImg.sprite = roomThumb; thImg.preserveAspect = false; thImg.color = new Color(0.95f, 0.97f, 1f, 0.92f); thImg.raycastTarget = false;
                }

                RectTransform oval = FliporaLandscapeKit.CreateOvalTableComposite(
                    tile.transform, $"Oval_{t}", t, new Vector2(214f, 114f), showMiniCardAccent: true);
                oval.anchorMin = oval.anchorMax = new Vector2(0.5f, 0.58f);
                oval.anchoredPosition = Vector2.zero;
                FliporaLandscapeKit.UpdateOvalTableTheme(oval, t, showTableOverlay: false);

                var lbl = CreateLabel(tile.transform, FliporaLandscapeKit.GetTableShortLabel(t).ToUpperInvariant(), 21f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                SetRect(lbl.rectTransform, 0f, 0f, 1f, 0f, 8f, 8f, -8f, 46f);

                GameObject eq = CreateCard(tile.transform, "EquippedBadge", FliporaPremiumSkin.CardStyle.Emerald);
                SetRect(eq.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, -92f, -20f, 92f, 18f);
                var eqLbl = CreateLabel(eq.transform, "EQUIPPED", 16f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                Stretch(eqLbl.rectTransform);
                equippedBadges.Add(eq);
            }

            RefreshTableSelection();
        }

        // =====================================================================
        // SHARED 16:9 LANDSCAPE COMPONENTS
        // =====================================================================

        private static GameObject CreateLandscapeShell(
            Transform parent,
            string title,
            out Transform stageRoot,
            out TextMeshProUGUI coinsTxt,
            out TextMeshProUGUI gemsTxt,
            Action onBack,
            Action onCoinsPlus,
            Action onGemsPlus,
            bool showGems,
            Action onSettings = null)
        {
            HomeLobbyModals.CloseActiveModal();

            GameObject root = new GameObject($"Page_{title.Replace(" ", "_")}", typeof(RectTransform), typeof(Image));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            root.transform.SetAsLastSibling();
            Stretch(root.GetComponent<RectTransform>());
            Image bgImg = root.GetComponent<Image>();
            bgImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            FliporaLandscapeKit.CreateTopHeaderStrip(
                root.transform, title, onBack, out coinsTxt, out gemsTxt,
                onCoinsPlus: onCoinsPlus,
                onGemsPlus: showGems ? onGemsPlus : null,
                onSettingsOrUtility: onSettings,
                showGems: showGems);

            GameObject stage = new GameObject("Landscape_Stage", typeof(RectTransform));
            stage.layer = 5; stage.transform.SetParent(root.transform, false);
            RectTransform sRt = stage.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(40f, 26f);
            sRt.offsetMax = new Vector2(-40f, -124f);

            stageRoot = stage.transform;
            return root;
        }

        private static void CreateTwoColumnContainers(Transform stage, float leftRatio, out Transform leftCol, out Transform rightCol, float gap = 26f)
        {
            GameObject left = new GameObject("Left_Column", typeof(RectTransform));
            left.layer = 5; left.transform.SetParent(stage, false);
            RectTransform lRt = left.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero; lRt.anchorMax = new Vector2(leftRatio, 1f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = new Vector2(-gap * 0.5f, 0f);
            leftCol = left.transform;

            GameObject right = new GameObject("Right_Column", typeof(RectTransform));
            right.layer = 5; right.transform.SetParent(stage, false);
            RectTransform rRt = right.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(leftRatio, 0f); rRt.anchorMax = Vector2.one;
            rRt.offsetMin = new Vector2(gap * 0.5f, 0f); rRt.offsetMax = Vector2.zero;
            rightCol = right.transform;
        }

        private static GameObject CreateCard(Transform parent, string name, FliporaPremiumSkin.CardStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5; go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(style);
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            return go;
        }

        private static Transform CreateScrollList(Transform parent, string name, float spacing, float bottomOffset = 20f, float topOffset = -20f)
        {
            GameObject scrollObj = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollObj.layer = 5; scrollObj.transform.SetParent(parent, false);
            RectTransform srt = scrollObj.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(20f, bottomOffset);
            srt.offsetMax = new Vector2(-20f, topOffset);
            scrollObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.002f);

            GameObject vp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vp.layer = 5; vp.transform.SetParent(scrollObj.transform, false);
            Stretch(vp.GetComponent<RectTransform>());

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.layer = 5; content.transform.SetParent(vp.transform, false);
            RectTransform crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.viewport = vp.GetComponent<RectTransform>();
            sr.content = crt;
            sr.horizontal = false; sr.vertical = true;
            return content.transform;
        }

        private static void CreateProgressMeter(Transform parent, float ratio, string centerText, float leftOff, float bottomOff, float rightOff, float height, Color textCol)
        {
            float clamped = Mathf.Clamp01(ratio);
            GameObject bg = CreateCard(parent, "ProgressMeter", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(bg.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, leftOff, bottomOff, rightOff, bottomOff + height);

            GameObject clip = new GameObject("Clip", typeof(RectTransform), typeof(RectMask2D));
            clip.layer = 5; clip.transform.SetParent(bg.transform, false);
            Stretch(clip.GetComponent<RectTransform>(), 4f, 4f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = 5; fill.transform.SetParent(clip.transform, false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(clamped, 1f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fImg = fill.GetComponent<Image>();
            fImg.sprite = FliporaPremiumSkin.GetProgressPillSprite();
            fImg.type = Image.Type.Sliced;
            fImg.color = new Color(0.10f, 0.82f, 1f, 1f);
            fImg.enabled = clamped > 0.005f;
            fImg.raycastTarget = false;

            var lbl = CreateLabel(bg.transform, centerText, 18f, textCol, FontStyles.Bold, TextAlignmentOptions.Center);
            lbl.outlineWidth = 0.25f;
            lbl.outlineColor = new Color32(4, 10, 28, 255);
            Stretch(lbl.rectTransform, 10f, 2f);
        }

        private static void CreateSliderRow(Transform parent, string label, float initialVal, float topY, Action<float> onChanged, float rowHeight = 102f)
        {
            GameObject row = CreateCard(parent, $"SliderRow_{label}", FliporaPremiumSkin.CardStyle.NavyGold);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, topY);
            rt.sizeDelta = new Vector2(-52f, rowHeight);

            var lblTmp = CreateLabel(row.transform, label, 22f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(lblTmp.rectTransform, 0f, 1f, 0.7f, 1f, 26f, -42f, 0f, -8f);

            var valTmp = CreateLabel(row.transform, $"{Mathf.RoundToInt(initialVal * 100f)}%", 22f, GoldBright, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            SetRect(valTmp.rectTransform, 0.7f, 1f, 1f, 1f, 0f, -42f, -26f, -8f);

            GameObject sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.layer = 5; sliderGo.transform.SetParent(row.transform, false);
            SetRect(sliderGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 26f, 14f, -26f, 52f);

            GameObject bg = CreateCard(sliderGo.transform, "Bg", FliporaPremiumSkin.CardStyle.RecessedWell);
            SetRect(bg.GetComponent<RectTransform>(), 0f, 0.5f, 1f, 0.5f, 0f, -10f, 0f, 10f);

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.layer = 5; fillArea.transform.SetParent(sliderGo.transform, false);
            SetRect(fillArea.GetComponent<RectTransform>(), 0f, 0.5f, 1f, 0.5f, 0f, -10f, 0f, 10f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = 5; fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            Image fImg = fill.GetComponent<Image>();
            fImg.sprite = FliporaPremiumSkin.GetProgressPillSprite();
            fImg.type = Image.Type.Sliced;
            fImg.color = CyanAccent;

            GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.layer = 5; handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>(), 16f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.layer = 5; handle.transform.SetParent(handleArea.transform, false);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
            Image hImg = handle.GetComponent<Image>();
            hImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            hImg.color = Color.white;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = hImg;
            slider.value = initialVal;
            slider.onValueChanged.AddListener(v =>
            {
                if (valTmp != null) valTmp.text = $"{Mathf.RoundToInt(v * 100f)}%";
                onChanged?.Invoke(v);
            });
        }

        private static void CreateSettingToggleRow(Transform parent, string label, bool initialState, float topY, Action<bool> onChanged, float rowHeight = 92f)
        {
            GameObject row = CreateCard(parent, $"ToggleRow_{label}", FliporaPremiumSkin.CardStyle.NavyGold);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, topY);
            rt.sizeDelta = new Vector2(-52f, rowHeight);

            var lbl = CreateLabel(row.transform, label, 23f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetRect(lbl.rectTransform, 0f, 0f, 1f, 1f, 26f, 0f, -180f, 0f);

            Button tog = FliporaLandscapeKit.CreatePillToggle(row.transform, label, initialState, onChanged);
            RectTransform tRt = tog.GetComponent<RectTransform>();
            tRt.anchorMin = tRt.anchorMax = new Vector2(1f, 0.5f);
            tRt.pivot = new Vector2(1f, 0.5f);
            tRt.anchoredPosition = new Vector2(-26f, 0f);
        }

        private static TMP_InputField CreateInputField(Transform parent, string initialText, string placeholder, float fontSize, TextAlignmentOptions align)
        {
            GameObject box = CreateCard(parent, "Input_Box", FliporaPremiumSkin.CardStyle.RecessedWell);
            Image bg = box.GetComponent<Image>();

            GameObject vp = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            vp.layer = 5; vp.transform.SetParent(box.transform, false);
            Stretch(vp.GetComponent<RectTransform>(), 16f, 6f);

            var ph = CreateLabel(vp.transform, placeholder, Mathf.Max(16f, fontSize * 0.80f), new Color(0.55f, 0.66f, 0.84f, 0.78f), FontStyles.Italic, align);
            Stretch(ph.rectTransform); ph.raycastTarget = false;

            var txt = CreateLabel(vp.transform, initialText, fontSize, Color.white, FontStyles.Bold, align);
            Stretch(txt.rectTransform); txt.raycastTarget = false;

            TMP_InputField input = box.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            input.textViewport = vp.GetComponent<RectTransform>();
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialText;
            return input;
        }

        private static void AddSpotlight(Transform parent, Vector2 anchorPos, Vector2 size, Color tint)
        {
            GameObject g = new GameObject("Spotlight_Glow", typeof(RectTransform), typeof(Image));
            g.layer = 5; g.transform.SetParent(parent, false);
            RectTransform rt = g.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchorPos;
            rt.sizeDelta = size;
            Image img = g.GetComponent<Image>();
            img.sprite = FliporaPremiumSkin.GetSpotlightGlowSprite();
            img.color = tint;
            img.raycastTarget = false;
        }

        private static void ShowToast(TextMeshProUGUI toastTxt, string msg, Color color)
        {
            if (toastTxt == null) return;
            toastTxt.text = msg;
            toastTxt.color = color;
        }

        private static string BuildShopNextArenaSummary(int coins)
        {
            if (coins < 500) return "Need 500 Coins for New Delhi!";
            if (coins < 2500) return "Next Unlock: London (2,500)!";
            if (coins < 10000) return "Next Unlock: Paris (10,000)!";
            if (coins < 25000) return "Next Unlock: Dubai (25,000)!";
            if (coins < 50000) return "Next Unlock: Vegas (50,000)!";
            if (coins < 100000) return "Next Unlock: Monte Carlo 1 Lakh!";
            return "All 6 World Tour Arenas Unlocked!";
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string txt, float size, Color col, FontStyles style, TextAlignmentOptions align)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 5; go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(tmp);
            tmp.text = txt;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = align;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = size;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetRect(RectTransform rt, float axMin, float ayMin, float axMax, float ayMax, float oMinX, float oMinY, float oMaxX, float oMaxY)
        {
            rt.anchorMin = new Vector2(axMin, ayMin);
            rt.anchorMax = new Vector2(axMax, ayMax);
            rt.offsetMin = new Vector2(oMinX, oMinY);
            rt.offsetMax = new Vector2(oMaxX, oMaxY);
        }

        private static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void PlayClickSound()
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (clip != null) AudioManager.Instance?.PlayUI(clip);
        }

        private static void PlayCoinCascade()
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX_CardDeal") ?? Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (clip != null) AudioManager.Instance?.PlaySFX(clip);
        }
    }
}
