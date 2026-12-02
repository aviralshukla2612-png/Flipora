using System.IO;
using UnityEditor;
using UnityEditor.Build;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using Flipora.Core;
using Flipora.UI;
using Flipora.UI.Theme;
using Flipora.UI.Auth;
using Flipora.Navigation;
using Flipora.Audio;

namespace Flipora.EditorTools
{
    /// <summary>
    /// Automated setup utility for configuring FLIPORA scenes with
    /// core runtime systems, canvases, safe areas, and popup managers.
    /// </summary>
    public static class SceneSetupUtility
    {
        [InitializeOnLoadMethod]
        [MenuItem("FLIPORA/Setup/Enforce Player Settings & Splash Logo")]
        public static void EnforceInputSystemNew()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject playerSettings = new SerializedObject(assets[0]);
                bool modified = false;

                SerializedProperty prop = playerSettings.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue != 2)
                {
                    prop.intValue = 2; // 2 = Both (New Input System + Legacy Input Manager)
                    modified = true;
                    Debug.Log("[FLIPORA] Enforced PlayerSettings.activeInputHandler to Both (2).");
                }

                SerializedProperty unitySplashLogo = playerSettings.FindProperty("m_ShowUnitySplashLogo");
                if (unitySplashLogo != null && unitySplashLogo.boolValue)
                {
                    unitySplashLogo.boolValue = false;
                    modified = true;
                    Debug.Log("[FLIPORA] Disabled Unity Splash Logo (m_ShowUnitySplashLogo = false).");
                }

                SerializedProperty unitySplashScreen = playerSettings.FindProperty("m_ShowUnitySplashScreen");
                if (unitySplashScreen != null && unitySplashScreen.boolValue)
                {
                    unitySplashScreen.boolValue = false;
                    modified = true;
                    Debug.Log("[FLIPORA] Disabled Unity Splash Screen (m_ShowUnitySplashScreen = false).");
                }

                // Configure App Icon (Launcher Icon for Android Adaptive + Round/Legacy & Desktop)
                var logoTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Animations/logo.png");
                var adaptiveBgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Animations/logo_adaptive_bg.png");
                var adaptiveFgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Animations/logo_adaptive_fg.png");
                if (logoTex != null)
                {
                    var defaultIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
                    if (defaultIcons == null || defaultIcons.Length == 0 || defaultIcons[0] != logoTex)
                    {
                        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { logoTex }, IconKind.Any);
                        PlayerSettings.SetIcons(NamedBuildTarget.Android, new Texture2D[] { logoTex }, IconKind.Any);
                        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new Texture2D[] { logoTex }, IconKind.Any);
                        modified = true;
                        Debug.Log("[FLIPORA] Configured logo.png as application icon for Unknown, Android, and Standalone targets.");
                    }

#if UNITY_ANDROID
#pragma warning disable CS0618 // Keep Round & Legacy Android pre-8.0 slots populated alongside Adaptive
                    if (SetAndroidIconsIfNeeded(AndroidPlatformIconKind.Round, logoTex))
                        modified = true;
                    if (SetAndroidIconsIfNeeded(AndroidPlatformIconKind.Legacy, logoTex))
                        modified = true;
#pragma warning restore CS0618
                    if (adaptiveBgTex != null && adaptiveFgTex != null)
                    {
                        if (SetAndroidIconsIfNeeded(AndroidPlatformIconKind.Adaptive, adaptiveBgTex, adaptiveFgTex))
                            modified = true;
                    }
#endif
                }

                if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation ||
                    PlayerSettings.allowedAutorotateToPortrait ||
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown ||
                    !PlayerSettings.allowedAutorotateToLandscapeLeft ||
                    !PlayerSettings.allowedAutorotateToLandscapeRight)
                {
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                    PlayerSettings.allowedAutorotateToPortrait = false;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                    PlayerSettings.allowedAutorotateToLandscapeRight = true;
                    modified = true;
                    Debug.Log("[FLIPORA] Enforced Landscape-only AutoRotation across PlayerSettings.");
                }

                if (modified)
                {
                    playerSettings.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                }
            }
        }

