#pragma warning disable 0649, 0169
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Core;

namespace Flipora.UI.Auth
{
    /// <summary>
    /// Handles the FLIPORA 16:9 Landscape Welcome Gate (Continue with Google &amp; Play as Guest)
    /// and transitions cleanly into 02_MainMenu.
    /// </summary>
    [DisallowMultipleComponent]
    public class AuthFlowController : MonoBehaviour
    {
        private const string PrefAuthProvider = "Flipora_AuthProvider";

        [Tooltip("Legacy delay value kept for scene serialization compatibility; auto-advance only runs if _autoAdvanceAsGuest is also enabled.")]
        [SerializeField] private float _autoAdvanceDelay = 0f;

        [Tooltip("Must stay false so the user explicitly chooses Continue with Google or Play as Guest before entering the lobby.")]
        [SerializeField] private bool _autoAdvanceAsGuest = false;

        private bool _isSelectionLocked = false;
        private bool _hasTransitioned = false;
        private TextMeshProUGUI _statusText;
        private Button _googleButton;
        private Button _guestButton;

        private void Awake()
        {
            BuildWelcomeStageIfMissing();
        }

        private IEnumerator Start()
        {
            if (_autoAdvanceAsGuest && _autoAdvanceDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(_autoAdvanceDelay);
                while (SceneLoader.Instance != null && SceneLoader.Instance.IsLoading)
                {
                    yield return null;
                }
                ProceedToMainMenu();
            }
        }

        private void BuildWelcomeStageIfMissing()
        {
            Transform screenRoot = transform.Find("SafeAreaContainer/ScreenRoot");
            if (screenRoot == null) return;

            Transform existing = screenRoot.Find("LoginGateView");
            if (existing != null)
            {
                WireExistingLoginButtons(existing);
                return;
            }

            // Clear legacy guest spinner splash if present
            Transform oldSplash = screenRoot.Find("SplashView");
            if (oldSplash != null) Destroy(oldSplash.gameObject);

            GameObject created = BuildLoginHierarchy(screenRoot, this, out _statusText);
            if (created != null)
            {
                WireExistingLoginButtons(created.transform);
            }
        }

        private void WireExistingLoginButtons(Transform loginRoot)
        {
            _googleButton = loginRoot.Find("AuthButtons/Btn_ContinueGoogle")?.GetComponent<Button>();
            _guestButton = loginRoot.Find("AuthButtons/Btn_PlayGuest")?.GetComponent<Button>();
            _statusText = loginRoot.Find("Txt_Status")?.GetComponent<TextMeshProUGUI>();

            if (_googleButton != null)
            {
                _googleButton.onClick.RemoveAllListeners();
                _googleButton.onClick.AddListener(HandleContinueWithGoogle);
            }
            if (_guestButton != null)
            {
                _guestButton.onClick.RemoveAllListeners();
                _guestButton.onClick.AddListener(HandlePlayAsGuest);
            }

            AttachInteractiveLegalFooter(loginRoot);
        }

