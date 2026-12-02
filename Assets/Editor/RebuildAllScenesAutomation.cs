using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Flipora.Core;
using Flipora.UI;
using Flipora.UI.Auth;
using Flipora.UI.Theme;
using Flipora.Navigation;

namespace Flipora.EditorTools
{
    [InitializeOnLoad]
    public static class RebuildAllScenesAutomation
    {
        private const string TriggerFilePath = "scratch/trigger_rebuild.flag";
        private const string StatusFilePath = "scratch/rebuild_status.txt";

        private static double s_nextPollTime;

        static RebuildAllScenesAutomation()
        {
            EditorApplication.delayCall += CheckAndRunRebuild;
            EditorApplication.update -= PollRebuildTrigger;
            EditorApplication.update += PollRebuildTrigger;
        }

        private static void PollRebuildTrigger()
        {
            if (EditorApplication.timeSinceStartup < s_nextPollTime) return;
            s_nextPollTime = EditorApplication.timeSinceStartup + 1.2;

            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            if (File.Exists(TriggerFilePath))
            {
                CheckAndRunRebuild();
            }
        }

        [MenuItem("FLIPORA/Setup/Execute Clean Rebuild of All Scenes")]
        public static void ForceRebuild()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RebuildAllScenesAutomation] Exit Play Mode before rebuilding scenes.");
                return;
            }
            RunRebuild();
        }

        private static void CheckAndRunRebuild()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (File.Exists(TriggerFilePath))
            {
                RunRebuild();
            }
        }

        public static void EnsureHomeAndGameplaySpritesImported()
        {
            string[] dirs = new string[]
            {
                "Assets/Art/Sprites",
                "Assets/Art/Sprites/Cards",
                "Assets/Art/Sprites/Arena",
                "Assets/Art/Sprites/Cities",
                "Assets/Resources/UI",
                "Assets/Resources/UI/Cards",
                "Assets/Resources/UI/Arena",
                "Assets/Resources/UI/Avatars",
                "Assets/Resources/UI/Cities",
                "Assets/Resources/UI/Store",
                "Assets/Resources/UI/Icons",
                "Assets/Resources/UI/Premium",
                "Assets/Resources/UI/GameUI"
            };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string fullPath in Directory.GetFiles(dir, "*.png"))
                {
                    string normalizedPath = fullPath.Replace('\\', '/');
                    string file = Path.GetFileName(normalizedPath);
                    ConfigureSpriteImporter(normalizedPath, file);
                }
            }
        }

        private static void EnsureAudioClipsImportedPreloaded()
        {
            string[] audioDirs = new string[]
            {
                "Assets/Resources/Audio",
                "Assets/Art/Audio"
            };

            foreach (string dir in audioDirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string fullPath in Directory.GetFiles(dir, "*.wav"))
                {
                    string normalizedPath = fullPath.Replace('\\', '/');
                    if (Path.GetFileName(normalizedPath).StartsWith("BGM_", StringComparison.OrdinalIgnoreCase)) continue;

                    AudioImporter ai = AssetImporter.GetAtPath(normalizedPath) as AudioImporter;
                    if (ai == null)
                    {
                        AssetDatabase.ImportAsset(normalizedPath, ImportAssetOptions.ForceUpdate);
                        ai = AssetImporter.GetAtPath(normalizedPath) as AudioImporter;
                    }
                    if (ai == null) continue;

                    AudioImporterSampleSettings settings = ai.defaultSampleSettings;
                    bool dirty = false;
                    if (!settings.preloadAudioData)
                    {
                        settings.preloadAudioData = true;
                        dirty = true;
                    }
                    if (!ai.forceToMono)
                    {
                        ai.forceToMono = true;
                        dirty = true;
                    }
                    if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                    {
                        settings.loadType = AudioClipLoadType.DecompressOnLoad;
                        dirty = true;
                    }
                    if (settings.compressionFormat != AudioCompressionFormat.PCM)
                    {
                        settings.compressionFormat = AudioCompressionFormat.PCM;
                        dirty = true;
                    }
                    if (dirty)
                    {
                        ai.defaultSampleSettings = settings;
                        ai.SaveAndReimport();
                    }
                }
            }
        }

        private static void ConfigureSpriteImporter(string path, string file)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }

            Vector4 targetBorder = file switch
            {
                "Sprite_Rounded_Border.png" => new Vector4(32f, 32f, 32f, 32f),
                "QuickMatch_Banner.png" => new Vector4(80f, 40f, 80f, 40f),
                "Panel_Arcade_Dark.png" => new Vector4(40f, 40f, 40f, 40f),
                "Pill_Header_Dark.png" => new Vector4(40f, 24f, 40f, 24f),
                "Card_Bevel_Cyan.png" => new Vector4(42f, 42f, 42f, 42f),
                "Card_Bevel_Green.png" => new Vector4(42f, 42f, 42f, 42f),
                "Card_Bevel_Purple.png" => new Vector4(42f, 42f, 42f, 42f),
                "Card_Bevel_Slate.png" => new Vector4(42f, 42f, 42f, 42f),
                "Card_Daily_Today.png" => new Vector4(30f, 30f, 30f, 30f),
                "Btn_Arcade_EmeraldGold.png" => new Vector4(72f, 36f, 72f, 36f),
                "Btn_Arcade_Gold.png" => new Vector4(48f, 28f, 48f, 28f),
                "Btn_Arcade_Blue.png" => new Vector4(48f, 28f, 48f, 28f),
                "Btn_Arcade_Red.png" => new Vector4(48f, 28f, 48f, 28f),
                "Dock_Tab_Glow.png" => new Vector4(28f, 24f, 28f, 24f),
                _ => importer.spriteBorder
            };

            if (importer.spriteBorder != targetBorder)
            {
                importer.spriteBorder = targetBorder;
                dirty = true;
            }

            if (dirty || AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
            {
                importer.SaveAndReimport();
            }
        }

        private static void RunRebuild()
        {
            try
            {
                Debug.Log("[RebuildAllScenesAutomation] Starting full scenes rebuild...");

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // Ensure all newly generated Home & Gameplay PNG sprites import as clean RGBA Sprites
                EnsureHomeAndGameplaySpritesImported();

                // Ensure all SFX & announcer voice WAVs preload PCM into memory so PlayOneShot never drops frames
                EnsureAudioClipsImportedPreloaded();

                // Force reimport of Concept 3 logo asset so Android/Standalone icons pick up updated pixels
                if (File.Exists("Assets/Animations/logo.png"))
                {
                    AssetDatabase.ImportAsset("Assets/Animations/logo.png", ImportAssetOptions.ForceUpdate);
                }

                // 1. Enforce Player Settings (activeInputHandler = 2, splash screen disabled, launcher icon set)
                SceneSetupUtility.EnforceInputSystemNew();

                // 2. Configure 00_Boot
                SceneSetupUtility.ConfigureBootScene();

                // 3. Cleanly rebuild 01_Auth (no inside loading logo image)
                RebuildAuthScene();

                // 4. Cleanly build 02_MainMenu
                HomeScreenBuilder.BuildHomeScreen();

                // 5. Cleanly rebuild 03_Gameplay (with top-right Exit button & fixed ModePill) and verify
                GameplayScreenBuilder.BuildGameplayScreen();
                VerifyGameplayScene();

                // Remove trigger flag if present
                if (File.Exists(TriggerFilePath))
                {
                    File.Delete(TriggerFilePath);
                }

                File.WriteAllText(StatusFilePath, $"SUCCESS: All scenes cleanly rebuilt at {DateTime.Now}");
                Debug.Log("[RebuildAllScenesAutomation] All scenes successfully rebuilt and saved!");
            }
            catch (Exception ex)
            {
                File.WriteAllText(StatusFilePath, $"FAILED: {ex.Message}\n{ex.StackTrace}");
                Debug.LogError($"[RebuildAllScenesAutomation] Error rebuilding scenes: {ex}");
            }
        }

        private static void RebuildAuthScene()
        {
            string scenePath = "Assets/Scenes/01_Auth.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            Camera cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.depth = -1f;
            camGO.transform.position = new Vector3(0, 0, -10f);
            camGO.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            var inputModule = esGO.AddComponent<InputSystemUIInputModule>();
            try { inputModule.AssignDefaultActions(); } catch { }

            // 3. UI Canvas
            GameObject canvasGO = new GameObject("[UI_Canvas]");
            canvasGO.transform.localScale = Vector3.one;

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // Theme & Navigation Managers
            var themeMgr = canvasGO.AddComponent<UIThemeManager>();
            var palette = AssetDatabase.LoadAssetAtPath<FliporaPalette>("Assets/Settings/Theme/FliporaDefaultPalette.asset");
            if (palette != null)
            {
                SerializedObject soTheme = new SerializedObject(themeMgr);
                soTheme.FindProperty("_palette").objectReferenceValue = palette;
                soTheme.ApplyModifiedProperties();
            }

            canvasGO.AddComponent<NavigationManager>();
            canvasGO.AddComponent<ScreenManager>();

            // AuthFlowController (interactive Continue with Google + Play as Guest Login Gate)
            var authFlow = canvasGO.AddComponent<AuthFlowController>();
            SerializedObject soAuth = new SerializedObject(authFlow);
            var delayProp = soAuth.FindProperty("_autoAdvanceDelay");
            if (delayProp != null) delayProp.floatValue = 0f;
            soAuth.ApplyModifiedProperties();

            // Background
            GameObject bgGO = new GameObject("Background");
            bgGO.transform.SetParent(canvasGO.transform, false);
            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGO.AddComponent<Image>();
            bgImg.color = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            bgImg.raycastTarget = false;

            // Safe Area Container
            GameObject safeGO = new GameObject("SafeAreaContainer");
            safeGO.transform.SetParent(canvasGO.transform, false);
            var safeRect = safeGO.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeGO.AddComponent<SafeAreaController>();

            // ScreenRoot
            GameObject screenRootGO = new GameObject("ScreenRoot");
            screenRootGO.transform.SetParent(safeGO.transform, false);
            var screenRootRect = screenRootGO.AddComponent<RectTransform>();
            screenRootRect.anchorMin = Vector2.zero;
            screenRootRect.anchorMax = Vector2.one;
            screenRootRect.offsetMin = Vector2.zero;
            screenRootRect.offsetMax = Vector2.zero;

            // Build crisp 16:9 Landscape Login Gate
            AuthFlowController.BuildLoginHierarchy(screenRootGO.transform, authFlow, out _);

            // PopupRoot
            GameObject popupRootGO = new GameObject("PopupRoot");
            popupRootGO.transform.SetParent(canvasGO.transform, false);
            var popupRootRect = popupRootGO.AddComponent<RectTransform>();
            popupRootRect.anchorMin = Vector2.zero;
            popupRootRect.anchorMax = Vector2.one;
            popupRootRect.offsetMin = Vector2.zero;
            popupRootRect.offsetMax = Vector2.zero;

            GameObject scrimGO = new GameObject("ModalScrim");
            scrimGO.transform.SetParent(popupRootGO.transform, false);
            var scrimRect = scrimGO.AddComponent<RectTransform>();
            scrimRect.anchorMin = Vector2.zero;
            scrimRect.anchorMax = Vector2.one;
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;
            var scrimImg = scrimGO.AddComponent<Image>();
            scrimImg.color = FliporaPalette.ColorFromHex(FliporaPalette.HexScrim);
            var scrimBtn = scrimGO.AddComponent<Button>();
            scrimGO.SetActive(false);

            var popupManager = canvasGO.AddComponent<PopupManager>();
            SerializedObject soPopup = new SerializedObject(popupManager);
            soPopup.FindProperty("_popupRoot").objectReferenceValue = popupRootGO.transform;
            soPopup.FindProperty("_scrimImage").objectReferenceValue = scrimImg;
            soPopup.FindProperty("_scrimButton").objectReferenceValue = scrimBtn;
            soPopup.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log("[RebuildAllScenesAutomation] 01_Auth.unity cleanly rebuilt and saved.");
        }

        private static void VerifyGameplayScene()
        {
            string scenePath = "Assets/Scenes/03_Gameplay.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Ensure Main Camera exists with proper clear flags and depth
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGO = GameObject.Find("Main Camera");
                if (camGO != null) cam = camGO.GetComponent<Camera>();
            }

            if (cam == null)
            {
                GameObject camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                cam = camGO.AddComponent<Camera>();
                camGO.transform.position = new Vector3(0, 0, -10f);
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FliporaPalette.ColorFromHex(FliporaPalette.HexDeepNavy);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.depth = -1f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RebuildAllScenesAutomation] 03_Gameplay.unity verified and saved.");
        }
    }
}