#if UNITY_ANDROID
        private static bool SetAndroidIconsIfNeeded(PlatformIconKind kind, params Texture2D[] desired)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (icons == null || icons.Length == 0)
                return false;

            bool needsUpdate = false;
            for (int i = 0; i < icons.Length; i++)
            {
                var current = icons[i].GetTextures();
                if (current == null || current.Length != desired.Length)
                {
                    needsUpdate = true;
                    break;
                }
                for (int t = 0; t < desired.Length; t++)
                {
                    if (current[t] != desired[t])
                    {
                        needsUpdate = true;
                        break;
                    }
                }
                if (needsUpdate) break;
            }

            if (!needsUpdate)
                return false;

            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].SetTextures(desired);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            Debug.Log($"[FLIPORA] Configured Android {kind} launcher icons ({desired.Length} layer(s)).");
            return true;
        }
#endif

        [MenuItem("FLIPORA/Testing/Add 1 Lakh Coins (+1,00,000)")]
        public static void AddTestOneLakhCoins()
        {
            GameModeContext.AddCoins(100000);
            var home = UnityEngine.Object.FindFirstObjectByType<Flipora.UI.Home.HomeScreenView>();
            if (home != null) home.PopulateDefaultData();
            Debug.Log($"[FLIPORA] Added +1,00,000 test coins to {GameModeContext.Username}. New balance: {GameModeContext.FormatIndianCoins(GameModeContext.Coins)} Coins.");
        }

        [MenuItem("FLIPORA/Setup/Fix Boot and Auth Flow")]
        public static void FixBootAndAuthFlow()
        {
            ConfigureBootScene();
            ConfigureAuthScene();
            Debug.Log("[SceneSetupUtility] Boot and Auth flow fixed successfully.");
        }

        [MenuItem("FLIPORA/Setup/Configure All Scenes")]
        public static void ConfigureAllScenes()
        {
            ConfigureBootScene();
            ConfigureAuthScene();
            ConfigureUIScene(SceneNames.MainMenu);
            ConfigureUIScene(SceneNames.Gameplay);

            Debug.Log("[SceneSetupUtility] All scenes configured successfully.");
        }

        public static void ConfigureBootScene()
        {
            string scenePath = "Assets/Scenes/00_Boot.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Fix Camera background color to Deep Navy
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            }

            // Find or create [AppBootstrapper]
            GameObject bootGO = GameObject.Find("[AppBootstrapper]");
            if (bootGO == null)
            {
                bootGO = new GameObject("[AppBootstrapper]");
            }

            var bootstrapper = bootGO.GetComponent<AppBootstrapper>();
            if (bootstrapper == null)
            {
                bootstrapper = bootGO.AddComponent<AppBootstrapper>();
            }

            var sceneLoader = bootGO.GetComponent<SceneLoader>();
            if (sceneLoader == null)
            {
                sceneLoader = bootGO.AddComponent<SceneLoader>();
            }

            var audioManager = bootGO.GetComponent<AudioManager>();
            if (audioManager == null)
            {
                audioManager = bootGO.AddComponent<AudioManager>();
            }

            // Wire references via SerializedObject to persist in scene YAML
            SerializedObject so = new SerializedObject(bootstrapper);
            so.FindProperty("_nextScene").stringValue = SceneNames.Auth;
            so.FindProperty("_autoLoadNextScene").boolValue = true;
            so.FindProperty("_minBootDuration").floatValue = 0.5f;
            so.FindProperty("_sceneLoader").objectReferenceValue = sceneLoader;
            so.FindProperty("_audioManager").objectReferenceValue = audioManager;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SceneSetupUtility] Configured 00_Boot.unity.");
        }

        public static void ConfigureAuthScene()
        {
            ConfigureUIScene(SceneNames.Auth);

            string scenePath = "Assets/Scenes/01_Auth.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Fix Camera background color to Deep Navy
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            }

            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            if (canvasGO != null)
            {
                // Ensure AuthFlowController exists and waits for interactive user selection
                var authFlow = canvasGO.GetComponent<AuthFlowController>();
                if (authFlow == null)
                {
                    authFlow = canvasGO.AddComponent<AuthFlowController>();
                }
                SerializedObject soAuth = new SerializedObject(authFlow);
                var delayProp = soAuth.FindProperty("_autoAdvanceDelay");
                if (delayProp != null) delayProp.floatValue = 0f;
                soAuth.ApplyModifiedProperties();

                // Build clean 16:9 Landscape Login Gate in ScreenRoot
                Transform safeTransform = canvasGO.transform.Find("SafeAreaContainer");
                if (safeTransform != null)
                {
                    Transform screenRoot = safeTransform.Find("ScreenRoot");
                    if (screenRoot != null)
                    {
                        for (int i = screenRoot.childCount - 1; i >= 0; i--)
                        {
                            Object.DestroyImmediate(screenRoot.GetChild(i).gameObject);
                        }
                        AuthFlowController.BuildLoginHierarchy(screenRoot, authFlow, out _);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SceneSetupUtility] Configured 01_Auth.unity with AuthFlowController & SplashView.");
        }

        public static void ConfigureUIScene(string sceneName)
        {
            string scenePath = $"Assets/Scenes/{sceneName}.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // 0. Ensure Main Camera exists in every UI scene with Deep Navy background
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGO = GameObject.Find("Main Camera");
                if (camGO != null)
                {
                    mainCam = camGO.GetComponent<Camera>();
                }
            }

            if (mainCam == null)
            {
                GameObject camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                mainCam = camGO.AddComponent<Camera>();
                camGO.transform.position = new Vector3(0, 0, -10f);
                camGO.transform.rotation = Quaternion.identity;
            }

            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5f;
            mainCam.nearClipPlane = 0.1f;
            mainCam.farClipPlane = 1000f;
            mainCam.depth = -1f;

            if (mainCam.GetComponent<AudioListener>() == null && Object.FindFirstObjectByType<AudioListener>() == null)
            {
                mainCam.gameObject.AddComponent<AudioListener>();
            }

            // 1. Ensure EventSystem exists with robust Input handling
            EventSystem existingES = Object.FindFirstObjectByType<EventSystem>();
            if (existingES == null)
            {
                GameObject es = new GameObject("EventSystem");
                existingES = es.AddComponent<EventSystem>();
            }

            var inputModule = existingES.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = existingES.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            try
            {
                inputModule.AssignDefaultActions();
            }
            catch { }

            // Clean up legacy StandaloneInputModule to avoid InvalidOperationException with New Input System
            var legacyModule = existingES.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Object.DestroyImmediate(legacyModule, true);
            }

            // 2. Find or create root Canvas
            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            if (canvasGO == null)
            {
                canvasGO = new GameObject("[UI_Canvas]");
            }
            canvasGO.transform.localScale = Vector3.one;

            var canvas = canvasGO.GetComponent<Canvas>();
            if (canvas == null) canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvasGO.GetComponent<GraphicRaycaster>() == null)
            {
                canvasGO.AddComponent<GraphicRaycaster>();
            }

            // 3. UI Theme Manager
            var themeManager = canvasGO.GetComponent<UIThemeManager>();
            if (themeManager == null) themeManager = canvasGO.AddComponent<UIThemeManager>();
            var paletteAsset = AssetDatabase.LoadAssetAtPath<FliporaPalette>("Assets/Settings/Theme/FliporaDefaultPalette.asset");
            if (paletteAsset != null)
            {
                SerializedObject soTheme = new SerializedObject(themeManager);
                soTheme.FindProperty("_palette").objectReferenceValue = paletteAsset;
                soTheme.ApplyModifiedProperties();
            }

            // 4. Navigation & Screen Managers
            var navManager = canvasGO.GetComponent<NavigationManager>();
            if (navManager == null) navManager = canvasGO.AddComponent<NavigationManager>();

            var screenManager = canvasGO.GetComponent<ScreenManager>();
            if (screenManager == null) screenManager = canvasGO.AddComponent<ScreenManager>();

            // 5. Background (Full bleed, extends past safe area)
            Transform bgTransform = canvasGO.transform.Find("Background");
            GameObject bgGO = bgTransform != null ? bgTransform.gameObject : new GameObject("Background");
            bgGO.transform.SetParent(canvasGO.transform, false);
            bgGO.transform.SetAsFirstSibling();
            var bgRect = bgGO.GetComponent<RectTransform>();
            if (bgRect == null) bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGO.GetComponent<Image>();
            if (bgImg == null) bgImg = bgGO.AddComponent<Image>();
            bgImg.color = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            bgImg.raycastTarget = false; // Never block raycasts on background!
            var bgThemed = bgGO.GetComponent<ThemedGraphic>();
            if (bgThemed == null) bgThemed = bgGO.AddComponent<ThemedGraphic>();
            bgThemed.SemanticRole = SemanticColor.PrimaryBackground;

            // 6. Safe Area Container
            Transform safeTransform = canvasGO.transform.Find("SafeAreaContainer");
            GameObject safeGO = safeTransform != null ? safeTransform.gameObject : new GameObject("SafeAreaContainer");
            safeGO.transform.SetParent(canvasGO.transform, false);
            var safeRect = safeGO.GetComponent<RectTransform>();
            if (safeRect == null) safeRect = safeGO.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            var safeCtrl = safeGO.GetComponent<SafeAreaController>();
            if (safeCtrl == null) safeCtrl = safeGO.AddComponent<SafeAreaController>();

            // 7. Screen Root (Child of SafeAreaContainer)
            Transform screenRootTransform = safeGO.transform.Find("ScreenRoot");
            GameObject screenRootGO = screenRootTransform != null ? screenRootTransform.gameObject : new GameObject("ScreenRoot");
            screenRootGO.transform.SetParent(safeGO.transform, false);
            var screenRootRect = screenRootGO.GetComponent<RectTransform>();
            if (screenRootRect == null) screenRootRect = screenRootGO.AddComponent<RectTransform>();
            screenRootRect.anchorMin = Vector2.zero;
            screenRootRect.anchorMax = Vector2.one;
            screenRootRect.offsetMin = Vector2.zero;
            screenRootRect.offsetMax = Vector2.zero;

            // 8. Popup Root & Scrim
            Transform popupRootTransform = canvasGO.transform.Find("PopupRoot");
            GameObject popupRootGO = popupRootTransform != null ? popupRootTransform.gameObject : new GameObject("PopupRoot");
            popupRootGO.transform.SetParent(canvasGO.transform, false);
            var popupRootRect = popupRootGO.GetComponent<RectTransform>();
            if (popupRootRect == null) popupRootRect = popupRootGO.AddComponent<RectTransform>();
            popupRootRect.anchorMin = Vector2.zero;
            popupRootRect.anchorMax = Vector2.one;
            popupRootRect.offsetMin = Vector2.zero;
            popupRootRect.offsetMax = Vector2.zero;

            Transform scrimTransform = popupRootGO.transform.Find("ModalScrim");
            GameObject scrimGO = scrimTransform != null ? scrimTransform.gameObject : new GameObject("ModalScrim");
            scrimGO.transform.SetParent(popupRootGO.transform, false);
            var scrimRect = scrimGO.GetComponent<RectTransform>();
            if (scrimRect == null) scrimRect = scrimGO.AddComponent<RectTransform>();
            scrimRect.anchorMin = Vector2.zero;
            scrimRect.anchorMax = Vector2.one;
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;
            var scrimImg = scrimGO.GetComponent<Image>();
            if (scrimImg == null) scrimImg = scrimGO.AddComponent<Image>();
            scrimImg.color = FliporaPalette.ColorFromHex(FliporaPalette.HexScrim);
            var scrimBtn = scrimGO.GetComponent<Button>();
            if (scrimBtn == null) scrimBtn = scrimGO.AddComponent<Button>();
            scrimGO.SetActive(false);

            // 9. Popup Manager wiring
            var popupManager = canvasGO.GetComponent<PopupManager>();
            if (popupManager == null) popupManager = canvasGO.AddComponent<PopupManager>();
            SerializedObject soPopup = new SerializedObject(popupManager);
            soPopup.FindProperty("_popupRoot").objectReferenceValue = popupRootGO.transform;
            soPopup.FindProperty("_scrimImage").objectReferenceValue = scrimImg;
            soPopup.FindProperty("_scrimButton").objectReferenceValue = scrimBtn;
            soPopup.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SceneSetupUtility] Configured {sceneName}.unity.");
        }
    }
}
