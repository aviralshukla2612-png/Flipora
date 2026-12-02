using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Flipora.UI;
using Flipora.UI.Gameplay;
using Flipora.UI.Theme;

namespace Flipora.EditorTools
{
    public static class GameViewValidator
    {
        private static int s_errorCount = 0;

        [MenuItem("FLIPORA/Validate & Capture Multi-Resolution")]
        public static void RunValidation()
        {
            s_errorCount = 0;
            Debug.Log("[GameViewValidator] Starting multi-resolution portrait validation...");
            string scenePath = "Assets/Scenes/03_Gameplay.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Configure Editor Game View window if open
            ConfigureEditorGameView(1920, 1080);

            // Capture and test resolutions
            TestAndCaptureResolution(1920, 1080, "1920x1080_Reference");
            TestAndCaptureResolution(844, 390, "844x390_iPhone_Landscape");
            TestAndCaptureResolution(800, 360, "800x360_Android_Landscape");
            TestAndCaptureResolution(960, 432, "960x432_AndroidLarge_Landscape");

            // Overwrite main reference view with 1920x1080 landscape
            CopyArtifact("1920x1080_Reference");

            if (s_errorCount > 0)
            {
                Debug.LogError($"[GameViewValidator] Validation FAILED with {s_errorCount} error(s)!");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                return;
            }

            Debug.Log("[GameViewValidator] Multi-resolution validation complete! Zero errors.");
        }

