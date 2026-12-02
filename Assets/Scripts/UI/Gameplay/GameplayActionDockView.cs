#pragma warning disable 0649, 0169
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Bottom action dock containing PLAY CARD, DRAW CARD, and UNO! 3D glossy controls.
    /// Anchored cleanly above bottom-right safe area with beveled 9-slice buttons and specular UNO! orb.
    /// </summary>
    public class GameplayActionDockView : MonoBehaviour
    {
        [Header("Action Buttons")]
        [SerializeField] internal Button _drawButton;
        [SerializeField] internal TextMeshProUGUI _drawButtonText;
        [SerializeField] internal Button _unoButton;
        [SerializeField] internal TextMeshProUGUI _unoButtonText;
        [SerializeField] internal Button _playButton;
        [SerializeField] internal TextMeshProUGUI _playButtonText;

        public enum UnoButtonMode
        {
            Inactive,
            Declare,
            Challenge
        }

        public event Action OnDrawClicked;
        public event Action OnUnoClicked;
        public event Action OnPlayClicked;

        private UnoButtonMode _currentUnoMode = UnoButtonMode.Inactive;
        private Vector3 _unoBaseScale = Vector3.one;
        private Image _playImg;
        private Image _drawImg;
        private Image _unoImg;
        private Flipora.UI.FliporaPremiumSkin.BtnStyle? _lastPlayStyle;
        private Flipora.UI.FliporaPremiumSkin.BtnStyle? _lastDrawStyle;
        private bool? _lastUnoHighlight;

        private void Awake()
        {
            ApplyPremiumDockLayoutAndSkin();

            if (_drawButton != null)
                _drawButton.onClick.AddListener(() => OnDrawClicked?.Invoke());

            if (_unoButton != null)
                _unoButton.onClick.AddListener(() => OnUnoClicked?.Invoke());

            if (_playButton != null)
                _playButton.onClick.AddListener(() => OnPlayClicked?.Invoke());
        }

        private void ApplyPremiumDockLayoutAndSkin()
        {
            RectTransform dockRt = GetComponent<RectTransform>();
            if (dockRt != null)
            {
                dockRt.anchorMin = new Vector2(1f, 0f);
                dockRt.anchorMax = new Vector2(1f, 0f);
                dockRt.pivot = new Vector2(1f, 0f);
                dockRt.anchoredPosition = new Vector2(-26f, 20f);
                dockRt.sizeDelta = new Vector2(456f, 186f);
            }

            if (_playButton != null)
            {
                RectTransform pRt = _playButton.GetComponent<RectTransform>();
                if (pRt != null)
                {
                    pRt.anchorMin = new Vector2(0f, 1f);
                    pRt.anchorMax = new Vector2(0f, 1f);
                    pRt.pivot = new Vector2(0f, 1f);
                    pRt.anchoredPosition = new Vector2(0f, -6f);
                    pRt.sizeDelta = new Vector2(258f, 78f);
                }
                _playImg = _playButton.GetComponent<Image>();
                ConfigureGlossyPillButton(_playButton, _playImg, _playButtonText, Flipora.UI.FliporaPremiumSkin.BtnStyle.DarkSlate);
            }

            if (_drawButton != null)
            {
                RectTransform dRt = _drawButton.GetComponent<RectTransform>();
                if (dRt != null)
                {
                    dRt.anchorMin = new Vector2(0f, 0f);
                    dRt.anchorMax = new Vector2(0f, 0f);
                    dRt.pivot = new Vector2(0f, 0f);
                    dRt.anchoredPosition = new Vector2(0f, 6f);
                    dRt.sizeDelta = new Vector2(258f, 78f);
                }
                _drawImg = _drawButton.GetComponent<Image>();
                ConfigureGlossyPillButton(_drawButton, _drawImg, _drawButtonText, Flipora.UI.FliporaPremiumSkin.BtnStyle.Blue);
            }

            if (_unoButton != null)
            {
                RectTransform uRt = _unoButton.GetComponent<RectTransform>();
                if (uRt != null)
                {
                    uRt.anchorMin = new Vector2(1f, 0.5f);
                    uRt.anchorMax = new Vector2(1f, 0.5f);
                    uRt.pivot = new Vector2(1f, 0.5f);
                    uRt.anchoredPosition = new Vector2(0f, 0f);
                    uRt.sizeDelta = new Vector2(174f, 174f);
                    _unoBaseScale = Vector3.one;
                }

                _unoImg = _unoButton.GetComponent<Image>();
                ApplyUnoOrbVisual(false);

                _unoButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                ColorBlock uCb = _unoButton.colors;
                uCb.normalColor = Color.white;
                uCb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
                uCb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
                uCb.disabledColor = new Color(0.92f, 0.90f, 0.94f, 0.94f);
                uCb.fadeDuration = 0.08f;
                _unoButton.colors = uCb;
            }
        }

        private static void ConfigureGlossyPillButton(
            Button btn,
            Image img,
            TextMeshProUGUI txt,
            Flipora.UI.FliporaPremiumSkin.BtnStyle style)
        {
            if (img != null)
            {
                img.sprite = Flipora.UI.FliporaPremiumSkin.GetGlossyButtonSprite(style);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            if (btn != null)
            {
                btn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
                cb.pressedColor = new Color(0.84f, 0.88f, 0.94f, 1f);
                cb.disabledColor = new Color(0.86f, 0.90f, 0.96f, 0.92f);
                cb.fadeDuration = 0.08f;
                btn.colors = cb;
            }

            if (txt != null)
            {
                RectTransform tRt = txt.rectTransform;
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(16f, 6f);
                tRt.offsetMax = new Vector2(-16f, -4f);

                txt.fontSize = 24f;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 15f;
                txt.fontSizeMax = 25f;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.color = Color.white;
                txt.outlineWidth = 0.22f;
                txt.outlineColor = new Color32(6, 12, 28, 235);
            }
        }

        private void ApplyUnoOrbVisual(bool highlight)
        {
            if (_lastUnoHighlight.HasValue && _lastUnoHighlight.Value == highlight) return;
            _lastUnoHighlight = highlight;

            if (_unoImg == null && _unoButton != null) _unoImg = _unoButton.GetComponent<Image>();
            if (_unoImg != null)
            {
                Sprite orbSprite = Flipora.UI.FliporaPremiumSkin.GetGlossyOrbButtonSprite(highlight)
                    ?? Resources.Load<Sprite>("UI/Arena/Btn_Orb_Uno");
                if (orbSprite != null)
                {
                    _unoImg.sprite = orbSprite;
                    _unoImg.type = Image.Type.Simple;
                    _unoImg.preserveAspect = true;
                    _unoImg.color = Color.white;
                }
            }

            if (_unoButtonText != null)
            {
                RectTransform utRt = _unoButtonText.rectTransform;
                utRt.anchorMin = Vector2.zero;
                utRt.anchorMax = Vector2.one;
                utRt.offsetMin = new Vector2(10f, 6f);
                utRt.offsetMax = new Vector2(-10f, -4f);

                _unoButtonText.enableAutoSizing = true;
                _unoButtonText.fontSizeMin = 16f;
                _unoButtonText.fontSizeMax = 44f;
                _unoButtonText.fontStyle = FontStyles.Bold | FontStyles.Italic;
                _unoButtonText.outlineWidth = 0.30f;
                _unoButtonText.outlineColor = new Color32(42, 6, 8, 248);
            }
        }

        private void SetPlayPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle style, Color textColor)
        {
            if (!_lastPlayStyle.HasValue || _lastPlayStyle.Value != style)
            {
                _lastPlayStyle = style;
                if (_playImg == null && _playButton != null) _playImg = _playButton.GetComponent<Image>();
                if (_playImg != null)
                {
                    _playImg.sprite = Flipora.UI.FliporaPremiumSkin.GetGlossyButtonSprite(style);
                    _playImg.type = Image.Type.Sliced;
                    _playImg.color = Color.white;
                }
            }
            if (_playButtonText != null) _playButtonText.color = textColor;
        }

        private void SetDrawPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle style, Color textColor)
        {
            if (!_lastDrawStyle.HasValue || _lastDrawStyle.Value != style)
            {
                _lastDrawStyle = style;
                if (_drawImg == null && _drawButton != null) _drawImg = _drawButton.GetComponent<Image>();
                if (_drawImg != null)
                {
                    _drawImg.sprite = Flipora.UI.FliporaPremiumSkin.GetGlossyButtonSprite(style);
                    _drawImg.type = Image.Type.Sliced;
                    _drawImg.color = Color.white;
                }
            }
            if (_drawButtonText != null)
            {
                _drawButtonText.color = textColor;
                bool darkText = style == Flipora.UI.FliporaPremiumSkin.BtnStyle.Gold;
                _drawButtonText.outlineWidth = darkText ? 0.08f : 0.22f;
                _drawButtonText.outlineColor = darkText ? new Color32(255, 240, 190, 120) : new Color32(6, 12, 28, 235);
            }
        }

        private void Update()
        {
            if (_unoButton == null) return;
            if (_currentUnoMode == UnoButtonMode.Declare || _currentUnoMode == UnoButtonMode.Challenge)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.06f;
                _unoButton.transform.localScale = _unoBaseScale * s;
            }
            else if (_unoButton.transform.localScale != _unoBaseScale)
            {
                _unoButton.transform.localScale = _unoBaseScale;
            }
        }

        public void SetPlayInteractable(bool interactable)
        {
            if (_playButton != null)
                _playButton.interactable = interactable;
        }

        public void SetPlayButtonState(bool isHumanTurn, CardView selectedCard, Flipora.Gameplay.CardData topDiscard, Flipora.Gameplay.CardColor activeColor)
        {
            if (_playButton == null) return;

            if (!isHumanTurn)
            {
                _playButton.interactable = false;
                SetPlayPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.DarkSlate, new Color(0.68f, 0.78f, 0.94f, 0.90f));
                if (_playButtonText != null) _playButtonText.text = "WAITING...";
                return;
            }

            if (selectedCard == null || selectedCard.BoundData == null)
            {
                _playButton.interactable = false;
                SetPlayPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.DarkSlate, new Color(0.86f, 0.92f, 1f, 0.96f));
                if (_playButtonText != null) _playButtonText.text = "SELECT CARD";
                return;
            }

            bool isPlayable = topDiscard != null &&
                Flipora.Gameplay.RuleValidator.CanPlayCard(selectedCard.BoundData, topDiscard, activeColor, null, true);

            _playButton.interactable = isPlayable;
            if (isPlayable)
            {
                SetPlayPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.Emerald, Color.white);
                if (_playButtonText != null) _playButtonText.text = "PLAY CARD";
            }
            else
            {
                SetPlayPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.Red, new Color(1f, 0.90f, 0.90f, 0.96f));
                if (_playButtonText != null) _playButtonText.text = "CANNOT PLAY";
            }
        }

        public void SetDrawButtonState(bool isHumanTurn, bool hasDrawn)
        {
            if (_drawButton == null) return;

            if (!isHumanTurn)
            {
                _drawButton.interactable = false;
                SetDrawPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.DarkSlate, new Color(0.68f, 0.78f, 0.94f, 0.90f));
                if (_drawButtonText != null) _drawButtonText.text = "DRAW";
                return;
            }

            _drawButton.interactable = true;
            if (hasDrawn)
            {
                SetDrawPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.Gold, new Color(0.10f, 0.14f, 0.28f, 1f));
                if (_drawButtonText != null) _drawButtonText.text = "PASS TURN";
            }
            else
            {
                SetDrawPillStyle(Flipora.UI.FliporaPremiumSkin.BtnStyle.Blue, Color.white);
                if (_drawButtonText != null) _drawButtonText.text = "DRAW CARD";
            }
        }

        public void SetUnoButtonState(UnoButtonMode mode, string targetName = null, bool isDeclared = false)
        {
            _currentUnoMode = mode;
            if (_unoButton == null) return;
            _unoButton.gameObject.SetActive(true);

            switch (mode)
            {
                case UnoButtonMode.Challenge:
                    ApplyUnoOrbVisual(true);
                    _unoButton.interactable = true;
                    if (_unoButtonText != null)
                    {
                        _unoButtonText.text = string.IsNullOrEmpty(targetName) ? "CATCH!" : $"CATCH\n{targetName}";
                        _unoButtonText.color = Color.white;
                    }
                    break;

                case UnoButtonMode.Declare:
                    ApplyUnoOrbVisual(true);
                    _unoButton.interactable = true;
                    if (_unoButtonText != null)
                    {
                        _unoButtonText.text = isDeclared ? "SAFE!" : "FLIP!";
                        _unoButtonText.color = isDeclared ? new Color(0.84f, 1f, 0.88f) : new Color(1f, 0.96f, 0.72f);
                    }
                    break;

                case UnoButtonMode.Inactive:
                default:
                    ApplyUnoOrbVisual(false);
                    _unoButton.interactable = false;
                    if (_unoButtonText != null)
                    {
                        _unoButtonText.text = "FLIP!";
                        _unoButtonText.color = new Color(1f, 0.94f, 0.74f, 0.94f);
                    }
                    break;
            }
        }

        public void SetUnoActive(bool isActive)
        {
            if (_unoButton != null)
                _unoButton.gameObject.SetActive(isActive);
        }
    }
}
