#pragma warning disable 0649, 0169
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Core;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Displays dynamic 7-day login streak tiles, active day highlight, live reward values,
    /// and claim action — works cleanly on existing scenes and freshly built scenes alike.
    /// </summary>
    public class DailyRewardBannerView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] internal TextMeshProUGUI _streakText;
        [SerializeField] internal TextMeshProUGUI _rewardDetailText;
        [SerializeField] internal Button _claimButton;
        [SerializeField] internal TextMeshProUGUI _claimButtonText;
        [SerializeField] internal Image _claimButtonBg;

        public event Action OnClaimClicked;

        private bool _cachedSprites;
        private Sprite _todayTileSprite;
        private Sprite _normalTileSprite;
        private Sprite _checkSprite;
        private Sprite _coinSprite;
        private Sprite _gemSprite;
        private Sprite _giftSprite;
        private Transform _valBadgeTransform;

        private void Awake()
        {
            CacheSceneTileSprites();

            if (_claimButton != null)
            {
                _claimButton.onClick.AddListener(() => OnClaimClicked?.Invoke());
            }

            // Also make the entire streak card interactive so tapping any tile opens/claims daily rewards
            Image panelImg = GetComponent<Image>();
            Button panelBtn = GetComponent<Button>();
            if (panelBtn == null && panelImg != null)
            {
                panelBtn = gameObject.AddComponent<Button>();
                panelBtn.targetGraphic = panelImg;
                panelBtn.transition = Selectable.Transition.None;
                panelBtn.onClick.AddListener(() => OnClaimClicked?.Invoke());
            }
        }

        private void CacheSceneTileSprites()
        {
            if (_cachedSprites) return;
            _cachedSprites = true;

            Transform daysRow = transform.Find("Days_Row");
            if (daysRow == null) return;

            Transform d1 = daysRow.Find("Day_1");
            Transform d4 = daysRow.Find("Day_4");
            Transform d5 = daysRow.Find("Day_5");
            Transform d6 = daysRow.Find("Day_6");
            Transform d7 = daysRow.Find("Day_7");

            if (d4 != null)
            {
                _todayTileSprite = d4.GetComponent<Image>()?.sprite;
                _coinSprite = d4.Find("Icon")?.GetComponent<Image>()?.sprite;
                _valBadgeTransform = d4.Find("Txt_Val");
            }
            if (d5 != null)
            {
                _normalTileSprite = d5.GetComponent<Image>()?.sprite;
                _gemSprite = d5.Find("Icon")?.GetComponent<Image>()?.sprite;
            }
            if (d1 != null)
            {
                _checkSprite = d1.Find("Icon")?.GetComponent<Image>()?.sprite;
                if (_normalTileSprite == null) _normalTileSprite = d1.GetComponent<Image>()?.sprite;
            }
            if (d6 != null && _coinSprite == null)
            {
                _coinSprite = d6.Find("Icon")?.GetComponent<Image>()?.sprite;
            }
            if (d7 != null)
            {
                _giftSprite = d7.Find("Icon")?.GetComponent<Image>()?.sprite;
            }
        }

        public void Configure(int streakDay, string rewardText, bool isClaimable, string nextClaimIn = "")
        {
            CacheSceneTileSprites();
            int clampedDay = Mathf.Clamp(streakDay, 1, 7);
            bool isCompactRail = transform.Find("Days_Row") == null;

            if (_streakText != null)
            {
                if (isCompactRail)
                {
                    string colHex = isClaimable ? "#FFE048" : "#6BF5A4";
                    _streakText.text = $"STREAK\n<color={colHex}>{clampedDay}/7</color>";
                }
                else
                {
                    _streakText.text = isClaimable
                        ? $"DAILY STREAK: <color=#FFE048>DAY {clampedDay}/7 • READY!</color>"
                        : $"DAILY STREAK: <color=#6BF5A4>DAY {clampedDay}/7 • COLLECTED</color>";
                }
            }

            if (isCompactRail)
            {
                Transform checkBadge = transform.Find("Streak_Check_Badge");
                if (checkBadge != null)
                {
                    checkBadge.gameObject.SetActive(!isClaimable);
                }
            }

            if (_rewardDetailText != null)
            {
                _rewardDetailText.text = rewardText;
            }

            if (_claimButton != null)
            {
                _claimButton.interactable = true;
            }

            if (_claimButtonBg != null)
            {
                _claimButtonBg.color = isClaimable
                    ? new Color(0.08f, 0.80f, 0.34f, 1f)
                    : new Color(0.10f, 0.42f, 0.68f, 0.96f);
            }

            if (_claimButtonText != null)
            {
                _claimButtonText.text = isClaimable ? "CLAIM" : (string.IsNullOrEmpty(nextClaimIn) ? "CLAIMED" : nextClaimIn);
            }

            RefreshSevenTiles(clampedDay, isClaimable);
        }

        private void RefreshSevenTiles(int currentDay, bool isClaimable)
        {
            Transform daysRow = transform.Find("Days_Row");
            if (daysRow == null) return;

            var tiers = GameModeContext.DailyStreakTiers;

            for (int d = 1; d <= 7; d++)
            {
                Transform tile = daysRow.Find($"Day_{d}");
                if (tile == null) continue;

                bool isPast = d < currentDay;
                bool isToday = d == currentDay;
                bool done = isPast || (isToday && !isClaimable);

                Image tileImg = tile.GetComponent<Image>();
                if (tileImg != null)
                {
                    if (isToday && _todayTileSprite != null)
                    {
                        tileImg.sprite = _todayTileSprite;
                        tileImg.type = Image.Type.Sliced;
                        tileImg.color = isClaimable ? Color.white : new Color(0.75f, 0.92f, 0.82f, 1f);
                    }
                    else if (_normalTileSprite != null)
                    {
                        tileImg.sprite = _normalTileSprite;
                        tileImg.type = Image.Type.Sliced;
                        tileImg.color = isPast ? new Color(0.50f, 0.78f, 0.88f, 0.92f) : Color.white;
                    }
                }

                // Update day number text color contrast cleanly
                Transform numT = tile.Find("Txt_Day");
                if (numT != null)
                {
                    var numTmp = numT.GetComponent<TextMeshProUGUI>();
                    if (numTmp != null)
                    {
                        numTmp.color = isToday ? new Color(0.24f, 0.12f, 0.02f) : Color.white;
                    }
                }

                // Update tile center Icon
                Transform iconT = tile.Find("Icon");
                if (iconT != null)
                {
                    Image iconImg = iconT.GetComponent<Image>();
                    RectTransform iconRt = iconT.GetComponent<RectTransform>();
                    if (iconImg != null)
                    {
                        Sprite targetIcon = done && _checkSprite != null
                            ? _checkSprite
                            : (d == 5 && _gemSprite != null ? _gemSprite
                                : (d == 7 && _giftSprite != null ? _giftSprite
                                    : (_coinSprite != null ? _coinSprite : iconImg.sprite)));
                        iconImg.sprite = targetIcon;
                    }
                    if (iconRt != null)
                    {
                        iconRt.anchoredPosition = isToday ? new Vector2(0f, 24f) : new Vector2(0f, 8f);
                        iconRt.sizeDelta = isToday ? new Vector2(54f, 48f) : new Vector2(52f, 52f);
                    }
                }

                // Place active Claim Button and Value label cleanly on currentDay tile
                if (isToday)
                {
                    if (_claimButton != null)
                    {
                        _claimButton.transform.SetParent(tile, false);
                        RectTransform cbRt = _claimButton.GetComponent<RectTransform>();
                        cbRt.anchorMin = new Vector2(0.5f, 0f);
                        cbRt.anchorMax = new Vector2(0.5f, 0f);
                        cbRt.pivot = new Vector2(0.5f, 0f);
                        cbRt.anchoredPosition = new Vector2(0f, 8f);
                        cbRt.sizeDelta = new Vector2(114f, 34f);
                    }

                    if (_valBadgeTransform != null)
                    {
                        _valBadgeTransform.SetParent(tile, false);
                        RectTransform vRt = _valBadgeTransform.GetComponent<RectTransform>();
                        vRt.anchorMin = new Vector2(0.5f, 0.5f);
                        vRt.anchorMax = new Vector2(0.5f, 0.5f);
                        vRt.anchoredPosition = new Vector2(0f, -12f);
                        vRt.sizeDelta = new Vector2(114f, 32f);
                        var vTmp = _valBadgeTransform.GetComponent<TextMeshProUGUI>();
                        if (vTmp != null && d - 1 < tiers.Length)
                        {
                            vTmp.text = tiers[d - 1].ShortLabel;
                        }
                    }

                    Transform oldDyn = tile.Find("Txt_SubVal");
                    if (oldDyn != null) oldDyn.gameObject.SetActive(false);
                }
                else
                {
                    // Ensure future/past tiles show clean short reward or "DONE" text at bottom
                    string lblText = done ? "DONE" : (d - 1 < tiers.Length ? tiers[d - 1].ShortLabel : "");
                    Color lblCol = done ? new Color(0.45f, 0.96f, 0.65f, 1f) : new Color(0.98f, 0.86f, 0.42f, 1f);
                    EnsureSubLabel(tile, lblText, lblCol);
                }
            }
        }

        private static void EnsureSubLabel(Transform tile, string text, Color col)
        {
            Transform subT = tile.Find("Txt_SubVal");
            TextMeshProUGUI tmp;
            if (subT == null)
            {
                GameObject go = new GameObject("Txt_SubVal", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.layer = 5;
                go.transform.SetParent(tile, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = new Vector2(4f, 8f);
                rt.offsetMax = new Vector2(-4f, 34f);
                tmp = go.GetComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
                tmp.fontSize = 16f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
            }
            else
            {
                subT.gameObject.SetActive(true);
                tmp = subT.GetComponent<TextMeshProUGUI>();
            }
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = col;
            }
        }
    }
}
