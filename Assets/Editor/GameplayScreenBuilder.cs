#pragma warning disable 0649, 0169
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Flipora.Gameplay;
using Flipora.UI;
using Flipora.UI.Gameplay;
using Flipora.UI.Theme;

namespace Flipora.EditorTools
{
    /// <summary>
    /// Automated builder that constructs the complete Four-Player Classic Gameplay screen
    /// in Assets/Scenes/03_Gameplay.unity, matching the approved Milestone 2 reference board.
    /// Captures a crisp 1080x1920 Game View render for verification.
    /// </summary>
    public static class GameplayScreenBuilder
    {
        private static TMP_FontAsset s_defaultFont;
        private static Sprite s_roundedBoxSprite;
        private static Sprite s_capsuleSprite;
        private static Sprite s_circleSprite;
        private static Sprite s_timerRingSprite;
        private static Sprite s_cardSprite;
        private static Sprite s_coinSprite;
        private static Sprite s_greenDotSprite;

        // Luxury Slices
        private static Sprite s_arenaBgSprite;
        private static Sprite s_tableArenaSprite;
        private static Sprite s_avatarAanya;
        private static Sprite s_avatarKiara;
        private static Sprite s_avatarMeera;
        private static Sprite s_avatarSrajan;
        private static Sprite s_crownGold;
        private static Sprite s_iconSettings;
        private static Sprite s_iconChat;
        private static Sprite s_iconPause;
        private static Sprite s_iconExit;
        private static Sprite s_cardBackFlipora;
        private static Sprite s_cardDiscardStack;
        private static Sprite s_cardRed;
        private static Sprite s_cardYellow;
        private static Sprite s_cardGreen;
        private static Sprite s_cardBlue;
        private static Sprite s_cardWild;
        private static Sprite s_btnDrawCard;
        private static Sprite s_btnUno;
        private static Sprite s_btnPlayCard;
        private static Sprite s_btnArcadeBlue;
        private static Sprite s_btnArcadeGold;
        private static Sprite s_btnArcadeEmeraldGold;
        private static Sprite s_btnArcadeRed;

        [MenuItem("FLIPORA/Build 4-Player Gameplay Screen")]
        public static void BuildAndCapture()
        {
            Debug.Log("[GameplayScreenBuilder] Starting automated 4-Player Gameplay screen build...");
            BuildGameplayScreen();
            CaptureGameplayView();
            Debug.Log("[GameplayScreenBuilder] Complete! Gameplay screen built and preview captured.");
        }

        public static void BuildGameplayScreen()
        {
            LoadAssets();
            BuildGameplayHierarchy();
        }

        private static Sprite LoadSpriteSafe(string path, Vector4? sliceBorder = null)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null && !sliceBorder.HasValue) return sp;

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (sliceBorder.HasValue && importer.spriteBorder != sliceBorder.Value) { importer.spriteBorder = sliceBorder.Value; dirty = true; }
                if (dirty || sp == null) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void LoadAssets()
        {
            GenerateNavyBackgroundTexture();
            GenerateBlackTableTexture();
            GenerateTimerRingTexture();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string timerRingPath = "Assets/Art/Sprites/Sprite_TimerRing.png";
            TextureImporter ringImporter = AssetImporter.GetAtPath(timerRingPath) as TextureImporter;
            if (ringImporter != null && (ringImporter.textureType != TextureImporterType.Sprite || ringImporter.spriteImportMode != SpriteImportMode.Single || !ringImporter.alphaIsTransparency))
            {
                ringImporter.textureType = TextureImporterType.Sprite;
                ringImporter.spriteImportMode = SpriteImportMode.Single;
                ringImporter.filterMode = FilterMode.Bilinear;
                ringImporter.alphaIsTransparency = true;
                ringImporter.mipmapEnabled = false;
                ringImporter.SaveAndReimport();
            }

            string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
            s_defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);

            string spriteDir = "Assets/Art/Sprites";
            s_roundedBoxSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_Rounded_16.png");
            s_capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_Capsule.png");
            s_circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_Circle.png");
            s_timerRingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(timerRingPath);
            s_cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_CardFrame.png");
            s_coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_Coin.png");
            s_greenDotSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Sprite_Dot_Green.png");

