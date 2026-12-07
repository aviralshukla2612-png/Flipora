#pragma warning disable 0649, 0169
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Core;
using Flipora.UI;
using Flipora.UI.Home;
using Flipora.UI.Theme;

namespace Flipora.EditorTools
{
    /// <summary>
    /// Master builder for the 16:9 Landscape AAA FLIPORA Home Screen (02_MainMenu.unity).
    /// Full-bleed Hero Stage champion backdrop, sleek top-left profile capsule &amp; top-right currency/utility bar,
    /// left vertical Live-Ops rail (Streak, Quests, Tourney, Friends, Shop 5X),
    /// and lower-right 2x2 mode capsules + emerald Quick Match CTA with zero bottom dock clutter.
    /// </summary>
    public static class HomeScreenBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/02_MainMenu.unity";
        private const string SpriteDir = "Assets/Art/Sprites";
        private const string GameUiDir = "Assets/Resources/UI/GameUI";

        private static TMP_FontAsset s_defaultFont;

        // Core Shapes & Currency
        private static Sprite s_bgHeroStage16x9;
        private static Sprite s_bgArcadeRoyal;
        private static Sprite s_pillHeaderDark;
        private static Sprite s_cardCyan;
        private static Sprite s_cardGreen;
        private static Sprite s_cardPurple;
        private static Sprite s_cardSlate;
        private static Sprite s_btnEmeraldGold;
        private static Sprite s_circleSprite;
        private static Sprite s_capsuleSprite;
        private static Sprite s_coinSprite;
        private static Sprite s_gemSprite;

        // Art & Icons
        private static Sprite s_avatarSrajan;
        private static Sprite s_iconSwords;
        private static Sprite s_iconCardsArcade;
        private static Sprite s_iconFriendsArcade;
        private static Sprite s_iconLockArcade;
        private static Sprite s_iconGiftBox;
        private static Sprite s_iconCheckGreen;
        private static Sprite s_iconPlusGreen;
        private static Sprite s_iconBadgeLv12;
        private static Sprite s_iconTrophyGold;
        private static Sprite s_iconQuestsBoard;
        private static Sprite s_iconPlayArrow;
        private static Sprite s_iconBell;
        private static Sprite s_iconSettings;
        private static Sprite s_iconShop;

        [MenuItem("FLIPORA/Setup/Build Home Screen & Capture")]
        public static void BuildAndCapture()
        {
            EnsureTmpResources();
            LoadLuxurySprites();
            BuildHomeScreen();
            CaptureHomeView();
        }

        public static void EnsureTmpResources()
        {
            s_defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (s_defaultFont == null)
            {
                s_defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
            if (s_defaultFont != null)
            {
                TMP_Settings.defaultFontAsset = s_defaultFont;
            }
        }

        private static Sprite LoadSpriteAtFullPath(string assetPath, Vector4? sliceBorder = null)
        {
            if (!File.Exists(assetPath)) return null;
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp != null && !sliceBorder.HasValue) return sp;

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (sliceBorder.HasValue && importer.spriteBorder != sliceBorder.Value) { importer.spriteBorder = sliceBorder.Value; dirty = true; }

                if (dirty || sp == null)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite LoadSpriteSafe(string fileName, Vector4? sliceBorder = null)
        {
            return LoadSpriteAtFullPath($"{SpriteDir}/{fileName}", sliceBorder);
        }

        public static void LoadLuxurySprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            s_bgHeroStage16x9 = LoadSpriteAtFullPath($"{GameUiDir}/Hero_Stage_Champion_16x9.png");
            s_bgArcadeRoyal = LoadSpriteSafe("Bg_Arcade_RoyalBlue.png");
            s_pillHeaderDark = LoadSpriteSafe("Pill_Header_Dark.png", new Vector4(40f, 24f, 40f, 24f));
            s_cardCyan = LoadSpriteSafe("Card_Bevel_Cyan.png", new Vector4(42f, 42f, 42f, 42f));
            s_cardGreen = LoadSpriteSafe("Card_Bevel_Green.png", new Vector4(42f, 42f, 42f, 42f));
            s_cardPurple = LoadSpriteSafe("Card_Bevel_Purple.png", new Vector4(42f, 42f, 42f, 42f));
            s_cardSlate = LoadSpriteSafe("Card_Bevel_Slate.png", new Vector4(42f, 42f, 42f, 42f));
            s_btnEmeraldGold = LoadSpriteSafe("Btn_Arcade_EmeraldGold.png", new Vector4(72f, 36f, 72f, 36f));
            s_circleSprite = LoadSpriteSafe("Sprite_Circle.png");
            s_capsuleSprite = LoadSpriteSafe("Sprite_Capsule.png");
            s_coinSprite = LoadSpriteSafe("Sprite_Coin.png");
            s_gemSprite = LoadSpriteSafe("Sprite_Gem.png");

            s_avatarSrajan = LoadSpriteSafe("Avatar_Srajan.png");
            s_iconSwords = LoadSpriteSafe("Icon_Swords_1v1.png");
            s_iconCardsArcade = LoadSpriteSafe("Icon_Cards_Arcade.png");
            s_iconFriendsArcade = LoadSpriteSafe("Icon_Friends_Arcade.png");
            s_iconLockArcade = LoadSpriteSafe("Icon_Lock_Arcade.png");
            s_iconGiftBox = LoadSpriteSafe("Icon_Gift_Box.png");
            s_iconCheckGreen = LoadSpriteSafe("Icon_Check_Green.png");
            s_iconPlusGreen = LoadSpriteSafe("Icon_Plus_Green.png");
            s_iconBadgeLv12 = LoadSpriteSafe("Icon_Badge_Lv12.png");
            s_iconTrophyGold = LoadSpriteSafe("Icon_Trophy_Gold.png");
            s_iconQuestsBoard = LoadSpriteSafe("Icon_Quests_Board.png");
            s_iconPlayArrow = LoadSpriteSafe("Icon_PlayArrow.png");
            s_iconBell = LoadSpriteSafe("Icon_Bell.png");
            s_iconSettings = LoadSpriteSafe("Icon_Settings.png");
            s_iconShop = LoadSpriteSafe("Icon_Shop.png");
        }