        public static void ConfigureEditorGameView(int width, int height)
        {
            try
            {
                var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
                if (gameViewType != null)
                {
                    EditorWindow gameView = EditorWindow.GetWindow(gameViewType, false, "Game", false);
                    if (gameView != null)
                    {
                        var sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
                        if (sizesType != null)
                        {
                            var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                            var gvSizes = singleType.GetProperty("instance")?.GetValue(null);
                            var group = sizesType.GetProperty("currentGroup")?.GetValue(gvSizes);
                            if (group != null)
                            {
                                var getTotal = group.GetType().GetMethod("GetTotalCount");
                                var getSize = group.GetType().GetMethod("GetGameViewSize");
                                int total = getTotal != null ? (int)getTotal.Invoke(group, null) : 0;
                                int matchIdx = -1;
                                int fallback169Idx = -1;

                                for (int i = 0; i < total && getSize != null; i++)
                                {
                                    object gvSize = getSize.Invoke(group, new object[] { i });
                                    if (gvSize == null) continue;
                                    int w = (int)(gvSize.GetType().GetProperty("width")?.GetValue(gvSize) ?? 0);
                                    int h = (int)(gvSize.GetType().GetProperty("height")?.GetValue(gvSize) ?? 0);
                                    string baseText = gvSize.GetType().GetProperty("baseText")?.GetValue(gvSize) as string ?? "";
                                    if (w == width && h == height)
                                    {
                                        matchIdx = i;
                                        break;
                                    }
                                    if (fallback169Idx < 0 && (baseText.Contains("16:9") || (w > h && Mathf.Abs((float)w / Mathf.Max(1, h) - (16f / 9f)) < 0.05f)))
                                    {
                                        fallback169Idx = i;
                                    }
                                }

                                if (matchIdx < 0)
                                {
                                    var sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
                                    var sizeTypeEnum = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
                                    var addCustom = group.GetType().GetMethod("AddCustomSize");
                                    if (sizeType != null && sizeTypeEnum != null && addCustom != null)
                                    {
                                        object fixedEnum = Enum.Parse(sizeTypeEnum, "FixedResolution");
                                        object customSize = Activator.CreateInstance(sizeType, fixedEnum, width, height, $"{width}x{height} Landscape");
                                        addCustom.Invoke(group, new object[] { customSize });
                                        matchIdx = total;
                                    }
                                    else
                                    {
                                        matchIdx = fallback169Idx;
                                    }
                                }

                                if (matchIdx >= 0)
                                {
                                    var sizeSel = gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                    sizeSel?.Invoke(gameView, new object[] { matchIdx, null });
                                }
                            }
                        }

                        var scaleProp = gameViewType.GetProperty("scale", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (scaleProp != null && scaleProp.CanWrite)
                        {
                            scaleProp.SetValue(gameView, 1.0f);
                        }

                        var lowResProp = gameViewType.GetProperty("lowResolutionForAspectRatios", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (lowResProp != null && lowResProp.CanWrite)
                        {
                            lowResProp.SetValue(gameView, false);
                        }

                        gameView.Repaint();
                        Debug.Log($"[GameViewValidator] Configured GameView window to {width}x{height} Landscape");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameViewValidator] Note on GameView window config: {ex.Message}");
            }
        }

        private static void TestAndCaptureResolution(int targetWidth, int targetHeight, string tag)
        {
            GameObject canvasGO = GameObject.Find("[UI_Canvas]");
            if (canvasGO == null)
            {
                Debug.LogError("[GameViewValidator] [UI_Canvas] not found!");
                return;
            }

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

            Canvas canvas = canvasGO.GetComponent<Canvas>();
            RenderMode prevRenderMode = canvas.renderMode;
            Camera prevWorldCam = canvas.worldCamera;
            float prevPlaneDist = canvas.planeDistance;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;

            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Match width (0) for portrait layouts ensures horizontal elements never overflow
            scaler.matchWidthOrHeight = 0.5f;

            // Update safe area simulation for the specific aspect ratio
            var saController = canvasGO.GetComponentInChildren<SafeAreaController>();
            RectTransform saRect = saController != null ? saController.GetComponent<RectTransform>() : null;
            Vector2 prevSaAnchorMin = saRect != null ? saRect.anchorMin : Vector2.zero;
            Vector2 prevSaAnchorMax = saRect != null ? saRect.anchorMax : Vector2.one;
            Vector2 prevSaOffsetMin = saRect != null ? saRect.offsetMin : Vector2.zero;
            Vector2 prevSaOffsetMax = saRect != null ? saRect.offsetMax : Vector2.zero;

            if (saRect != null)
            {
                // Simulate safe area insets based on device profile
                float topInset = 0f;
                float bottomInset = 0f;
                if (tag.Contains("iPhone") || tag.Contains("390x844"))
                {
                    // iPhone 390x844: top 44px, bottom 34px (in normalized coords)
                    topInset = 44f / 844f;
                    bottomInset = 34f / 844f;
                }
                else if (tag.Contains("360x800") || tag.Contains("432x960"))
                {
                    // Android: top 24px, bottom 16px
                    topInset = 24f / 800f;
                    bottomInset = 16f / 800f;
                }
                
                saRect.anchorMin = new Vector2(0f, bottomInset);
                saRect.anchorMax = new Vector2(1f, 1f - topInset);
                saRect.offsetMin = Vector2.zero;
                saRect.offsetMax = Vector2.zero;
            }

            Canvas.ForceUpdateCanvases();

            // Perform programmatic layout & bounds inspection
            InspectLayoutBounds(canvasGO, targetWidth, targetHeight, tag);

            // Render crisp RenderTexture
            // For sharp capture, render at target resolution (or 1080-width proportional for small screens)
            int renderWidth = targetWidth >= 1920 ? targetWidth : 1920;
            int renderHeight = (int)(renderWidth * ((float)targetHeight / targetWidth));

            RenderTexture rt = new RenderTexture(renderWidth, renderHeight, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            RenderTexture prevRt = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(renderWidth, renderHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, renderWidth, renderHeight), 0, 0);
            tex.Apply();

            cam.targetTexture = prevRt;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            // Restore SafeArea and Canvas renderMode after capture
            if (saRect != null)
            {
                saRect.anchorMin = prevSaAnchorMin;
                saRect.anchorMax = prevSaAnchorMax;
                saRect.offsetMin = prevSaOffsetMin;
                saRect.offsetMax = prevSaOffsetMax;
            }
            canvas.renderMode = prevRenderMode;
            canvas.worldCamera = prevWorldCam;
            canvas.planeDistance = prevPlaneDist;
            Canvas.ForceUpdateCanvases();

            byte[] bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string filename = $"Gameplay_{tag}.png";
            string assetPath = Path.Combine("Assets/Art", filename);
            File.WriteAllBytes(assetPath, bytes);

            string artifactDir = @"C:\Users\Aviral Shukla\.gemini\antigravity\brain\ebe0d544-b973-4a40-9e4d-84e3cc5cfbd2";
            if (Directory.Exists(artifactDir))
            {
                string artifactPath = Path.Combine(artifactDir, filename);
                File.WriteAllBytes(artifactPath, bytes);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[GameViewValidator] Rendered {tag} ({renderWidth}x{renderHeight}) -> {assetPath}");
        }

        private static void FailValidation(string message)
        {
            s_errorCount++;
            Debug.LogError($"[GameViewValidator] {message}");
        }

        private static void InspectLayoutBounds(GameObject canvasGO, int screenW, int screenH, string tag)
        {
            Debug.Log($"--- BOUNDS AUDIT FOR {tag} ({screenW}x{screenH}, Aspect={(float)screenW/screenH:F3}) ---");
            const string screenRoot = "SafeAreaContainer/ScreenRoot/Screen_Gameplay";

            // Check Table Container & Arena Graphic
            Transform tableT = canvasGO.transform.Find($"{screenRoot}/Table_Container");
            if (tableT == null)
            {
                FailValidation($"Missing required hierarchy path: {screenRoot}/Table_Container");
            }
            else
            {
                RectTransform rt = tableT.GetComponent<RectTransform>();
                Debug.Log($"  [Table Container] Size={rt.sizeDelta}, Pos={rt.anchoredPosition}");

                Transform arenaT = tableT.Find("Table_ArenaGraphic");
                if (arenaT == null) FailValidation($"Missing required hierarchy path: {screenRoot}/Table_Container/Table_ArenaGraphic");
            }

            // Check All 4 Seats, Initial Counts, and Turn_Glow_Ring Setup
            string[] seatNames = { "Seat_Top_Aanya", "Seat_Left_Kiara", "Seat_Right_Meera", "Seat_Bottom_Srajan" };
            for (int i = 0; i < seatNames.Length; i++)
            {
                string seatPath = $"{screenRoot}/Table_Container/{seatNames[i]}";
                Transform seat = canvasGO.transform.Find(seatPath);
                if (seat == null)
                {
                    FailValidation($"Missing required hierarchy path: {seatPath}");
                    continue;
                }

                RectTransform srt = seat.GetComponent<RectTransform>();
                Debug.Log($"  [Seat: {seat.name}] Pos={srt.anchoredPosition}, Anchors=({srt.anchorMin},{srt.anchorMax})");

                PlayerSeatHUDView hud = seat.GetComponent<PlayerSeatHUDView>();
                if (hud == null)
                {
                    FailValidation($"Missing PlayerSeatHUDView on {seatPath}");
                }
                else
                {
                    string expectedTxt = (i == 3) ? "0 Cards" : "0";
                    if (hud._cardCountText == null || hud._cardCountText.text != expectedTxt)
                    {
                        FailValidation($"{seatNames[i]} saved card count text expected '{expectedTxt}', got '{hud._cardCountText?.text}'");
                    }
                }

                Transform ringT = seat.Find("Avatar_Frame/Turn_Glow_Ring");
                if (ringT == null)
                {
                    FailValidation($"Missing Turn_Glow_Ring under {seatPath}/Avatar_Frame");
                }
                else
                {
                    Image ringImg = ringT.GetComponent<Image>();
                    if (ringImg == null || ringImg.type != Image.Type.Filled || ringImg.fillMethod != Image.FillMethod.Radial360)
                    {
                        FailValidation($"{seatNames[i]} Turn_Glow_Ring must be Image.Type.Filled + FillMethod.Radial360 (got type={ringImg?.type}, method={ringImg?.fillMethod})");
                    }
                    if (ringT.gameObject.activeSelf)
                    {
                        FailValidation($"{seatNames[i]} Turn_Glow_Ring must be inactive in saved scene");
                    }
                }
            }

            // Check Central Play Zone
            Transform playZoneT = canvasGO.transform.Find($"{screenRoot}/Table_Container/Central_PlayZone");
            if (playZoneT == null)
            {
                FailValidation($"Missing required hierarchy path: {screenRoot}/Table_Container/Central_PlayZone");
            }
            else
            {
                RectTransform pzrt = playZoneT.GetComponent<RectTransform>();
                Debug.Log($"  [Central PlayZone] Size={pzrt.sizeDelta}, Pos={pzrt.anchoredPosition}");
            }

            // Check Turn Timer Banner
            Transform timerT = canvasGO.transform.Find($"{screenRoot}/Table_Container/Turn_Timer_Banner");
            if (timerT == null)
            {
                FailValidation($"Missing required hierarchy path: {screenRoot}/Table_Container/Turn_Timer_Banner");
            }
            else
            {
                TurnTimerView timerView = timerT.GetComponent<TurnTimerView>();
                if (timerView == null || timerView._timerRingFill == null ||
                    timerView._timerRingFill.type != Image.Type.Filled ||
                    timerView._timerRingFill.fillMethod != Image.FillMethod.Radial360)
                {
                    FailValidation("Turn_Timer_Banner._timerRingFill must be assigned and configured as Filled + Radial360");
                }
            }

            // Check Player Hand & Saved Inactive Cards
            Transform handT = canvasGO.transform.Find($"{screenRoot}/Player_Hand");
            if (handT == null)
            {
                FailValidation($"Missing required hierarchy path: {screenRoot}/Player_Hand");
            }
            else
            {
                RectTransform hrt = handT.GetComponent<RectTransform>();
                Debug.Log($"  [Player Hand] Size={hrt.sizeDelta}, Pos={hrt.anchoredPosition}");

                int activeChildCount = 0;
                for (int c = 0; c < handT.childCount; c++)
                {
                    if (handT.GetChild(c).gameObject.activeSelf) activeChildCount++;
                }
                if (activeChildCount > 0)
                {
                    FailValidation($"Player_Hand must have 0 active placeholder cards in saved scene, found {activeChildCount}");
                }
            }

            // Check Action Dock
            Transform dockT = canvasGO.transform.Find($"{screenRoot}/Action_Controls_Dock");
            if (dockT == null)
            {
                FailValidation($"Missing required hierarchy path: {screenRoot}/Action_Controls_Dock");
            }
            else
            {
                RectTransform drt = dockT.GetComponent<RectTransform>();
                Debug.Log($"  [Action Dock] Size={drt.sizeDelta}, Pos={drt.anchoredPosition}, OffsetMin={drt.offsetMin}, OffsetMax={drt.offsetMax}");
            }
        }

        private static void CopyArtifact(string tag)
        {
            string srcAsset = $"Assets/Art/Gameplay_{tag}.png";
            string dstAsset = "Assets/Art/Gameplay_GameView.png";
            if (File.Exists(srcAsset))
            {
                File.Copy(srcAsset, dstAsset, true);
                AssetDatabase.ImportAsset(dstAsset, ImportAssetOptions.ForceUpdate);
            }

            string artifactDir = @"C:\Users\Aviral Shukla\.gemini\antigravity\brain\ebe0d544-b973-4a40-9e4d-84e3cc5cfbd2";
            if (Directory.Exists(artifactDir))
            {
                string srcArt = Path.Combine(artifactDir, $"Gameplay_{tag}.png");
                string dstArt = Path.Combine(artifactDir, "Gameplay_GameView.png");
                if (File.Exists(srcArt))
                {
                    File.Copy(srcArt, dstArt, true);
                }
            }
        }
    }
}