            s_tableArenaSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Table_Arena_Complete.png");
            s_arenaBgSprite = LoadSpriteSafe("Assets/Resources/UI/GameUI/Hero_Stage_Champion_16x9.png")
                              ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Arena_Background_Luxury.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Oval_Rim_16x9.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Oval_Mask_16x9.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Felt_H_Emerald.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Felt_H_Crimson.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Felt_H_MonteCarlo.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Felt_H_VegasGold.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Table_Felt_H_Winter.png");
            LoadSpriteSafe("Assets/Resources/UI/GameUI/Icon_Sound_On.png");
            s_avatarAanya = LoadSpriteSafe("Assets/Resources/UI/Avatars/Avatar_Aanya.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Avatars/Avatar_Aanya.png");
            s_avatarKiara = LoadSpriteSafe("Assets/Resources/UI/Avatars/Avatar_Kiara.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Avatars/Avatar_Kiara.png");
            s_avatarMeera = LoadSpriteSafe("Assets/Resources/UI/Avatars/Avatar_Meera.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Avatars/Avatar_Meera.png");
            s_avatarSrajan = LoadSpriteSafe("Assets/Resources/UI/Avatars/Avatar_Srajan.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Avatar_Srajan.png");
            s_crownGold = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Crown_Gold.png");
            s_iconSettings = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Icon_Settings.png");
            s_iconChat = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Icon_Chat.png");
            s_iconPause = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Icon_Pause.png");
            s_iconExit = LoadSpriteSafe($"{spriteDir}/Icon_Exit.png");
            s_cardBackFlipora = LoadSpriteSafe($"{spriteDir}/Cards/Card_Back_Flipora.png");
            if (s_cardBackFlipora == null) s_cardBackFlipora = LoadSpriteSafe($"{spriteDir}/Card_Back_Flipora.png");
            s_cardRed = LoadSpriteSafe($"{spriteDir}/Cards/Card_Red.png");
            s_cardYellow = LoadSpriteSafe($"{spriteDir}/Cards/Card_Yellow.png");
            s_cardGreen = LoadSpriteSafe($"{spriteDir}/Cards/Card_Green.png");
            s_cardBlue = LoadSpriteSafe($"{spriteDir}/Cards/Card_Blue.png");
            s_cardWild = LoadSpriteSafe($"{spriteDir}/Cards/Card_Wild.png");
            s_cardDiscardStack = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Card_Discard_Stack.png");
            s_btnDrawCard = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Button_DrawCard_Ref.png");
            s_btnUno = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Button_Uno_Ref.png");
            s_btnPlayCard = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/Button_PlayCard_Ref.png");
            s_btnArcadeBlue = LoadSpriteSafe($"{spriteDir}/Btn_Arcade_Blue.png", new Vector4(48f, 28f, 48f, 28f));
            s_btnArcadeGold = LoadSpriteSafe($"{spriteDir}/Btn_Arcade_Gold.png", new Vector4(48f, 28f, 48f, 28f));
            s_btnArcadeEmeraldGold = LoadSpriteSafe($"{spriteDir}/Btn_Arcade_EmeraldGold.png", new Vector4(72f, 36f, 72f, 36f));
            s_btnArcadeRed = LoadSpriteSafe($"{spriteDir}/Btn_Arcade_Red.png", new Vector4(48f, 28f, 48f, 28f));
        }

        private static void BuildGameplayHierarchy()
        {
            // Ensure baseline UI Canvas exists first
            SceneSetupUtility.ConfigureUIScene(Flipora.Core.SceneNames.Gameplay);

            string scenePath = "Assets/Scenes/03_Gameplay.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            if (canvasGO == null)
            {
                Debug.LogError("[GameplayScreenBuilder] [UI_Canvas] not found in 03_Gameplay.unity!");
                return;
            }

            Transform safeArea = canvasGO.transform.Find("SafeAreaContainer");
            if (safeArea == null)
            {
                GameObject saGO = new GameObject("SafeAreaContainer");
                saGO.layer = 5;
                saGO.transform.SetParent(canvasGO.transform, false);
                RectTransform saRect = saGO.AddComponent<RectTransform>();
                saRect.anchorMin = Vector2.zero;
                saRect.anchorMax = Vector2.one;
                saRect.offsetMin = Vector2.zero;
                saRect.offsetMax = Vector2.zero;
                saGO.AddComponent<SafeAreaController>();
                safeArea = saGO.transform;
            }

            Transform screenRoot = safeArea.Find("ScreenRoot");
            if (screenRoot == null)
            {
                GameObject srGO = new GameObject("ScreenRoot");
                srGO.layer = 5;
                srGO.transform.SetParent(safeArea, false);
                RectTransform srRect = srGO.AddComponent<RectTransform>();
                srRect.anchorMin = Vector2.zero;
                srRect.anchorMax = Vector2.one;
                srRect.offsetMin = Vector2.zero;
                srRect.offsetMax = Vector2.zero;
                screenRoot = srGO.transform;
            }

            // Remove any old Screen_Gameplay
            Transform existingScreen = screenRoot.Find("Screen_Gameplay");
            if (existingScreen != null)
            {
                GameObject.DestroyImmediate(existingScreen.gameObject);
            }

            // Color Palette
            Color colNavy = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            Color colRoyalBlue = FliporaPalette.ColorFromHex(FliporaPalette.HexRoyalBlue);
            Color colCyan = FliporaPalette.ColorFromHex(FliporaPalette.HexCyan);
            Color colGold = FliporaPalette.ColorFromHex(FliporaPalette.HexGold);
            Color colEmerald = FliporaPalette.ColorFromHex(FliporaPalette.HexEmeraldGreen);
            Color colCardRed = FliporaPalette.ColorFromHex(FliporaPalette.HexCardRed);
            Color colCardYellow = FliporaPalette.ColorFromHex(FliporaPalette.HexCardYellow);
            Color colCardGreen = FliporaPalette.ColorFromHex(FliporaPalette.HexCardGreen);
            Color colCardBlue = FliporaPalette.ColorFromHex(FliporaPalette.HexCardBlue);
            Color colSecondaryBg = FliporaPalette.ColorFromHex(FliporaPalette.HexSecondaryBackground);
            Color colSurface = FliporaPalette.ColorFromHex(FliporaPalette.HexSurface);

            // Create Screen_Gameplay
            GameObject gameplayScreenGO = new GameObject("Screen_Gameplay");
            gameplayScreenGO.layer = 5;
            gameplayScreenGO.transform.SetParent(screenRoot, false);
            RectTransform screenRect = gameplayScreenGO.AddComponent<RectTransform>();
            screenRect.anchorMin = Vector2.zero;
            screenRect.anchorMax = Vector2.one;
            screenRect.offsetMin = Vector2.zero;
            screenRect.offsetMax = Vector2.zero;

            CanvasGroup canvasGroup = gameplayScreenGO.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;

            GameplayScreenView gameplayView = gameplayScreenGO.AddComponent<GameplayScreenView>();
            SerializedObject soView = new SerializedObject(gameplayView);
            soView.FindProperty("_screenId").stringValue = "Screen_Gameplay";

            // 1. Luxury Casino Arena Background
            GameObject bgGO = new GameObject("Background_DeepNavy");
            bgGO.layer = 5;
            bgGO.transform.SetParent(gameplayScreenGO.transform, false);
            RectTransform bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            // Default to full-screen 16:9 Arena backdrop; GameplayScreenView swaps dynamically per theme
            bgImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Arena/Arena_Bg_Emerald")
                           ?? FliporaPremiumSkin.GetPageBackdropSprite();
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;

            // 2. Top Header HUD (Top-Left Arena Pot + Coin Pill; Top-Right Chat, Sound/Pause, Settings)
            GameObject headerGO = new GameObject("Header_HUD");
            headerGO.layer = 5;
            headerGO.transform.SetParent(gameplayScreenGO.transform, false);
            RectTransform headerRect = headerGO.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -18f);
            headerRect.sizeDelta = new Vector2(0f, 92f);

            // Top-Left Pot Plaque ("MONTE CARLO • POT")
            TextMeshProUGUI txtModePill = CreateModePill(headerGO.transform, "CLASSIC 4P • POT\n<color=#FFE048>1,000</color>", colGold, colSecondaryBg);

            // Top-Left Adjacent Coins Balance Capsule
            GameObject coinsPill = new GameObject("Coins_Counter", typeof(RectTransform), typeof(Image));
            coinsPill.layer = 5;
            coinsPill.transform.SetParent(headerGO.transform, false);
            RectTransform cPillRt = coinsPill.GetComponent<RectTransform>();
            cPillRt.anchorMin = cPillRt.anchorMax = new Vector2(0f, 0.5f);
            cPillRt.pivot = new Vector2(0f, 0.5f);
            cPillRt.anchoredPosition = new Vector2(404f, 0f);
            cPillRt.sizeDelta = new Vector2(216f, 54f);
            Image cPillImg = coinsPill.GetComponent<Image>();
            cPillImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            cPillImg.type = Image.Type.Sliced;

            Sprite coinIconSp = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");
            if (coinIconSp != null)
            {
                GameObject cIco = new GameObject("Icon_Coin", typeof(RectTransform), typeof(Image));
                cIco.layer = 5; cIco.transform.SetParent(coinsPill.transform, false);
                RectTransform ciRt = cIco.GetComponent<RectTransform>();
                ciRt.anchorMin = ciRt.anchorMax = new Vector2(0f, 0.5f);
                ciRt.anchoredPosition = new Vector2(26f, 0f);
                ciRt.sizeDelta = new Vector2(34f, 34f);
                Image ciImg = cIco.GetComponent<Image>();
                ciImg.sprite = coinIconSp; ciImg.preserveAspect = true; ciImg.raycastTarget = false;
            }
            GameObject cTxtGo = new GameObject("Txt_Coins", typeof(RectTransform));
            cTxtGo.layer = 5; cTxtGo.transform.SetParent(coinsPill.transform, false);
            RectTransform ctRt = cTxtGo.GetComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero; ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(48f, 2f); ctRt.offsetMax = new Vector2(-14f, -2f);
            TextMeshProUGUI coinsTmp = CreateTextMeshPro(cTxtGo);
            coinsTmp.text = "1,24,500";
            coinsTmp.fontSize = 22f; coinsTmp.fontStyle = FontStyles.Bold;
            coinsTmp.color = Color.white; coinsTmp.alignment = TextAlignmentOptions.Center;

            // Top-Right 3 Round Utility Buttons (Chat, Sound/Pause, Settings)
            Sprite soundSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Icon_Sound_On") ?? s_iconPause;
            Button btnChat = CreateHeaderButton(headerGO.transform, "Btn_Chat", new Vector2(-218f, 0f), s_iconChat, colGold, colSecondaryBg, isRightAnchor: true);
            Button btnPause = CreateHeaderButton(headerGO.transform, "Btn_Pause", new Vector2(-134f, 0f), soundSprite, colGold, colSecondaryBg, isRightAnchor: true);
            Button btnSettings = CreateHeaderButton(headerGO.transform, "Btn_Settings", new Vector2(-50f, 0f), s_iconSettings, colGold, colSecondaryBg, isRightAnchor: true);
            Button btnExit = null;

            // 3. 16:9 Oval Brushed-Gold Casino Table Container
            GameObject tableContainer = new GameObject("Table_Container");
            tableContainer.layer = 5;
            tableContainer.transform.SetParent(gameplayScreenGO.transform, false);
            RectTransform tableRect = tableContainer.AddComponent<RectTransform>();
            tableRect.anchorMin = new Vector2(0.5f, 0.5f);
            tableRect.anchorMax = new Vector2(0.5f, 0.5f);
            tableRect.pivot = new Vector2(0.5f, 0.5f);
            tableRect.anchoredPosition = new Vector2(0f, 38f);
            tableRect.sizeDelta = new Vector2(1340f, 590f);

            // Validation anchor + fallback felt image
            GameObject arenaArtGO = new GameObject("Table_ArenaGraphic");
            arenaArtGO.layer = 5;
            arenaArtGO.transform.SetParent(tableContainer.transform, false);
            RectTransform artRect = arenaArtGO.AddComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero; artRect.anchorMax = Vector2.one;
            artRect.offsetMin = Vector2.zero; artRect.offsetMax = Vector2.zero;
            Image arenaImg = arenaArtGO.AddComponent<Image>();
            arenaImg.color = Color.clear;
            arenaImg.enabled = false;
            arenaImg.raycastTarget = false;

            // Unified 16:9 Floor Stage Composite (Gold Poker Table Overlay disabled so Arena_Bg_* floor renders directly)
            RectTransform ovalTable = FliporaLandscapeKit.CreateOvalTableComposite(
                tableContainer.transform, "Oval_Table_Composite", Flipora.Core.TableThemeType.EmeraldClassic, new Vector2(1340f, 590f), showMiniCardAccent: false);
            ovalTable.anchorMin = Vector2.zero; ovalTable.anchorMax = Vector2.one;
            ovalTable.offsetMin = Vector2.zero; ovalTable.offsetMax = Vector2.zero;
            FliporaLandscapeKit.UpdateOvalTableTheme(ovalTable, Flipora.Core.TableThemeType.EmeraldClassic, showTableOverlay: false);

            // 4. Four Player Seat HUDs arranged cleanly around the 16:9 oval arena
            PlayerSeatHUDView seatTop = CreateOpponentSeat(tableContainer.transform, "Seat_Top_Aanya", "Aanya", 0, new Vector2(0f, 296f), colGold, s_avatarAanya, s_crownGold);
            PlayerSeatHUDView seatLeft = CreateOpponentSeat(tableContainer.transform, "Seat_Left_Kiara", "Kiara", 0, new Vector2(-650f, 28f), colGold, s_avatarKiara);
            PlayerSeatHUDView seatRight = CreateOpponentSeat(tableContainer.transform, "Seat_Right_Meera", "Meera", 0, new Vector2(650f, 28f), colGold, s_avatarMeera);
            PlayerSeatHUDView seatBottom = CreateOpponentSeat(tableContainer.transform, "Seat_Bottom_Srajan", "Srajan (You)", 0, new Vector2(-760f, -380f), colGold, s_avatarSrajan, null, isHuman: true);

            // 5. Central Play Zone (3D FLIPORA Stack + Illuminated Discard + Curved Turn Arrows)
            CentralPlayZoneView playZoneView = CreateCentralPlayZone(tableContainer.transform, colCardRed, colGold, colNavy);

            // 6. Sleek Turn Indicator & Timer inside lower rim clearance
            TurnTimerView timerView = CreateTurnTimer(tableContainer.transform, new Vector2(0f, -184f), colEmerald, colNavy);

            // 7. Wide Arched Player Hand (Bottom Center)
            PlayerHandView handView = CreatePlayerHand(gameplayScreenGO.transform, new Vector2(0f, -384f), colCardRed, colCardYellow, colCardGreen, colCardBlue, colGold);

            // 8. Action Controls Dock (Lower Right Golden UNO! Orb + Draw & Play Pills)
            GameplayActionDockView actionDockView = CreateActionDock(gameplayScreenGO.transform, colEmerald, colGold, colSecondaryBg, colCyan);

            // Wire Serialized Properties
            soView.FindProperty("_settingsButton").objectReferenceValue = btnSettings;
            soView.FindProperty("_chatButton").objectReferenceValue = btnChat;
            soView.FindProperty("_pauseButton").objectReferenceValue = btnPause;
            soView.FindProperty("_exitButton").objectReferenceValue = btnExit;
            soView.FindProperty("_modePillText").objectReferenceValue = txtModePill;
            soView.FindProperty("_tableFeltImage").objectReferenceValue = arenaImg;
            soView.FindProperty("_goldBumperImage").objectReferenceValue = arenaImg;

            SerializedProperty seatsProp = soView.FindProperty("_playerSeats");
            seatsProp.ClearArray();
            seatsProp.InsertArrayElementAtIndex(0);
            seatsProp.GetArrayElementAtIndex(0).objectReferenceValue = seatTop;
            seatsProp.InsertArrayElementAtIndex(1);
            seatsProp.GetArrayElementAtIndex(1).objectReferenceValue = seatLeft;
            seatsProp.InsertArrayElementAtIndex(2);
            seatsProp.GetArrayElementAtIndex(2).objectReferenceValue = seatRight;
            seatsProp.InsertArrayElementAtIndex(3);
            seatsProp.GetArrayElementAtIndex(3).objectReferenceValue = seatBottom;

            soView.FindProperty("_centralPlayZone").objectReferenceValue = playZoneView;
            soView.FindProperty("_turnTimer").objectReferenceValue = timerView;
            soView.FindProperty("_playerHand").objectReferenceValue = handView;
            soView.FindProperty("_actionDock").objectReferenceValue = actionDockView;

            // Audio Clips Wiring
            soView.FindProperty("_bgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/BGM_CasinoLounge.wav");
            soView.FindProperty("_sfxShuffle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_Shuffle.wav");
            soView.FindProperty("_sfxDeal").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardDeal.wav");
            soView.FindProperty("_sfxCardPlay").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardPlay.wav");
            soView.FindProperty("_sfxCardDraw").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_CardDraw.wav");
            soView.FindProperty("_sfxUnoCall").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_UnoCall.wav");
            soView.FindProperty("_sfxButtonClick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/SFX_ButtonClick.wav");
            soView.FindProperty("_cardBackSprite").objectReferenceValue = s_cardBackFlipora;

            soView.ApplyModifiedProperties();

            // Ensure AudioManager exists in 03_Gameplay scene
            GameObject audioMgrGO = GameObject.Find("[Audio_Manager]");
            if (audioMgrGO == null)
            {
                audioMgrGO = new GameObject("[Audio_Manager]");
            }
            var audioMgr = audioMgrGO.GetComponent<Flipora.Audio.AudioManager>();
            if (audioMgr == null) audioMgr = audioMgrGO.AddComponent<Flipora.Audio.AudioManager>();

            // Wire CardAnimationManager
            CardAnimationManager animMgr = gameplayScreenGO.GetComponent<CardAnimationManager>();
            if (animMgr == null) animMgr = gameplayScreenGO.AddComponent<CardAnimationManager>();
            SerializedObject soAnim = new SerializedObject(animMgr);
            soAnim.FindProperty("_cardBackSprite").objectReferenceValue = s_cardBackFlipora;
            soAnim.ApplyModifiedProperties();

            // Register screen with ScreenManager in 03_Gameplay
            ScreenManager screenMgr = canvasGO.GetComponent<ScreenManager>();
            if (screenMgr != null)
            {
                SerializedObject soScreenMgr = new SerializedObject(screenMgr);
                SerializedProperty screensProp = soScreenMgr.FindProperty("_initialScreens");
                screensProp.ClearArray();
                screensProp.InsertArrayElementAtIndex(0);
                screensProp.GetArrayElementAtIndex(0).objectReferenceValue = gameplayView;
                soScreenMgr.ApplyModifiedProperties();
            }

            // Ensure GameManager is present on canvasGO
            Flipora.Gameplay.GameManager gm = canvasGO.GetComponent<Flipora.Gameplay.GameManager>();
            if (gm == null)
            {
                gm = canvasGO.AddComponent<Flipora.Gameplay.GameManager>();
            }

            SerializedObject soGM = new SerializedObject(gm);
            SerializedProperty spConfig = soGM.FindProperty("_ruleConfig");
            if (spConfig != null && spConfig.objectReferenceValue == null)
            {
                string configPath = "Assets/Resources/DefaultMatchRuleConfig.asset";
                MatchRuleConfig cfg = AssetDatabase.LoadAssetAtPath<MatchRuleConfig>(configPath);
                if (cfg == null)
                {
                    cfg = ScriptableObject.CreateInstance<MatchRuleConfig>();
                    AssetDatabase.CreateAsset(cfg, configPath);
                    AssetDatabase.SaveAssets();
                }
                spConfig.objectReferenceValue = cfg;
                soGM.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameplayScreenBuilder] 4-Player Gameplay Screen hierarchy built and saved in 03_Gameplay.unity!");
        }

        private static Button CreateHeaderButton(Transform parent, string name, Vector2 pos, Sprite iconSprite, Color rimCol, Color bgCol, bool isRightAnchor = false)
        {
            GameObject btnGO = new GameObject(name);
            btnGO.layer = 5;
            btnGO.transform.SetParent(parent, false);
            RectTransform rect = btnGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(isRightAnchor ? 1f : 0f, 0.5f);
            rect.anchorMax = new Vector2(isRightAnchor ? 1f : 0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(68f, 68f);

            // Outer Metallic Glowing Rim
            Image rimImg = btnGO.AddComponent<Image>();
            if (s_circleSprite != null) rimImg.sprite = s_circleSprite;
            rimImg.color = rimCol;

            // Inner Dark Glassmorphic Core
            GameObject innerGO = new GameObject("Inner");
            innerGO.layer = 5;
            innerGO.transform.SetParent(btnGO.transform, false);
            RectTransform inRect = innerGO.AddComponent<RectTransform>();
            inRect.anchorMin = Vector2.zero;
            inRect.anchorMax = Vector2.one;
            inRect.offsetMin = new Vector2(3f, 3f);
            inRect.offsetMax = new Vector2(-3f, -3f);
            Image inImg = innerGO.AddComponent<Image>();
            if (s_circleSprite != null) inImg.sprite = s_circleSprite;
            inImg.color = bgCol;

            // Centered High-Res Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.layer = 5;
            iconGO.transform.SetParent(innerGO.transform, false);
            RectTransform iRect = iconGO.AddComponent<RectTransform>();
            iRect.anchorMin = new Vector2(0.5f, 0.5f);
            iRect.anchorMax = new Vector2(0.5f, 0.5f);
            iRect.pivot = new Vector2(0.5f, 0.5f);
            iRect.anchoredPosition = Vector2.zero;
            iRect.sizeDelta = new Vector2(40f, 40f);

            Image iconImg = iconGO.AddComponent<Image>();
            if (iconSprite != null)
            {
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
            }

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = rimImg;
            return btn;
        }

        private static Button CreateExitHeaderButton(Transform parent, Vector2 pos, Sprite iconSprite, Color goldCol)
        {
            GameObject btnGO = new GameObject("Btn_Exit");
            btnGO.layer = 5;
            btnGO.transform.SetParent(parent, false);
            RectTransform rect = btnGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(134f, 62f);

            Image bgImg = btnGO.AddComponent<Image>();
            if (s_btnArcadeRed != null)
            {
                bgImg.sprite = s_btnArcadeRed;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else if (s_capsuleSprite != null)
            {
                bgImg.sprite = s_capsuleSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = new Color(0.84f, 0.16f, 0.22f, 1f);
            }

            if (iconSprite != null)
            {
                GameObject iconGO = new GameObject("Icon");
                iconGO.layer = 5;
                iconGO.transform.SetParent(btnGO.transform, false);
                RectTransform iRect = iconGO.AddComponent<RectTransform>();
                iRect.anchorMin = new Vector2(0f, 0.5f);
                iRect.anchorMax = new Vector2(0f, 0.5f);
                iRect.pivot = new Vector2(0.5f, 0.5f);
                iRect.anchoredPosition = new Vector2(28f, 2f);
                iRect.sizeDelta = new Vector2(26f, 26f);
                Image iconImg = iconGO.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
            }

            GameObject txtGO = new GameObject("Txt_Exit");
            txtGO.layer = 5;
            txtGO.transform.SetParent(btnGO.transform, false);
            RectTransform tRect = txtGO.AddComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(iconSprite != null ? 40f : 8f, 4f);
            tRect.offsetMax = new Vector2(-10f, 0f);
            TextMeshProUGUI txt = CreateTextMeshPro(txtGO);
            txt.text = "EXIT";
            txt.fontSize = 22f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            txt.outlineWidth = 0.22f;
            txt.outlineColor = new Color32(48, 8, 12, 235);
            txt.alignment = TextAlignmentOptions.Center;

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            ColorBlock cb = btn.colors;
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = cb;
            return btn;
        }

        private static TextMeshProUGUI CreateModePill(Transform parent, string modeName, Color goldCol, Color bgCol)
        {
            GameObject pillGO = new GameObject("ModePill_Center");
            pillGO.layer = 5;
            pillGO.transform.SetParent(parent, false);
            RectTransform rect = pillGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(44f, 0f);
            rect.sizeDelta = new Vector2(340f, 70f);

            Image img = pillGO.AddComponent<Image>();
            img.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            img.type = Image.Type.Sliced;

            GameObject innerGO = new GameObject("Inner");
            innerGO.layer = 5;
            innerGO.transform.SetParent(pillGO.transform, false);
            RectTransform inRect = innerGO.AddComponent<RectTransform>();
            inRect.anchorMin = Vector2.zero; inRect.anchorMax = Vector2.one;
            inRect.offsetMin = new Vector2(4f, 4f); inRect.offsetMax = new Vector2(-4f, -4f);

            GameObject txtGO = new GameObject("Txt_Mode");
            txtGO.layer = 5;
            txtGO.transform.SetParent(innerGO.transform, false);
            RectTransform tRect = txtGO.AddComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero; tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(14f, 2f); tRect.offsetMax = new Vector2(-14f, -2f);
            TextMeshProUGUI txt = CreateTextMeshPro(txtGO);
            txt.text = modeName;
            txt.fontSize = 20f;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 14f;
            txt.fontSizeMax = 21f;
            txt.lineSpacing = -8f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            txt.alignment = TextAlignmentOptions.Center;
            return txt;
        }

        private static PlayerSeatHUDView CreateOpponentSeat(Transform parent, string name, string playerName, int cardCount, Vector2 pos, Color borderCol, Sprite avatarSprite = null, Sprite crownSprite = null, bool isHuman = false)
        {
            GameObject seatGO = new GameObject(name);
            seatGO.layer = 5;
            seatGO.transform.SetParent(parent, false);
            RectTransform rect = seatGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(176f, 178f);

            PlayerSeatHUDView seatView = seatGO.AddComponent<PlayerSeatHUDView>();

            // Circular Brushed Gold Avatar Frame
            GameObject avGO = new GameObject("Avatar_Frame");
            avGO.layer = 5;
            avGO.transform.SetParent(seatGO.transform, false);
            RectTransform avRect = avGO.AddComponent<RectTransform>();
            avRect.anchorMin = new Vector2(0.5f, 1f);
            avRect.anchorMax = new Vector2(0.5f, 1f);
            avRect.pivot = new Vector2(0.5f, 1f);
            avRect.sizeDelta = new Vector2(106f, 106f);

            Image borderImg = avGO.AddComponent<Image>();
            Sprite ringSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Avatar_Gold_Ring") ?? s_circleSprite;
            if (ringSprite != null) borderImg.sprite = ringSprite;
            borderImg.color = Color.white;

            // Circular Mask for crisp circular bust portrait
            GameObject innerMaskGO = new GameObject("Avatar_Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            innerMaskGO.layer = 5;
            innerMaskGO.transform.SetParent(avGO.transform, false);
            RectTransform maskRt = innerMaskGO.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero; maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = new Vector2(6f, 6f); maskRt.offsetMax = new Vector2(-6f, -6f);
            Image maskImg = innerMaskGO.GetComponent<Image>();
            if (s_circleSprite != null) maskImg.sprite = s_circleSprite;
            maskImg.raycastTarget = false;
            innerMaskGO.GetComponent<Mask>().showMaskGraphic = false;

            GameObject innerGO = new GameObject("Avatar_Inner");
            innerGO.layer = 5;
            innerGO.transform.SetParent(innerMaskGO.transform, false);
            RectTransform inRect = innerGO.AddComponent<RectTransform>();
            inRect.anchorMin = Vector2.zero; inRect.anchorMax = Vector2.one;
            inRect.offsetMin = Vector2.zero; inRect.offsetMax = Vector2.zero;
            Image avImg = innerGO.AddComponent<Image>();
            if (avatarSprite != null)
            {
                avImg.sprite = avatarSprite;
                avImg.preserveAspect = true;
                avImg.color = Color.white;
            }
            else if (s_circleSprite != null)
            {
                avImg.sprite = s_circleSprite;
                avImg.color = new Color(0.12f, 0.35f, 0.55f);
            }
            else if (s_circleSprite != null)
            {
                avImg.sprite = s_circleSprite;
                avImg.color = new Color(0.12f, 0.35f, 0.55f);
            }

            // Crown for leader / top seat (Pristine clean crown with NO camera or pixel artifacts)
            if (crownSprite != null)
            {
                GameObject crownGO = new GameObject("Crown");
                crownGO.layer = 5;
                crownGO.transform.SetParent(avGO.transform, false);
                RectTransform crRect = crownGO.AddComponent<RectTransform>();
                crRect.anchorMin = new Vector2(0.5f, 1f);
                crRect.anchorMax = new Vector2(0.5f, 1f);
                crRect.pivot = new Vector2(0.5f, 0f);
                crRect.anchoredPosition = new Vector2(0f, 4f);
                crRect.sizeDelta = new Vector2(40f, 30f);
                Image crImg = crownGO.AddComponent<Image>();
                crImg.sprite = crownSprite;
                crImg.preserveAspect = true;
            }

            // Active Turn Glow Ring
            GameObject turnGlowGO = new GameObject("Turn_Glow_Ring");
            turnGlowGO.layer = 5;
            turnGlowGO.transform.SetParent(avGO.transform, false);
            RectTransform tgRect = turnGlowGO.AddComponent<RectTransform>();
            tgRect.anchorMin = Vector2.zero;
            tgRect.anchorMax = Vector2.one;
            tgRect.offsetMin = new Vector2(-10f, -10f);
            tgRect.offsetMax = new Vector2(10f, 10f);
            tgRect.SetAsFirstSibling();
            Image tgImg = turnGlowGO.AddComponent<Image>();
            tgImg.sprite = s_timerRingSprite != null ? s_timerRingSprite : s_circleSprite;
            tgImg.type = Image.Type.Filled;
            tgImg.fillMethod = Image.FillMethod.Radial360;
            tgImg.fillOrigin = (int)Image.Origin360.Top;
            tgImg.fillClockwise = true;
            tgImg.fillAmount = 1f;
            tgImg.color = new Color(0f, 0.85f, 1f, 0.95f);
            tgImg.raycastTarget = false;
            turnGlowGO.SetActive(false);

            // Card Count Badge (Gold card icon + count)
            GameObject badgeGO = new GameObject("Badge_Cards");
            badgeGO.layer = 5;
            badgeGO.transform.SetParent(avGO.transform, false);
            RectTransform bRect = badgeGO.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.5f, 0f);
            bRect.anchorMax = new Vector2(0.5f, 0f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(0f, -4f);
            bRect.sizeDelta = new Vector2(isHuman ? 122f : 76f, 30f);

            Image bImg = badgeGO.AddComponent<Image>();
            if (s_capsuleSprite != null) { bImg.sprite = s_capsuleSprite; bImg.type = Image.Type.Sliced; }
            bImg.color = new Color(0.04f, 0.12f, 0.20f, 0.95f);

            // Gold card icon inside badge
            GameObject bIconGO = new GameObject("Icon_Card");
            bIconGO.layer = 5;
            bIconGO.transform.SetParent(badgeGO.transform, false);
            RectTransform biRect = bIconGO.AddComponent<RectTransform>();
            biRect.anchorMin = new Vector2(0f, 0.5f);
            biRect.anchorMax = new Vector2(0f, 0.5f);
            biRect.pivot = new Vector2(0f, 0.5f);
            biRect.anchoredPosition = new Vector2(10f, 0f);
            biRect.sizeDelta = new Vector2(16f, 20f);
            Image biImg = bIconGO.AddComponent<Image>();
            if (s_cardSprite != null) biImg.sprite = s_cardSprite;
            biImg.color = borderCol;

            GameObject bTxtGO = new GameObject("Txt");
            bTxtGO.layer = 5;
            bTxtGO.transform.SetParent(badgeGO.transform, false);
            RectTransform btRect = bTxtGO.AddComponent<RectTransform>();
            btRect.anchorMin = new Vector2(0f, 0f);
            btRect.anchorMax = new Vector2(1f, 1f);
            btRect.offsetMin = new Vector2(30f, 0f);
            btRect.offsetMax = new Vector2(-8f, 0f);
            TextMeshProUGUI bTxt = CreateTextMeshPro(bTxtGO);
            bTxt.text = isHuman ? $"{cardCount} Cards" : $"{cardCount}";
            bTxt.fontSize = 18f;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.color = borderCol;
            bTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Name
            GameObject nameGO = new GameObject("Txt_Name");
            nameGO.layer = 5;
            nameGO.transform.SetParent(seatGO.transform, false);
            RectTransform nRect = nameGO.AddComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0f, 0f);
            nRect.anchorMax = new Vector2(1f, 0f);
            nRect.pivot = new Vector2(0.5f, 0f);
            nRect.anchoredPosition = new Vector2(0f, 4f);
            nRect.sizeDelta = new Vector2(0f, 32f);
            TextMeshProUGUI nTxt = CreateTextMeshPro(nameGO);
            nTxt.text = playerName;
            nTxt.fontSize = 20f;
            nTxt.fontStyle = FontStyles.Bold;
            nTxt.color = isHuman ? new Color(0.96f, 0.82f, 0.38f) : Color.white;
            nTxt.alignment = TextAlignmentOptions.Center;

            SerializedObject soSeat = new SerializedObject(seatView);
            soSeat.FindProperty("_avatarImage").objectReferenceValue = avImg;
            soSeat.FindProperty("_avatarBorder").objectReferenceValue = borderImg;
            soSeat.FindProperty("_activeTurnGlow").objectReferenceValue = tgImg;
            soSeat.FindProperty("_nameText").objectReferenceValue = nTxt;
            soSeat.FindProperty("_cardCountText").objectReferenceValue = bTxt;
            soSeat.ApplyModifiedProperties();

            return seatView;
        }

        private static PlayerSeatHUDView CreateLocalPlayerHUD(Transform parent, string playerName, int cardCount, string coins, Vector2 pos, Color goldCol, Sprite avatarSprite = null, Sprite crownSprite = null)
        {
            GameObject hudGO = new GameObject("Player_HUD_Srajan");
            hudGO.layer = 5;
            hudGO.transform.SetParent(parent, false);
            RectTransform rect = hudGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(520f, 72f);

            Image bg = hudGO.AddComponent<Image>();
            if (s_capsuleSprite != null) { bg.sprite = s_capsuleSprite; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.06f, 0.16f, 0.28f, 0.95f); // Clean dark glassmorphic navy

            PlayerSeatHUDView seatView = hudGO.AddComponent<PlayerSeatHUDView>();

            // Avatar with Crown
            GameObject avGO = new GameObject("Avatar");
            avGO.layer = 5;
            avGO.transform.SetParent(hudGO.transform, false);
            RectTransform avRect = avGO.AddComponent<RectTransform>();
            avRect.anchorMin = new Vector2(0f, 0.5f);
            avRect.anchorMax = new Vector2(0f, 0.5f);
            avRect.pivot = new Vector2(0.5f, 0.5f);
            avRect.anchoredPosition = new Vector2(44f, 0f);
            avRect.sizeDelta = new Vector2(68f, 68f);

            Image borderImg = avGO.AddComponent<Image>();
            if (s_circleSprite != null) borderImg.sprite = s_circleSprite;
            borderImg.color = goldCol;

            // Active Turn Glow Ring
            GameObject turnGlowGO = new GameObject("Turn_Glow_Ring");
            turnGlowGO.layer = 5;
            turnGlowGO.transform.SetParent(avGO.transform, false);
            RectTransform tgRect = turnGlowGO.AddComponent<RectTransform>();
            tgRect.anchorMin = Vector2.zero;
            tgRect.anchorMax = Vector2.one;
            tgRect.offsetMin = new Vector2(-8f, -8f);
            tgRect.offsetMax = new Vector2(8f, 8f);
            tgRect.SetAsFirstSibling();
            Image tgImg = turnGlowGO.AddComponent<Image>();
            tgImg.sprite = s_timerRingSprite != null ? s_timerRingSprite : s_circleSprite;
            tgImg.type = Image.Type.Filled;
            tgImg.fillMethod = Image.FillMethod.Radial360;
            tgImg.fillOrigin = (int)Image.Origin360.Top;
            tgImg.fillClockwise = true;
            tgImg.fillAmount = 1f;
            tgImg.color = new Color(0f, 0.85f, 1f, 0.95f);
            tgImg.raycastTarget = false;
            turnGlowGO.SetActive(false);

            GameObject inGO = new GameObject("Inner");
            inGO.layer = 5;
            inGO.transform.SetParent(avGO.transform, false);
            RectTransform inRect = inGO.AddComponent<RectTransform>();
            inRect.anchorMin = Vector2.zero;
            inRect.anchorMax = Vector2.one;
            inRect.offsetMin = new Vector2(3f, 3f);
            inRect.offsetMax = new Vector2(-3f, -3f);
            Image inImg = inGO.AddComponent<Image>();
            if (avatarSprite != null)
            {
                inImg.sprite = avatarSprite;
                inImg.color = Color.white;
            }
            else if (s_circleSprite != null)
            {
                inImg.sprite = s_circleSprite;
                inImg.color = new Color(0.85f, 0.45f, 0.15f);
            }

            if (crownSprite != null)
            {
                GameObject crownGO = new GameObject("Crown");
                crownGO.layer = 5;
                crownGO.transform.SetParent(avGO.transform, false);
                RectTransform crRect = crownGO.AddComponent<RectTransform>();
                crRect.anchorMin = new Vector2(0.5f, 1f);
                crRect.anchorMax = new Vector2(0.5f, 1f);
                crRect.pivot = new Vector2(0.5f, 0f);
                crRect.anchoredPosition = new Vector2(0f, 2f);
                crRect.sizeDelta = new Vector2(34f, 24f);
                Image crImg = crownGO.AddComponent<Image>();
                crImg.sprite = crownSprite;
            }

            // Name + Coins + Cards Text
            GameObject infoGO = new GameObject("Txt_Info");
            infoGO.layer = 5;
            infoGO.transform.SetParent(hudGO.transform, false);
            RectTransform iRect = infoGO.AddComponent<RectTransform>();
            iRect.anchorMin = new Vector2(0f, 0f);
            iRect.anchorMax = new Vector2(1f, 1f);
            iRect.offsetMin = new Vector2(90f, 0f);
            iRect.offsetMax = new Vector2(-24f, 0f);
            TextMeshProUGUI infoTxt = CreateTextMeshPro(infoGO);
            infoTxt.text = $"{playerName}  ›  <color=#F5C842>{coins}</color>  •  <color=#00B8D9>{cardCount} Cards</color>";
            infoTxt.fontSize = 18f;
            infoTxt.fontStyle = FontStyles.Bold;
            infoTxt.color = Color.white;
            infoTxt.alignment = TextAlignmentOptions.MidlineLeft;
            infoTxt.overflowMode = TextOverflowModes.Truncate;

            SerializedObject soSeat = new SerializedObject(seatView);
            soSeat.FindProperty("_avatarImage").objectReferenceValue = inImg;
            soSeat.FindProperty("_avatarBorder").objectReferenceValue = borderImg;
            soSeat.FindProperty("_activeTurnGlow").objectReferenceValue = tgImg;
            soSeat.FindProperty("_nameText").objectReferenceValue = infoTxt;
            soSeat.ApplyModifiedProperties();

            return seatView;
        }

        private static CentralPlayZoneView CreateCentralPlayZone(Transform parent, Color colRed, Color colGold, Color colNavy)
        {
            GameObject playZoneGO = new GameObject("Central_PlayZone");
            playZoneGO.layer = 5;
            playZoneGO.transform.SetParent(parent, false);
            RectTransform rect = playZoneGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -5f);
            rect.sizeDelta = new Vector2(600f, 320f);

            CentralPlayZoneView view = playZoneGO.AddComponent<CentralPlayZoneView>();

            // Draw Pile (Left) - Sliced Filigree Flipora Card Back
            GameObject drawGO = new GameObject("Draw_Pile");
            drawGO.layer = 5;
            drawGO.transform.SetParent(playZoneGO.transform, false);
            RectTransform dRect = drawGO.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0.5f, 0.5f);
            dRect.anchorMax = new Vector2(0.5f, 0.5f);
            dRect.pivot = new Vector2(0.5f, 0.5f);
            dRect.anchoredPosition = new Vector2(-115f, 0f);
            dRect.sizeDelta = new Vector2(144f, 216f);

            Image dImg = drawGO.AddComponent<Image>();
            if (s_cardBackFlipora != null)
            {
                dImg.sprite = s_cardBackFlipora;
                dImg.preserveAspect = true;
            }
            else
            {
                if (s_cardSprite != null) { dImg.sprite = s_cardSprite; dImg.type = Image.Type.Sliced; }
                dImg.color = colNavy;
            }

            Button drawBtn = drawGO.AddComponent<Button>();

            // Discard Pile (Right) - Stacked Red 7
            GameObject discardGO = new GameObject("Discard_Pile");
            discardGO.layer = 5;
            discardGO.transform.SetParent(playZoneGO.transform, false);
            RectTransform dcRect = discardGO.AddComponent<RectTransform>();
            dcRect.anchorMin = new Vector2(0.5f, 0.5f);
            dcRect.anchorMax = new Vector2(0.5f, 0.5f);
            dcRect.pivot = new Vector2(0.5f, 0.5f);
            dcRect.anchoredPosition = new Vector2(115f, 0f);
            dcRect.sizeDelta = new Vector2(144f, 216f);

            // Shadow under Discard (Clean dark drop shadow, NO green artifact)
            GameObject stackUnderGO = new GameObject("Stack_Shadow");
            stackUnderGO.layer = 5;
            stackUnderGO.transform.SetParent(discardGO.transform, false);
            RectTransform suRect = stackUnderGO.AddComponent<RectTransform>();
            suRect.anchorMin = Vector2.zero;
            suRect.anchorMax = Vector2.one;
            suRect.offsetMin = new Vector2(-4f, -4f);
            suRect.offsetMax = new Vector2(4f, -4f);
            suRect.sizeDelta = Vector2.zero;
            Image suImg = stackUnderGO.AddComponent<Image>();
            if (s_cardSprite != null) { suImg.sprite = s_cardSprite; suImg.type = Image.Type.Sliced; }
            suImg.color = new Color(0f, 0f, 0f, 0.45f);

            // Metallic Gold Outer Border
            GameObject dcGoldBorder = new GameObject("Border_Gold");
            dcGoldBorder.layer = 5;
            dcGoldBorder.transform.SetParent(discardGO.transform, false);
            RectTransform dcgbRect = dcGoldBorder.AddComponent<RectTransform>();
            dcgbRect.anchorMin = Vector2.zero;
            dcgbRect.anchorMax = Vector2.one;
            dcgbRect.offsetMin = Vector2.zero;
            dcgbRect.offsetMax = Vector2.zero;
            dcgbRect.sizeDelta = Vector2.zero;
            Image dcgbImg = dcGoldBorder.AddComponent<Image>();
            if (s_cardSprite != null) { dcgbImg.sprite = s_cardSprite; dcgbImg.type = Image.Type.Sliced; }
            dcgbImg.color = colGold;

            // Card face frame
            GameObject dcInner = new GameObject("Face");
            dcInner.layer = 5;
            dcInner.transform.SetParent(dcGoldBorder.transform, false);
            RectTransform dciRect = dcInner.AddComponent<RectTransform>();
            dciRect.anchorMin = Vector2.zero;
            dciRect.anchorMax = Vector2.one;
            dciRect.offsetMin = new Vector2(4f, 4f);
            dciRect.offsetMax = new Vector2(-4f, -4f);
            dciRect.sizeDelta = Vector2.zero;
            Image dcFace = dcInner.AddComponent<Image>();
            if (s_cardRed != null)
            {
                dcFace.sprite = s_cardRed;
                dcFace.color = Color.white;
            }
            else
            {
                if (s_cardSprite != null) { dcFace.sprite = s_cardSprite; dcFace.type = Image.Type.Sliced; }
                dcFace.color = colRed;
            }

            // Tilted White Center Oval Swoosh
            GameObject ovalGO = new GameObject("CenterOval");
            ovalGO.layer = 5;
            ovalGO.transform.SetParent(dcInner.transform, false);
            RectTransform ovRect = ovalGO.AddComponent<RectTransform>();
            ovRect.anchorMin = new Vector2(0.5f, 0.5f);
            ovRect.anchorMax = new Vector2(0.5f, 0.5f);
            ovRect.pivot = new Vector2(0.5f, 0.5f);
            ovRect.sizeDelta = new Vector2(98f, 142f);
            Image ovImg = ovalGO.AddComponent<Image>();
            if (s_cardRed != null)
            {
                ovImg.color = Color.clear; // Card sprite already contains the tilted swoosh
            }
            else
            {
                ovRect.localEulerAngles = new Vector3(0f, 0f, -18f);
                if (s_circleSprite != null) ovImg.sprite = s_circleSprite;
                ovImg.color = Color.white;
            }

            GameObject numGO = new GameObject("Txt_Number");
            numGO.layer = 5;
            numGO.transform.SetParent(ovalGO.transform, false);
            RectTransform numRect = numGO.AddComponent<RectTransform>();
            numRect.anchorMin = Vector2.zero;
            numRect.anchorMax = Vector2.one;
            numRect.offsetMin = new Vector2(4f, 0f);
            numRect.offsetMax = new Vector2(-4f, 0f);
            numRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI numTxt = CreateTextMeshPro(numGO);
            numTxt.text = "7";
            numTxt.enableAutoSizing = true;
            numTxt.fontSizeMin = 24f;
            numTxt.fontSizeMax = 60f;
            numTxt.textWrappingMode = TextWrappingModes.NoWrap;
            numTxt.overflowMode = TextOverflowModes.Ellipsis;
            numTxt.fontStyle = FontStyles.Bold;
            numTxt.color = colRed;
            numTxt.alignment = TextAlignmentOptions.Center;

            Button discardBtn = discardGO.AddComponent<Button>();

            // Direction Arrow Indicator (Center)
            GameObject arrowGO = new GameObject("Direction_Arrow");
            arrowGO.layer = 5;
            arrowGO.transform.SetParent(playZoneGO.transform, false);
            RectTransform aRect = arrowGO.AddComponent<RectTransform>();
            aRect.anchorMin = new Vector2(0.5f, 0.5f);
            aRect.anchorMax = new Vector2(0.5f, 0.5f);
            aRect.pivot = new Vector2(0.5f, 0.5f);
            aRect.anchoredPosition = new Vector2(0f, 0f);
            aRect.sizeDelta = new Vector2(60f, 60f);
            TextMeshProUGUI aTxt = CreateTextMeshPro(arrowGO);
            aTxt.text = ">>";
            aTxt.fontSize = 32f;
            aTxt.fontStyle = FontStyles.Bold;
            aTxt.color = new Color(0.96f, 0.78f, 0.26f, 0.9f);
            aTxt.alignment = TextAlignmentOptions.Center;

            // Active Color Hub (Above Piles - Illuminated Luxury Status Badge)
            GameObject hubGO = new GameObject("Active_Color_Hub");
            hubGO.layer = 5;
            hubGO.transform.SetParent(playZoneGO.transform, false);
            RectTransform hRect = hubGO.AddComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0.5f, 0.5f);
            hRect.anchorMax = new Vector2(0.5f, 0.5f);
            hRect.pivot = new Vector2(0.5f, 0.5f);
            hRect.anchoredPosition = new Vector2(0f, 175f);
            hRect.sizeDelta = new Vector2(180f, 42f);

            Image hubBg = hubGO.AddComponent<Image>();
            if (s_capsuleSprite != null) { hubBg.sprite = s_capsuleSprite; hubBg.type = Image.Type.Sliced; }
            hubBg.color = new Color(0.04f, 0.09f, 0.16f, 0.95f);

            // Glowing Outer Border
            GameObject borderObj = new GameObject("Border_Glow", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(hubGO.transform, false);
            var bRt = borderObj.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(-2f, -2f);
            bRt.offsetMax = new Vector2(2f, 2f);
            bRt.sizeDelta = Vector2.zero;
            var bImg = borderObj.GetComponent<Image>();
            if (s_capsuleSprite != null) { bImg.sprite = s_capsuleSprite; bImg.type = Image.Type.Sliced; }
            bImg.color = new Color(0.96f, 0.78f, 0.27f, 0.65f);
            borderObj.transform.SetAsFirstSibling();

            // Left-aligned circular glowing gemstone
            GameObject pipGO = new GameObject("ColorPip");
            pipGO.layer = 5;
            pipGO.transform.SetParent(hubGO.transform, false);
            RectTransform pRect = pipGO.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 0.5f);
            pRect.anchorMax = new Vector2(0f, 0.5f);
            pRect.pivot = new Vector2(0.5f, 0.5f);
            pRect.anchoredPosition = new Vector2(24f, 0f);
            pRect.sizeDelta = new Vector2(20f, 20f);
            Image pipImg = pipGO.AddComponent<Image>();
            if (s_circleSprite != null) pipImg.sprite = s_circleSprite;
            pipImg.color = colRed;

            // Centered bold suit name
            GameObject hubTxtGO = new GameObject("Label");
            hubTxtGO.layer = 5;
            hubTxtGO.transform.SetParent(hubGO.transform, false);
            RectTransform htRect = hubTxtGO.AddComponent<RectTransform>();
            htRect.anchorMin = Vector2.zero;
            htRect.anchorMax = Vector2.one;
            htRect.offsetMin = new Vector2(40f, 0f);
            htRect.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI htTxt = CreateTextMeshPro(hubTxtGO);
            htTxt.text = "RED";
            htTxt.fontSize = 18f;
            htTxt.fontStyle = FontStyles.Bold;
            htTxt.color = Color.white;
            htTxt.alignment = TextAlignmentOptions.Center;

            SerializedObject soPlayZone = new SerializedObject(view);
            soPlayZone.FindProperty("_drawPileButton").objectReferenceValue = drawBtn;
            soPlayZone.FindProperty("_discardPileButton").objectReferenceValue = discardBtn;
            soPlayZone.FindProperty("_discardCardFace").objectReferenceValue = dcFace;
            soPlayZone.FindProperty("_discardCardNumber").objectReferenceValue = numTxt;
            soPlayZone.FindProperty("_activeColorPip").objectReferenceValue = pipImg;
            soPlayZone.FindProperty("_activeColorLabel").objectReferenceValue = htTxt;
            soPlayZone.FindProperty("_directionArrowText").objectReferenceValue = aTxt;
            soPlayZone.ApplyModifiedProperties();

            return view;
        }

        private static TurnTimerView CreateTurnTimer(Transform parent, Vector2 pos, Color colEmerald, Color colNavy)
        {
            GameObject timerGO = new GameObject("Turn_Timer_Banner");
            timerGO.layer = 5;
            timerGO.transform.SetParent(parent, false);
            RectTransform rect = timerGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(320f, 46f);

            Image bg = timerGO.AddComponent<Image>();
            if (s_capsuleSprite != null) { bg.sprite = s_capsuleSprite; bg.type = Image.Type.Sliced; }
            bg.color = new Color(0.04f, 0.14f, 0.25f, 0.92f); // Sleek midnight slate-navy glass

            TurnTimerView timerView = timerGO.AddComponent<TurnTimerView>();

            // Pulsing Status Dot
            GameObject dotGO = new GameObject("Dot_Status");
            dotGO.layer = 5;
            dotGO.transform.SetParent(timerGO.transform, false);
            RectTransform dRect = dotGO.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0f, 0.5f);
            dRect.anchorMax = new Vector2(0f, 0.5f);
            dRect.pivot = new Vector2(0.5f, 0.5f);
            dRect.anchoredPosition = new Vector2(24f, 0f);
            dRect.sizeDelta = new Vector2(12f, 12f);
            Image dotImg = dotGO.AddComponent<Image>();
            if (s_circleSprite != null) dotImg.sprite = s_circleSprite;
            dotImg.color = colEmerald;
            dotImg.raycastTarget = false;

            // Radial Timer Ring around Dot_Status
            GameObject ringGO = new GameObject("Timer_Ring_Fill");
            ringGO.layer = 5;
            ringGO.transform.SetParent(timerGO.transform, false);
            RectTransform rRect = ringGO.AddComponent<RectTransform>();
            rRect.anchorMin = new Vector2(0f, 0.5f);
            rRect.anchorMax = new Vector2(0f, 0.5f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(24f, 0f);
            rRect.sizeDelta = new Vector2(22f, 22f);
            Image ringImg = ringGO.AddComponent<Image>();
            ringImg.sprite = s_timerRingSprite != null ? s_timerRingSprite : s_circleSprite;
            ringImg.type = Image.Type.Filled;
            ringImg.fillMethod = Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)Image.Origin360.Top;
            ringImg.fillClockwise = true;
            ringImg.fillAmount = 1f;
            ringImg.color = colEmerald;
            ringImg.raycastTarget = false;

            // Timer Text - perfectly centered vertically and horizontally
            GameObject txtGO = new GameObject("Txt_Timer");
            txtGO.layer = 5;
            txtGO.transform.SetParent(timerGO.transform, false);
            RectTransform tRect = txtGO.AddComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(40f, 0f);
            tRect.offsetMax = new Vector2(-16f, 0f);
            tRect.anchoredPosition = Vector2.zero;
            tRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI txt = CreateTextMeshPro(txtGO);
            txt.text = "YOUR TURN • 15s";
            txt.fontSize = 19f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            txt.alignment = TextAlignmentOptions.Center;
            txt.verticalAlignment = VerticalAlignmentOptions.Middle;

            SerializedObject soTimer = new SerializedObject(timerView);
            soTimer.FindProperty("_statusDot").objectReferenceValue = dotImg;
            soTimer.FindProperty("_timerRingFill").objectReferenceValue = ringImg;
            soTimer.FindProperty("_turnLabelText").objectReferenceValue = txt;
            soTimer.ApplyModifiedProperties();

            return timerView;
        }

        private static PlayerHandView CreatePlayerHand(Transform parent, Vector2 pos, Color colRed, Color colYellow, Color colGreen, Color colBlue, Color colGold)
        {
            GameObject handGO = new GameObject("Player_Hand");
            handGO.layer = 5;
            handGO.transform.SetParent(parent, false);
            RectTransform rect = handGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(960f, 240f);

            PlayerHandView handView = handGO.AddComponent<PlayerHandView>();

            // 6 Cards matching the luxury reference hand: Red 5, Yellow 7, Green 3, Green 1 (lifted/selected), Blue 6, Wild +4
            // Straight upright alignment with uniform baseline (0 rotation)
            var cardConfigs = new[]
            {
                new { Id = "Card_Red_5", Value = "5", Col = colRed, Dark = false, Pos = new Vector2(-225f, 0f), Rot = 0f, Selected = false },
                new { Id = "Card_Yellow_7", Value = "7", Col = colYellow, Dark = true, Pos = new Vector2(-135f, 0f), Rot = 0f, Selected = false },
                new { Id = "Card_Green_3", Value = "3", Col = colGreen, Dark = false, Pos = new Vector2(-45f, 0f), Rot = 0f, Selected = false },
                new { Id = "Card_Green_1", Value = "1", Col = colGreen, Dark = false, Pos = new Vector2(45f, 0f), Rot = 0f, Selected = false },
                new { Id = "Card_Blue_6", Value = "6", Col = colBlue, Dark = false, Pos = new Vector2(135f, 0f), Rot = 0f, Selected = false },
                new { Id = "Card_Wild_Draw4", Value = "+4", Col = new Color(0.10f, 0.12f, 0.16f), Dark = false, Pos = new Vector2(225f, 0f), Rot = 0f, Selected = false }
            };

            SerializedObject soHand = new SerializedObject(handView);
            SerializedProperty cardsProp = soHand.FindProperty("_cards");
            cardsProp.ClearArray();

            for (int i = 0; i < cardConfigs.Length; i++)
            {
                var cfg = cardConfigs[i];
                CardView card = CreateSingleCard(handGO.transform, cfg.Id, cfg.Value, cfg.Col, cfg.Dark, cfg.Pos, cfg.Rot, cfg.Selected, colGold);
                cardsProp.InsertArrayElementAtIndex(i);
                cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = card;
            }

            soHand.ApplyModifiedProperties();
            return handView;
        }

        private static CardView CreateSingleCard(Transform parent, string cardId, string value, Color suitCol, bool isDark, Vector2 pos, float rot, bool isSelected, Color goldCol)
        {
            GameObject cardGO = new GameObject(cardId);
            cardGO.layer = 5;
            cardGO.transform.SetParent(parent, false);
            RectTransform rect = cardGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.localEulerAngles = new Vector3(0f, 0f, rot);
            rect.sizeDelta = new Vector2(144f, 206f);

            CardView cardView = cardGO.AddComponent<CardView>();
            cardView.SetOriginalTransform(pos, rot);

            // Transparent base graphic to ensure 100% reliable raycasting across entire card touch rect
            Image baseImg = cardGO.AddComponent<Image>();
            baseImg.color = Color.clear;
            baseImg.raycastTarget = true;

            // Glow Border (For selection)
            GameObject glowGO = new GameObject("Glow_Border");
            glowGO.layer = 5;
            glowGO.transform.SetParent(cardGO.transform, false);
            RectTransform gRect = glowGO.AddComponent<RectTransform>();
            gRect.anchorMin = Vector2.zero;
            gRect.anchorMax = Vector2.one;
            gRect.offsetMin = new Vector2(-6f, -6f);
            gRect.offsetMax = new Vector2(6f, 6f);
            Image glowImg = glowGO.AddComponent<Image>();
            if (s_cardSprite != null) { glowImg.sprite = s_cardSprite; glowImg.type = Image.Type.Sliced; }
            glowImg.color = goldCol;
            glowImg.raycastTarget = false;
            glowGO.SetActive(isSelected);

            // Metallic Gold Outer Border (Luxury Card Rim)
            GameObject borderGO = new GameObject("Border_Gold");
            borderGO.layer = 5;
            borderGO.transform.SetParent(cardGO.transform, false);
            RectTransform bRect = borderGO.AddComponent<RectTransform>();
            bRect.anchorMin = Vector2.zero;
            bRect.anchorMax = Vector2.one;
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            bRect.sizeDelta = Vector2.zero;
            Image bImg = borderGO.AddComponent<Image>();
            if (s_cardSprite != null) { bImg.sprite = s_cardSprite; bImg.type = Image.Type.Sliced; }
            bImg.color = goldCol;
            bImg.raycastTarget = false;

            // Suit Background Face
            GameObject faceGO = new GameObject("Face");
            faceGO.layer = 5;
            faceGO.transform.SetParent(borderGO.transform, false);
            RectTransform fRect = faceGO.AddComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = new Vector2(4f, 4f);
            fRect.offsetMax = new Vector2(-4f, -4f);
            Image faceImg = faceGO.AddComponent<Image>();
            Sprite cardFaceSprite = null;
            if (suitCol.r > 0.70f && suitCol.g > 0.50f && suitCol.b < 0.35f) cardFaceSprite = s_cardYellow;
            else if (suitCol.r > 0.65f && suitCol.g < 0.35f && suitCol.b < 0.35f) cardFaceSprite = s_cardRed;
            else if (suitCol.g > 0.50f && suitCol.r < 0.35f) cardFaceSprite = s_cardGreen;
            else if (suitCol.b > 0.60f && suitCol.r < 0.35f) cardFaceSprite = s_cardBlue;
            else cardFaceSprite = s_cardWild;

            if (cardFaceSprite != null)
            {
                faceImg.sprite = cardFaceSprite;
                faceImg.color = Color.white;
            }
            else
            {
                if (s_cardSprite != null) { faceImg.sprite = s_cardSprite; faceImg.type = Image.Type.Sliced; }
                faceImg.color = suitCol;
            }
            faceImg.raycastTarget = false;

            // Tilted White Center Oval Swoosh
            GameObject ovalGO = new GameObject("Center_Oval");
            ovalGO.layer = 5;
            ovalGO.transform.SetParent(faceGO.transform, false);
            RectTransform ovRect = ovalGO.AddComponent<RectTransform>();
            ovRect.anchorMin = new Vector2(0.5f, 0.5f);
            ovRect.anchorMax = new Vector2(0.5f, 0.5f);
            ovRect.pivot = new Vector2(0.5f, 0.5f);
            ovRect.sizeDelta = new Vector2(96f, 138f);
            Image ovImg = ovalGO.AddComponent<Image>();
            if (cardFaceSprite != null)
            {
                ovImg.color = Color.clear; // Swoosh is pre-rendered in luxury card sprite
            }
            else
            {
                ovRect.localEulerAngles = new Vector3(0f, 0f, -18f);
                if (s_circleSprite != null) ovImg.sprite = s_circleSprite;
                ovImg.color = Color.white;
            }
            ovImg.raycastTarget = false;

            // Center Number Text (Counter-rotated inside tilted oval)
            GameObject numGO = new GameObject("Txt_Center");
            numGO.layer = 5;
            numGO.transform.SetParent(ovalGO.transform, false);
            RectTransform nRect = numGO.AddComponent<RectTransform>();
            nRect.anchorMin = Vector2.zero;
            nRect.anchorMax = Vector2.one;
            nRect.localEulerAngles = new Vector3(0f, 0f, 18f);
            TextMeshProUGUI cTxt = CreateTextMeshPro(numGO);
            cTxt.text = value;
            cTxt.fontSize = 54f;
            cTxt.fontStyle = FontStyles.Bold;
            cTxt.color = isDark ? new Color(0.04f, 0.10f, 0.18f) : (cardFaceSprite == s_cardWild ? Color.white : suitCol);
            cTxt.alignment = TextAlignmentOptions.Center;
            cTxt.raycastTarget = false;

            // Top-Left Number Text
            GameObject tlGO = new GameObject("Txt_TopLeft");
            tlGO.layer = 5;
            tlGO.transform.SetParent(faceGO.transform, false);
            RectTransform tlRect = tlGO.AddComponent<RectTransform>();
            tlRect.anchorMin = new Vector2(0f, 1f);
            tlRect.anchorMax = new Vector2(0f, 1f);
            tlRect.pivot = new Vector2(0f, 1f);
            tlRect.anchoredPosition = new Vector2(8f, -6f);
            tlRect.sizeDelta = new Vector2(36f, 36f);
            TextMeshProUGUI tlTxt = CreateTextMeshPro(tlGO);
            tlTxt.text = value;
            tlTxt.fontSize = 24f;
            tlTxt.fontStyle = FontStyles.Bold;
            tlTxt.color = isDark ? new Color(0.04f, 0.10f, 0.18f) : Color.white;
            tlTxt.alignment = TextAlignmentOptions.Center;
            tlTxt.raycastTarget = false;

            // Bottom-Right Number Text (Inverted 180 degrees in-place around center pivot so it never pokes below card)
            GameObject brGO = new GameObject("Txt_BottomRight");
            brGO.layer = 5;
            brGO.transform.SetParent(faceGO.transform, false);
            RectTransform brRect = brGO.AddComponent<RectTransform>();
            brRect.anchorMin = new Vector2(1f, 0f);
            brRect.anchorMax = new Vector2(1f, 0f);
            brRect.pivot = new Vector2(0.5f, 0.5f);
            brRect.anchoredPosition = new Vector2(-24f, 24f);
            brRect.localEulerAngles = new Vector3(0f, 0f, 180f);
            brRect.sizeDelta = new Vector2(36f, 36f);
            TextMeshProUGUI brTxt = CreateTextMeshPro(brGO);
            brTxt.text = value;
            brTxt.fontSize = 24f;
            brTxt.fontStyle = FontStyles.Bold;
            brTxt.color = isDark ? new Color(0.04f, 0.10f, 0.18f) : Color.white;
            brTxt.alignment = TextAlignmentOptions.Center;
            brTxt.raycastTarget = false;
            brGO.SetActive(true);

            Button cardBtn = cardGO.AddComponent<Button>();
            cardBtn.targetGraphic = baseImg;

            SerializedObject soCard = new SerializedObject(cardView);
            soCard.FindProperty("_backgroundImage").objectReferenceValue = faceImg;
            soCard.FindProperty("_borderGlowImage").objectReferenceValue = glowImg;
            soCard.FindProperty("_centerEmblemImage").objectReferenceValue = ovImg;
            soCard.FindProperty("_centerValueText").objectReferenceValue = cTxt;
            soCard.FindProperty("_topLeftValueText").objectReferenceValue = tlTxt;
            soCard.FindProperty("_bottomRightValueText").objectReferenceValue = brTxt;
            soCard.FindProperty("_cardButton").objectReferenceValue = cardBtn;
            soCard.ApplyModifiedProperties();

            cardGO.SetActive(false);

            return cardView;
        }

        private static GameplayActionDockView CreateActionDock(Transform parent, Color colEmerald, Color colGold, Color colNavy, Color colCyan)
        {
            GameObject dockGO = new GameObject("Action_Controls_Dock");
            dockGO.layer = 5;
            dockGO.transform.SetParent(parent, false);
            RectTransform rect = dockGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-26f, 20f);
            rect.sizeDelta = new Vector2(456f, 186f);

            GameplayActionDockView dockView = dockGO.AddComponent<GameplayActionDockView>();

            // 1. Draw Card Button (Bottom-Left 3D Glossy Azure Pill)
            GameObject drawGO = new GameObject("Btn_DrawCard");
            drawGO.layer = 5;
            drawGO.transform.SetParent(dockGO.transform, false);
            RectTransform dRect = drawGO.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0f, 0f);
            dRect.anchorMax = new Vector2(0f, 0f);
            dRect.pivot = new Vector2(0f, 0f);
            dRect.anchoredPosition = new Vector2(0f, 6f);
            dRect.sizeDelta = new Vector2(258f, 78f);

            Image dImg = drawGO.AddComponent<Image>();
            dImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Blue);
            dImg.type = Image.Type.Sliced;
            dImg.color = Color.white;

            GameObject dtGO = new GameObject("Txt");
            dtGO.layer = 5;
            dtGO.transform.SetParent(drawGO.transform, false);
            RectTransform dtRect = dtGO.AddComponent<RectTransform>();
            dtRect.anchorMin = Vector2.zero; dtRect.anchorMax = Vector2.one;
            dtRect.offsetMin = new Vector2(16f, 6f); dtRect.offsetMax = new Vector2(-16f, -4f);
            TextMeshProUGUI dtTxt = CreateTextMeshPro(dtGO);
            dtTxt.text = "DRAW CARD";
            dtTxt.fontSize = 24f; dtTxt.fontStyle = FontStyles.Bold;
            dtTxt.color = Color.white; dtTxt.alignment = TextAlignmentOptions.Center;

            Button drawBtn = drawGO.AddComponent<Button>();
            ColorBlock dCb = drawBtn.colors;
            dCb.disabledColor = new Color(0.86f, 0.90f, 0.96f, 0.92f);
            drawBtn.colors = dCb;

            // 2. Gleaming 3D Ruby-Gold UNO! Orb (Bottom-Right Feature Button)
            GameObject unoGO = new GameObject("Btn_Uno");
            unoGO.layer = 5;
            unoGO.transform.SetParent(dockGO.transform, false);
            RectTransform uRect = unoGO.AddComponent<RectTransform>();
            uRect.anchorMin = new Vector2(1f, 0.5f);
            uRect.anchorMax = new Vector2(1f, 0.5f);
            uRect.pivot = new Vector2(1f, 0.5f);
            uRect.anchoredPosition = Vector2.zero;
            uRect.sizeDelta = new Vector2(174f, 174f);

            Image uImg = unoGO.AddComponent<Image>();
            uImg.sprite = FliporaPremiumSkin.GetGlossyOrbButtonSprite(false);
            uImg.preserveAspect = true;
            uImg.color = Color.white;

            GameObject utGO = new GameObject("Txt");
            utGO.layer = 5;
            utGO.transform.SetParent(unoGO.transform, false);
            RectTransform utRect = utGO.AddComponent<RectTransform>();
            utRect.anchorMin = Vector2.zero; utRect.anchorMax = Vector2.one;
            utRect.offsetMin = new Vector2(10f, 6f); utRect.offsetMax = new Vector2(-10f, -4f);
            TextMeshProUGUI utTxt = CreateTextMeshPro(utGO);
            utTxt.text = "FLIP!";
            utTxt.fontSize = 42f; utTxt.fontStyle = FontStyles.Bold | FontStyles.Italic;
            utTxt.color = new Color(1f, 0.94f, 0.74f);
            utTxt.alignment = TextAlignmentOptions.Center;

            Button unoBtn = unoGO.AddComponent<Button>();
            ColorBlock uCb = unoBtn.colors;
            uCb.disabledColor = new Color(0.92f, 0.90f, 0.94f, 0.94f);
            unoBtn.colors = uCb;

            // 3. Play Card Button (Stacked right above DRAW beside UNO! orb)
            GameObject playGO = new GameObject("Btn_PlayCard");
            playGO.layer = 5;
            playGO.transform.SetParent(dockGO.transform, false);
            RectTransform pRect = playGO.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 1f);
            pRect.anchorMax = new Vector2(0f, 1f);
            pRect.pivot = new Vector2(0f, 1f);
            pRect.anchoredPosition = new Vector2(0f, -6f);
            pRect.sizeDelta = new Vector2(258f, 78f);

            Image pImg = playGO.AddComponent<Image>();
            pImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
            pImg.type = Image.Type.Sliced;
            pImg.color = Color.white;

            GameObject ptGO = new GameObject("Txt");
            ptGO.layer = 5;
            ptGO.transform.SetParent(playGO.transform, false);
            RectTransform ptRect = ptGO.AddComponent<RectTransform>();
            ptRect.anchorMin = Vector2.zero; ptRect.anchorMax = Vector2.one;
            ptRect.offsetMin = new Vector2(16f, 6f); ptRect.offsetMax = new Vector2(-16f, -4f);
            TextMeshProUGUI ptTxt = CreateTextMeshPro(ptGO);
            ptTxt.text = "PLAY CARD";
            ptTxt.fontSize = 24f; ptTxt.fontStyle = FontStyles.Bold;
            ptTxt.color = Color.white; ptTxt.alignment = TextAlignmentOptions.Center;

            Button playBtn = playGO.AddComponent<Button>();
            ColorBlock pCb = playBtn.colors;
            pCb.disabledColor = new Color(0.86f, 0.90f, 0.96f, 0.92f);
            playBtn.colors = pCb;

            SerializedObject soDock = new SerializedObject(dockView);
            soDock.FindProperty("_drawButton").objectReferenceValue = drawBtn;
            soDock.FindProperty("_drawButtonText").objectReferenceValue = dtTxt;
            soDock.FindProperty("_unoButton").objectReferenceValue = unoBtn;
            soDock.FindProperty("_unoButtonText").objectReferenceValue = utTxt;
            soDock.FindProperty("_playButton").objectReferenceValue = playBtn;
            soDock.FindProperty("_playButtonText").objectReferenceValue = ptTxt;
            soDock.ApplyModifiedProperties();

            return dockView;
        }

        private static TextMeshProUGUI CreateTextMeshPro(GameObject go)
        {
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (s_defaultFont != null)
            {
                tmp.font = s_defaultFont;
            }
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CaptureGameplayView()
        {
            string scenePath = "Assets/Scenes/03_Gameplay.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGO = GameObject.Find("Main Camera");
                if (camGO != null) cam = camGO.GetComponent<Camera>();
            }

            if (cam == null)
            {
                var camGO = new GameObject("Main Camera", typeof(Camera));
                cam = camGO.GetComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.cullingMask = ~0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            cam.transform.position = new Vector3(0, 0, -10f);
            cam.transform.rotation = Quaternion.identity;

            // Ensure Canvas is set up with ScreenSpaceCamera for crisp rendering to RenderTexture
            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            CanvasScaler scaler = null;
            if (canvasGO != null)
            {
                Canvas canvas = canvasGO.GetComponent<Canvas>();
                if (canvas != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = 10f;
                }

                scaler = canvasGO.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            // Multi-Resolution Landscape Validation Targets
            var targets = new[]
            {
                new { Tag = "1920x1080", Width = 1920, Height = 1080, TopInset = 0f, BottomInset = 0f },
                new { Tag = "2337x1080", Width = 2337, Height = 1080, TopInset = 0f, BottomInset = 0f },
                new { Tag = "2400x1080", Width = 2400, Height = 1080, TopInset = 0f, BottomInset = 0f },
                new { Tag = "1440x1080", Width = 1440, Height = 1080, TopInset = 0f, BottomInset = 0f }
            };

            string artifactDir = @"C:\Users\Aviral Shukla\.gemini\antigravity\brain\ebe0d544-b973-4a40-9e4d-84e3cc5cfbd2";
            bool writeArtifacts = Directory.Exists(artifactDir);

            var saController = canvasGO != null ? canvasGO.GetComponentInChildren<SafeAreaController>() : null;
            RectTransform saRect = saController != null ? saController.GetComponent<RectTransform>() : null;

            foreach (var t in targets)
            {
                if (saRect != null)
                {
                    saRect.anchorMin = new Vector2(0f, t.BottomInset);
                    saRect.anchorMax = new Vector2(1f, 1f - t.TopInset);
                    saRect.offsetMin = Vector2.zero;
                    saRect.offsetMax = Vector2.zero;
                }

                Canvas.ForceUpdateCanvases();

                RenderTexture rt = new RenderTexture(t.Width, t.Height, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 4;
                RenderTexture prevRt = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(t.Width, t.Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, t.Width, t.Height), 0, 0);
                tex.Apply();

                cam.targetTexture = prevRt;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);

                byte[] bytes = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);

                string assetPath = $"Assets/Art/Gameplay_{t.Tag}.png";
                File.WriteAllBytes(assetPath, bytes);

                if (writeArtifacts)
                {
                    string artPath = Path.Combine(artifactDir, $"Gameplay_{t.Tag}.png");
                    File.WriteAllBytes(artPath, bytes);
                }

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

                if (t.Tag == "1920x1080")
                {
                    string mainAsset = "Assets/Art/Gameplay_GameView.png";
                    string afterAsset = "Assets/Art/Gameplay_After_Correction.png";
                    File.WriteAllBytes(mainAsset, bytes);
                    File.WriteAllBytes(afterAsset, bytes);
                    if (writeArtifacts)
                    {
                        File.WriteAllBytes(Path.Combine(artifactDir, "Gameplay_GameView.png"), bytes);
                        File.WriteAllBytes(Path.Combine(artifactDir, "Gameplay_After_Correction.png"), bytes);
                    }
                    AssetDatabase.ImportAsset(mainAsset, ImportAssetOptions.ForceUpdate);
                    AssetDatabase.ImportAsset(afterAsset, ImportAssetOptions.ForceUpdate);
                }

                Debug.Log($"[GameplayScreenBuilder] Captured {t.Tag} ({t.Width}x{t.Height}) -> {assetPath}");
            }

            // Restore Safe Area container
            if (saRect != null)
            {
                saRect.anchorMin = Vector2.zero;
                saRect.anchorMax = Vector2.one;
                saRect.offsetMin = Vector2.zero;
                saRect.offsetMax = Vector2.zero;
            }
            Canvas.ForceUpdateCanvases();
        }

        public static void GenerateTimerRingTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            float center = (size - 1) * 0.5f;
            float maxRadius = size * 0.5f;

            // Inner edge: 0.80..0.82 (100/120 = 0.8333, so 100px Avatar_Frame sits cleanly inside transparent center)
            // Outer edge: 0.96..0.98
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float rNorm = Mathf.Sqrt(dx * dx + dy * dy) / maxRadius;

                    float innerAlpha = Mathf.Clamp01((rNorm - 0.80f) / 0.02f);
                    float outerAlpha = Mathf.Clamp01((0.98f - rNorm) / 0.02f);
                    float alpha = Mathf.Min(innerAlpha, outerAlpha);

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            string path = "Assets/Art/Sprites/Sprite_TimerRing.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void GenerateBlackTableTexture()
        {
            int width = 880;
            int height = 1160;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];

            float centerX = width / 2f;
            float centerY = height / 2f;

            // VIP Rectangular Card Table with Smooth Stadium Corners
            float rOuter = 140f;
            float rBezelOuter = 132f;
            float rFelt = 106f;
            float rPinstripe = 92f;

            float wHalf = centerX - rOuter - 12f; // ~288px
            float hHalf = centerY - rOuter - 12f; // ~428px

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x - centerX);
                    float dy = Mathf.Abs(y - centerY);

                    // 2D Signed Distance to Rounded Rectangle core
                    float qx = Mathf.Max(dx - wHalf, 0f);
                    float qy = Mathf.Max(dy - hHalf, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy);

                    if (dist > rOuter)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist > rBezelOuter)
                    {
                        // Soft outer gold rim antialiasing
                        float t = Mathf.Clamp01((rOuter - dist) / (rOuter - rBezelOuter));
                        byte alpha = (byte)(t * 255);
                        pixels[y * width + x] = new Color32(245, 197, 66, alpha);
                    }
                    else if (dist > rFelt)
                    {
                        // Double Gold Metallic Bumper
                        float angle = Mathf.Atan2(dy, dx);
                        float shine = Mathf.Sin(angle * 6f) * 0.12f + 0.88f;
                        float rimT = Mathf.Clamp01((dist - rFelt) / (rBezelOuter - rFelt));

                        Color goldBase = Color.Lerp(
                            new Color(0.96f, 0.82f, 0.38f),
                            new Color(0.68f, 0.48f, 0.10f),
                            rimT
                        ) * shine;

                        // Outer gold ridge
                        if (dist > rBezelOuter - 4f)
                        {
                            goldBase = Color.Lerp(goldBase, Color.white, 0.40f);
                        }
                        // Inner gold ridge
                        else if (dist < rFelt + 4f)
                        {
                            goldBase *= 0.65f;
                        }

                        pixels[y * width + x] = (Color32)goldBase;
                    }
                    else
                    {
                        // Rich Black Velvet/Carbon Felt Center
                        float feltNorm = dist / rFelt;
                        Color feltCol = Color.Lerp(
                            new Color(0.09f, 0.11f, 0.14f), // Soft charcoal center
                            new Color(0.03f, 0.04f, 0.05f), // Deep obsidian black edge
                            feltNorm
                        );

                        // Subtle Gold Inner Pinstripe
                        float pinDist = Mathf.Abs(dist - rPinstripe);
                        if (pinDist < 1.8f)
                        {
                            float pinAlpha = 1f - (pinDist / 1.8f);
                            feltCol = Color.Lerp(feltCol, new Color(0.96f, 0.82f, 0.38f), pinAlpha * 0.45f);
                        }

                        // Inner Bezel Drop Shadow on felt
                        if (dist > rFelt - 16f)
                        {
                            float shadowT = (dist - (rFelt - 16f)) / 16f;
                            feltCol *= Mathf.Lerp(1f, 0.40f, shadowT);
                        }

                        pixels[y * width + x] = (Color32)feltCol;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            string path = "Assets/Art/Sprites/Table_Arena_Complete.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void GenerateNavyBackgroundTexture()
        {
            int width = 1920;
            int height = 1080;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];

            Vector2 center = new Vector2(960f, 540f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - center.x) / 960f;
                    float dy = (y - center.y) / 540f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Pure Luxury Navy Blue gradient
                    Color navyCenter = new Color(0.06f, 0.18f, 0.32f); // Vibrant sapphire navy
                    Color navyEdge = new Color(0.02f, 0.05f, 0.10f);   // Deep midnight navy

                    Color col = Color.Lerp(navyCenter, navyEdge, Mathf.Clamp01(dist * 0.95f));

                    float topVignette = Mathf.Clamp01((height - y) / 360f);
                    if (topVignette < 1f) col *= Mathf.Lerp(0.5f, 1f, topVignette);

                    float botVignette = Mathf.Clamp01(y / 400f);
                    if (botVignette < 1f) col *= Mathf.Lerp(0.4f, 1f, botVignette);

                    pixels[y * width + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            string path = "Assets/Art/Sprites/Arena_Background_Luxury.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