        private static TextMeshProUGUI CreateArcadeText(GameObject go, float fontSize, FontStyles style, Color color, TextAlignmentOptions align, bool outline = true)
        {
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (s_defaultFont != null) tmp.font = s_defaultFont;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            if (outline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(6, 16, 44, 240);
            }
            return tmp;
        }

        [MenuItem("FLIPORA/Setup/Build Home Screen")]
        public static void BuildHomeScreen()
        {
            EnsureTmpResources();
            LoadLuxurySprites();
            SceneSetupUtility.ConfigureUIScene(SceneNames.MainMenu);

            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            if (canvasGO == null)
            {
                Debug.LogError("[HomeScreenBuilder] [UI_Canvas] missing in 02_MainMenu.unity!");
                return;
            }

            // Remove legacy SceneSetupUtility solid navy Background so Hero_Stage_Champion_16x9 is never covered!
            Transform legacyBg = canvasGO.transform.Find("Background");
            if (legacyBg != null) GameObject.DestroyImmediate(legacyBg.gameObject);

            // Full-bleed 16:9 Hero Stage Champion backdrop outside SafeArea (zero black letterboxing!)
            Transform oldGlobalBg = canvasGO.transform.Find("Global_Arcade_BG");
            if (oldGlobalBg != null) GameObject.DestroyImmediate(oldGlobalBg.gameObject);
            GameObject globalBg = new GameObject("Global_Arcade_BG", typeof(RectTransform), typeof(Image));
            globalBg.layer = 5;
            globalBg.transform.SetParent(canvasGO.transform, false);
            globalBg.transform.SetAsFirstSibling();
            RectTransform gBgRt = globalBg.GetComponent<RectTransform>();
            gBgRt.anchorMin = Vector2.zero;
            gBgRt.anchorMax = Vector2.one;
            gBgRt.offsetMin = Vector2.zero;
            gBgRt.offsetMax = Vector2.zero;
            Image gBgImg = globalBg.GetComponent<Image>();
            Sprite heroStageSprite = s_bgHeroStage16x9
                ?? Resources.Load<Sprite>("UI/GameUI/Hero_Stage_Champion_16x9")
                ?? s_bgArcadeRoyal
                ?? FliporaPremiumSkin.GetPageBackdropSprite();
            gBgImg.sprite = heroStageSprite;
            gBgImg.type = Image.Type.Simple;
            gBgImg.preserveAspect = false;
            gBgImg.color = Color.white;
            gBgImg.raycastTarget = false;

            Transform safeArea = canvasGO.transform.Find("SafeAreaContainer");
            Transform screenRoot = safeArea != null ? safeArea.Find("ScreenRoot") : null;
            if (screenRoot == null)
            {
                Debug.LogError("[HomeScreenBuilder] SafeAreaContainer/ScreenRoot missing in [UI_Canvas]!");
                return;
            }

            Transform existingScreen = screenRoot.Find("Screen_Home");
            if (existingScreen != null)
            {
                GameObject.DestroyImmediate(existingScreen.gameObject);
            }

            GameObject homeGO = new GameObject("Screen_Home", typeof(RectTransform), typeof(CanvasGroup));
            homeGO.layer = 5;
            homeGO.transform.SetParent(screenRoot, false);
            RectTransform homeRect = homeGO.GetComponent<RectTransform>();
            homeRect.anchorMin = Vector2.zero;
            homeRect.anchorMax = Vector2.one;
            homeRect.offsetMin = Vector2.zero;
            homeRect.offsetMax = Vector2.zero;

            HomeScreenView homeView = homeGO.AddComponent<HomeScreenView>();

            // 1. Sleek Top HUD (Left Avatar + LV Crest + XP bar; Right Coins + Gems + Bell + Gear)
            PlayerProfileHeaderView headerView = BuildTopHeader(homeGO.transform);

            // 2. Left Vertical Live-Ops Rail (Streak 5/7, Quests 3/3, Tourney, Friends, Shop 5X — NO bottom dock!)
            BuildLeftLiveOpsRail(
                homeGO.transform,
                out DailyRewardBannerView dailyView,
                out Button tourneyBtn,
                out Button questsBtn,
                out TextMeshProUGUI questsBadgeTxt,
                out BottomNavDockView railTabRouter);

            // 3. Lower-Right Compact 2x2 Mode Capsules + Rounded Emerald QUICK MATCH CTA
            BuildRightModeActionCluster(
                homeGO.transform,
                out Button quickMatchBtn,
                out GameModeCardView duelCard,
                out GameModeCardView classicCard,
                out GameModeCardView privateCard,
                out GameModeCardView teamCard);

            // Wire HomeScreenView serialized references
            SerializedObject soHome = new SerializedObject(homeView);
            soHome.FindProperty("_screenId").stringValue = "Screen_Home";
            soHome.FindProperty("_headerView").objectReferenceValue = headerView;
            soHome.FindProperty("_quickMatchButton").objectReferenceValue = quickMatchBtn;
            soHome.FindProperty("_weeklyTournamentButton").objectReferenceValue = tourneyBtn;
            soHome.FindProperty("_dailyQuestsButton").objectReferenceValue = questsBtn;
            soHome.FindProperty("_dailyQuestsBadgeText").objectReferenceValue = questsBadgeTxt;
            soHome.FindProperty("_dailyRewardBanner").objectReferenceValue = dailyView;
            soHome.FindProperty("_bottomNavDock").objectReferenceValue = railTabRouter;

            SerializedProperty cardsProp = soHome.FindProperty("_gameModeCards");
            cardsProp.ClearArray();
            GameModeCardView[] allCards = { duelCard, classicCard, privateCard, teamCard };
            for (int i = 0; i < allCards.Length; i++)
            {
                cardsProp.InsertArrayElementAtIndex(i);
                cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = allCards[i];
            }

            soHome.FindProperty("_bgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/BGM_CasinoLounge.wav");
            soHome.FindProperty("_buttonClickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_ButtonClick.wav");
            soHome.ApplyModifiedProperties();

            ScreenManager screenMgr = canvasGO.GetComponent<ScreenManager>();
            if (screenMgr != null)
            {
                SerializedObject soMgr = new SerializedObject(screenMgr);
                SerializedProperty screensProp = soMgr.FindProperty("_initialScreens");
                screensProp.ClearArray();
                screensProp.InsertArrayElementAtIndex(0);
                screensProp.GetArrayElementAtIndex(0).objectReferenceValue = homeView;
                soMgr.ApplyModifiedProperties();
            }

            GameObject audioMgrGO = GameObject.Find("[Audio_Manager]");
            if (audioMgrGO == null) audioMgrGO = new GameObject("[Audio_Manager]");
            if (audioMgrGO.GetComponent<Flipora.Audio.AudioManager>() == null) audioMgrGO.AddComponent<Flipora.Audio.AudioManager>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HomeScreenBuilder] 16:9 Landscape AAA Hero Home Screen built & saved in 02_MainMenu.unity!");
        }

        private static PlayerProfileHeaderView BuildTopHeader(Transform parent)
        {
            GameObject headerGO = new GameObject("TopBar_HUD", typeof(RectTransform));
            headerGO.layer = 5;
            headerGO.transform.SetParent(parent, false);
            RectTransform rt = headerGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -14f);
            rt.sizeDelta = new Vector2(0f, 118f);

            PlayerProfileHeaderView headerView = headerGO.AddComponent<PlayerProfileHeaderView>();

            // Left Sapphire-Gold Profile Capsule
            GameObject profileCard = new GameObject("Profile_Capsule", typeof(RectTransform), typeof(Image), typeof(Button));
            profileCard.layer = 5;
            profileCard.transform.SetParent(headerGO.transform, false);
            RectTransform pcRt = profileCard.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0f, 1f);
            pcRt.anchorMax = new Vector2(0f, 1f);
            pcRt.pivot = new Vector2(0f, 1f);
            pcRt.anchoredPosition = new Vector2(36f, -4f);
            pcRt.sizeDelta = new Vector2(530f, 108f);
            Image pcBg = profileCard.GetComponent<Image>();
            pcBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            pcBg.type = Image.Type.Sliced;
            Button avatarBtn = profileCard.GetComponent<Button>();

            // Masked Circular Portrait inside Left of Profile Capsule
            Image portraitRing = FliporaLandscapeKit.CreateCircularPortrait(
                profileCard.transform, "Avatar_Circle", s_avatarSrajan, 90f);
            RectTransform ringRt = portraitRing.GetComponent<RectTransform>();
            ringRt.anchorMin = ringRt.anchorMax = new Vector2(0f, 0.5f);
            ringRt.pivot = new Vector2(0.5f, 0.5f);
            ringRt.anchoredPosition = new Vector2(54f, 0f);
            Image avImg = portraitRing.transform.Find("Mask/Portrait")?.GetComponent<Image>() ?? portraitRing;

            // Level Crest Shield (Deep sapphire + gold border for high contrast)
            GameObject lvShield = new GameObject("Lv_Shield", typeof(RectTransform), typeof(Image));
            lvShield.layer = 5;
            lvShield.transform.SetParent(profileCard.transform, false);
            RectTransform lvRt = lvShield.GetComponent<RectTransform>();
            lvRt.anchorMin = lvRt.anchorMax = new Vector2(0f, 0.5f);
            lvRt.pivot = new Vector2(0.5f, 0.5f);
            lvRt.anchoredPosition = new Vector2(142f, 2f);
            lvRt.sizeDelta = new Vector2(72f, 72f);
            Image lvImg = lvShield.GetComponent<Image>();
            lvImg.sprite = FliporaPremiumSkin.GetLevelShieldSprite() ?? s_iconBadgeLv12;
            lvImg.preserveAspect = true;
            lvImg.raycastTarget = false;

            GameObject lvTxtGO = new GameObject("Txt_Level", typeof(RectTransform));
            lvTxtGO.layer = 5;
            lvTxtGO.transform.SetParent(lvShield.transform, false);
            RectTransform lvtRt = lvTxtGO.GetComponent<RectTransform>();
            lvtRt.anchorMin = Vector2.zero; lvtRt.anchorMax = Vector2.one;
            lvtRt.offsetMin = new Vector2(6f, 6f); lvtRt.offsetMax = new Vector2(-6f, -6f);
            TextMeshProUGUI lvTxt = CreateArcadeText(lvTxtGO, 19f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            lvTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lvTxt.enableAutoSizing = true;
            lvTxt.fontSizeMin = 12f;
            lvTxt.fontSizeMax = 21f;
            lvTxt.lineSpacing = -14f;
            lvTxt.outlineWidth = 0.28f;
            lvTxt.outlineColor = new Color32(4, 12, 34, 255);
            lvTxt.text = "<size=58%><color=#FFD866>LV</color></size>\n<b>1</b>";

            // Username default placeholder
            GameObject nameGO = new GameObject("Txt_Username", typeof(RectTransform));
            nameGO.layer = 5;
            nameGO.transform.SetParent(profileCard.transform, false);
            RectTransform nameRt = nameGO.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0.5f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.offsetMin = new Vector2(188f, 4f);
            nameRt.offsetMax = new Vector2(-20f, -10f);
            TextMeshProUGUI nameTxt = CreateArcadeText(nameGO, 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            nameTxt.text = "Player";

            // Cyan XP Progress Bar (RectMask2D + 9-sliced capsule pill so left/right edges never pinch into a needle)
            GameObject xpBg = new GameObject("XP_Bar_BG", typeof(RectTransform), typeof(Image));
            xpBg.layer = 5;
            xpBg.transform.SetParent(profileCard.transform, false);
            RectTransform xpRt = xpBg.GetComponent<RectTransform>();
            xpRt.anchorMin = new Vector2(0f, 0f);
            xpRt.anchorMax = new Vector2(1f, 0f);
            xpRt.pivot = new Vector2(0.5f, 0f);
            xpRt.offsetMin = new Vector2(186f, 16f);
            xpRt.offsetMax = new Vector2(-22f, 46f);
            Image xpBgImg = xpBg.GetComponent<Image>();
            xpBgImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
            xpBgImg.type = Image.Type.Sliced;
            xpBgImg.raycastTarget = false;

            GameObject xpClipGO = new GameObject("XP_Clip", typeof(RectTransform), typeof(RectMask2D));
            xpClipGO.layer = 5;
            xpClipGO.transform.SetParent(xpBg.transform, false);
            RectTransform xpcRt = xpClipGO.GetComponent<RectTransform>();
            xpcRt.anchorMin = Vector2.zero; xpcRt.anchorMax = Vector2.one;
            xpcRt.offsetMin = new Vector2(4f, 4f); xpcRt.offsetMax = new Vector2(-4f, -4f);

            GameObject xpFillGO = new GameObject("XP_Bar_Fill", typeof(RectTransform), typeof(Image));
            xpFillGO.layer = 5;
            xpFillGO.transform.SetParent(xpClipGO.transform, false);
            RectTransform xpfRt = xpFillGO.GetComponent<RectTransform>();
            xpfRt.anchorMin = Vector2.zero; xpfRt.anchorMax = new Vector2(0.525f, 1f);
            xpfRt.offsetMin = Vector2.zero; xpfRt.offsetMax = Vector2.zero;
            Image xpFill = xpFillGO.GetComponent<Image>();
            xpFill.sprite = FliporaPremiumSkin.GetProgressPillSprite();
            xpFill.type = Image.Type.Sliced;
            xpFill.color = new Color(0.08f, 0.80f, 1f, 1f);
            xpFill.raycastTarget = false;

            GameObject xpTxtGO = new GameObject("Txt_XP", typeof(RectTransform));
            xpTxtGO.layer = 5;
            xpTxtGO.transform.SetParent(xpBg.transform, false);
            RectTransform xptRt = xpTxtGO.GetComponent<RectTransform>();
            xptRt.anchorMin = Vector2.zero; xptRt.anchorMax = Vector2.one;
            xptRt.offsetMin = new Vector2(10f, 0f); xptRt.offsetMax = new Vector2(-10f, 0f);
            TextMeshProUGUI xpTxt = CreateArcadeText(xpTxtGO, 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            xpTxt.outlineWidth = 0.28f;
            xpTxt.outlineColor = new Color32(4, 10, 28, 255);
            xpTxt.text = "0 / 2,000 XP";

            // Right Cluster: Single Horizontal Row (Coins +, Gems +, Round Bell, Round Settings)
            Button settingsBtn = CreateRoundHeaderUtility(headerGO.transform, "Btn_Settings", new Vector2(-68f, -46f), s_iconSettings, out _);
            Button bellBtn = CreateRoundHeaderUtility(headerGO.transform, "Btn_Notification", new Vector2(-148f, -46f), s_iconBell, out GameObject notifBadge);

            CurrencyPillView gemsPill = CreateHorizontalCurrencyPill(headerGO.transform, "Gems_Pill", new Vector2(-196f, -18f), 192f, s_gemSprite, "25");
            CurrencyPillView coinsPill = CreateHorizontalCurrencyPill(headerGO.transform, "Coins_Pill", new Vector2(-404f, -18f), 252f, s_coinSprite, "5,000");

            SerializedObject soHeader = new SerializedObject(headerView);
            soHeader.FindProperty("_avatarImage").objectReferenceValue = avImg;
            soHeader.FindProperty("_avatarButton").objectReferenceValue = avatarBtn;
            soHeader.FindProperty("_usernameText").objectReferenceValue = nameTxt;
            soHeader.FindProperty("_levelText").objectReferenceValue = lvTxt;
            soHeader.FindProperty("_xpProgressBarFill").objectReferenceValue = xpFill;
            soHeader.FindProperty("_xpText").objectReferenceValue = xpTxt;
            soHeader.FindProperty("_goldPill").objectReferenceValue = coinsPill;
            soHeader.FindProperty("_gemsPill").objectReferenceValue = gemsPill;
            soHeader.FindProperty("_notificationButton").objectReferenceValue = bellBtn;
            soHeader.FindProperty("_notificationBadge").objectReferenceValue = notifBadge;
            soHeader.FindProperty("_settingsButton").objectReferenceValue = settingsBtn;
            soHeader.ApplyModifiedProperties();

            return headerView;
        }

        private static Button CreateRoundHeaderUtility(Transform parent, string name, Vector2 pos, Sprite icon, out GameObject redBadge)
        {
            Button btn = FliporaLandscapeKit.CreateRoundIconButton(parent, name, pos, 66f, icon, null, isLeftAnchor: false);

            redBadge = null;
            if (name == "Btn_Notification")
            {
                redBadge = new GameObject("Notif_Badge", typeof(RectTransform), typeof(Image));
                redBadge.layer = 5;
                redBadge.transform.SetParent(btn.transform, false);
                RectTransform brt = redBadge.GetComponent<RectTransform>();
                brt.anchorMin = brt.anchorMax = new Vector2(1f, 1f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = new Vector2(-6f, -6f);
                brt.sizeDelta = new Vector2(26f, 26f);
                Image bImg = redBadge.GetComponent<Image>();
                if (s_circleSprite != null) bImg.sprite = s_circleSprite;
                bImg.color = new Color(0.95f, 0.22f, 0.24f, 1f);
                bImg.raycastTarget = false;

                GameObject bt = new GameObject("Txt", typeof(RectTransform));
                bt.layer = 5;
                bt.transform.SetParent(redBadge.transform, false);
                RectTransform btrt = bt.GetComponent<RectTransform>();
                btrt.anchorMin = Vector2.zero; btrt.anchorMax = Vector2.one;
                btrt.offsetMin = Vector2.zero; btrt.offsetMax = Vector2.zero;
                TextMeshProUGUI numTxt = CreateArcadeText(bt, 15f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, false);
                numTxt.text = "3";
            }

            return btn;
        }

        private static CurrencyPillView CreateHorizontalCurrencyPill(Transform parent, string name, Vector2 rightTopPos, float width, Sprite icon, string val)
        {
            GameObject pill = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CurrencyPillView));
            pill.layer = 5;
            pill.transform.SetParent(parent, false);
            RectTransform rt = pill.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = rightTopPos;
            rt.sizeDelta = new Vector2(width, 56f);
            Image bg = pill.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            bg.type = Image.Type.Sliced;

            GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            ic.layer = 5;
            ic.transform.SetParent(pill.transform, false);
            RectTransform icRt = ic.GetComponent<RectTransform>();
            icRt.anchorMin = icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(26f, 0f);
            icRt.sizeDelta = new Vector2(36f, 36f);
            Image icImg = ic.GetComponent<Image>();
            if (icon != null) { icImg.sprite = icon; icImg.preserveAspect = true; }
            icImg.raycastTarget = false;

            GameObject txtGO = new GameObject("Txt_Amount", typeof(RectTransform));
            txtGO.layer = 5;
            txtGO.transform.SetParent(pill.transform, false);
            RectTransform tRt = txtGO.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(46f, 2f); tRt.offsetMax = new Vector2(-46f, -2f);
            TextMeshProUGUI amtTxt = CreateArcadeText(txtGO, 23f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            amtTxt.enableAutoSizing = true;
            amtTxt.fontSizeMin = 15f;
            amtTxt.fontSizeMax = 24f;
            amtTxt.text = val;

            GameObject plusBtnGO = new GameObject("Btn_Add", typeof(RectTransform), typeof(Image), typeof(Button));
            plusBtnGO.layer = 5;
            plusBtnGO.transform.SetParent(pill.transform, false);
            RectTransform pRt = plusBtnGO.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0.5f);
            pRt.anchoredPosition = new Vector2(-24f, 0f);
            pRt.sizeDelta = new Vector2(36f, 36f);
            Image pImg = plusBtnGO.GetComponent<Image>();
            pImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
            pImg.type = Image.Type.Sliced;
            Button buyBtn = plusBtnGO.GetComponent<Button>();

            GameObject plTxtGO = new GameObject("Txt_Plus", typeof(RectTransform));
            plTxtGO.layer = 5;
            plTxtGO.transform.SetParent(plusBtnGO.transform, false);
            RectTransform pltRt = plTxtGO.GetComponent<RectTransform>();
            pltRt.anchorMin = Vector2.zero; pltRt.anchorMax = Vector2.one;
            pltRt.offsetMin = Vector2.zero; pltRt.offsetMax = Vector2.zero;
            TextMeshProUGUI plusTxt = CreateArcadeText(plTxtGO, 24f, FontStyles.Bold, new Color(0.14f, 0.08f, 0.01f), TextAlignmentOptions.Center, outline: false);
            plusTxt.text = "+";

            CurrencyPillView pillComp = pill.GetComponent<CurrencyPillView>();
            SerializedObject soPill = new SerializedObject(pillComp);
            soPill.FindProperty("_amountText").objectReferenceValue = amtTxt;
            soPill.FindProperty("_currencyIcon").objectReferenceValue = icImg;
            soPill.FindProperty("_buyButton").objectReferenceValue = buyBtn;
            soPill.ApplyModifiedProperties();
            return pillComp;
        }

        private static void BuildLeftLiveOpsRail(
            Transform parent,
            out DailyRewardBannerView dailyBannerView,
            out Button tourneyBtn,
            out Button questsBtn,
            out TextMeshProUGUI questsBadgeTxt,
            out BottomNavDockView railRouter)
        {
            GameObject rail = new GameObject("Left_LiveOps_Rail", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(BottomNavDockView));
            rail.layer = 5;
            rail.transform.SetParent(parent, false);
            RectTransform rRt = rail.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0.5f);
            rRt.anchorMax = new Vector2(0f, 0.5f);
            rRt.pivot = new Vector2(0f, 0.5f);
            rRt.anchoredPosition = new Vector2(34f, -44f);
            rRt.sizeDelta = new Vector2(248f, 690f);

            VerticalLayoutGroup vlg = rail.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // 1. STREAK 5/7 Pill (wired as DailyRewardBannerView compact rail card)
            GameObject streakGO = new GameObject("Btn_DailyStreak", typeof(RectTransform), typeof(Image), typeof(Button), typeof(DailyRewardBannerView));
            streakGO.layer = 5;
            streakGO.transform.SetParent(rail.transform, false);
            streakGO.GetComponent<RectTransform>().sizeDelta = new Vector2(236f, 88f);
            Image stBg = streakGO.GetComponent<Image>();
            stBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            stBg.type = Image.Type.Sliced;

            AddRailIcon(streakGO.transform, s_iconGiftBox, new Vector2(44f, 0f), new Vector2(68f, 68f));

            GameObject chkGO = new GameObject("Streak_Check_Badge", typeof(RectTransform), typeof(Image));
            chkGO.layer = 5;
            chkGO.transform.SetParent(streakGO.transform, false);
            RectTransform cRt = chkGO.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0f, 1f);
            cRt.anchoredPosition = new Vector2(72f, -16f);
            cRt.sizeDelta = new Vector2(28f, 28f);
            Image cImg = chkGO.GetComponent<Image>();
            if (s_iconCheckGreen != null) { cImg.sprite = s_iconCheckGreen; cImg.preserveAspect = true; }
            cImg.raycastTarget = false;

            GameObject stTxtGO = new GameObject("Txt_Streak", typeof(RectTransform));
            stTxtGO.layer = 5;
            stTxtGO.transform.SetParent(streakGO.transform, false);
            RectTransform stRt = stTxtGO.GetComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero; stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(88f, 6f); stRt.offsetMax = new Vector2(-12f, -6f);
            TextMeshProUGUI streakTxt = CreateArcadeText(stTxtGO, 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            streakTxt.lineSpacing = -6f;
            streakTxt.text = "STREAK\n<color=#FFE048>5/7</color>";

            dailyBannerView = streakGO.GetComponent<DailyRewardBannerView>();
            SerializedObject soDaily = new SerializedObject(dailyBannerView);
            soDaily.FindProperty("_streakText").objectReferenceValue = streakTxt;
            soDaily.FindProperty("_claimButton").objectReferenceValue = streakGO.GetComponent<Button>();
            soDaily.ApplyModifiedProperties();

            // 2. QUESTS 3/3 Pill
            GameObject questsGO = new GameObject("Btn_DailyQuests", typeof(RectTransform), typeof(Image), typeof(Button));
            questsGO.layer = 5;
            questsGO.transform.SetParent(rail.transform, false);
            questsGO.GetComponent<RectTransform>().sizeDelta = new Vector2(236f, 88f);
            Image qBg = questsGO.GetComponent<Image>();
            qBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            qBg.type = Image.Type.Sliced;
            questsBtn = questsGO.GetComponent<Button>();

            AddRailIcon(questsGO.transform, s_iconQuestsBoard, new Vector2(44f, 0f), new Vector2(66f, 66f));

            GameObject qTitleGO = new GameObject("Txt_Title", typeof(RectTransform));
            qTitleGO.layer = 5;
            qTitleGO.transform.SetParent(questsGO.transform, false);
            RectTransform qtRt = qTitleGO.GetComponent<RectTransform>();
            qtRt.anchorMin = new Vector2(0f, 0.5f); qtRt.anchorMax = new Vector2(1f, 1f);
            qtRt.offsetMin = new Vector2(88f, 0f); qtRt.offsetMax = new Vector2(-10f, -10f);
            TextMeshProUGUI qTitleTxt = CreateArcadeText(qTitleGO, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.BottomLeft);
            qTitleTxt.text = "QUESTS";

            GameObject qSubGO = new GameObject("Txt_Count", typeof(RectTransform));
            qSubGO.layer = 5;
            qSubGO.transform.SetParent(questsGO.transform, false);
            RectTransform qsRt = qSubGO.GetComponent<RectTransform>();
            qsRt.anchorMin = new Vector2(0f, 0f); qsRt.anchorMax = new Vector2(1f, 0.5f);
            qsRt.offsetMin = new Vector2(88f, 8f); qsRt.offsetMax = new Vector2(-12f, 0f);
            questsBadgeTxt = CreateArcadeText(qSubGO, 19f, FontStyles.Bold, FliporaLandscapeKit.GoldAccent, TextAlignmentOptions.TopLeft);
            questsBadgeTxt.enableAutoSizing = true;
            questsBadgeTxt.fontSizeMin = 13f;
            questsBadgeTxt.fontSizeMax = 19f;
            questsBadgeTxt.text = "2/3";

            // 3. TOURNEY Circular Medallion
            tourneyBtn = CreateLeftCircularMedallion(rail.transform, "Btn_WeeklyTournament", "TOURNEY", s_iconTrophyGold, out _, ribbonText: null);

            // 4. FRIENDS Circular Medallion
            Button friendsBtn = CreateLeftCircularMedallion(rail.transform, "Btn_Friends", "FRIENDS", s_iconFriendsArcade, out GameObject friendsBadge, ribbonText: null, showRedDot: true);

            // 5. SHOP 5X Circular Medallion
            Button shopBtn = CreateLeftCircularMedallion(rail.transform, "Btn_Shop", "SHOP", s_iconGiftBox != null ? s_iconGiftBox : s_iconShop, out _, ribbonText: "5X");

            // Bind logical BottomNavDockView component on the Left Rail (no bottom bar rendered on Home!)
            railRouter = rail.GetComponent<BottomNavDockView>();
            SerializedObject soDock = new SerializedObject(railRouter);
            soDock.FindProperty("_friendsTabBtn").objectReferenceValue = friendsBtn;
            soDock.FindProperty("_rewardsTabBtn").objectReferenceValue = questsBtn;
            soDock.FindProperty("_shopTabBtn").objectReferenceValue = shopBtn;
            soDock.FindProperty("_friendsBadge").objectReferenceValue = friendsBadge;
            soDock.ApplyModifiedProperties();
        }

        private static void AddRailIcon(Transform parent, Sprite sprite, Vector2 leftCenterPos, Vector2 size)
        {
            if (sprite == null) return;
            GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            ic.layer = 5;
            ic.transform.SetParent(parent, false);
            RectTransform rt = ic.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = leftCenterPos;
            rt.sizeDelta = size;
            Image img = ic.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static Button CreateLeftCircularMedallion(
            Transform parent, string name, string label, Sprite icon,
            out GameObject badgeObj, string ribbonText, bool showRedDot = false)
        {
            GameObject wrap = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            wrap.layer = 5;
            wrap.transform.SetParent(parent, false);
            wrap.GetComponent<RectTransform>().sizeDelta = new Vector2(124f, 134f);

            // Invisible hit-target graphic so clicking anywhere on medallion + label works
            Image hitImg = wrap.GetComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.001f);

            GameObject ring = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            ring.layer = 5;
            ring.transform.SetParent(wrap.transform, false);
            RectTransform rRt = ring.GetComponent<RectTransform>();
            rRt.anchorMin = rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 1f);
            rRt.anchoredPosition = new Vector2(0f, -2f);
            rRt.sizeDelta = new Vector2(94f, 94f);
            Image rImg = ring.GetComponent<Image>();
            rImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Avatar_Gold_Ring") ?? s_circleSprite;
            rImg.color = Color.white;
            rImg.raycastTarget = false;

            GameObject innerBg = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            innerBg.layer = 5;
            innerBg.transform.SetParent(ring.transform, false);
            RectTransform inRt = innerBg.GetComponent<RectTransform>();
            inRt.anchorMin = Vector2.zero; inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(6f, 6f); inRt.offsetMax = new Vector2(-6f, -6f);
            Image inImg = innerBg.GetComponent<Image>();
            if (s_circleSprite != null) inImg.sprite = s_circleSprite;
            inImg.color = new Color(0.05f, 0.16f, 0.42f, 0.96f);
            inImg.raycastTarget = false;

            if (icon != null)
            {
                GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                ic.layer = 5;
                ic.transform.SetParent(ring.transform, false);
                RectTransform iRt = ic.GetComponent<RectTransform>();
                iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
                iRt.sizeDelta = new Vector2(64f, 64f);
                Image iImg = ic.GetComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            badgeObj = null;
            if (showRedDot)
            {
                badgeObj = new GameObject("Badge_Pip", typeof(RectTransform), typeof(Image));
                badgeObj.layer = 5;
                badgeObj.transform.SetParent(ring.transform, false);
                RectTransform bRt = badgeObj.GetComponent<RectTransform>();
                bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 1f);
                bRt.anchoredPosition = new Vector2(-10f, -10f);
                bRt.sizeDelta = new Vector2(24f, 24f);
                Image bImg = badgeObj.GetComponent<Image>();
                if (s_circleSprite != null) bImg.sprite = s_circleSprite;
                bImg.color = new Color(0.95f, 0.22f, 0.24f, 1f);
                bImg.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(ribbonText))
            {
                GameObject pill = new GameObject($"Badge_{ribbonText}", typeof(RectTransform), typeof(Image), typeof(Outline));
                pill.layer = 5;
                pill.transform.SetParent(ring.transform, false);
                RectTransform prt = pill.GetComponent<RectTransform>();
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 1f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = new Vector2(-10f, -8f);
                prt.sizeDelta = new Vector2(46f, 24f);
                Image pImg = pill.GetComponent<Image>();
                pImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Red);
                pImg.type = Image.Type.Sliced;
                pImg.color = Color.white;
                pImg.raycastTarget = false;
                Outline pOut = pill.GetComponent<Outline>();
                pOut.effectColor = new Color(0.98f, 0.82f, 0.28f, 1f);
                pOut.effectDistance = new Vector2(1.5f, -1.5f);

                GameObject pt = new GameObject("Txt", typeof(RectTransform));
                pt.layer = 5;
                pt.transform.SetParent(pill.transform, false);
                RectTransform ptRt = pt.GetComponent<RectTransform>();
                ptRt.anchorMin = Vector2.zero; ptRt.anchorMax = Vector2.one;
                ptRt.offsetMin = new Vector2(3f, 1f); ptRt.offsetMax = new Vector2(-3f, -1f);
                TextMeshProUGUI pTxt = CreateArcadeText(pt, 14f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, outline: true);
                pTxt.text = ribbonText;
            }

            GameObject lblGO = new GameObject("Txt_Label", typeof(RectTransform));
            lblGO.layer = 5;
            lblGO.transform.SetParent(wrap.transform, false);
            RectTransform lRt = lblGO.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f); lRt.anchorMax = new Vector2(1f, 0f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = Vector2.zero;
            lRt.sizeDelta = new Vector2(0f, 34f);
            TextMeshProUGUI lblTxt = CreateArcadeText(lblGO, 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            lblTxt.text = label;

            return wrap.GetComponent<Button>();
        }

        private static void BuildRightModeActionCluster(
            Transform parent,
            out Button quickMatchBtn,
            out GameModeCardView duelCard,
            out GameModeCardView classicCard,
            out GameModeCardView privateCard,
            out GameModeCardView teamCard)
        {
            GameObject cluster = new GameObject("Right_Mode_Cluster", typeof(RectTransform), typeof(VerticalLayoutGroup));
            cluster.layer = 5;
            cluster.transform.SetParent(parent, false);
            RectTransform cRt = cluster.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0f);
            cRt.anchorMax = new Vector2(1f, 0f);
            cRt.pivot = new Vector2(1f, 0f);
            cRt.anchoredPosition = new Vector2(-38f, 32f);
            cRt.sizeDelta = new Vector2(604f, 412f);

            VerticalLayoutGroup vlg = cluster.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.LowerRight;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject topRow = CreateModeRow(cluster.transform, "ModeRow_Top", 122f);
            duelCard = CreateCompactLandscapeModeCard(
                topRow.transform, "Duel_1v1", "1v1 DUEL", "2X STAKE", "2,418 LIVE",
                FliporaPremiumSkin.CardStyle.CobaltBlue, s_iconSwords, isLightText: true);
            classicCard = CreateCompactLandscapeModeCard(
                topRow.transform, "Classic_4P", "CLASSIC 4P", "4 PLAYERS", "5,120 LIVE",
                FliporaPremiumSkin.CardStyle.Emerald, s_iconCardsArcade, isLightText: true);

            GameObject botRow = CreateModeRow(cluster.transform, "ModeRow_Bottom", 122f);
            privateCard = CreateCompactLandscapeModeCard(
                botRow.transform, "Private_Room", "PRIVATE ROOM", "2-20P CODE", "HOST / JOIN",
                FliporaPremiumSkin.CardStyle.RoyalPurple, s_iconLockArcade ?? s_iconFriendsArcade, isLightText: true);
            teamCard = CreateCompactLandscapeModeCard(
                botRow.transform, "Team_2v2", "TEAM 2v2", "CO-OP", "1,890 LIVE",
                FliporaPremiumSkin.CardStyle.ActiveGold, s_iconTrophyGold, isLightText: true);

            quickMatchBtn = BuildCompactQuickMatchCTA(cluster.transform);
        }

        private static GameObject CreateModeRow(Transform parent, string name, float height)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = 5;
            row.transform.SetParent(parent, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(604f, height);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return row;
        }

        private static GameModeCardView CreateCompactLandscapeModeCard(
            Transform parent, string modeId, string title, string sub, string pillLabel,
            FliporaPremiumSkin.CardStyle cardStyle, Sprite iconSprite, bool isLightText)
        {
            GameObject cardGO = new GameObject($"Card_{modeId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(GameModeCardView));
            cardGO.layer = 5;
            cardGO.transform.SetParent(parent, false);

            Image cardBg = cardGO.GetComponent<Image>();
            cardBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(cardStyle);
            cardBg.type = Image.Type.Sliced;

            Button playBtn = cardGO.GetComponent<Button>();
            ColorBlock cb = playBtn.colors;
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            playBtn.colors = cb;

            // Left Icon
            GameObject icGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icGO.layer = 5;
            icGO.transform.SetParent(cardGO.transform, false);
            RectTransform icRt = icGO.GetComponent<RectTransform>();
            icRt.anchorMin = icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(18f, 0f);
            icRt.sizeDelta = new Vector2(72f, 72f);
            Image icImg = icGO.GetComponent<Image>();
            if (iconSprite != null) { icImg.sprite = iconSprite; icImg.preserveAspect = true; }
            icImg.raycastTarget = false;

            Color titleColor = isLightText ? Color.white : new Color(0.12f, 0.08f, 0.02f, 1f);
            Color subColor = isLightText ? new Color(0.90f, 0.96f, 1f, 0.94f) : new Color(0.22f, 0.14f, 0.03f, 0.95f);

            // Title
            GameObject titleGO = new GameObject("Txt_Title", typeof(RectTransform));
            titleGO.layer = 5;
            titleGO.transform.SetParent(cardGO.transform, false);
            RectTransform tRt = titleGO.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.44f);
            tRt.anchorMax = new Vector2(1f, 0.92f);
            tRt.offsetMin = new Vector2(102f, 0f);
            tRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI titleTxt = CreateArcadeText(titleGO, 24f, FontStyles.Bold, titleColor, TextAlignmentOptions.BottomLeft, outline: isLightText);
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 17f;
            titleTxt.fontSizeMax = 25f;
            titleTxt.lineSpacing = -8f;
            titleTxt.text = title;

            // Subtitle
            GameObject subGO = new GameObject("Txt_Sub", typeof(RectTransform));
            subGO.layer = 5;
            subGO.transform.SetParent(cardGO.transform, false);
            RectTransform sRt = subGO.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.08f);
            sRt.anchorMax = new Vector2(1f, 0.46f);
            sRt.offsetMin = new Vector2(102f, 0f);
            sRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI subTxt = CreateArcadeText(subGO, 18f, FontStyles.Bold, subColor, TextAlignmentOptions.TopLeft, outline: isLightText);
            subTxt.enableAutoSizing = true;
            subTxt.fontSizeMin = 13f;
            subTxt.fontSizeMax = 19f;
            subTxt.text = sub;

            // Hidden compatible live-count label for SetOnlineCount calls
            GameObject hiddenLive = new GameObject("Txt_LiveHidden", typeof(RectTransform));
            hiddenLive.layer = 5;
            hiddenLive.transform.SetParent(cardGO.transform, false);
            TextMeshProUGUI liveTxt = CreateArcadeText(hiddenLive, 1f, FontStyles.Normal, Color.clear, TextAlignmentOptions.Center, false);
            liveTxt.text = pillLabel;

            GameModeCardView cardComp = cardGO.GetComponent<GameModeCardView>();
            SerializedObject soCard = new SerializedObject(cardComp);
            soCard.FindProperty("_modeId").stringValue = modeId;
            soCard.FindProperty("_titleText").objectReferenceValue = titleTxt;
            soCard.FindProperty("_subtitleText").objectReferenceValue = subTxt;
            soCard.FindProperty("_activeCountText").objectReferenceValue = liveTxt;
            soCard.FindProperty("_playButton").objectReferenceValue = playBtn;
            soCard.FindProperty("_accentStripe").objectReferenceValue = cardBg;
            soCard.ApplyModifiedProperties();

            return cardComp;
        }

        private static Button BuildCompactQuickMatchCTA(Transform parent)
        {
            GameObject cta = new GameObject("Btn_QuickMatch", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            cta.layer = 5;
            cta.transform.SetParent(parent, false);
            cta.GetComponent<RectTransform>().sizeDelta = new Vector2(604f, 126f);
            LayoutElement le = cta.GetComponent<LayoutElement>();
            le.preferredHeight = 126f;
            le.minHeight = 120f;

            Image img = cta.GetComponent<Image>();
            img.sprite = s_btnEmeraldGold != null
                ? s_btnEmeraldGold
                : FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
            img.type = Image.Type.Sliced;

            GameObject contentRow = new GameObject("CTA_Content", typeof(RectTransform));
            contentRow.layer = 5;
            contentRow.transform.SetParent(cta.transform, false);
            RectTransform crRt = contentRow.GetComponent<RectTransform>();
            crRt.anchorMin = Vector2.zero; crRt.anchorMax = Vector2.one;
            crRt.offsetMin = new Vector2(36f, 6f); crRt.offsetMax = new Vector2(-36f, -6f);

            if (s_iconPlayArrow != null)
            {
                GameObject arr = new GameObject("Icon_Play", typeof(RectTransform), typeof(Image));
                arr.layer = 5;
                arr.transform.SetParent(contentRow.transform, false);
                RectTransform aRt = arr.GetComponent<RectTransform>();
                aRt.anchorMin = aRt.anchorMax = new Vector2(0.5f, 0.5f);
                aRt.anchoredPosition = new Vector2(-162f, 0f);
                aRt.sizeDelta = new Vector2(34f, 34f);
                Image aImg = arr.GetComponent<Image>();
                aImg.sprite = s_iconPlayArrow;
                aImg.preserveAspect = true;
                aImg.raycastTarget = false;
            }

            GameObject titleGO = new GameObject("Txt_QuickMatch", typeof(RectTransform));
            titleGO.layer = 5;
            titleGO.transform.SetParent(contentRow.transform, false);
            RectTransform tRt = titleGO.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(30f, 0f); tRt.offsetMax = Vector2.zero;
            TextMeshProUGUI titleTxt = CreateArcadeText(titleGO, 44f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            titleTxt.text = "QUICK MATCH";

            return cta.GetComponent<Button>();
        }

        public static void CaptureHomeView()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam == null) return;

            int width = 1920;
            int height = 1080;
            RenderTexture rt = new RenderTexture(width, height, 24);
            RenderTexture prevRt = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D screenTex = new Texture2D(width, height, TextureFormat.RGB24, false);
            screenTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            screenTex.Apply();

            cam.targetTexture = prevRt;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            string outPath = "Assets/Art/HomeScreen_Redesigned.png";
            File.WriteAllBytes(outPath, screenTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(screenTex);

            string brainDir = @"C:\Users\Aviral Shukla\.gemini\antigravity\brain\ebe0d544-b973-4a40-9e4d-84e3cc5cfbd2";
            if (Directory.Exists(brainDir))
            {
                File.Copy(outPath, Path.Combine(brainDir, "HomeScreen_Redesigned.png"), true);
            }
            Debug.Log($"[HomeScreenBuilder] Captured 16:9 Landscape Home Screen to {outPath}");
        }
    }
}
