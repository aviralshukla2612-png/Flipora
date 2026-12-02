using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Core;
using Flipora.UI;
using Flipora.UI.Theme;
using Flipora.Navigation;
using Flipora.Audio;

namespace Flipora.EditorTools
{
    public static class RuntimeVerificationTests
    {
        private static int s_passedTests = 0;
        private static int s_failedTests = 0;
        private static List<string> s_testLogs = new List<string>();

        private static void Assert(bool condition, string testName, string details = "")
        {
            if (condition)
            {
                s_passedTests++;
                string msg = $"[PASS] {testName}";
                s_testLogs.Add(msg);
                Debug.Log(msg);
            }
            else
            {
                s_failedTests++;
                string msg = $"[FAIL] {testName}: {details}";
                s_testLogs.Add(msg);
                Debug.LogError(msg);
            }
        }

        [MenuItem("FLIPORA/Tests/Run Runtime Verification Tests")]
        public static void RunAllTests()
        {
            s_passedTests = 0;
            s_failedTests = 0;
            s_testLogs.Clear();

            Debug.Log("==================================================");
            Debug.Log("FLIPORA PHASE 3 RUNTIME INTEGRATION TEST SUITE");
            Debug.Log("==================================================");

            // 1. Ensure scenes are configured
            SceneSetupUtility.ConfigureAllScenes();

            // 2. Execute test suites
            TestBootScene();
            TestUIScenes();
            TestNavigationManager();
            TestPopupManager();
            TestBackButtonPriority();
            TestAudioManager();
            TestSafeAreaCalculations();

            Debug.Log("==================================================");
            Debug.Log($"TEST EXECUTION FINISHED: {s_passedTests} PASSED, {s_failedTests} FAILED.");
            Debug.Log("==================================================");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(s_failedTests > 0 ? 1 : 0);
            }
        }

        private static void TestBootScene()
        {
            Debug.Log("\n--- Test Suite 1: 00_Boot Scene Verification ---");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/00_Boot.unity", OpenSceneMode.Single);

            GameObject bootGO = GameObject.Find("[AppBootstrapper]");
            Assert(bootGO != null, "BootScene: [AppBootstrapper] GameObject exists");

            if (bootGO != null)
            {
                var bootstrapper = bootGO.GetComponent<AppBootstrapper>();
                Assert(bootstrapper != null, "BootScene: AppBootstrapper component attached");

                var sceneLoader = bootGO.GetComponent<SceneLoader>();
                Assert(sceneLoader != null, "BootScene: SceneLoader component attached");

                var audioManager = bootGO.GetComponent<AudioManager>();
                Assert(audioManager != null, "BootScene: AudioManager component attached");

                SerializedObject so = new SerializedObject(bootstrapper);
                string nextScene = so.FindProperty("_nextScene").stringValue;
                Assert(nextScene == SceneNames.Auth, "BootScene: Target next scene is 01_Auth", $"Got '{nextScene}'");

                bool autoLoad = so.FindProperty("_autoLoadNextScene").boolValue;
                Assert(autoLoad == true, "BootScene: Auto-load next scene is enabled");

                var slRef = so.FindProperty("_sceneLoader").objectReferenceValue;
                Assert(slRef != null, "BootScene: SceneLoader wired to AppBootstrapper");

                var amRef = so.FindProperty("_audioManager").objectReferenceValue;
                Assert(amRef != null, "BootScene: AudioManager wired to AppBootstrapper");
            }
        }

