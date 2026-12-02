#pragma warning disable 0649, 0169
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Individual playing card component in the player's hand or table.
    /// Handles selection lift (-28 px), glow outline, and click callbacks.
    /// </summary>
    public class CardView : MonoBehaviour
    {
        [Header("Card References")]
        [SerializeField] internal Image _backgroundImage;
        [SerializeField] internal Image _borderGlowImage;
        [SerializeField] internal Image _centerEmblemImage;
        [SerializeField] internal TextMeshProUGUI _centerValueText;
        [SerializeField] internal TextMeshProUGUI _topLeftValueText;
        [SerializeField] internal TextMeshProUGUI _bottomRightValueText;
        [SerializeField] internal Button _cardButton;

        public event Action<CardView> OnCardClicked;

        private bool _isSelected;
        private Vector2 _originalAnchoredPosition;
        private float _originalRotation;

        public bool IsSelected => _isSelected;
        public string CardId { get; private set; }
        public string SuitColor { get; private set; }
        public string FaceValue { get; private set; }
        public Flipora.Gameplay.CardData BoundData { get; private set; }
        private Color _baseColor = Color.white;

        private void Awake()
        {
            if (_cardButton != null)
            {
                _cardButton.onClick.AddListener(() => OnCardClicked?.Invoke(this));
            }
            EnforceCardGeometry();
        }

        private void EnforceCardGeometry()
        {
            // Ensure card root is clean 144 x 206
            var rootRt = transform as RectTransform;
            if (rootRt != null && (rootRt.sizeDelta.x > 180f || rootRt.sizeDelta.y > 260f))
            {
                rootRt.sizeDelta = new Vector2(144f, 206f);
            }

            // Enforce gold border has 0 delta so it never stretches beyond card boundary
            Transform border = transform.Find("Border_Gold");
            if (border != null)
            {
                var bRt = border.GetComponent<RectTransform>();
                if (bRt != null)
                {
                    bRt.anchorMin = Vector2.zero;
                    bRt.anchorMax = Vector2.one;
                    bRt.offsetMin = Vector2.zero;
                    bRt.offsetMax = Vector2.zero;
                    bRt.sizeDelta = Vector2.zero;
                }
            }

            // Enforce Face inside Border_Gold
            if (_backgroundImage != null)
            {
                var fRt = _backgroundImage.rectTransform;
                if (fRt != null)
                {
                    fRt.anchorMin = Vector2.zero;
                    fRt.anchorMax = Vector2.one;
                    fRt.offsetMin = Vector2.zero;
                    fRt.offsetMax = Vector2.zero;
                    fRt.sizeDelta = Vector2.zero;
                }
            }

            // Hide procedural center emblem image since luxury card face sprite already features the tilted swoosh
            if (_centerEmblemImage != null)
            {
                _centerEmblemImage.color = Color.clear;
                _centerEmblemImage.enabled = false;
            }

            // Enforce Txt_BottomRight is active and inverted 180 degrees around center pivot so it never pokes below card
            if (_bottomRightValueText != null)
            {
                _bottomRightValueText.gameObject.SetActive(true);
                var brRt = _bottomRightValueText.rectTransform;
                brRt.anchorMin = new Vector2(1f, 0f);
                brRt.anchorMax = new Vector2(1f, 0f);
                brRt.pivot = new Vector2(0.5f, 0.5f);
                brRt.anchoredPosition = new Vector2(-24f, 24f);
                brRt.localEulerAngles = new Vector3(0f, 0f, 180f);
            }
        }

        public void SetupFromData(Flipora.Gameplay.CardData data)
        {
            BoundData = data;
            if (data == null) return;

            Color col = data.Color switch
            {
                Flipora.Gameplay.CardColor.Red => new Color(0.86f, 0.12f, 0.14f),
                Flipora.Gameplay.CardColor.Yellow => new Color(0.98f, 0.70f, 0.04f),
                Flipora.Gameplay.CardColor.Green => new Color(0.02f, 0.64f, 0.28f),
                Flipora.Gameplay.CardColor.Blue => new Color(0.05f, 0.42f, 0.88f),
                _ => new Color(0.12f, 0.14f, 0.18f) // Wild / Special Dark Carbon
            };
            bool isDark = data.Color == Flipora.Gameplay.CardColor.Yellow;

            if (_backgroundImage != null)
            {
                Sprite suitSprite = FliporaUITheme.GetCardSuitSprite(data.Color);
                if (suitSprite != null)
                {
                    _backgroundImage.sprite = suitSprite;
                    _backgroundImage.color = Color.white;
                }
                else
                {
                    _backgroundImage.color = col;
                }
            }

            Setup(data.Id, data.Color.ToString(), data.GetDisplayValue(), col, isDark);
        }

        public void Setup(string cardId, string suitColor, string faceValue, Color suitColorVal, bool isDarkText = false)
        {
            EnforceCardGeometry();
            CardId = cardId;
            SuitColor = suitColor;
            FaceValue = faceValue;
            _baseColor = suitColorVal;

            if (_backgroundImage != null && _backgroundImage.sprite == null)
            {
                _backgroundImage.color = suitColorVal;
            }

            string centerText = faceValue;
            string cornerText = faceValue;

            switch (faceValue)
            {
                case "SKIP":
                    centerText = "SKIP";
                    cornerText = "SK";
                    break;
                case "REVERSE":
                case "REV":
                    centerText = "REV";
                    cornerText = "REV";
                    break;
                case "DRAW_TWO":
                case "+2":
                    centerText = "+2";
                    cornerText = "+2";
                    break;
                case "WILD":
                    centerText = "WILD";
                    cornerText = "W";
                    break;
                case "WILD_DRAW4":
                case "+4":
                    centerText = "+4";
                    cornerText = "+4";
                    break;
                default:
                    centerText = faceValue;
                    cornerText = faceValue;
                    break;
            }

            bool isWildCard = suitColorVal == new Color(0.12f, 0.14f, 0.18f) || suitColor.Equals("Wild", StringComparison.OrdinalIgnoreCase);

            if (_centerValueText != null)
            {
                _centerValueText.enableAutoSizing = true;
                _centerValueText.fontSizeMin = 22f;
                _centerValueText.fontSizeMax = (centerText.Length > 2) ? 40f : 66f;
                _centerValueText.fontStyle = FontStyles.Bold | FontStyles.Italic;
                _centerValueText.textWrappingMode = TextWrappingModes.NoWrap;
                _centerValueText.overflowMode = TextOverflowModes.Truncate;
                _centerValueText.text = centerText;
                // High contrast suit colors inside center swoosh (strong outline for Wild)
                _centerValueText.color = isWildCard ? Color.white : (isDarkText ? new Color(0.12f, 0.10f, 0.02f) : suitColorVal);
                _centerValueText.outlineWidth = isWildCard ? 0.28f : 0.12f;
                _centerValueText.outlineColor = isWildCard ? new Color32(10, 14, 28, 250) : new Color32(255, 255, 255, 160);
            }

            if (_topLeftValueText != null)
            {
                _topLeftValueText.gameObject.SetActive(true);
                _topLeftValueText.enableAutoSizing = true;
                _topLeftValueText.fontSizeMin = 14f;
                _topLeftValueText.fontSizeMax = (cornerText.Length > 2) ? 20f : 26f;
                _topLeftValueText.fontStyle = FontStyles.Bold | FontStyles.Italic;
                _topLeftValueText.textWrappingMode = TextWrappingModes.NoWrap;
                _topLeftValueText.overflowMode = TextOverflowModes.Truncate;
                _topLeftValueText.text = cornerText;
                _topLeftValueText.color = isDarkText ? new Color(0.04f, 0.10f, 0.18f) : Color.white;
            }

            if (_bottomRightValueText != null)
            {
                _bottomRightValueText.gameObject.SetActive(true);
                _bottomRightValueText.enableAutoSizing = true;
                _bottomRightValueText.fontSizeMin = 14f;
                _bottomRightValueText.fontSizeMax = (cornerText.Length > 2) ? 20f : 26f;
                _bottomRightValueText.fontStyle = FontStyles.Bold | FontStyles.Italic;
                _bottomRightValueText.textWrappingMode = TextWrappingModes.NoWrap;
                _bottomRightValueText.overflowMode = TextOverflowModes.Truncate;
                _bottomRightValueText.text = cornerText;
                _bottomRightValueText.color = isDarkText ? new Color(0.04f, 0.10f, 0.18f) : Color.white;
            }

            SetSelected(false);
        }

        public void SetPlayableHighlight(bool isPlayable, bool isHumanTurn)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.color = (isPlayable || !isHumanTurn) ? Color.white : new Color(0.70f, 0.70f, 0.75f, 1f);
            }

            if (_centerEmblemImage != null)
            {
                _centerEmblemImage.color = Color.clear;
                _centerEmblemImage.enabled = false;
            }

            // Brilliant glowing gold border for playable cards
            if (_borderGlowImage != null && !_isSelected)
            {
                _borderGlowImage.gameObject.SetActive(isPlayable && isHumanTurn);
                _borderGlowImage.color = new Color(0.96f, 0.82f, 0.32f, 0.95f);
            }

            // Playable cards are smoothly elevated +14px to invite the player's touch
            RectTransform rect = transform as RectTransform;
            if (rect != null && !_isSelected)
            {
                float liftY = (isPlayable && isHumanTurn) ? 14f : 0f;
                rect.anchoredPosition = _originalAnchoredPosition + new Vector2(0f, liftY);
            }
        }

        public void SetOriginalTransform(Vector2 pos, float rot)
        {
            _originalAnchoredPosition = pos;
            _originalRotation = rot;
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            RectTransform rect = transform as RectTransform;
            if (rect != null)
            {
                // Lift card exactly 28px when selected
                float liftY = _isSelected ? 28f : 0f;
                rect.anchoredPosition = _originalAnchoredPosition + new Vector2(0f, liftY);
            }

            if (_borderGlowImage != null)
            {
                _borderGlowImage.gameObject.SetActive(_isSelected);
            }
        }
    }
}
