#pragma warning disable 0649, 0169
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// HUD element for one player seat at the 4-player table.
    /// Handles avatar frame, player name, card count badge, and turn indicator.
    /// </summary>
    public class PlayerSeatHUDView : MonoBehaviour
    {
        [Header("Seat UI References")]
        [SerializeField] internal Image _avatarImage;
        [SerializeField] internal Image _avatarBorder;
        [SerializeField] internal Image _activeTurnGlow;
        [SerializeField] internal TextMeshProUGUI _nameText;
        [SerializeField] internal TextMeshProUGUI _cardCountText;
        [SerializeField] internal TextMeshProUGUI _coinsText;

        public string PlayerName { get; private set; }
        public int CardCount { get; private set; }

        private readonly Image[] _miniCardFan = new Image[5];
        private GameObject _miniFanRoot;
        private GameObject _allyBadgeObj;
        private GameObject _finishBadgeObj;
        private Image _finishBadgeBg;
        private TextMeshProUGUI _finishBadgeText;
        private Color _defaultCardCountColor = Color.white;
        private bool _styleInitialized;

        private void Awake()
        {
            EnsureArcadeSeatVisuals();
        }

        public void SetPlayer(string name, int cardCount, string coins = null, bool isLocalPlayer = false)
        {
            EnsureArcadeSeatVisuals();
            PlayerName = name;

            if (_nameText != null)
                _nameText.text = name;

            SetCardCount(cardCount, isLocalPlayer);

            if (_coinsText != null && !string.IsNullOrEmpty(coins))
                _coinsText.text = coins;
        }

        public void SetAvatar(Sprite avatar)
        {
            if (avatar == null) return;
            if (_avatarImage == null)
            {
                Transform inner = transform.Find("Avatar_Frame/Avatar_Mask/Avatar_Inner");
                if (inner != null) _avatarImage = inner.GetComponent<Image>();
            }
            if (_avatarImage != null)
            {
                _avatarImage.sprite = avatar;
                _avatarImage.preserveAspect = true;
                _avatarImage.color = Color.white;
            }
        }

        public void SetTeamAllyBadge(bool showAlly)
        {
            EnsureArcadeSeatVisuals();
            if (_allyBadgeObj != null)
            {
                _allyBadgeObj.SetActive(showAlly);
            }
        }

        public void SetFinishedRank(int finishRank, bool isLocalPlayer = false)
        {
            EnsureArcadeSeatVisuals();
            bool finished = finishRank > 0;
            if (_finishBadgeObj != null)
            {
                _finishBadgeObj.SetActive(finished);
                if (finished)
                {
                    if (_finishBadgeText != null)
                    {
                        _finishBadgeText.text = $"#{finishRank}";
                        _finishBadgeText.color = finishRank == 1 ? new Color(0.16f, 0.08f, 0f, 1f) : Color.white;
                    }
                    if (_finishBadgeBg != null)
                    {
                        _finishBadgeBg.color = finishRank switch
                        {
                            1 => new Color(1.00f, 0.82f, 0.20f, 1f),
                            2 => new Color(0.28f, 0.72f, 0.96f, 1f),
                            3 => new Color(0.84f, 0.50f, 0.24f, 1f),
                            _ => new Color(0.14f, 0.64f, 0.48f, 1f)
                        };
                    }
                }
            }

            if (_avatarImage != null)
            {
                _avatarImage.color = (!finished || finishRank == 1) ? Color.white : new Color(0.76f, 0.80f, 0.88f, 1f);
            }

            if (finished)
            {
                SetTurnActive(false);
                if (_miniFanRoot != null) _miniFanRoot.SetActive(false);
                if (_cardCountText != null)
                {
                    _cardCountText.text = finishRank == 1 ? "#1 WIN" : $"#{finishRank} DONE";
                    _cardCountText.color = finishRank == 1 ? new Color(1f, 0.86f, 0.28f, 1f) : new Color(0.56f, 0.92f, 1f, 1f);
                }
            }
            else if (_cardCountText != null)
            {
                _cardCountText.color = _defaultCardCountColor;
            }
        }

        public void SetCardCount(int cardCount, bool isLocalPlayer = false)
        {
            EnsureArcadeSeatVisuals();
            CardCount = cardCount;
            if (_cardCountText != null)
                _cardCountText.text = isLocalPlayer ? $"{cardCount} Cards" : $"{cardCount}";

            if (_miniFanRoot != null)
            {
                bool showFan = !isLocalPlayer && cardCount > 0;
                _miniFanRoot.SetActive(showFan);
                if (showFan)
                {
                    int visible = Mathf.Clamp(cardCount, 1, _miniCardFan.Length);
                    for (int i = 0; i < _miniCardFan.Length; i++)
                    {
                        if (_miniCardFan[i] != null)
                        {
                            _miniCardFan[i].gameObject.SetActive(i < visible);
                        }
                    }
                }
            }
        }

        public void SetTurnActive(bool isActive)
        {
            if (_activeTurnGlow != null)
            {
                EnsureFilledRing();
                _activeTurnGlow.gameObject.SetActive(isActive);
                _activeTurnGlow.fillAmount = isActive ? 1f : 0f;
            }
        }

        public void SetTurnTimerProgress(float normalizedRemaining)
        {
            if (_activeTurnGlow == null) return;
            EnsureFilledRing();
            if (!_activeTurnGlow.gameObject.activeSelf)
            {
                _activeTurnGlow.gameObject.SetActive(true);
            }
            _activeTurnGlow.fillAmount = Mathf.Clamp01(normalizedRemaining);
        }

        public void SetTurnProgress(float remainingSeconds, float totalSeconds = 15f, bool isActive = true)
        {
            if (_activeTurnGlow != null)
            {
                if (!isActive || remainingSeconds <= 0.005f)
                {
                    SetTurnActive(false);
                    return;
                }

                float denom = totalSeconds > 0f ? totalSeconds : 15f;
                SetTurnTimerProgress(remainingSeconds / denom);
            }
        }

        private void EnsureFilledRing()
        {
            if (_activeTurnGlow != null)
            {
                if (_activeTurnGlow.sprite == null)
                {
                    _activeTurnGlow.sprite = Resources.Load<Sprite>("UI/Sprite_TimerRing");
                }
                if (_activeTurnGlow.type != Image.Type.Filled || _activeTurnGlow.fillMethod != Image.FillMethod.Radial360)
                {
                    _activeTurnGlow.type = Image.Type.Filled;
                    _activeTurnGlow.fillMethod = Image.FillMethod.Radial360;
                    _activeTurnGlow.fillOrigin = (int)Image.Origin360.Top;
                    _activeTurnGlow.fillClockwise = true;
                }
            }
        }

        private void EnsureArcadeSeatVisuals()
        {
            if (_styleInitialized) return;
            _styleInitialized = true;
            if (_cardCountText != null) _defaultCardCountColor = _cardCountText.color;

            if (_nameText != null)
            {
                _nameText.outlineWidth = 0.28f;
                _nameText.outlineColor = new Color32(6, 10, 24, 245);

                // Dedicated compact nameplate capsule directly behind Txt_Name for readability on all arena themes
                Transform nameParent = _nameText.transform.parent;
                if (nameParent != null && nameParent.Find("Name_Backing") == null)
                {
                    GameObject pillGO = new GameObject("Name_Backing", typeof(RectTransform), typeof(Image));
                    pillGO.layer = gameObject.layer;
                    pillGO.transform.SetParent(nameParent, false);
                    int textSibling = _nameText.transform.GetSiblingIndex();
                    pillGO.transform.SetSiblingIndex(textSibling);

                    RectTransform nRt = _nameText.rectTransform;
                    RectTransform pRt = pillGO.GetComponent<RectTransform>();
                    pRt.anchorMin = new Vector2(0.5f, 0f);
                    pRt.anchorMax = new Vector2(0.5f, 0f);
                    pRt.pivot = new Vector2(0.5f, 0f);
                    pRt.anchoredPosition = new Vector2(0f, nRt.anchoredPosition.y + 2f);
                    pRt.sizeDelta = new Vector2(132f, 28f);

                    Image pillBg = pillGO.GetComponent<Image>();
                    Sprite cap = Resources.Load<Sprite>("UI/Sprite_Capsule");
                    if (cap != null) { pillBg.sprite = cap; pillBg.type = Image.Type.Sliced; }
                    pillBg.color = new Color(0.04f, 0.08f, 0.18f, 0.86f);
                    pillBg.raycastTarget = false;
                }
            }

            // Build Dynamic Fanned Mini Card Backs beside Avatar
            if (_avatarBorder != null && _miniFanRoot == null)
            {
                Sprite cardBack = Resources.Load<Sprite>("UI/Cards/Card_Back_Flipora");
                if (cardBack != null)
                {
                    _miniFanRoot = new GameObject("MiniCardFan", typeof(RectTransform));
                    _miniFanRoot.layer = gameObject.layer;
                    _miniFanRoot.transform.SetParent(_avatarBorder.transform, false);
                    RectTransform fanRt = _miniFanRoot.GetComponent<RectTransform>();
                    fanRt.anchorMin = new Vector2(0.5f, 0.5f);
                    fanRt.anchorMax = new Vector2(0.5f, 0.5f);
                    // Put fan cleanly on the inner table edge (or right below top chin) clear of piles & turn halo
                    float localX = transform.localPosition.x;
                    float localY = transform.localPosition.y;
                    if (Mathf.Abs(localX) <= 120f && localY > 120f)
                    {
                        fanRt.anchoredPosition = new Vector2(0f, -64f);
                        _miniFanRoot.transform.SetAsFirstSibling();
                    }
                    else
                    {
                        float sideX = localX < -120f ? 104f : -104f;
                        fanRt.anchoredPosition = new Vector2(sideX, -4f);
                    }
                    fanRt.sizeDelta = new Vector2(72f, 46f);

                    for (int i = 0; i < _miniCardFan.Length; i++)
                    {
                        GameObject cGO = new GameObject($"MiniCard_{i}", typeof(RectTransform), typeof(Image));
                        cGO.layer = gameObject.layer;
                        cGO.transform.SetParent(_miniFanRoot.transform, false);
                        RectTransform cRt = cGO.GetComponent<RectTransform>();
                        cRt.sizeDelta = new Vector2(26f, 38f);
                        float offset = i - 2f;
                        cRt.anchoredPosition = new Vector2(offset * 7.5f, -Mathf.Abs(offset) * 1.4f);
                        cRt.localRotation = Quaternion.Euler(0f, 0f, -offset * 9.5f);

                        Image cImg = cGO.GetComponent<Image>();
                        cImg.sprite = cardBack;
                        cImg.preserveAspect = true;
                        cImg.raycastTarget = false;
                        _miniCardFan[i] = cImg;
                    }
                    _miniFanRoot.SetActive(false);
                }
            }

            // Build Team 2v2 Ally Badge
            if (_avatarBorder != null && _allyBadgeObj == null)
            {
                _allyBadgeObj = new GameObject("Ally_Badge", typeof(RectTransform), typeof(Image));
                _allyBadgeObj.layer = gameObject.layer;
                _allyBadgeObj.transform.SetParent(_avatarBorder.transform, false);
                RectTransform aRt = _allyBadgeObj.GetComponent<RectTransform>();
                aRt.anchorMin = new Vector2(0.5f, 1f);
                aRt.anchorMax = new Vector2(0.5f, 1f);
                aRt.pivot = new Vector2(0.5f, 0f);
                aRt.anchoredPosition = new Vector2(0f, 8f);
                aRt.sizeDelta = new Vector2(78f, 24f);

                Image aImg = _allyBadgeObj.GetComponent<Image>();
                Sprite cap = Resources.Load<Sprite>("UI/Sprite_Capsule");
                if (cap != null) { aImg.sprite = cap; aImg.type = Image.Type.Sliced; }
                aImg.color = new Color(0.06f, 0.72f, 0.56f, 1f);
                aImg.raycastTarget = false;

                GameObject lblGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGO.transform.SetParent(_allyBadgeObj.transform, false);
                RectTransform lRt = lblGO.GetComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
                lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
                TextMeshProUGUI lbl = lblGO.GetComponent<TextMeshProUGUI>();
                lbl.text = "ALLY";
                lbl.fontSize = 14f;
                lbl.fontStyle = FontStyles.Bold;
                lbl.color = Color.white;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.raycastTarget = false;

                _allyBadgeObj.SetActive(false);
            }

            // Build Dynamic Finish-Rank Crown Pill (#1, #2, #3...)
            if (_avatarBorder != null && _finishBadgeObj == null)
            {
                _finishBadgeObj = new GameObject("FinishRank_Badge", typeof(RectTransform), typeof(Image));
                _finishBadgeObj.layer = gameObject.layer;
                _finishBadgeObj.transform.SetParent(_avatarBorder.transform, false);
                RectTransform fRt = _finishBadgeObj.GetComponent<RectTransform>();
                fRt.anchorMin = new Vector2(1f, 1f);
                fRt.anchorMax = new Vector2(1f, 1f);
                fRt.pivot = new Vector2(0.85f, 0.85f);
                fRt.anchoredPosition = new Vector2(4f, 6f);
                fRt.sizeDelta = new Vector2(54f, 28f);

                _finishBadgeBg = _finishBadgeObj.GetComponent<Image>();
                Sprite cap = Resources.Load<Sprite>("UI/Sprite_Capsule");
                if (cap != null) { _finishBadgeBg.sprite = cap; _finishBadgeBg.type = Image.Type.Sliced; }
                _finishBadgeBg.color = new Color(1.00f, 0.82f, 0.20f, 1f);
                _finishBadgeBg.raycastTarget = false;

                GameObject fLblGO = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                fLblGO.layer = gameObject.layer;
                fLblGO.transform.SetParent(_finishBadgeObj.transform, false);
                RectTransform flRt = fLblGO.GetComponent<RectTransform>();
                flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
                flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
                _finishBadgeText = fLblGO.GetComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) _finishBadgeText.font = TMP_Settings.defaultFontAsset;
                _finishBadgeText.text = "#1";
                _finishBadgeText.fontSize = 15f;
                _finishBadgeText.fontStyle = FontStyles.Bold;
                _finishBadgeText.color = new Color(0.16f, 0.08f, 0f, 1f);
                _finishBadgeText.alignment = TextAlignmentOptions.Center;
                _finishBadgeText.raycastTarget = false;

                _finishBadgeObj.SetActive(false);
            }
        }
    }
}
