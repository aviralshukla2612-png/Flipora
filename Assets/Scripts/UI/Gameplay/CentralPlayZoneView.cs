#pragma warning disable 0649, 0169
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Central play zone containing draw pile, discard pile, active color indicator, and flow arrow.
    /// Features AAA casino luxury styling, exact card dimensions, and illuminated active color badge.
    /// </summary>
    public class CentralPlayZoneView : MonoBehaviour
    {
        [Header("Central Zone Elements")]
        [SerializeField] internal Button _drawPileButton;
        [SerializeField] internal Button _discardPileButton;
        [SerializeField] internal Image _discardCardFace;
        [SerializeField] internal TextMeshProUGUI _discardCardNumber;
        [SerializeField] internal Image _activeColorPip;
        [SerializeField] internal TextMeshProUGUI _activeColorLabel;
        [SerializeField] internal TextMeshProUGUI _directionArrowText;
        [SerializeField] internal Image _activeColorBorder;

        private RectTransform _orbitalArrowsRect;
        private Image _orbitalArrowsImg;
        private bool _isClockwise = true;
        private float _arrowPulseTimer = 0f;
        public Color ThemeArrowColor { get; private set; } = new Color(0.22f, 0.90f, 1f, 0.95f);

        public event Action OnDrawPileClicked;
        public event Action OnDiscardPileClicked;

        private void Awake()
        {
            if (_drawPileButton != null)
            {
                _drawPileButton.onClick.AddListener(() => OnDrawPileClicked?.Invoke());
                BuildDrawDeckDepthLayers();
                _drawPileButton.transform.localRotation = Quaternion.Euler(0f, 0f, 3.5f);
            }

            if (_discardPileButton != null)
            {
                _discardPileButton.onClick.AddListener(() => OnDiscardPileClicked?.Invoke());
                _discardPileButton.transform.localRotation = Quaternion.Euler(0f, 0f, -2.5f);

                // Enforce exact 144x216 card bounds & zero-margin border at runtime
                var dcRt = _discardPileButton.GetComponent<RectTransform>();
                if (dcRt != null) dcRt.sizeDelta = new Vector2(144f, 216f);

                Transform borderGold = _discardPileButton.transform.Find("Border_Gold");
                if (borderGold != null)
                {
                    var bgRt = borderGold.GetComponent<RectTransform>();
                    if (bgRt != null)
                    {
                        bgRt.anchorMin = Vector2.zero;
                        bgRt.anchorMax = Vector2.one;
                        bgRt.offsetMin = Vector2.zero;
                        bgRt.offsetMax = Vector2.zero;
                        bgRt.sizeDelta = Vector2.zero;
                    }

                    // Hide redundant procedural CenterOval if present
                    Transform centerOval = borderGold.Find("Face/CenterOval");
                    if (centerOval != null)
                    {
                        var covImg = centerOval.GetComponent<Image>();
                        if (covImg != null)
                        {
                            covImg.color = Color.clear;
                            covImg.enabled = false;
                        }
                    }
                }
            }

            StyleActiveColorHub();
            BuildFloorAmbientShadow();
            BuildOrbitalTurnArrows();
        }

        private void BuildFloorAmbientShadow()
        {
            if (transform.Find("Floor_AmbientHalo") != null) return;
            Sprite glowSp = Flipora.UI.FliporaPremiumSkin.GetSpotlightGlowSprite();
            if (glowSp == null) return;

            GameObject halo = new GameObject("Floor_AmbientHalo", typeof(RectTransform), typeof(Image));
            halo.layer = gameObject.layer;
            halo.transform.SetParent(transform, false);
            halo.transform.SetAsFirstSibling();

            RectTransform hRt = halo.GetComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.anchoredPosition = new Vector2(0f, -10f);
            hRt.sizeDelta = new Vector2(540f, 320f);

            Image hImg = halo.GetComponent<Image>();
            hImg.sprite = glowSp;
            hImg.color = new Color(0.03f, 0.08f, 0.22f, 0.22f);
            hImg.raycastTarget = false;
        }

        private void BuildDrawDeckDepthLayers()
        {
            if (_drawPileButton == null) return;
            Transform parent = _drawPileButton.transform;
            if (parent.Find("Deck_Depth_1") != null) return;

            Image topImg = _drawPileButton.GetComponent<Image>();
            Sprite backSprite = topImg != null && topImg.sprite != null
                ? topImg.sprite
                : Resources.Load<Sprite>("UI/Cards/Card_Back_Flipora");

            for (int i = 2; i >= 1; i--)
            {
                GameObject layerGO = new GameObject($"Deck_Depth_{i}", typeof(RectTransform), typeof(Image));
                layerGO.layer = _drawPileButton.gameObject.layer;
                layerGO.transform.SetParent(parent, false);
                layerGO.transform.SetAsFirstSibling();

                RectTransform lRt = layerGO.GetComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = new Vector2(-4f * i, -5f * i);
                lRt.offsetMax = new Vector2(-4f * i, -5f * i);

                Image lImg = layerGO.GetComponent<Image>();
                lImg.sprite = backSprite;
                lImg.preserveAspect = true;
                float shade = i == 2 ? 0.45f : 0.65f;
                lImg.color = new Color(shade, shade, shade + 0.05f, 1f);
                lImg.raycastTarget = false;
            }
        }

        private void BuildOrbitalTurnArrows()
        {
            if (_orbitalArrowsRect != null) return;
            Sprite arrowRing = Resources.Load<Sprite>("UI/Arena/FX_TurnArrowRing");
            if (arrowRing == null) return;

            GameObject ringGO = new GameObject("Orbital_TurnArrows", typeof(RectTransform), typeof(Image));
            ringGO.layer = gameObject.layer;
            ringGO.transform.SetParent(transform, false);
            ringGO.transform.SetAsFirstSibling();

            _orbitalArrowsRect = ringGO.GetComponent<RectTransform>();
            _orbitalArrowsRect.anchorMin = new Vector2(0.5f, 0.5f);
            _orbitalArrowsRect.anchorMax = new Vector2(0.5f, 0.5f);
            _orbitalArrowsRect.pivot = new Vector2(0.5f, 0.5f);
            _orbitalArrowsRect.anchoredPosition = Vector2.zero;
            _orbitalArrowsRect.sizeDelta = new Vector2(400f, 340f);

            _orbitalArrowsImg = ringGO.GetComponent<Image>();
            _orbitalArrowsImg.sprite = arrowRing;
            _orbitalArrowsImg.preserveAspect = false;
            _orbitalArrowsImg.color = ThemeArrowColor;
            _orbitalArrowsImg.raycastTarget = false;
            ringGO.SetActive(false);

            if (_directionArrowText != null)
            {
                _directionArrowText.gameObject.SetActive(true);
                _directionArrowText.rectTransform.anchoredPosition = new Vector2(0f, 134f);
                _directionArrowText.fontSize = 22f;
                _directionArrowText.fontStyle = FontStyles.Bold;
                _directionArrowText.outlineWidth = 0.24f;
                _directionArrowText.outlineColor = new Color32(6, 14, 34, 215);
                _directionArrowText.text = "CW >>";
                _directionArrowText.color = ThemeArrowColor;
            }
        }

        private void Update()
        {
            if (_orbitalArrowsRect == null || !_orbitalArrowsRect.gameObject.activeSelf) return;
            float speed = _isClockwise ? -260f : 260f;
            _orbitalArrowsRect.Rotate(0f, 0f, speed * Time.deltaTime);

            if (_arrowPulseTimer > 0f)
            {
                _arrowPulseTimer -= Time.deltaTime;
                float u = Mathf.Clamp01(_arrowPulseTimer / 0.85f);
                if (_orbitalArrowsImg != null)
                {
                    Color c = ThemeArrowColor;
                    c.a = u;
                    _orbitalArrowsImg.color = c;
                }
                if (_arrowPulseTimer <= 0f)
                {
                    _orbitalArrowsRect.gameObject.SetActive(false);
                }
            }
        }

        public void SetThemeArrowColor(Color col)
        {
            ThemeArrowColor = new Color(col.r, col.g, col.b, 0.95f);
            if (_orbitalArrowsImg != null)
            {
                _orbitalArrowsImg.color = ThemeArrowColor;
            }
            if (_directionArrowText != null)
            {
                _directionArrowText.color = ThemeArrowColor;
            }
        }

        private void StyleActiveColorHub()
        {
            Transform hub = transform.Find("Active_Color_Hub");
            if (hub == null) return;

            var hRt = hub.GetComponent<RectTransform>();
            if (hRt != null)
            {
                hRt.anchoredPosition = new Vector2(0f, 175f);
                hRt.sizeDelta = new Vector2(180f, 42f);
            }

            var hubImg = hub.GetComponent<Image>();
            if (hubImg != null)
            {
                var cap = FliporaUITheme.GetCapsuleSprite();
                if (cap != null)
                {
                    hubImg.sprite = cap;
                    hubImg.type = Image.Type.Sliced;
                }
                hubImg.color = new Color(0.04f, 0.09f, 0.16f, 0.95f);
            }

            // Create or style outer glowing border
            Transform borderTr = hub.Find("Border_Glow");
            if (borderTr == null)
            {
                GameObject borderObj = new GameObject("Border_Glow", typeof(RectTransform), typeof(Image));
                borderObj.transform.SetParent(hub, false);
                var bRt = borderObj.GetComponent<RectTransform>();
                bRt.anchorMin = Vector2.zero;
                bRt.anchorMax = Vector2.one;
                bRt.offsetMin = new Vector2(-2f, -2f);
                bRt.offsetMax = new Vector2(2f, 2f);
                bRt.sizeDelta = Vector2.zero;

                var bImg = borderObj.GetComponent<Image>();
                var cap = FliporaUITheme.GetCapsuleSprite();
                if (cap != null)
                {
                    bImg.sprite = cap;
                    bImg.type = Image.Type.Sliced;
                }
                bImg.color = new Color(0.96f, 0.78f, 0.27f, 0.65f);
                borderObj.transform.SetAsFirstSibling();
                _activeColorBorder = bImg;
            }
            else
            {
                _activeColorBorder = borderTr.GetComponent<Image>();
            }

            // Reposition ColorPip to the left side
            if (_activeColorPip != null)
            {
                var pRt = _activeColorPip.rectTransform;
                pRt.anchorMin = new Vector2(0f, 0.5f);
                pRt.anchorMax = new Vector2(0f, 0.5f);
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = new Vector2(24f, 0f);
                pRt.sizeDelta = new Vector2(20f, 20f);

                var circle = FliporaUITheme.GetCircleSprite();
                if (circle != null) _activeColorPip.sprite = circle;
            }

            // Center the Color Name label
            if (_activeColorLabel != null)
            {
                var lRt = _activeColorLabel.rectTransform;
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = new Vector2(40f, 0f);
                lRt.offsetMax = new Vector2(-12f, 0f);
                _activeColorLabel.alignment = TextAlignmentOptions.Center;
                _activeColorLabel.fontSize = 18f;
                _activeColorLabel.fontStyle = FontStyles.Bold;
                _activeColorLabel.characterSpacing = 2f;
            }
        }

        public void SetDiscardVisible(bool visible)
        {
            if (_discardCardFace != null)
                _discardCardFace.gameObject.SetActive(visible);

            if (_discardCardNumber != null)
                _discardCardNumber.gameObject.SetActive(visible);
        }

        public void SetDiscardCard(string number, Color suitColor)
        {
            SetDiscardVisible(true);

            Flipora.Gameplay.CardColor suitEnum = Flipora.Gameplay.CardColor.Wild;
            if (suitColor.r > 0.65f && suitColor.g < 0.35f && suitColor.b < 0.35f)
                suitEnum = Flipora.Gameplay.CardColor.Red;
            else if (suitColor.r > 0.70f && suitColor.g > 0.50f && suitColor.b < 0.35f)
                suitEnum = Flipora.Gameplay.CardColor.Yellow;
            else if (suitColor.g > 0.50f && suitColor.r < 0.35f)
                suitEnum = Flipora.Gameplay.CardColor.Green;
            else if (suitColor.b > 0.60f && suitColor.r < 0.35f)
                suitEnum = Flipora.Gameplay.CardColor.Blue;

            if (_discardCardFace != null)
            {
                // Hide procedural CenterOval image so the pre-rendered luxury swoosh shines through
                Transform centerOval = _discardCardFace.transform.Find("CenterOval");
                if (centerOval != null)
                {
                    var covImg = centerOval.GetComponent<Image>();
                    if (covImg != null)
                    {
                        covImg.color = Color.clear;
                        covImg.enabled = false;
                    }
                }

                Sprite suitSprite = FliporaUITheme.GetCardSuitSprite(suitEnum);
                if (suitSprite != null)
                {
                    _discardCardFace.sprite = suitSprite;
                    _discardCardFace.color = Color.white;
                }
                else
                {
                    _discardCardFace.color = suitColor;
                }

                var rt = _discardCardFace.rectTransform;
                if (rt != null)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.sizeDelta = Vector2.zero;
                }
            }

            if (_discardCardNumber != null)
            {
                _discardCardNumber.enableAutoSizing = true;
                _discardCardNumber.fontSizeMin = 22f;
                _discardCardNumber.fontSizeMax = (number.Length > 2) ? 40f : 66f;
                _discardCardNumber.fontStyle = FontStyles.Bold | FontStyles.Italic;
                _discardCardNumber.textWrappingMode = TextWrappingModes.NoWrap;
                _discardCardNumber.overflowMode = TextOverflowModes.Truncate;
                _discardCardNumber.text = number;

                bool isWild = suitEnum == Flipora.Gameplay.CardColor.Wild;
                bool isYellow = suitEnum == Flipora.Gameplay.CardColor.Yellow;
                _discardCardNumber.color = isWild ? Color.white : (isYellow ? new Color(0.12f, 0.10f, 0.02f) : suitColor);
            }
        }

        public void SetActiveColor(string colorName, Color colorVal)
        {
            if (_activeColorPip != null)
                _activeColorPip.color = colorVal;

            if (_activeColorLabel != null)
            {
                _activeColorLabel.text = colorName.ToUpper();
                _activeColorLabel.fontStyle = FontStyles.Bold;
                _activeColorLabel.color = Color.white;
            }

            if (_activeColorBorder != null)
            {
                _activeColorBorder.color = new Color(colorVal.r, colorVal.g, colorVal.b, 0.85f);
            }
        }

        public void SetDirection(bool clockwise)
        {
            _isClockwise = clockwise;

            if (_directionArrowText != null)
            {
                _directionArrowText.text = clockwise ? "CW >>" : "<< CCW";
            }
        }
    }
}
