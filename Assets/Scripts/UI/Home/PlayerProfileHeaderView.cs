#pragma warning disable 0649, 0169
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Flipora.Core;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Top profile and status header for the FLIPORA home screen.
    /// Manages player identity, level crest, smooth animated XP progress bar, currencies, and notification access.
    /// </summary>
    public class PlayerProfileHeaderView : MonoBehaviour
    {
        private const string PrefUiLevel = "Flipora_LastShownLevel";
        private const string PrefUiXP = "Flipora_LastShownXP";

        [Header("Identity References")]
        [SerializeField] internal Image _avatarImage;
        [SerializeField] internal Button _avatarButton;
        [SerializeField] internal TextMeshProUGUI _usernameText;
        [SerializeField] internal TextMeshProUGUI _levelText;
        [SerializeField] internal Image _xpProgressBarFill;
        [SerializeField] internal TextMeshProUGUI _xpText;

        [Header("Currency References")]
        [SerializeField] internal CurrencyPillView _goldPill;
        [SerializeField] internal CurrencyPillView _gemsPill;

        [Header("Quick Utility References")]
        [SerializeField] internal Button _notificationButton;
        [SerializeField] internal GameObject _notificationBadge;
        [SerializeField] internal Button _settingsButton;

        private bool _skinUpgraded;
        private RectTransform _levelShieldRt;
        private Coroutine _xpAnimCoroutine;

        public CurrencyPillView GoldPill => _goldPill;
        public CurrencyPillView GemsPill => _gemsPill;

        public event Action OnAvatarClicked;
        public event Action OnNotificationClicked;
        public event Action OnSettingsClicked;

        private void Awake()
        {
            if (_avatarButton != null)
            {
                _avatarButton.onClick.AddListener(() => OnAvatarClicked?.Invoke());
            }

            if (_notificationButton != null)
            {
                _notificationButton.onClick.AddListener(() => OnNotificationClicked?.Invoke());
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(() => OnSettingsClicked?.Invoke());
            }

            UpgradeHeaderVisuals();
        }

        private void UpgradeHeaderVisuals()
        {
            if (_skinUpgraded) return;
            _skinUpgraded = true;

            // 1. Replace pale white-on-white shield with dark sapphire-gold crest + crisp stacked LV label
            if (_levelText != null)
            {
                Transform shieldTr = _levelText.transform.parent;
                if (shieldTr != null)
                {
                    _levelShieldRt = shieldTr as RectTransform;
                    if (_levelShieldRt != null)
                    {
                        _levelShieldRt.sizeDelta = new Vector2(72f, 72f);
                    }
                    Image shieldImg = shieldTr.GetComponent<Image>();
                    if (shieldImg != null)
                    {
                        shieldImg.sprite = FliporaPremiumSkin.GetLevelShieldSprite();
                        shieldImg.color = Color.white;
                        shieldImg.preserveAspect = true;
                    }
                }

                RectTransform lvRt = _levelText.rectTransform;
                lvRt.offsetMin = new Vector2(6f, 6f);
                lvRt.offsetMax = new Vector2(-6f, -6f);
                _levelText.textWrappingMode = TextWrappingModes.NoWrap;
                _levelText.enableAutoSizing = true;
                _levelText.fontSizeMin = 12f;
                _levelText.fontSizeMax = 21f;
                _levelText.lineSpacing = -14f;
                _levelText.alignment = TextAlignmentOptions.Center;
                _levelText.color = Color.white;
                _levelText.outlineWidth = 0.28f;
                _levelText.outlineColor = new Color32(4, 12, 34, 255);
            }

            // 2. Replace circle-stretched needle XP fill with crisp 9-sliced capsule inside a RectMask2D track
            if (_xpProgressBarFill != null)
            {
                Transform xpBgTr = _xpProgressBarFill.transform.parent;
                RectTransform fillRt = _xpProgressBarFill.rectTransform;

                if (xpBgTr != null)
                {
                    Transform existingClip = xpBgTr.Find("XP_Clip");
                    RectTransform clipRt;
                    if (existingClip == null)
                    {
                        GameObject clipGo = new GameObject("XP_Clip", typeof(RectTransform), typeof(RectMask2D));
                        clipGo.layer = xpBgTr.gameObject.layer;
                        clipGo.transform.SetParent(xpBgTr, false);
                        clipRt = clipGo.GetComponent<RectTransform>();
                        clipRt.anchorMin = Vector2.zero;
                        clipRt.anchorMax = Vector2.one;
                        clipRt.offsetMin = new Vector2(4f, 4f);
                        clipRt.offsetMax = new Vector2(-4f, -4f);
                        fillRt.SetParent(clipRt, false);
                    }
                    else
                    {
                        clipRt = existingClip.GetComponent<RectTransform>();
                        if (fillRt.parent != clipRt) fillRt.SetParent(clipRt, false);
                    }
                }

                _xpProgressBarFill.sprite = FliporaPremiumSkin.GetProgressPillSprite();
                _xpProgressBarFill.type = Image.Type.Sliced;
                _xpProgressBarFill.color = new Color(0.08f, 0.80f, 1f, 1f);
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(1f, 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
            }

            if (_xpText != null)
            {
                _xpText.transform.SetAsLastSibling();
                _xpText.textWrappingMode = TextWrappingModes.NoWrap;
                _xpText.enableAutoSizing = true;
                _xpText.fontSizeMin = 11f;
                _xpText.fontSizeMax = 16f;
                _xpText.color = Color.white;
                _xpText.outlineWidth = 0.28f;
                _xpText.outlineColor = new Color32(4, 10, 28, 255);
            }
        }

        public void SetPlayerData(string username, int level, float xpProgress, int gold, int gems, bool hasUnreadNotifications)
        {
            UpgradeHeaderVisuals();

            if (_usernameText != null) _usernameText.text = username;
            if (_goldPill != null) _goldPill.SetAmount(gold);
            if (_gemsPill != null) _gemsPill.SetAmount(gems);
            if (_notificationBadge != null) _notificationBadge.SetActive(hasUnreadNotifications);

            int reqCurrent = GameModeContext.GetXPRequiredForLevel(level);
            int targetXp = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(xpProgress) * reqCurrent), 0, reqCurrent);

            int prevLevel = PlayerPrefs.GetInt(PrefUiLevel, level);
            int prevXp = PlayerPrefs.GetInt(PrefUiXP, targetXp);
            if (!PlayerPrefs.HasKey(PrefUiLevel) || !PlayerPrefs.HasKey(PrefUiXP))
            {
                prevLevel = level;
                prevXp = targetXp;
                PlayerPrefs.SetInt(PrefUiLevel, prevLevel);
                PlayerPrefs.SetInt(PrefUiXP, prevXp);
                PlayerPrefs.Save();
            }

            bool hasGain = gameObject.activeInHierarchy &&
                (level > prevLevel || (level == prevLevel && targetXp > prevXp));

            if (hasGain)
            {
                if (_xpAnimCoroutine != null) StopCoroutine(_xpAnimCoroutine);
                _xpAnimCoroutine = StartCoroutine(AnimateXPGainRoutine(prevLevel, prevXp, level, targetXp));
            }
            else
            {
                ApplyLevelAndXPVisual(level, targetXp, reqCurrent);
                PlayerPrefs.SetInt(PrefUiLevel, level);
                PlayerPrefs.SetInt(PrefUiXP, targetXp);
                PlayerPrefs.Save();
            }
        }

        private void ApplyLevelAndXPVisual(int level, int currentXp, int requiredXp)
        {
            float ratio = requiredXp > 0 ? Mathf.Clamp01(currentXp / (float)requiredXp) : 0f;
            if (_levelText != null)
            {
                _levelText.text = $"<size=58%><color=#FFD866>LV</color></size>\n<b>{level}</b>";
            }
            if (_xpProgressBarFill != null)
            {
                RectTransform fillRt = _xpProgressBarFill.rectTransform;
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(ratio, 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                _xpProgressBarFill.enabled = ratio > 0.005f;
            }
            if (_xpText != null)
            {
                _xpText.text = $"{currentXp:N0} / {requiredXp:N0} XP";
            }
        }

        private IEnumerator AnimateXPGainRoutine(int fromLevel, int fromXp, int toLevel, int toXp)
        {
            int curLv = fromLevel;
            int curXp = fromXp;
            ApplyLevelAndXPVisual(curLv, curXp, GameModeContext.GetXPRequiredForLevel(curLv));

            float dur = 0.85f;
            float elapsed = 0f;

            // Compute continuous total XP delta across any level-ups
            int totalDelta = 0;
            if (toLevel == fromLevel)
            {
                totalDelta = Mathf.Max(0, toXp - fromXp);
            }
            else
            {
                totalDelta += Mathf.Max(0, GameModeContext.GetXPRequiredForLevel(fromLevel) - fromXp);
                for (int lv = fromLevel + 1; lv < toLevel; lv++)
                {
                    totalDelta += GameModeContext.GetXPRequiredForLevel(lv);
                }
                totalDelta += Mathf.Max(0, toXp);
            }

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                int stepDelta = Mathf.RoundToInt(totalDelta * eased);

                int simLv = fromLevel;
                int simXp = fromXp + stepDelta;
                int simReq = GameModeContext.GetXPRequiredForLevel(simLv);
                while (simXp >= simReq && simLv < toLevel)
                {
                    simXp -= simReq;
                    simLv++;
                    simReq = GameModeContext.GetXPRequiredForLevel(simLv);
                }

                if (simLv > curLv && _levelShieldRt != null)
                {
                    StartCoroutine(PunchLevelShieldRoutine());
                }
                curLv = simLv;
                ApplyLevelAndXPVisual(simLv, Mathf.Clamp(simXp, 0, simReq), simReq);
                yield return null;
            }

            int finalReq = GameModeContext.GetXPRequiredForLevel(toLevel);
            ApplyLevelAndXPVisual(toLevel, toXp, finalReq);
            if (toLevel > fromLevel && _levelShieldRt != null)
            {
                StartCoroutine(PunchLevelShieldRoutine());
            }

            PlayerPrefs.SetInt(PrefUiLevel, toLevel);
            PlayerPrefs.SetInt(PrefUiXP, toXp);
            PlayerPrefs.Save();
            _xpAnimCoroutine = null;
        }

        private IEnumerator PunchLevelShieldRoutine()
        {
            if (_levelShieldRt == null) yield break;
            float t = 0f;
            const float dur = 0.42f;
            while (t < dur)
            {
                if (_levelShieldRt == null) yield break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = 1f + 0.24f * Mathf.Sin(u * Mathf.PI);
                _levelShieldRt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (_levelShieldRt != null) _levelShieldRt.localScale = Vector3.one;
        }

        public void SetNotificationUnread(bool unread)
        {
            if (_notificationBadge != null) _notificationBadge.SetActive(unread);
        }
    }
}
