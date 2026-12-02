#pragma warning disable 0649
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Core;
using Flipora.UI.Gameplay;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Unified full-screen page router and active overlay lifecycle manager for FLIPORA Main Menu.
    /// All former floating center dialogs now route cleanly to dedicated full-screen Royal Arcade pages
    /// in HomeLobbyPages and WorldCityTourModal.
    /// </summary>
    public static class HomeLobbyModals
    {
        private static GameObject s_activeModal;

        public static void CloseActiveModal()
        {
            if (s_activeModal != null)
            {
                UnityEngine.Object.Destroy(s_activeModal);
                s_activeModal = null;
            }
        }

        public static void RegisterExternalActiveModal(GameObject modalRoot)
        {
            if (s_activeModal != null && s_activeModal != modalRoot)
            {
                UnityEngine.Object.Destroy(s_activeModal);
            }
            s_activeModal = modalRoot;
        }

        public static void ShowInfoDialog(Transform parent, string title, string message, string ctaLabel = "OK", Action onConfirm = null)
        {
            if (parent == null) return;
            CloseActiveModal();

            GameObject root = new GameObject($"Page_Info_{title}", typeof(RectTransform), typeof(Image));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            root.transform.SetAsLastSibling();
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.024f, 0.055f, 0.140f, 1.0f);

            // Top Header
            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.layer = 5;
            header.transform.SetParent(root.transform, false);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -44f);
            hRt.sizeDelta = new Vector2(0f, 110f);

            GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.layer = 5;
            titleGo.transform.SetParent(header.transform, false);
            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(40f, 0f);
            tRt.offsetMax = new Vector2(-40f, 0f);
            var tTmp = titleGo.GetComponent<TextMeshProUGUI>();
            tTmp.text = title;
            tTmp.fontSize = 36f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = new Color(0.98f, 0.84f, 0.34f, 1f);

            // Full-Screen Center Plaque
            GameObject card = new GameObject("InfoCard", typeof(RectTransform), typeof(Image));
            card.layer = 5;
            card.transform.SetParent(root.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.08f, 0.28f);
            crt.anchorMax = new Vector2(0.92f, 0.72f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            Image cImg = card.GetComponent<Image>();
            Sprite rounded = Resources.Load<Sprite>("UI/Sprite_Rounded_16") ?? FliporaUITheme.GetRoundedRectSprite();
            if (rounded != null) { cImg.sprite = rounded; cImg.type = Image.Type.Sliced; }
            cImg.color = new Color(0.055f, 0.115f, 0.255f, 0.96f);
            Outline cOl = card.AddComponent<Outline>();
            cOl.effectColor = new Color(0.92f, 0.72f, 0.24f, 0.85f);
            cOl.effectDistance = new Vector2(2.5f, -2.5f);

            GameObject msgGo = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            msgGo.layer = 5;
            msgGo.transform.SetParent(card.transform, false);
            RectTransform mRt = msgGo.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0f, 0.28f);
            mRt.anchorMax = new Vector2(1f, 0.94f);
            mRt.offsetMin = new Vector2(44f, 0f);
            mRt.offsetMax = new Vector2(-44f, 0f);
            var mTmp = msgGo.GetComponent<TextMeshProUGUI>();
            mTmp.text = message;
            mTmp.fontSize = 28f;
            mTmp.color = Color.white;
            mTmp.alignment = TextAlignmentOptions.Center;
            mTmp.textWrappingMode = TextWrappingModes.Normal;

            GameObject btnGo = new GameObject("Btn_Confirm", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.layer = 5;
            btnGo.transform.SetParent(card.transform, false);
            RectTransform bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.15f);
            bRt.sizeDelta = new Vector2(380f, 82f);
            Image bImg = btnGo.GetComponent<Image>();
            Sprite btnSp = Resources.Load<Sprite>("UI/Btn_Arcade_EmeraldGold") ?? FliporaUITheme.GetCapsuleSprite();
            if (btnSp != null) { bImg.sprite = btnSp; bImg.type = Image.Type.Sliced; }
            bImg.color = Color.white;

            GameObject lblGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.layer = 5;
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            var lTmp = lblGo.GetComponent<TextMeshProUGUI>();
            lTmp.text = ctaLabel;
            lTmp.fontSize = 26f;
            lTmp.fontStyle = FontStyles.Bold;
            lTmp.color = Color.white;
            lTmp.alignment = TextAlignmentOptions.Center;

            btnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                CloseActiveModal();
                onConfirm?.Invoke();
            });

            RegisterExternalActiveModal(root);
        }

        public static void ShowPrivateRoomDialog(Transform parent, Action<string, int> onLaunchMatch)
        {
            HomeLobbyPages.ShowPrivateRoomPage(parent, onLaunchMatch);
        }

        public static void ShowShopDialog(Transform parent, Action onWalletChanged, Action onClosed = null)
        {
            HomeLobbyPages.ShowShopPage(parent, onWalletChanged, onClosed);
        }

        public static void ShowFriendsDialog(Transform parent, Action onChallenge1v1, Action onChallenge2v2 = null, Action onWalletUpdated = null)
        {
            HomeLobbyPages.ShowFriendsPage(parent, onWalletUpdated, onChallenge1v1, onChallenge2v2 ?? onChallenge1v1);
        }

        public static void ShowProfileDialog(Transform parent, Action onOpenSettings = null, Action onWalletUpdated = null)
        {
            HomeLobbyPages.ShowProfilePage(parent, onOpenSettings, onWalletUpdated);
        }

        public static void ShowNotificationsDialog(Transform parent, Action onMarkedRead, Action onWalletUpdated = null)
        {
            HomeLobbyPages.ShowNotificationsPage(parent, onMarkedRead, onWalletUpdated);
        }

        public static void ShowTournamentDialog(Transform parent, Action onEnterTournament, Action onWalletUpdated = null)
        {
            HomeLobbyPages.ShowTournamentPage(parent, onEnterTournament, onWalletUpdated);
        }

        public static void ShowOnlineMatchDialog(Transform parent, MonoBehaviour coroutineHost, MatchModeType mode, Action onWalletUpdated, Action onLaunchMatch)
        {
            WorldCityTourModal.Show(parent, coroutineHost, mode, onWalletUpdated, onLaunchMatch);
        }

        public static void ShowDailyQuestsDialog(Transform parent, Action onWalletUpdated)
        {
            HomeLobbyPages.ShowRewardsPage(parent, onWalletUpdated);
        }

        public static void ShowSettingsDialog(Transform parent, Action onBack = null, Action onWalletUpdated = null)
        {
            HomeLobbyPages.ShowSettingsPage(parent, onBack, onWalletUpdated);
        }
    }
}
