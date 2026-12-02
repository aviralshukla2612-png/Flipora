#pragma warning disable 0649
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Audio;
using Flipora.Core;
using Flipora.UI.Home;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// 16:9 Landscape AAA Royal Sapphire &amp; Brushed-Gold Settings Dialog.
    /// Left column: Master/Music/SFX glowing cyan sliders, audio mute toggle, Save &amp; Exit Match.
    /// Right column: 2-1-2 Luxury Oval Table Felt Gallery powered by HomeLobbyPages.BuildLuxury212TableVault.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SettingsPopup : BasePopup
    {
        [Header("Sliders")]
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;

        [Header("Readout Texts")]
        [SerializeField] private TextMeshProUGUI _masterValText;
        [SerializeField] private TextMeshProUGUI _musicValText;
        [SerializeField] private TextMeshProUGUI _sfxValText;

        [Header("Toggles &amp; Buttons")]
        [SerializeField] private Toggle _muteToggle;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _doneButton;
        [SerializeField] private Image _toggleHandle;
        [SerializeField] private Image _toggleTrack;

        public static event Action OnTableThemeChanged;

        protected override void OnInitialize()
        {
            base.OnInitialize();

            var field = typeof(BasePopup).GetField("_popupId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(this, PopupIds.Settings);

            if (_masterSlider != null)
            {
                _masterSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetMasterVolume(v);
                    if (_masterValText != null) _masterValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
            }

            if (_musicSlider != null)
            {
                _musicSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetMusicVolume(v);
                    if (_musicValText != null) _musicValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
            }

            if (_sfxSlider != null)
            {
                _sfxSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetSFXVolume(v);
                    if (_sfxValText != null) _sfxValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
            }

            if (_muteToggle != null)
            {
                _muteToggle.onValueChanged.AddListener(m =>
                {
                    AudioManager.Instance?.SetMuted(m);
                    UpdateToggleVisual(m);
                });
            }

            _closeButton?.onClick.AddListener(() =>
            {
                AudioManager.Instance?.SavePreferences();
                Close();
            });
            _doneButton?.onClick.AddListener(() =>
            {
                AudioManager.Instance?.SavePreferences();
                Close();
            });
        }

        protected override void OnShow(object args)
        {
            base.OnShow(args);

            if (AudioManager.Instance != null)
            {
                if (_masterSlider != null)
                {
                    _masterSlider.value = AudioManager.Instance.MasterVolume;
                    if (_masterValText != null) _masterValText.text = $"{Mathf.RoundToInt(AudioManager.Instance.MasterVolume * 100f)}%";
                }
                if (_musicSlider != null)
                {
                    _musicSlider.value = AudioManager.Instance.MusicVolume;
                    if (_musicValText != null) _musicValText.text = $"{Mathf.RoundToInt(AudioManager.Instance.MusicVolume * 100f)}%";
                }
                if (_sfxSlider != null)
                {
                    _sfxSlider.value = AudioManager.Instance.SFXVolume;
                    if (_sfxValText != null) _sfxValText.text = $"{Mathf.RoundToInt(AudioManager.Instance.SFXVolume * 100f)}%";
                }
                if (_muteToggle != null)
                {
                    _muteToggle.isOn = AudioManager.Instance.IsMuted;
                    UpdateToggleVisual(AudioManager.Instance.IsMuted);
                }
            }
        }

        private void UpdateToggleVisual(bool isMuted)
        {
            if (_toggleTrack != null)
            {
                _toggleTrack.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                    !isMuted ? FliporaPremiumSkin.BtnStyle.Emerald : FliporaPremiumSkin.BtnStyle.DarkSlate);
                _toggleTrack.color = Color.white;
            }
            if (_toggleHandle != null)
            {
                var rt = _toggleHandle.rectTransform;
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(!isMuted ? 22f : -22f, 0f);
                }
            }
        }

        public static SettingsPopup CreateDynamic(Transform parent)
        {
            Sprite capsuleSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Capsule") ?? FliporaUITheme.GetCapsuleSprite();
            Sprite circleSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle") ?? FliporaUITheme.GetCircleSprite();

            GameObject popupObj = new GameObject("Page_Settings", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            popupObj.layer = 5;
            popupObj.SetActive(false);
            popupObj.transform.SetParent(parent, false);

            RectTransform rootRt = popupObj.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;

            Image scrimImg = popupObj.GetComponent<Image>();
            scrimImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = true;

            // Top Header Bar
            FliporaLandscapeKit.CreateTopHeaderStrip(
                popupObj.transform,
                "GAME SETTINGS",
                null,
                out _,
                out _,
                onCoinsPlus: null,
                onGemsPlus: null);

            Transform backTrans = popupObj.transform.Find("TopHeader_Bar/Btn_Back");
            Button cBtn = backTrans != null ? backTrans.GetComponent<Button>() : null;

            // Main 2-Column 16:9 Stage
            GameObject stage = new GameObject("Settings_Stage", typeof(RectTransform));
            stage.layer = 5; stage.transform.SetParent(popupObj.transform, false);
            RectTransform sRt = stage.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(40f, 26f); sRt.offsetMax = new Vector2(-40f, -124f);

            GameObject leftCol = new GameObject("Left_AudioColumn", typeof(RectTransform), typeof(Image));
            leftCol.layer = 5; leftCol.transform.SetParent(stage.transform, false);
            RectTransform lRt = leftCol.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero; lRt.anchorMax = new Vector2(0.45f, 1f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = new Vector2(-13f, 0f);
            Image lBg = leftCol.GetComponent<Image>();
            lBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.GlassSapphire);
            lBg.type = Image.Type.Sliced;

            GameObject rightCol = new GameObject("Right_TableVaultColumn", typeof(RectTransform));
            rightCol.layer = 5; rightCol.transform.SetParent(stage.transform, false);
            RectTransform rRt = rightCol.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.45f, 0f); rRt.anchorMax = Vector2.one;
            rRt.offsetMin = new Vector2(13f, 0f); rRt.offsetMax = Vector2.zero;

            // Header inside Left Audio Card
            GameObject aHdrGo = new GameObject("Txt_AudioHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
            aHdrGo.layer = 5; aHdrGo.transform.SetParent(leftCol.transform, false);
            RectTransform ahRt = aHdrGo.GetComponent<RectTransform>();
            ahRt.anchorMin = new Vector2(0f, 1f); ahRt.anchorMax = new Vector2(1f, 1f);
            ahRt.offsetMin = new Vector2(24f, -64f); ahRt.offsetMax = new Vector2(-24f, -14f);
            TextMeshProUGUI aHdr = aHdrGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(aHdr);
            aHdr.text = "AUDIO & PREFERENCES";
            aHdr.fontSize = 26f; aHdr.fontStyle = FontStyles.Bold;
            aHdr.color = FliporaLandscapeKit.GoldAccent;
            aHdr.alignment = TextAlignmentOptions.Center;

            // 3 Cyan Sliders
            Slider masterS = CreateCyanSliderRow(leftCol.transform, "MASTER VOLUME", -100f, 1.0f, capsuleSprite, circleSprite, out TextMeshProUGUI masterValTxt);
            Slider musicS = CreateCyanSliderRow(leftCol.transform, "MUSIC VOLUME", -222f, 0.7f, capsuleSprite, circleSprite, out TextMeshProUGUI musicValTxt);
            Slider sfxS = CreateCyanSliderRow(leftCol.transform, "SOUND FX", -344f, 0.8f, capsuleSprite, circleSprite, out TextMeshProUGUI sfxValTxt);

            // Mute All Audio Toggle
            Toggle muteToggle = CreateGreenToggleRow(leftCol.transform, "MUTE ALL AUDIO", -476f, capsuleSprite, circleSprite, out Image trackImg, out Image handleImg);

            // Quick Rules Summary Strip
            GameObject rulesStrip = new GameObject("QuickRules_Strip", typeof(RectTransform), typeof(Image));
            rulesStrip.layer = 5; rulesStrip.transform.SetParent(leftCol.transform, false);
            RectTransform rsRt = rulesStrip.GetComponent<RectTransform>();
            rsRt.anchorMin = new Vector2(0f, 0f); rsRt.anchorMax = new Vector2(1f, 0f);
            rsRt.offsetMin = new Vector2(26f, 134f); rsRt.offsetMax = new Vector2(-26f, 326f);
            Image rsImg = rulesStrip.GetComponent<Image>();
            rsImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
            rsImg.type = Image.Type.Sliced;

            GameObject rtGo = new GameObject("Txt_Rules", typeof(RectTransform), typeof(TextMeshProUGUI));
            rtGo.layer = 5; rtGo.transform.SetParent(rulesStrip.transform, false);
            RectTransform rtr = rtGo.GetComponent<RectTransform>();
            rtr.anchorMin = Vector2.zero; rtr.anchorMax = Vector2.one;
            rtr.offsetMin = new Vector2(18f, 12f); rtr.offsetMax = new Vector2(-18f, -12f);
            TextMeshProUGUI rTmp = rtGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(rTmp);
            rTmp.text =
                "• Match top discard by Color, Number, or Action.\n" +
                "• REVERSE flips turn direction; SKIP blocks next player.\n" +
                "• Tap the golden FLIP! orb on your second-to-last card!";
            rTmp.fontSize = 18f; rTmp.lineSpacing = 8f;
            rTmp.color = new Color(0.88f, 0.94f, 1f, 0.95f);

            // Action Buttons (SAVE & RESUME + LEAVE MATCH in Gameplay)
            bool isInGameplay = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Gameplay;
            Button doneBtn = FliporaPremiumSkin.CreateBeveledButton(
                leftCol.transform, isInGameplay ? "SAVE & RESUME" : "SAVE & CLOSE",
                FliporaPremiumSkin.BtnStyle.Emerald, isInGameplay ? 350f : 720f, 84f, 23f, null).GetComponent<Button>();
            RectTransform dRt = doneBtn.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(isInGameplay ? 0f : 0.5f, 0f);
            dRt.pivot = new Vector2(isInGameplay ? 0f : 0.5f, 0f);
            dRt.anchoredPosition = new Vector2(isInGameplay ? 26f : 0f, 26f);

            if (isInGameplay)
            {
                Button exitBtn = null;
                exitBtn = FliporaPremiumSkin.CreateBeveledButton(
                    leftCol.transform, "LEAVE MATCH", FliporaPremiumSkin.BtnStyle.Red, 350f, 84f, 23f, () =>
                    {
                        if (exitBtn != null) exitBtn.interactable = false;
                        if (doneBtn != null) doneBtn.interactable = false;
                        AudioManager.Instance?.SavePreferences();
                        Flipora.Gameplay.GameManager.ExitToMainMenu(refundEntryFee: false);
                    }).GetComponent<Button>();
                RectTransform eRt = exitBtn.GetComponent<RectTransform>();
                eRt.anchorMin = eRt.anchorMax = new Vector2(1f, 0f);
                eRt.pivot = new Vector2(1f, 0f);
                eRt.anchoredPosition = new Vector2(-26f, 26f);
            }

            // Right Column: Shared 2-1-2 Table Felt Gallery
            HomeLobbyPages.BuildLuxury212TableVault(rightCol.transform, () => OnTableThemeChanged?.Invoke());

            SettingsPopup popup = popupObj.AddComponent<SettingsPopup>();
            SetField(popup, "_masterSlider", masterS);
            SetField(popup, "_musicSlider", musicS);
            SetField(popup, "_sfxSlider", sfxS);
            SetField(popup, "_masterValText", masterValTxt);
            SetField(popup, "_musicValText", musicValTxt);
            SetField(popup, "_sfxValText", sfxValTxt);
            SetField(popup, "_muteToggle", muteToggle);
            SetField(popup, "_closeButton", cBtn);
            SetField(popup, "_doneButton", doneBtn);
            SetField(popup, "_toggleTrack", trackImg);
            SetField(popup, "_toggleHandle", handleImg);

            popup.Initialize();
            return popup;
        }

        private static Slider CreateCyanSliderRow(Transform parent, string label, float posY, float initialVal, Sprite capsuleSprite, Sprite circleSprite, out TextMeshProUGUI valTxtOut)
        {
            GameObject rowObj = new GameObject($"Row_{label}", typeof(RectTransform), typeof(Image));
            rowObj.layer = 5; rowObj.transform.SetParent(parent, false);
            RectTransform rt = rowObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, posY);
            rt.sizeDelta = new Vector2(-52f, 108f);

            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            rowBg.type = Image.Type.Sliced;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.layer = 5; lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lrt = lblObj.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(0.75f, 1f);
            lrt.offsetMin = new Vector2(24f, -44f); lrt.offsetMax = new Vector2(0f, -10f);
            TextMeshProUGUI lTxt = lblObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(lTxt);
            lTxt.text = label; lTxt.fontSize = 21f; lTxt.fontStyle = FontStyles.Bold; lTxt.color = Color.white;

            GameObject valObj = new GameObject("Txt_Val", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.layer = 5; valObj.transform.SetParent(rowObj.transform, false);
            RectTransform vrt = valObj.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0.7f, 1f); vrt.anchorMax = new Vector2(1f, 1f);
            vrt.offsetMin = new Vector2(0f, -44f); vrt.offsetMax = new Vector2(-24f, -10f);
            valTxtOut = valObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(valTxtOut);
            valTxtOut.text = $"{Mathf.RoundToInt(initialVal * 100f)}%";
            valTxtOut.fontSize = 21f; valTxtOut.fontStyle = FontStyles.Bold;
            valTxtOut.alignment = TextAlignmentOptions.Right;
            valTxtOut.color = FliporaLandscapeKit.GoldAccent;

            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObj.layer = 5; sliderObj.transform.SetParent(rowObj.transform, false);
            RectTransform srt = sliderObj.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f);
            srt.offsetMin = new Vector2(24f, 16f); srt.offsetMax = new Vector2(-24f, 52f);

            Slider slider = sliderObj.GetComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = initialVal;

            GameObject bgTrack = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgTrack.layer = 5; bgTrack.transform.SetParent(sliderObj.transform, false);
            RectTransform bgrt = bgTrack.GetComponent<RectTransform>();
            bgrt.anchorMin = new Vector2(0f, 0.25f); bgrt.anchorMax = new Vector2(1f, 0.75f);
            bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;
            Image bgImg = bgTrack.GetComponent<Image>();
            bgImg.sprite = capsuleSprite; bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.04f, 0.10f, 0.24f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.layer = 5; fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fart = fillArea.GetComponent<RectTransform>();
            fart.anchorMin = new Vector2(0f, 0.25f); fart.anchorMax = new Vector2(1f, 0.75f);
            fart.offsetMin = new Vector2(2f, 0f); fart.offsetMax = new Vector2(-2f, 0f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = 5; fill.transform.SetParent(fillArea.transform, false);
            RectTransform frt = fill.GetComponent<RectTransform>();
            frt.sizeDelta = Vector2.zero;
            Image fImg = fill.GetComponent<Image>();
            fImg.sprite = capsuleSprite; fImg.type = Image.Type.Sliced;
            fImg.color = new Color(0.24f, 0.88f, 1f, 1f);
            slider.fillRect = frt;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.layer = 5; handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform hart = handleArea.GetComponent<RectTransform>();
            hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one;
            hart.offsetMin = new Vector2(14f, 0f); hart.offsetMax = new Vector2(-14f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.layer = 5; handle.transform.SetParent(handleArea.transform, false);
            RectTransform hrt = handle.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(32f, 32f);
            Image hImg = handle.GetComponent<Image>();
            hImg.sprite = circleSprite; hImg.color = Color.white;

            slider.handleRect = hrt;
            slider.targetGraphic = hImg;
            return slider;
        }

        private static Toggle CreateGreenToggleRow(Transform parent, string label, float posY, Sprite capsuleSprite, Sprite circleSprite, out Image trackOut, out Image handleOut)
        {
            GameObject rowObj = new GameObject($"Row_{label}", typeof(RectTransform), typeof(Image));
            rowObj.layer = 5; rowObj.transform.SetParent(parent, false);
            RectTransform rt = rowObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, posY);
            rt.sizeDelta = new Vector2(-52f, 92f);

            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            rowBg.type = Image.Type.Sliced;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.layer = 5; lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lrt = lblObj.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(0.72f, 1f);
            lrt.offsetMin = new Vector2(24f, 0f); lrt.offsetMax = Vector2.zero;
            TextMeshProUGUI lTxt = lblObj.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(lTxt);
            lTxt.text = label; lTxt.fontSize = 22f; lTxt.fontStyle = FontStyles.Bold;
            lTxt.color = Color.white; lTxt.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject toggleObj = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle));
            toggleObj.layer = 5; toggleObj.transform.SetParent(rowObj.transform, false);
            RectTransform trt = toggleObj.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(1f, 0.5f);
            trt.pivot = new Vector2(1f, 0.5f);
            trt.anchoredPosition = new Vector2(-26f, 0f);
            trt.sizeDelta = new Vector2(114f, 48f);

            GameObject trackObj = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackObj.layer = 5; trackObj.transform.SetParent(toggleObj.transform, false);
            RectTransform trackRt = trackObj.GetComponent<RectTransform>();
            trackRt.anchorMin = Vector2.zero; trackRt.anchorMax = Vector2.one;
            trackRt.sizeDelta = Vector2.zero;
            trackOut = trackObj.GetComponent<Image>();
            trackOut.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Emerald);
            trackOut.type = Image.Type.Sliced;

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleObj.layer = 5; handleObj.transform.SetParent(trackObj.transform, false);
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();
            handleRt.anchorMin = handleRt.anchorMax = new Vector2(0.5f, 0.5f);
            handleRt.anchoredPosition = new Vector2(22f, 0f);
            handleRt.sizeDelta = new Vector2(36f, 36f);
            handleOut = handleObj.GetComponent<Image>();
            handleOut.sprite = circleSprite; handleOut.color = Color.white;

            Toggle toggle = toggleObj.GetComponent<Toggle>();
            toggle.targetGraphic = trackOut;
            return toggle;
        }

        private static void SetField(object target, string name, object value)
        {
            var f = target.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f?.SetValue(target, value);
        }
    }
}
