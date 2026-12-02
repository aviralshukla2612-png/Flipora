using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Color mode determining how ThemedGraphic pulls color from the active theme.
    /// </summary>
    public enum ThemedColorMode
    {
        Semantic,
        CardColor
    }

    /// <summary>
    /// Automatic theming helper component.
    /// Attaches to any GameObject with a Graphic (Image, Text, TMP_Text) and binds
    /// its color to the FLIPORA design system. Updates immediately in the Unity Scene view.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public class ThemedGraphic : MonoBehaviour
    {
        [Header("Theme Binding")]
        [SerializeField] private ThemedColorMode _mode = ThemedColorMode.Semantic;
        [SerializeField] private SemanticColor _semanticRole = SemanticColor.PrimaryBackground;
        [SerializeField] private CardColorType _cardColor = CardColorType.Blue;

        [Header("Options")]
        [Tooltip("Preserve the graphic's current alpha channel instead of replacing it.")]
        [SerializeField] private bool _preserveAlpha = false;

        private Graphic _graphic;

        public ThemedColorMode Mode
        {
            get => _mode;
            set { _mode = value; ApplyTheme(); }
        }

        public SemanticColor SemanticRole
        {
            get => _semanticRole;
            set { _semanticRole = value; ApplyTheme(); }
        }

        public CardColorType CardColor
        {
            get => _cardColor;
            set { _cardColor = value; ApplyTheme(); }
        }

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            ApplyTheme();
        }

        private void OnEnable()
        {
            _graphic = GetComponent<Graphic>();
            UIThemeManager.OnThemeChanged += HandleThemeChanged;
            ApplyTheme();
        }

        private void OnDisable()
        {
            UIThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void OnValidate()
        {
            if (_graphic == null)
            {
                _graphic = GetComponent<Graphic>();
            }
            ApplyTheme();
        }

        private void HandleThemeChanged(FliporaPalette palette)
        {
            ApplyTheme(palette);
        }

        /// <summary>
        /// Applies the current theme color to the target graphic component.
        /// </summary>
        public void ApplyTheme(FliporaPalette palette = null)
        {
            if (_graphic == null)
            {
                _graphic = GetComponent<Graphic>();
                if (_graphic == null) return;
            }

            var active = palette ?? UIThemeManager.ActivePalette;
            Color targetColor = _mode switch
            {
                ThemedColorMode.Semantic => active.GetColor(_semanticRole),
                ThemedColorMode.CardColor => active.GetCardColor(_cardColor),
                _ => active.PrimaryBackground
            };

            if (_preserveAlpha)
            {
                targetColor.a = _graphic.color.a;
            }

            _graphic.color = targetColor;
        }
    }
}
