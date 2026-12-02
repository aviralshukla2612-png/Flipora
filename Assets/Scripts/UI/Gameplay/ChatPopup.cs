#pragma warning disable 0649
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// AAA Luxury Casino Live Table Chat Dialog.
    /// Supports custom live text input, quick reaction phrases, and recent message history.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ChatPopup : BasePopup
    {
        public event Action<string> OnChatSelected;

        [SerializeField] private Button _closeButton;
        private TextMeshProUGUI _historyText;

        protected override void OnInitialize()
        {
            base.OnInitialize();

            var field = typeof(BasePopup).GetField("_popupId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(this, "Popup_Chat");

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(() => Close());
            }
        }

        public void SelectChat(string message)
        {
            var clickClip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick") ?? Resources.Load<AudioClip>("SFX_ButtonClick");
            if (clickClip != null)
            {
                Flipora.Audio.AudioManager.Instance?.PlayUI(clickClip);
            }
            Flipora.Core.GameModeContext.RecordChatSent();
            Close();
            OnChatSelected?.Invoke(message);
        }

        public void SetHistoryLines(IReadOnlyList<string> recentLines)
        {
            if (_historyText == null) return;
            if (recentLines == null || recentLines.Count == 0)
            {
                _historyText.text = "Type a live message or tap a quick table phrase";
                return;
            }
            _historyText.text = string.Join("   |   ", recentLines);
        }

        public static ChatPopup CreateDynamic(Transform parent)
        {
            Sprite roundedSprite = Resources.Load<Sprite>("UI/Sprite_Rounded_16") ?? FliporaUITheme.GetRoundedRectSprite();

            // 1. Fullscreen Sapphire Page Root (inactive first so Awake runs after _closeButton is wired)
            GameObject popupObj = new GameObject("Page_Chat", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            popupObj.layer = 5;
            popupObj.SetActive(false);
            popupObj.transform.SetParent(parent, false);

            RectTransform rootRt = popupObj.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.sizeDelta = Vector2.zero;

            Image scrimImg = popupObj.GetComponent<Image>();
            scrimImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = true;

            GameObject cardInnerObj = new GameObject("Page_Content", typeof(RectTransform));
            cardInnerObj.layer = 5;
            cardInnerObj.transform.SetParent(popupObj.transform, false);
            RectTransform cardInnerRt = cardInnerObj.GetComponent<RectTransform>();
            cardInnerRt.anchorMin = Vector2.zero;
            cardInnerRt.anchorMax = Vector2.one;
            cardInnerRt.offsetMin = Vector2.zero;
            cardInnerRt.offsetMax = Vector2.zero;

            // 2. Full-Screen Flush Sculpted Header Bar (< Back | QUICK CHAT)
            GameObject headerObj = new GameObject("Header_Bar", typeof(RectTransform), typeof(Image));
            headerObj.layer = 5;
            headerObj.transform.SetParent(cardInnerObj.transform, false);
            RectTransform hrt = headerObj.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, 146f);
            Image hImg = headerObj.GetComponent<Image>();
            hImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.HeaderBar);
            hImg.type = Image.Type.Simple;
            hImg.color = Color.white;

            GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.layer = 5;
            titleObj.transform.SetParent(headerObj.transform, false);
            RectTransform trt = titleObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(120f, 0f);
            trt.offsetMax = new Vector2(-120f, 0f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(titleTxt);
            titleTxt.text = "TABLE CHAT";
            titleTxt.fontSize = 36f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.characterSpacing = 2f;
            titleTxt.color = new Color(1f, 0.86f, 0.34f, 1f);
            titleTxt.alignment = TextAlignmentOptions.Center;

            // 3D Gold Square < Back Button (Top Left)
            GameObject closeBtnObj = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnObj.layer = 5;
            closeBtnObj.transform.SetParent(headerObj.transform, false);
            RectTransform crt = closeBtnObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 0.5f);
            crt.anchorMax = new Vector2(0f, 0.5f);
            crt.pivot = new Vector2(0f, 0.5f);
            crt.anchoredPosition = new Vector2(34f, -6f);
            crt.sizeDelta = new Vector2(76f, 76f);

            Image closeImg = closeBtnObj.GetComponent<Image>();
            closeImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
            closeImg.type = Image.Type.Sliced;
            closeImg.color = Color.white;

            GameObject xTxtObj = new GameObject("Txt_Back", typeof(RectTransform), typeof(TextMeshProUGUI));
            xTxtObj.layer = 5;
            xTxtObj.transform.SetParent(closeBtnObj.transform, false);
            RectTransform xrt = xTxtObj.GetComponent<RectTransform>();
            xrt.anchorMin = Vector2.zero;
            xrt.anchorMax = Vector2.one;
            xrt.offsetMin = Vector2.zero;
            xrt.offsetMax = Vector2.zero;
            TextMeshProUGUI xTxt = xTxtObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(xTxt);
            xTxt.text = "<";
            xTxt.fontSize = 36f;
            xTxt.fontStyle = FontStyles.Bold;
            xTxt.alignment = TextAlignmentOptions.Center;
            xTxt.color = new Color(0.18f, 0.09f, 0.01f, 1f);
            Button cBtn = closeBtnObj.GetComponent<Button>();

            // Gold Divider under Header
            GameObject divObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divObj.layer = 5;
            divObj.transform.SetParent(headerObj.transform, false);
            RectTransform divRt = divObj.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.pivot = new Vector2(0.5f, 0f);
            divRt.sizeDelta = new Vector2(-48f, 2f);
            divObj.GetComponent<Image>().color = new Color(0.95f, 0.78f, 0.28f, 0.40f);

            // Subtitle Hint
            GameObject subObj = new GameObject("Txt_Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            subObj.layer = 5;
            subObj.transform.SetParent(cardInnerObj.transform, false);
            RectTransform srt = subObj.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.anchoredPosition = new Vector2(0f, -166f);
            srt.sizeDelta = new Vector2(-80f, 38f);
            var subTmp = subObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(subTmp);
            subTmp.text = "Type a live message or tap a quick table phrase";
            subTmp.fontSize = 22f;
            subTmp.color = new Color(0.84f, 0.88f, 0.96f, 0.92f);
            subTmp.alignment = TextAlignmentOptions.Center;

            ChatPopup popup = popupObj.AddComponent<ChatPopup>();
            popup._historyText = subTmp;

            // Live Custom Message Input Bar (Input Field + SEND Button)
            GameObject inputRow = new GameObject("CustomChat_Row", typeof(RectTransform));
            inputRow.layer = 5;
            inputRow.transform.SetParent(cardInnerObj.transform, false);
            RectTransform irRt = inputRow.GetComponent<RectTransform>();
            irRt.anchorMin = new Vector2(0.5f, 1f);
            irRt.anchorMax = new Vector2(0.5f, 1f);
            irRt.pivot = new Vector2(0.5f, 1f);
            irRt.anchoredPosition = new Vector2(0f, -214f);
            irRt.sizeDelta = new Vector2(1112f, 92f);

            GameObject inputBox = new GameObject("Chat_InputBox", typeof(RectTransform), typeof(Image));
            inputBox.layer = 5;
            inputBox.transform.SetParent(inputRow.transform, false);
            RectTransform ibRt = inputBox.GetComponent<RectTransform>();
            ibRt.anchorMin = Vector2.zero;
            ibRt.anchorMax = Vector2.one;
            ibRt.offsetMin = new Vector2(0f, 0f);
            ibRt.offsetMax = new Vector2(-246f, 0f);
            Image ibBg = inputBox.GetComponent<Image>();
            ibBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
            ibBg.type = Image.Type.Sliced;

            GameObject vp = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            vp.layer = 5;
            vp.transform.SetParent(inputBox.transform, false);
            RectTransform vpRt = vp.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(22f, 8f); vpRt.offsetMax = new Vector2(-22f, -8f);

            GameObject phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phGo.layer = 5; phGo.transform.SetParent(vp.transform, false);
            RectTransform phRt = phGo.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.offsetMin = phRt.offsetMax = Vector2.zero;
            var phTmp = phGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(phTmp);
            phTmp.text = "Type your live message here...";
            phTmp.fontSize = 24f;
            phTmp.fontStyle = FontStyles.Italic;
            phTmp.color = new Color(0.62f, 0.72f, 0.90f, 0.75f);
            phTmp.alignment = TextAlignmentOptions.MidlineLeft;
            phTmp.raycastTarget = false;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.layer = 5; txtGo.transform.SetParent(vp.transform, false);
            RectTransform txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one; txtRt.offsetMin = txtRt.offsetMax = Vector2.zero;
            var msgTmp = txtGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(msgTmp);
            msgTmp.text = string.Empty;
            msgTmp.fontSize = 26f;
            msgTmp.fontStyle = FontStyles.Bold;
            msgTmp.color = Color.white;
            msgTmp.alignment = TextAlignmentOptions.MidlineLeft;
            msgTmp.raycastTarget = false;

            TMP_InputField chatInput = inputBox.AddComponent<TMP_InputField>();
            chatInput.targetGraphic = ibBg;
            chatInput.textViewport = vpRt;
            chatInput.textComponent = msgTmp;
            chatInput.fontAsset = msgTmp.font;
            chatInput.pointSize = msgTmp.fontSize;
            chatInput.placeholder = phTmp;
            chatInput.characterLimit = 100;

            void SubmitTypedChat()
            {
                string typed = chatInput.text != null ? chatInput.text.Trim() : string.Empty;
                if (string.IsNullOrEmpty(typed)) return;
                chatInput.text = string.Empty;
                popup.SelectChat(typed);
            }

            chatInput.onSubmit.AddListener(_ => SubmitTypedChat());

            GameObject sendBtnObj = FliporaPremiumSkin.CreateBeveledButton(
                inputRow.transform, "SEND", FliporaPremiumSkin.BtnStyle.Emerald, 224f, 92f, 26f, SubmitTypedChat);
            RectTransform sbRt = sendBtnObj.GetComponent<RectTransform>();
            sbRt.anchorMin = sbRt.anchorMax = new Vector2(1f, 0.5f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = Vector2.zero;

            // 3. Clean Quick Table Phrases (No cheesy fake lines)
            string[] messages = new string[]
            {
                "Good Luck!",
                "Nice Move!",
                "Haha!",
                "One Second...",
                "Watch This Move!",
                "Great Game!",
                "Oops!",
                "FLIP!"
            };

            float startY = -336f;
            float rowHeight = 132f;
            for (int i = 0; i < messages.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;

                float posX = (col == 0) ? -290f : 290f;
                float posY = startY - (row * rowHeight);

                string msg = messages[i];
                CreateChatButton(cardInnerObj.transform, msg, new Vector2(posX, posY), roundedSprite, () => popup.SelectChat(msg));
            }

            // Bottom Full-Width Back CTA
            GameObject backFoot = new GameObject("Btn_BackToTable", typeof(RectTransform), typeof(Image), typeof(Button));
            backFoot.layer = 5;
            backFoot.transform.SetParent(cardInnerObj.transform, false);
            RectTransform bfRt = backFoot.GetComponent<RectTransform>();
            bfRt.anchorMin = new Vector2(0.5f, 0f);
            bfRt.anchorMax = new Vector2(0.5f, 0f);
            bfRt.pivot = new Vector2(0.5f, 0f);
            bfRt.anchoredPosition = new Vector2(0f, 44f);
            bfRt.sizeDelta = new Vector2(860f, 84f);
            Image bfImg = backFoot.GetComponent<Image>();
            bfImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Blue);
            bfImg.type = Image.Type.Sliced;
            bfImg.color = Color.white;
            backFoot.GetComponent<Button>().onClick.AddListener(() => popup.Close());

            GameObject bfTxtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            bfTxtGo.layer = 5;
            bfTxtGo.transform.SetParent(backFoot.transform, false);
            RectTransform bftRt = bfTxtGo.GetComponent<RectTransform>();
            bftRt.anchorMin = Vector2.zero;
            bftRt.anchorMax = Vector2.one;
            bftRt.offsetMin = Vector2.zero;
            bftRt.offsetMax = Vector2.zero;
            var bfTmp = bfTxtGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(bfTmp);
            bfTmp.text = "BACK TO TABLE";
            bfTmp.fontSize = 27f;
            bfTmp.fontStyle = FontStyles.Bold;
            bfTmp.color = Color.white;
            bfTmp.alignment = TextAlignmentOptions.Center;

            var f = popup.GetType().GetField("_closeButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f?.SetValue(popup, cBtn);

            popup.Initialize();
            return popup;
        }

        private static void CreateChatButton(Transform parent, string message, Vector2 pos, Sprite roundedSprite, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = new GameObject($"Btn_{message}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.layer = 5;
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(536f, 112f);

            Image bgImg = btnObj.GetComponent<Image>();
            bgImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;

            Button btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = bgImg;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            cb.pressedColor = new Color(0.8f, 0.9f, 1.0f);
            btn.colors = cb;
            btn.onClick.AddListener(action);

            GameObject txtObj = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.layer = 5;
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 8f);
            trt.offsetMax = new Vector2(-18f, -8f);

            TextMeshProUGUI txt = txtObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(txt);
            txt.text = message;
            txt.fontSize = 30f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = FliporaUITheme.TextWhite;
        }
    }
}