        private static void TestUIScenes()
        {
            Debug.Log("\n--- Test Suite 2: UI Scenes Configuration ---");
            string[] scenes = { SceneNames.Auth, SceneNames.MainMenu, SceneNames.Gameplay };

            foreach (string sceneName in scenes)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{sceneName}.unity", OpenSceneMode.Single);

                GameObject canvasGO = GameObject.Find("[UI_Canvas]");
                Assert(canvasGO != null, $"{sceneName}: [UI_Canvas] root exists");

                if (canvasGO != null)
                {
                    var scaler = canvasGO.GetComponent<CanvasScaler>();
                    Assert(scaler != null, $"{sceneName}: CanvasScaler attached");
                    if (scaler != null)
                    {
                        Assert(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize, $"{sceneName}: CanvasScaler mode is ScaleWithScreenSize");
                        Assert(scaler.referenceResolution == new Vector2(1920, 1080), $"{sceneName}: Reference resolution is 1920x1080");
                        Assert(Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f), $"{sceneName}: Match width/height is 0.5");
                    }

                    var nav = canvasGO.GetComponent<NavigationManager>();
                    Assert(nav != null, $"{sceneName}: NavigationManager attached");

                    var screenMgr = canvasGO.GetComponent<ScreenManager>();
                    Assert(screenMgr != null, $"{sceneName}: ScreenManager attached");

                    var popupMgr = canvasGO.GetComponent<PopupManager>();
                    Assert(popupMgr != null, $"{sceneName}: PopupManager attached");

                    var themeMgr = canvasGO.GetComponent<UIThemeManager>();
                    Assert(themeMgr != null, $"{sceneName}: UIThemeManager attached");

                    Transform safeArea = canvasGO.transform.Find("SafeAreaContainer");
                    Assert(safeArea != null, $"{sceneName}: SafeAreaContainer exists");
                    if (safeArea != null)
                    {
                        var safeCtrl = safeArea.GetComponent<SafeAreaController>();
                        Assert(safeCtrl != null, $"{sceneName}: SafeAreaController attached to container");
                    }

                    Transform popupRoot = canvasGO.transform.Find("PopupRoot");
                    Assert(popupRoot != null, $"{sceneName}: PopupRoot exists");
                    if (popupRoot != null)
                    {
                        Transform scrim = popupRoot.Find("ModalScrim");
                        Assert(scrim != null, $"{sceneName}: ModalScrim exists");
                    }
                }
            }
        }

        private static void TestNavigationManager()
        {
            Debug.Log("\n--- Test Suite 3: Navigation System Unit Tests ---");

            GameObject testHost = new GameObject("NavTestHost");
            var nav = testHost.AddComponent<NavigationManager>();
            var screenMgr = testHost.AddComponent<ScreenManager>();

            // Create mock test screens
            var s1 = CreateMockScreen("Home", testHost.transform);
            var s2 = CreateMockScreen("Friends", testHost.transform);
            var s3 = CreateMockScreen("Settings", testHost.transform);

            screenMgr.RegisterScreen(s1);
            screenMgr.RegisterScreen(s2);
            screenMgr.RegisterScreen(s3);

            // Test 1: Initial navigation
            bool nav1 = nav.NavigateTo("Home");
            Assert(nav1 == true, "Nav: NavigateTo Home succeeds");
            Assert(nav.CurrentScreenId == "Home", "Nav: CurrentScreenId is Home");
            Assert(s1.IsVisible, "Nav: Home screen is visible");
            Assert(nav.HistoryCount == 0, "Nav: Initial screen has 0 history count");

            // Test 2: Push navigation
            bool nav2 = nav.NavigateTo("Friends");
            Assert(nav2 == true, "Nav: NavigateTo Friends succeeds");
            Assert(nav.CurrentScreenId == "Friends", "Nav: CurrentScreenId is Friends");
            Assert(s2.IsVisible, "Nav: Friends screen is visible");
            Assert(!s1.IsVisible, "Nav: Home screen is hidden");
            Assert(nav.HistoryCount == 1, "Nav: History count is 1 after pushing Friends");

            // Test 3: Duplicate navigation prevention
            bool navDup = nav.NavigateTo("Friends");
            Assert(navDup == false, "Nav: Duplicate NavigateTo to active screen is rejected");
            Assert(nav.HistoryCount == 1, "Nav: History count unchanged after duplicate attempt");

            // Test 4: Back navigation
            bool navBack = nav.NavigateBack();
            Assert(navBack == true, "Nav: NavigateBack succeeds");
            Assert(nav.CurrentScreenId == "Home", "Nav: Restored screen is Home");
            Assert(s1.IsVisible, "Nav: Home is visible again");
            Assert(!s2.IsVisible, "Nav: Friends is hidden again");
            Assert(nav.HistoryCount == 0, "Nav: History count is 0 after back");

            // Test 5: CanGoBack guard
            bool navBackEmpty = nav.NavigateBack();
            Assert(navBackEmpty == false, "Nav: NavigateBack on empty history is rejected");

            // Test 6: Replace navigation
            bool rep = nav.Replace("Settings");
            Assert(rep == true, "Nav: Replace succeeds");
            Assert(nav.CurrentScreenId == "Settings", "Nav: CurrentScreenId replaced to Settings");
            Assert(nav.HistoryCount == 0, "Nav: Replace does not push to history");

            // Cleanup
            UnityEngine.Object.DestroyImmediate(testHost);
        }

        private static void TestPopupManager()
        {
            Debug.Log("\n--- Test Suite 4: Popup System Unit Tests ---");

            GameObject testHost = new GameObject("PopupTestHost");
            var popupMgr = testHost.AddComponent<PopupManager>();

            GameObject popupRoot = new GameObject("PopupRoot");
            popupRoot.transform.SetParent(testHost.transform);

            GameObject scrimGO = new GameObject("ModalScrim");
            scrimGO.transform.SetParent(popupRoot.transform);
            var scrimImg = scrimGO.AddComponent<Image>();
            var scrimBtn = scrimGO.AddComponent<Button>();

            // Setup mock popups
            var p1 = CreateMockPopup(PopupIds.ExitMatch, popupRoot.transform, closeOnScrim: true, closeOnBack: true);
            var p2 = CreateMockPopup(PopupIds.Settings, popupRoot.transform, closeOnScrim: false, closeOnBack: true);

            SerializedObject so = new SerializedObject(popupMgr);
            so.FindProperty("_popupRoot").objectReferenceValue = popupRoot.transform;
            so.FindProperty("_scrimImage").objectReferenceValue = scrimImg;
            so.FindProperty("_scrimButton").objectReferenceValue = scrimBtn;
            so.ApplyModifiedProperties();

            popupMgr.RegisterPopup(p1);
            popupMgr.RegisterPopup(p2);

            // Test 1: Open popup
            bool open1 = popupMgr.OpenPopup(PopupIds.ExitMatch);
            Assert(open1 == true, "Popup: Open ExitMatch succeeds");
            Assert(p1.IsVisible, "Popup: ExitMatch is visible");
            Assert(popupMgr.HasActivePopups, "Popup: HasActivePopups is true");
            Assert(popupMgr.ActivePopupCount == 1, "Popup: ActivePopupCount is 1");
            Assert(popupMgr.TopPopup == p1, "Popup: TopPopup is ExitMatch");
            Assert(scrimGO.activeSelf, "Popup: Scrim is activated");

            // Test 2: Duplicate open prevention
            bool openDup = popupMgr.OpenPopup(PopupIds.ExitMatch);
            Assert(openDup == false, "Popup: Duplicate popup opening rejected");
            Assert(popupMgr.ActivePopupCount == 1, "Popup: Count unchanged after duplicate attempt");

            // Test 3: Multiple popup stacking
            bool open2 = popupMgr.OpenPopup(PopupIds.Settings);
            Assert(open2 == true, "Popup: Open Settings on top of ExitMatch succeeds");
            Assert(popupMgr.ActivePopupCount == 2, "Popup: ActivePopupCount is 2");
            Assert(popupMgr.TopPopup == p2, "Popup: TopPopup is now Settings");

            // Test 4: Scrim tap dismissal check (Settings has closeOnScrim = false)
            // Simulating scrim tap
            scrimBtn.onClick.Invoke();
            Assert(popupMgr.TopPopup == p2, "Popup: Settings with closeOnScrim=false was not dismissed by scrim");

            // Test 5: Back-button dismissal (Settings has closeOnBack = true)
            bool backDismiss = popupMgr.DismissTopPopup();
            Assert(backDismiss == true, "Popup: DismissTopPopup dismissed Settings");
            Assert(popupMgr.ActivePopupCount == 1, "Popup: Count returned to 1");
            Assert(popupMgr.TopPopup == p1, "Popup: Restored ExitMatch as top popup");

            // Test 6: Scrim tap on ExitMatch (closeOnScrim = true)
            scrimBtn.onClick.Invoke();
            Assert(!popupMgr.HasActivePopups, "Popup: ExitMatch dismissed by scrim tap");
            Assert(!scrimGO.activeSelf, "Popup: Scrim deactivated when all popups closed");

            // Cleanup
            UnityEngine.Object.DestroyImmediate(testHost);
        }

        private static void TestBackButtonPriority()
        {
            Debug.Log("\n--- Test Suite 5: Back Button Priority Tests ---");

            GameObject testHost = new GameObject("BackPriorityHost");
            var nav = testHost.AddComponent<NavigationManager>();
            var screenMgr = testHost.AddComponent<ScreenManager>();
            var popupMgr = testHost.AddComponent<PopupManager>();

            var s1 = CreateMockScreen("Lobby", testHost.transform);
            var s2 = CreateMockScreen("Room", testHost.transform);
            screenMgr.RegisterScreen(s1);
            screenMgr.RegisterScreen(s2);

            nav.NavigateTo("Lobby");
            nav.NavigateTo("Room");

            GameObject popupRoot = new GameObject("PopupRoot");
            popupRoot.transform.SetParent(testHost.transform);
            GameObject scrimGO = new GameObject("ModalScrim");
            scrimGO.transform.SetParent(popupRoot.transform);
            var scrimImg = scrimGO.AddComponent<Image>();
            var scrimBtn = scrimGO.AddComponent<Button>();

            SerializedObject so = new SerializedObject(popupMgr);
            so.FindProperty("_popupRoot").objectReferenceValue = popupRoot.transform;
            so.FindProperty("_scrimImage").objectReferenceValue = scrimImg;
            so.FindProperty("_scrimButton").objectReferenceValue = scrimBtn;
            so.ApplyModifiedProperties();

            var p = CreateMockPopup("ConfirmLeave", popupRoot.transform, closeOnScrim: true, closeOnBack: true);
            popupMgr.RegisterPopup(p);

            // Open popup over "Room" screen
            popupMgr.OpenPopup("ConfirmLeave");
            Assert(popupMgr.HasActivePopups, "BackPriority: Popup open over Room screen");
            Assert(nav.CurrentScreenId == "Room", "BackPriority: Active screen is still Room");

            // Call HandleBackInput via reflection
            var method = typeof(NavigationManager).GetMethod("HandleBackInput", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(nav, null);

            // Verified: Top popup must be closed, but screen navigation stack must NOT have navigated back yet
            Assert(!popupMgr.HasActivePopups, "BackPriority: Top popup was dismissed first by back button");
            Assert(nav.CurrentScreenId == "Room", "BackPriority: Screen remained on Room (did NOT navigate back to Lobby prematurely)");

            // Second back press should now navigate screen back to Lobby
            method.Invoke(nav, null);
            Assert(nav.CurrentScreenId == "Lobby", "BackPriority: Subsequent back press navigated screen back to Lobby");

            // Cleanup
            UnityEngine.Object.DestroyImmediate(testHost);
        }

        private static void TestAudioManager()
        {
            Debug.Log("\n--- Test Suite 6: Audio System & Persistence Tests ---");

            GameObject audioHost = new GameObject("AudioHost");
            var audioMgr = audioHost.AddComponent<AudioManager>();

            // Test volume setting and clamping
            audioMgr.SetMasterVolume(0.65f);
            Assert(Mathf.Approximately(audioMgr.MasterVolume, 0.65f), "Audio: Master volume updated to 0.65");
            Assert(Mathf.Approximately(PlayerPrefs.GetFloat("FLIPORA_MasterVolume"), 0.65f), "Audio: Master volume persisted in PlayerPrefs");

            audioMgr.SetMusicVolume(0.45f);
            Assert(Mathf.Approximately(audioMgr.MusicVolume, 0.45f), "Audio: Music volume updated to 0.45");
            Assert(Mathf.Approximately(PlayerPrefs.GetFloat("FLIPORA_MusicVolume"), 0.45f), "Audio: Music volume persisted in PlayerPrefs");

            audioMgr.SetSFXVolume(0.85f);
            Assert(Mathf.Approximately(audioMgr.SFXVolume, 0.85f), "Audio: SFX volume updated to 0.85");
            Assert(Mathf.Approximately(PlayerPrefs.GetFloat("FLIPORA_SFXVolume"), 0.85f), "Audio: SFX volume persisted in PlayerPrefs");

            audioMgr.SetMuted(true);
            Assert(audioMgr.IsMuted == true, "Audio: Mute enabled");
            Assert(PlayerPrefs.GetInt("FLIPORA_IsMuted") == 1, "Audio: Mute persisted in PlayerPrefs");

            audioMgr.SetMuted(false);
            Assert(audioMgr.IsMuted == false, "Audio: Mute disabled");

            // Cleanup
            UnityEngine.Object.DestroyImmediate(audioHost);
        }

        private static void TestSafeAreaCalculations()
        {
            Debug.Log("\n--- Test Suite 7: Safe Area Calculations ---");

            GameObject host = new GameObject("SafeAreaHost");
            var rectTransform = host.AddComponent<RectTransform>();
            var safeCtrl = host.AddComponent<SafeAreaController>();

            // Test 1: Standard full screen (no notch, 1920x1080 landscape)
            Rect standardScreen = new Rect(0, 0, 1920, 1080);
            CallApplySafeArea(safeCtrl, standardScreen, 1920, 1080);
            Assert(rectTransform.anchorMin == Vector2.zero, "SafeArea: Standard screen anchorMin is (0,0)");
            Assert(rectTransform.anchorMax == Vector2.one, "SafeArea: Standard screen anchorMax is (1,1)");

            // Test 2: Landscape notched phone (side cutout 68px left/right, bottom bar 28px at 2340x1080)
            Rect notchScreen = new Rect(68, 28, 2340 - 136, 1080 - 28);
            CallApplySafeArea(safeCtrl, notchScreen, 2340, 1080);
            float expectedBottom = 28f / 1080f;
            float expectedLeft = 68f / 2340f;
            Assert(Mathf.Approximately(rectTransform.anchorMin.y, expectedBottom), "SafeArea: Bottom inset calculated accurately", $"Got {rectTransform.anchorMin.y}, expected {expectedBottom}");
            Assert(Mathf.Approximately(rectTransform.anchorMin.x, expectedLeft), "SafeArea: Left cutout inset calculated accurately", $"Got {rectTransform.anchorMin.x}, expected {expectedLeft}");

            // Cleanup
            UnityEngine.Object.DestroyImmediate(host);
        }

        #region Helper Mock Classes

        private static MockScreen CreateMockScreen(string id, Transform parent)
        {
            GameObject go = new GameObject($"Screen_{id}");
            go.transform.SetParent(parent);
            go.AddComponent<CanvasGroup>();
            var screen = go.AddComponent<MockScreen>();
            SerializedObject so = new SerializedObject(screen);
            so.FindProperty("_screenId").stringValue = id;
            so.ApplyModifiedProperties();
            return screen;
        }

        private static MockPopup CreateMockPopup(string id, Transform parent, bool closeOnScrim, bool closeOnBack)
        {
            GameObject go = new GameObject($"Popup_{id}");
            go.transform.SetParent(parent);
            go.AddComponent<CanvasGroup>();
            var popup = go.AddComponent<MockPopup>();
            SerializedObject so = new SerializedObject(popup);
            so.FindProperty("_popupId").stringValue = id;
            so.FindProperty("_closeOnScrimTap").boolValue = closeOnScrim;
            so.FindProperty("_closeOnBack").boolValue = closeOnBack;
            so.ApplyModifiedProperties();
            return popup;
        }

        private static void CallApplySafeArea(SafeAreaController ctrl, Rect safeArea, int width, int height)
        {
            var method = typeof(SafeAreaController).GetMethod("ApplySafeArea", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(ctrl, new object[] { safeArea, width, height });
        }

        private class MockScreen : BaseScreen { }
        private class MockPopup : BasePopup { }

        #endregion
    }
}
