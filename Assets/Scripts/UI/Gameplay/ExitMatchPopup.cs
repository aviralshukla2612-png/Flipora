#pragma warning disable 0649
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Core;
using Flipora.Gameplay;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Arcade-styled confirmation popup triggered from the table Exit or Pause button.
    /// Uses matching sapphire-gold Winner Podium card styling, glossy 3D action buttons,
    /// and safe inactive-before-AddComponent wiring so every button responds immediately.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ExitMatchPopup : BasePopup
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private Button _exitToMenuButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _closeButton;

        protected override void OnInitialize()
        {
            base.OnInitialize();

            var field = typeof(BasePopup).GetField("_popupId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(this, PopupIds.ExitMatch);

            WireButtonListeners();
        }

        protected override void OnShow(object args)
        {
            base.OnShow(args);
            WireButtonListeners();
            if (_restartButton != null)
            {
                _restartButton.gameObject.SetActive(!GameModeContext.IsOnlineMatch);
            }
            if (_messageText != null)
            {
                if (GameModeContext.IsOnlineMatch)
                {
                    _messageText.text = "Leaving an active online match transfers your seat to Auto-Pilot.";
                }
                else
                {
                    _messageText.text = GameModeContext.EntryFee > 0
                        ? $"Leaving now forfeits your {GameModeContext.EntryFee:N0} Coin entry.\nFinish to win +{GameModeContext.GetWinCoinPrize():N0} Coins!"
                        : "Return to the Main Menu anytime,\nor restart the table with a fresh deal.";
                }
            }
        }

        private void WireButtonListeners()
        {
            if (_exitToMenuButton != null)
            {
                _exitToMenuButton.onClick.RemoveListener(HandleExitToMenu);
                _exitToMenuButton.onClick.AddListener(HandleExitToMenu);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(HandleRestartMatch);
                _restartButton.onClick.AddListener(HandleRestartMatch);
            }

            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveListener(HandleResumeGame);
                _resumeButton.onClick.AddListener(HandleResumeGame);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(HandleResumeGame);
                _closeButton.onClick.AddListener(HandleResumeGame);
            }
        }

        private void HandleResumeGame()
        {
            CloseThisPopup();
        }

        private void HandleExitToMenu()
        {
            if (_exitToMenuButton != null) _exitToMenuButton.interactable = false;
            if (_restartButton != null) _restartButton.interactable = false;
            if (_resumeButton != null) _resumeButton.interactable = false;
            GameManager.ExitToMainMenu(refundEntryFee: false);
        }

        private void HandleRestartMatch()
        {
            Time.timeScale = 1f;
            CloseThisPopup();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewMatch();
            }
        }

        public static ExitMatchPopup CreateDynamic(Transform parent)
        {
            Sprite panelSprite = FliporaUITheme.GetPanelArcadeDarkSprite();
            Sprite pillDark = FliporaUITheme.GetPillHeaderDarkSprite();
            Sprite circleSprite = FliporaUITheme.GetCircleSprite();
            Sprite btnRed = FliporaUITheme.GetArcadeButtonSprite("Red");
            Sprite btnBlue = FliporaUITheme.GetArcadeButtonSprite("Blue");
            Sprite btnEmerald = FliporaUITheme.GetArcadeButtonSprite("EmeraldGold");

            // Create root inactive FIRST so AddComponent does not prematurely lock Awake() before button assignment
            GameObject popupObj = new GameObject("Popup_ExitMatch", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            popupObj.layer = 5;
            popupObj.SetActive(false);
            popupObj.transform.SetParent(parent, false);

            RectTransform rootRt = popupObj.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image scrimImg = popupObj.GetComponent<Image>();
            scrimImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = true;

            // Full-Screen Page Container (NO cramped floating popup box!)
            GameObject cardObj = new GameObject("Page_LeaveTable", typeof(RectTransform));
            cardObj.layer = 5;
            cardObj.transform.SetParent(popupObj.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = Vector2.zero;
            cardRt.anchorMax = Vector2.one;
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            // Top Sculpted Header Bar (< Resume | TABLE PAUSED)
            GameObject headerObj = new GameObject("Header_Bar", typeof(RectTransform), typeof(Image));
            headerObj.layer = 5;
            headerObj.transform.SetParent(cardObj.transform, false);
            RectTransform hRt = headerObj.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 146f);
            Image hImg = headerObj.GetComponent<Image>();
            hImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.HeaderBar);
            hImg.type = Image.Type.Simple;
            hImg.color = Color.white;

            GameObject divObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divObj.layer = 5;
            divObj.transform.SetParent(headerObj.transform, false);
            RectTransform divRt = divObj.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.pivot = new Vector2(0.5f, 0f);
            divRt.sizeDelta = new Vector2(0f, 3f);
            divObj.GetComponent<Image>().color = new Color(0.98f, 0.80f, 0.28f, 0.85f);

            // Title ("TABLE PAUSED")
            GameObject titleGO = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.layer = 5;
            titleGO.transform.SetParent(headerObj.transform, false);
            RectTransform titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(120f, 0f);
            titleRt.offsetMax = new Vector2(-120f, 0f);
            TextMeshProUGUI titleTxt = ConfigureTmp(titleGO, 36f, FontStyles.Bold, new Color(1f, 0.86f, 0.34f), TextAlignmentOptions.Center, true);
            titleTxt.text = "TABLE PAUSED";
            titleTxt.characterSpacing = 1.5f;

            // Back Button (< Top Left Gold Sculpted)
            GameObject closeGO = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.layer = 5;
            closeGO.transform.SetParent(headerObj.transform, false);
            RectTransform closeRt = closeGO.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0f, 0.5f);
            closeRt.anchorMax = new Vector2(0f, 0.5f);
            closeRt.pivot = new Vector2(0f, 0.5f);
            closeRt.anchoredPosition = new Vector2(34f, -6f);
            closeRt.sizeDelta = new Vector2(76f, 76f);
            Image closeImg = closeGO.GetComponent<Image>();
            closeImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
            closeImg.type = Image.Type.Sliced;
            closeImg.color = Color.white;
            Button closeBtn = closeGO.GetComponent<Button>();

            GameObject closeTxtGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeTxtGO.layer = 5;
            closeTxtGO.transform.SetParent(closeGO.transform, false);
            RectTransform closeTxtRt = closeTxtGO.GetComponent<RectTransform>();
            closeTxtRt.anchorMin = Vector2.zero;
            closeTxtRt.anchorMax = Vector2.one;
            closeTxtRt.offsetMin = Vector2.zero;
            closeTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI closeTxt = ConfigureTmp(closeTxtGO, 36f, FontStyles.Bold, new Color(0.18f, 0.09f, 0.01f, 1f), TextAlignmentOptions.Center, false);
            closeTxt.text = "<";

            // Center Full-Width Sculpted Match Summary Plaque
            GameObject msgPanel = new GameObject("Msg_Plaque", typeof(RectTransform), typeof(Image));
            msgPanel.layer = 5;
            msgPanel.transform.SetParent(cardObj.transform, false);
            RectTransform mpRt = msgPanel.GetComponent<RectTransform>();
            mpRt.anchorMin = new Vector2(0.5f, 0.5f);
            mpRt.anchorMax = new Vector2(0.5f, 0.5f);
            mpRt.pivot = new Vector2(0.5f, 0.5f);
            mpRt.anchoredPosition = new Vector2(0f, 220f);
            mpRt.sizeDelta = new Vector2(880f, 340f);
            Image mpImg = msgPanel.GetComponent<Image>();
            mpImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            mpImg.type = Image.Type.Sliced;
            mpImg.color = Color.white;
            mpImg.raycastTarget = false;

            GameObject msgGO = new GameObject("Txt_Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            msgGO.layer = 5;
            msgGO.transform.SetParent(msgPanel.transform, false);
            RectTransform msgRt = msgGO.GetComponent<RectTransform>();
            msgRt.anchorMin = Vector2.zero;
            msgRt.anchorMax = Vector2.one;
            msgRt.offsetMin = new Vector2(40f, 28f);
            msgRt.offsetMax = new Vector2(-40f, -28f);
            TextMeshProUGUI msgTxt = ConfigureTmp(msgGO, 30f, FontStyles.Bold, new Color(0.92f, 0.96f, 1f), TextAlignmentOptions.Center, false);
            msgTxt.textWrappingMode = TextWrappingModes.Normal;
            msgTxt.lineSpacing = 12f;
            msgTxt.text = $"Mode: {Flipora.Core.GameModeContext.ModeDisplayName}  •  Win Prize: {Flipora.Core.GameModeContext.FormatIndianCoins(Flipora.Core.GameModeContext.GetWinCoinPrize())} Coins\nReturn to the Main Menu anytime, or restart with a fresh deal.";

            // Spacious Sculpted Full-Page Action Buttons
            Button resumeBtn = CreateArcadeActionButton(cardObj.transform, "Btn_Resume", "RESUME GAME", new Vector2(0f, -1040f), FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald));
            Button restartBtn = CreateArcadeActionButton(cardObj.transform, "Btn_RestartMatch", "RESTART MATCH", new Vector2(0f, -1180f), FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Blue));
            Button exitBtn = CreateArcadeActionButton(cardObj.transform, "Btn_ExitToMenu", "EXIT TO MAIN MENU", new Vector2(0f, -1320f), FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Red));

            ExitMatchPopup popup = popupObj.AddComponent<ExitMatchPopup>();
            popup._titleText = titleTxt;
            popup._messageText = msgTxt;
            popup._exitToMenuButton = exitBtn;
            popup._restartButton = restartBtn;
            popup._resumeButton = resumeBtn;
            popup._closeButton = closeBtn;

            popup.Initialize();
            return popup;
        }

        private static TextMeshProUGUI ConfigureTmp(GameObject go, float fontSize, FontStyles style, Color color, TextAlignmentOptions align, bool outline)
        {
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            if (outline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(10, 22, 54, 235);
            }
            return tmp;
        }

        private static Button CreateArcadeActionButton(Transform parent, string name, string label, Vector2 anchoredTopPos, Sprite bgSprite)
        {
            GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.layer = 5;
            btnGO.transform.SetParent(parent, false);
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredTopPos;
            rt.sizeDelta = new Vector2(820f, 102f);

            Image img = btnGO.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            GameObject txtGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.layer = 5;
            txtGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(0f, 4f);
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI txt = ConfigureTmp(txtGO, 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, true);
            txt.text = label;
            txt.characterSpacing = 1f;

            return btnGO.GetComponent<Button>();
        }
    }
}