        private static void AttachInteractiveLegalFooter(Transform loginRoot)
        {
            if (loginRoot == null) return;
            Transform existingFooter = loginRoot.Find("LegalFooter_Row");
            if (existingFooter != null) return;

            Transform oldTxt = loginRoot.Find("Txt_Legal");
            if (oldTxt != null) oldTxt.gameObject.SetActive(false);

            GameObject row = new GameObject("LegalFooter_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = 5;
            row.transform.SetParent(loginRoot, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.04f);
            rt.sizeDelta = new Vector2(680f, 40f);
            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            void AddLink(string label, bool showPrivacy)
            {
                GameObject btnGo = new GameObject($"Btn_{label.Replace(" ", "")}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.layer = 5;
                btnGo.transform.SetParent(row.transform, false);
                Image bg = btnGo.GetComponent<Image>();
                bg.color = new Color(1f, 1f, 1f, 0.01f);
                LayoutElement le = btnGo.GetComponent<LayoutElement>();
                le.preferredWidth = 188f;
                Button btn = btnGo.GetComponent<Button>();
                btn.onClick.AddListener(() => ShowLegalDialog(loginRoot.root, showPrivacy));

                GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.layer = 5;
                txtGo.transform.SetParent(btnGo.transform, false);
                RectTransform tr = txtGo.GetComponent<RectTransform>();
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                FliporaLandscapeKit.ApplyDefaultFont(tmp);
                tmp.text = $"<u>{label}</u>";
                tmp.fontSize = 19f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.84f, 0.92f, 1f, 0.96f);
                tmp.raycastTarget = false;
            }

            void AddSeparator(string text, float width)
            {
                GameObject sepGo = new GameObject("Sep", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
                sepGo.layer = 5;
                sepGo.transform.SetParent(row.transform, false);
                sepGo.GetComponent<LayoutElement>().preferredWidth = width;
                TextMeshProUGUI tmp = sepGo.GetComponent<TextMeshProUGUI>();
                FliporaLandscapeKit.ApplyDefaultFont(tmp);
                tmp.text = text;
                tmp.fontSize = 18f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.70f, 0.80f, 0.94f, 0.85f);
                tmp.raycastTarget = false;
            }

            AddLink("Terms of Service", false);
            AddSeparator("•", 20f);
            AddLink("Privacy Policy", true);
            AddSeparator($"•  v{Application.version}", 104f);
        }

        /// <summary>
        /// Displays a scrollable in-app Terms of Service &amp; Privacy Policy dialog over the active canvas.
        /// </summary>
        public static void ShowLegalDialog(Transform rootParent, bool startWithPrivacy)
        {
            if (rootParent == null) return;
            Transform old = rootParent.Find("Modal_LegalInfo");
            if (old != null) Destroy(old.gameObject);

            GameObject modal = new GameObject("Modal_LegalInfo", typeof(RectTransform), typeof(Image));
            modal.layer = 5;
            modal.transform.SetParent(rootParent, false);
            modal.transform.SetAsLastSibling();
            RectTransform mRt = modal.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
            mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;
            Image scrim = modal.GetComponent<Image>();
            scrim.color = new Color(0.02f, 0.05f, 0.14f, 0.88f);
            scrim.raycastTarget = true;

            GameObject card = new GameObject("Legal_Card", typeof(RectTransform), typeof(Image));
            card.layer = 5;
            card.transform.SetParent(modal.transform, false);
            RectTransform cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(1260f, 760f);
            Image cBg = card.GetComponent<Image>();
            cBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            cBg.type = Image.Type.Sliced;
            cBg.color = Color.white;

            GameObject hdrGo = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            hdrGo.layer = 5;
            hdrGo.transform.SetParent(card.transform, false);
            RectTransform hRt = hdrGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = new Vector2(40f, -86f); hRt.offsetMax = new Vector2(-140f, -24f);
            TextMeshProUGUI titleTmp = hdrGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(titleTmp);
            titleTmp.text = startWithPrivacy ? "PRIVACY POLICY" : "TERMS OF SERVICE";
            titleTmp.fontSize = 30f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = FliporaLandscapeKit.GoldAccent;

            GameObject bodyGo = new GameObject("Txt_Body", typeof(RectTransform), typeof(TextMeshProUGUI));
            bodyGo.layer = 5;
            bodyGo.transform.SetParent(card.transform, false);
            RectTransform bRt = bodyGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(44f, 122f); bRt.offsetMax = new Vector2(-44f, -104f);
            TextMeshProUGUI bodyTmp = bodyGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(bodyTmp);
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;
            bodyTmp.fontSize = 21f;
            bodyTmp.lineSpacing = 8f;
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.color = new Color(0.92f, 0.96f, 1f, 0.96f);

            const string privacyCopy =
                "FLIPORA Privacy Notice\n\n" +
                "• Local Storage: Your display name, avatar choice, virtual coins, gems, match stats, and audio preferences are stored locally on your device using Unity PlayerPrefs.\n" +
                "• Multiplayer & Chat: When connected to an online game server, your chosen display name, avatar index, and in-match card actions or quick chat messages are transmitted to synchronize active rooms.\n" +
                "• No Real-Money Gambling: Virtual Coins and Gems have zero real-world monetary value and cannot be exchanged, withdrawn, or cashed out.\n" +
                "• Data Deletion: You can erase all locally stored player profile and preference data anytime from Settings -> Reset Data.\n" +
                "• Updates: Please review this notice before installing store updates.";

            const string termsCopy =
                "FLIPORA Terms of Service\n\n" +
                "• License & Fair Play: FLIPORA is provided for personal entertainment. Automated bots/exploits against other players are prohibited.\n" +
                "• Virtual Currency: Coins, Gems, Arena Stamps, and Leaderboard points are virtual game items only with no cash or real-world value.\n" +
                "• Fair Scoring Notice: Virtual Coins and Gems are used purely for in-game match entry and tournament scoring with zero monetary value.\n" +
                "• Availability: Online multiplayer features require an active network server; single-player and local bot tables remain playable offline.";

            void ApplyTab(bool privacy)
            {
                titleTmp.text = privacy ? "PRIVACY POLICY" : "TERMS OF SERVICE";
                bodyTmp.text = privacy ? privacyCopy : termsCopy;
            }
            ApplyTab(startWithPrivacy);

            GameObject tabPrivacy = FliporaPremiumSkin.CreateBeveledButton(
                card.transform, "PRIVACY POLICY", FliporaPremiumSkin.BtnStyle.Blue, 250f, 64f, 20f, () => ApplyTab(true));
            RectTransform tpRt = tabPrivacy.GetComponent<RectTransform>();
            tpRt.anchorMin = tpRt.anchorMax = new Vector2(0f, 0f);
            tpRt.pivot = new Vector2(0f, 0f);
            tpRt.anchoredPosition = new Vector2(42f, 30f);

            GameObject tabTerms = FliporaPremiumSkin.CreateBeveledButton(
                card.transform, "TERMS OF SERVICE", FliporaPremiumSkin.BtnStyle.DarkSlate, 260f, 64f, 20f, () => ApplyTab(false));
            RectTransform tt2Rt = tabTerms.GetComponent<RectTransform>();
            tt2Rt.anchorMin = tt2Rt.anchorMax = new Vector2(0f, 0f);
            tt2Rt.pivot = new Vector2(0f, 0f);
            tt2Rt.anchoredPosition = new Vector2(310f, 30f);

            GameObject closeBtn = FliporaPremiumSkin.CreateBeveledButton(
                card.transform, "CLOSE", FliporaPremiumSkin.BtnStyle.Emerald, 220f, 64f, 22f, () => Destroy(modal));
            RectTransform clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = clRt.anchorMax = new Vector2(1f, 0f);
            clRt.pivot = new Vector2(1f, 0f);
            clRt.anchoredPosition = new Vector2(-42f, 30f);
        }

        /// <summary>
        /// Builds the full-screen 16:9 Royal Midnight Sapphire Login Gate with Continue with Google &amp; Play as Guest.
        /// Shared by runtime Awake and SceneSetup/Rebuild editor builders.
        /// </summary>
        public static GameObject BuildLoginHierarchy(Transform screenRoot, AuthFlowController controller, out TextMeshProUGUI statusTmp)
        {
            statusTmp = null;
            if (screenRoot == null) return null;

            GameObject root = new GameObject("LoginGateView", typeof(RectTransform));
            root.layer = 5;
            root.transform.SetParent(screenRoot, false);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Hero 16:9 Championship & FLIPORA Crown Stage
            GameObject bgGo = new GameObject("Hero_Stage_BG", typeof(RectTransform), typeof(Image));
            bgGo.layer = 5;
            bgGo.transform.SetParent(root.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            Sprite heroSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Hero_Stage_Champion_16x9");
            if (heroSprite != null)
            {
                bgImg.sprite = heroSprite;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            }
            bgImg.raycastTarget = false;

            // 2. Subtitle pill ("ROYAL CARD ARENA") beneath FLIPORA crown artwork
            GameObject tagPill = new GameObject("Tagline_Pill", typeof(RectTransform), typeof(Image));
            tagPill.layer = 5;
            tagPill.transform.SetParent(root.transform, false);
            RectTransform tagRt = tagPill.GetComponent<RectTransform>();
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 0.77f);
            tagRt.sizeDelta = new Vector2(390f, 52f);
            Image tagImg = tagPill.GetComponent<Image>();
            tagImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            tagImg.type = Image.Type.Sliced;
            tagImg.raycastTarget = false;

            GameObject tagTxtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagTxtGo.layer = 5;
            tagTxtGo.transform.SetParent(tagPill.transform, false);
            RectTransform ttRt = tagTxtGo.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero; ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(16f, 2f); ttRt.offsetMax = new Vector2(-16f, -2f);
            TextMeshProUGUI tagTmp = tagTxtGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(tagTmp);
            tagTmp.text = "ROYAL CARD ARENA";
            tagTmp.fontSize = 23f;
            tagTmp.fontStyle = FontStyles.Bold;
            tagTmp.alignment = TextAlignmentOptions.Center;
            tagTmp.color = FliporaLandscapeKit.GoldAccent;
            tagTmp.raycastTarget = false;

            // 3. Center-Bottom Dual Primary CTA Row: Continue with Google + Play as Guest
            GameObject btnRow = new GameObject("AuthButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.layer = 5;
            btnRow.transform.SetParent(root.transform, false);
            RectTransform rowRt = btnRow.GetComponent<RectTransform>();
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.135f);
            rowRt.sizeDelta = new Vector2(960f, 108f);

            HorizontalLayoutGroup hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 42f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // Left Button: Continue with Google
            GameObject googleGo = FliporaPremiumSkin.CreateBeveledButton(
                btnRow.transform, "CONTINUE WITH GOOGLE", FliporaPremiumSkin.BtnStyle.GooglePearl,
                450f, 92f, 23f, () => controller?.HandleContinueWithGoogle());
            googleGo.name = "Btn_ContinueGoogle";

            Transform googleLbl = googleGo.transform.Find("Lbl");
            if (googleLbl != null)
            {
                RectTransform glRt = googleLbl.GetComponent<RectTransform>();
                glRt.offsetMin = new Vector2(84f, 6f);
                glRt.offsetMax = new Vector2(-20f, -4f);
            }

            Sprite gIcon = FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Icon_Google_G");
            if (gIcon != null)
            {
                GameObject gBadge = new GameObject("Icon_Google", typeof(RectTransform), typeof(Image));
                gBadge.layer = 5;
                gBadge.transform.SetParent(googleGo.transform, false);
                RectTransform gbRt = gBadge.GetComponent<RectTransform>();
                gbRt.anchorMin = gbRt.anchorMax = new Vector2(0f, 0.5f);
                gbRt.anchoredPosition = new Vector2(48f, 0f);
                gbRt.sizeDelta = new Vector2(46f, 46f);
                Image gbImg = gBadge.GetComponent<Image>();
                gbImg.sprite = gIcon;
                gbImg.preserveAspect = true;
                gbImg.raycastTarget = false;
            }

            // Right Button: Play as Guest
            GameObject guestGo = FliporaPremiumSkin.CreateBeveledButton(
                btnRow.transform, "> PLAY AS GUEST", FliporaPremiumSkin.BtnStyle.Emerald,
                450f, 92f, 25f, () => controller?.HandlePlayAsGuest());
            guestGo.name = "Btn_PlayGuest";

            // 4. Status + Legal Footer
            GameObject statusGo = new GameObject("Txt_Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusGo.layer = 5;
            statusGo.transform.SetParent(root.transform, false);
            RectTransform stRt = statusGo.GetComponent<RectTransform>();
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 0.22f);
            stRt.sizeDelta = new Vector2(720f, 40f);
            statusTmp = statusGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(statusTmp);
            statusTmp.text = string.Empty;
            statusTmp.fontSize = 22f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.color = FliporaLandscapeKit.GoldAccent;
            statusTmp.raycastTarget = false;

            GameObject legalGo = new GameObject("Txt_Legal", typeof(RectTransform), typeof(TextMeshProUGUI));
            legalGo.layer = 5;
            legalGo.transform.SetParent(root.transform, false);
            RectTransform lgRt = legalGo.GetComponent<RectTransform>();
            lgRt.anchorMin = lgRt.anchorMax = new Vector2(0.5f, 0.04f);
            lgRt.sizeDelta = new Vector2(760f, 36f);
            TextMeshProUGUI lgTmp = legalGo.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(lgTmp);
            lgTmp.text = "Terms of Service  •  Privacy Policy  •  v1.0";
            lgTmp.fontSize = 19f;
            lgTmp.alignment = TextAlignmentOptions.Center;
            lgTmp.color = new Color(0.76f, 0.85f, 0.98f, 0.88f);
            lgTmp.raycastTarget = false;

            return root;
        }

        public void HandleContinueWithGoogle()
        {
            if (_isSelectionLocked || _hasTransitioned) return;
            SetAuthButtonsLocked(true);

            AudioClip sfx = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (sfx != null) Flipora.Audio.AudioManager.Instance?.PlayUI(sfx);

            if (_statusText != null) _statusText.text = "OPENING GOOGLE SIGN-IN...";

            GoogleSignInBridge.Instance.SignIn(
                onSuccess: account =>
                {
                    if (_hasTransitioned) return;
                    GameModeContext.SetGoogleAccount(account.DisplayName, account.Email, account.UserId);
                    if (_statusText != null)
                        _statusText.text = $"SIGNED IN AS {GameModeContext.Username.ToUpperInvariant()} • CONNECTING...";
                    StartCoroutine(TransitionAfterBriefFeedback(0.28f));
                },
                onCancel: () =>
                {
                    if (_hasTransitioned) return;
                    SetAuthButtonsLocked(false);
                    if (_statusText != null)
                        _statusText.text = "GOOGLE SIGN-IN CANCELLED";
                },
                onError: err =>
                {
                    if (_hasTransitioned) return;
                    SetAuthButtonsLocked(false);
                    Debug.LogWarning($"[AuthFlowController] Google Sign-In failed: {err}");
                    if (_statusText != null)
                        _statusText.text = "GOOGLE POPUP UNAVAILABLE — TAP PLAY AS GUEST OR RETRY";
                });
        }

        public void HandlePlayAsGuest()
        {
            if (!GameModeContext.IsSignedInWithGoogle && string.IsNullOrEmpty(PlayerPrefs.GetString("Flipora_Username", string.Empty)))
            {
                GameModeContext.SetUsername(GameModeContext.DefaultUsername);
            }
            BeginAuthTransition(
                "Guest",
                "ENTERING ROYAL ARENA AS GUEST...",
                0.18f);
        }

        private void SetAuthButtonsLocked(bool locked)
        {
            _isSelectionLocked = locked;
            if (_googleButton != null) _googleButton.interactable = !locked;
            if (_guestButton != null) _guestButton.interactable = !locked;
        }

        private void BeginAuthTransition(string provider, string statusMessage, float feedbackDelay)
        {
            if (_isSelectionLocked || _hasTransitioned) return;
            SetAuthButtonsLocked(true);

            AudioClip sfx = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
            if (sfx != null) Flipora.Audio.AudioManager.Instance?.PlayUI(sfx);

            PlayerPrefs.SetString(PrefAuthProvider, provider);
            PlayerPrefs.Save();
            if (_statusText != null) _statusText.text = statusMessage;
            StartCoroutine(TransitionAfterBriefFeedback(feedbackDelay));
        }

        private IEnumerator TransitionAfterBriefFeedback(float wait)
        {
            yield return new WaitForSecondsRealtime(wait);
            while (SceneLoader.Instance != null && SceneLoader.Instance.IsLoading)
            {
                yield return null;
            }
            ProceedToMainMenu();
        }

        public void ProceedToMainMenu()
        {
            if (_hasTransitioned) return;
            _hasTransitioned = true;

            Debug.Log("[AuthFlowController] Transitioning to 02_MainMenu...");
            if (SceneLoader.Instance != null && !SceneLoader.Instance.IsLoading)
            {
                SceneLoader.Instance.LoadScene(SceneNames.MainMenu);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }
    }
}
