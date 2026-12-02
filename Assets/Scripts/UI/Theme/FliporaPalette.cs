using System;
using UnityEngine;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Semantic color roles used across all FLIPORA UI screens.
    /// </summary>
    public enum SemanticColor
    {
        PrimaryBackground,
        SecondaryBackground,
        Surface,
        PrimaryText,
        SecondaryText,
        Success,
        Warning,
        Error,
        Disabled,
        Border,
        BorderAccent
    }

    /// <summary>
    /// Card suit / gameplay color types for card visual identity.
    /// </summary>
    public enum CardColorType
    {
        Red,
        Yellow,
        Green,
        Blue
    }

    /// <summary>
    /// Central ScriptableObject color palette for FLIPORA.
    /// Encapsulates brand colors and semantic UI colors.
    /// Prohibits purple backgrounds.
    /// </summary>
    [CreateAssetMenu(fileName = "FliporaPalette", menuName = "FLIPORA/Theme/Palette")]
    public class FliporaPalette : ScriptableObject
    {
        #region Exact Brand Constants

        public const string HexDeepNavy = "#0A2540";
        public const string HexRoyalBlue = "#0676C8";
        public const string HexCyan = "#00B8D9";
        public const string HexGold = "#F5C842";
        public const string HexGoldPrimary = HexGold;
        public const string HexEmeraldGreen = "#1D9B55";
        public const string HexCardRed = "#D83E48";
        public const string HexCardYellow = "#E5BB2C";
        public const string HexCardGreen = "#269A69";
        public const string HexCardBlue = "#2876D5";

        // Semantic hex constants
        public const string HexSecondaryBackground = "#0E3153"; // Slate Navy (prohibits purple)
        public const string HexSurface = "#133B63";             // Midnight Blue surface
        public const string HexPrimaryText = "#FFFFFF";
        public const string HexSecondaryText = "#A0B8D0";       // Icy slate-blue text
        public const string HexTextSecondary = HexSecondaryText;
        public const string HexDisabled = "#4A5D70";            // Muted slate
        public const string HexBorder = "#1B4875";              // Deep navy border
        public const string HexScrim = "#000000B2";             // 70% opacity black modal scrim

        #endregion

        #region Serialized Brand Colors

        [Header("Brand Identity")]
        [Tooltip("Deep Navy #0A2540 - Primary background color")]
        [SerializeField] private Color _deepNavy = ColorFromHex(HexDeepNavy);

        [Tooltip("Royal Blue #0676C8 - Secondary buttons, headers, accents")]
        [SerializeField] private Color _royalBlue = ColorFromHex(HexRoyalBlue);

        [Tooltip("Cyan #00B8D9 - Highlights, active navigation, glowing accents")]
        [SerializeField] private Color _cyan = ColorFromHex(HexCyan);

        [Tooltip("Gold #F5C842 - Currency, stars, rank badges, premium CTAs")]
        [SerializeField] private Color _gold = ColorFromHex(HexGold);

        [Tooltip("Emerald Green #1D9B55 - Play buttons, confirmations, success")]
        [SerializeField] private Color _emeraldGreen = ColorFromHex(HexEmeraldGreen);

        [Header("Card Colors")]
        [Tooltip("Card Red #D83E48")]
        [SerializeField] private Color _cardRed = ColorFromHex(HexCardRed);

        [Tooltip("Card Yellow #E5BB2C")]
        [SerializeField] private Color _cardYellow = ColorFromHex(HexCardYellow);

        [Tooltip("Card Green #269A69")]
        [SerializeField] private Color _cardGreen = ColorFromHex(HexCardGreen);

        [Tooltip("Card Blue #2876D5")]
        [SerializeField] private Color _cardBlue = ColorFromHex(HexCardBlue);

        #endregion

        #region Serialized Semantic Colors

        [Header("Semantic Colors")]
        [Tooltip("Primary Background - Deep Navy #0A2540")]
        [SerializeField] private Color _primaryBackground = ColorFromHex(HexDeepNavy);

        [Tooltip("Secondary Background - Slate Navy #0E3153 (No purple)")]
        [SerializeField] private Color _secondaryBackground = ColorFromHex(HexSecondaryBackground);

        [Tooltip("Surface - Midnight Blue #133B63 (Cards, panels, popups)")]
        [SerializeField] private Color _surface = ColorFromHex(HexSurface);

        [Tooltip("Primary Text - White #FFFFFF")]
        [SerializeField] private Color _primaryText = ColorFromHex(HexPrimaryText);

        [Tooltip("Secondary Text - Icy Slate #A0B8D0")]
        [SerializeField] private Color _secondaryText = ColorFromHex(HexSecondaryText);

        [Tooltip("Success - Emerald Green #1D9B55")]
        [SerializeField] private Color _success = ColorFromHex(HexEmeraldGreen);

        [Tooltip("Warning - Gold #F5C842")]
        [SerializeField] private Color _warning = ColorFromHex(HexGold);

        [Tooltip("Error - Card Red #D83E48")]
        [SerializeField] private Color _error = ColorFromHex(HexCardRed);

        [Tooltip("Disabled State - Muted Slate #4A5D70")]
        [SerializeField] private Color _disabled = ColorFromHex(HexDisabled);

        [Tooltip("Border - Boundary Navy #1B4875")]
        [SerializeField] private Color _border = ColorFromHex(HexBorder);

        [Tooltip("Border Accent - Cyan #00B8D9")]
        [SerializeField] private Color _borderAccent = ColorFromHex(HexCyan);

        [Tooltip("Modal Dimming Scrim - #000000B2")]
        [SerializeField] private Color _scrim = ColorFromHex(HexScrim);

        #endregion

        #region Brand Properties

        public Color DeepNavy => _deepNavy;
        public Color RoyalBlue => _royalBlue;
        public Color Cyan => _cyan;
        public Color Gold => _gold;
        public Color EmeraldGreen => _emeraldGreen;
        public Color CardRed => _cardRed;
        public Color CardYellow => _cardYellow;
        public Color CardGreen => _cardGreen;
        public Color CardBlue => _cardBlue;

        #endregion

        #region Semantic Properties

        public Color PrimaryBackground => _primaryBackground;
        public Color SecondaryBackground => _secondaryBackground;
        public Color Surface => _surface;
        public Color PrimaryText => _primaryText;
        public Color SecondaryText => _secondaryText;
        public Color Success => _success;
        public Color Warning => _warning;
        public Color Error => _error;
        public Color Disabled => _disabled;
        public Color Border => _border;
        public Color BorderAccent => _borderAccent;
        public Color Scrim => _scrim;

        #endregion

        #region Public Methods

        /// <summary>
        /// Retrieves the corresponding color for a semantic role.
        /// </summary>
        public Color GetColor(SemanticColor role)
        {
            return role switch
            {
                SemanticColor.PrimaryBackground => _primaryBackground,
                SemanticColor.SecondaryBackground => _secondaryBackground,
                SemanticColor.Surface => _surface,
                SemanticColor.PrimaryText => _primaryText,
                SemanticColor.SecondaryText => _secondaryText,
                SemanticColor.Success => _success,
                SemanticColor.Warning => _warning,
                SemanticColor.Error => _error,
                SemanticColor.Disabled => _disabled,
                SemanticColor.Border => _border,
                SemanticColor.BorderAccent => _borderAccent,
                _ => _primaryBackground
            };
        }

        /// <summary>
        /// Retrieves the card gameplay color for a specific card suit/color.
        /// </summary>
        public Color GetCardColor(CardColorType type)
        {
            return type switch
            {
                CardColorType.Red => _cardRed,
                CardColorType.Yellow => _cardYellow,
                CardColorType.Green => _cardGreen,
                CardColorType.Blue => _cardBlue,
                _ => _cardBlue
            };
        }

        /// <summary>
        /// Creates an in-memory instance populated with exact FLIPORA defaults.
        /// Ensures safe fallback without requiring an existing disk asset.
        /// </summary>
        public static FliporaPalette CreateDefault()
        {
            var palette = CreateInstance<FliporaPalette>();
            palette.ResetToDefaults();
            return palette;
        }

        /// <summary>
        /// Resets all serialized colors to their canonical FLIPORA values.
        /// </summary>
        public void ResetToDefaults()
        {
            _deepNavy = ColorFromHex(HexDeepNavy);
            _royalBlue = ColorFromHex(HexRoyalBlue);
            _cyan = ColorFromHex(HexCyan);
            _gold = ColorFromHex(HexGold);
            _emeraldGreen = ColorFromHex(HexEmeraldGreen);
            _cardRed = ColorFromHex(HexCardRed);
            _cardYellow = ColorFromHex(HexCardYellow);
            _cardGreen = ColorFromHex(HexCardGreen);
            _cardBlue = ColorFromHex(HexCardBlue);

            _primaryBackground = ColorFromHex(HexDeepNavy);
            _secondaryBackground = ColorFromHex(HexSecondaryBackground);
            _surface = ColorFromHex(HexSurface);
            _primaryText = ColorFromHex(HexPrimaryText);
            _secondaryText = ColorFromHex(HexSecondaryText);
            _success = ColorFromHex(HexEmeraldGreen);
            _warning = ColorFromHex(HexGold);
            _error = ColorFromHex(HexCardRed);
            _disabled = ColorFromHex(HexDisabled);
            _border = ColorFromHex(HexBorder);
            _borderAccent = ColorFromHex(HexCyan);
            _scrim = ColorFromHex(HexScrim);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Safely parses an HTML hex color string (e.g. #0A2540 or 0A2540) to a Unity Color.
        /// Falls back to Color.magenta if invalid so parsing bugs are visually obvious in test.
        /// </summary>
        public static Color ColorFromHex(string hex)
        {
            if (string.IsNullOrEmpty(hex))
                return Color.black;

            if (!hex.StartsWith("#"))
                hex = "#" + hex;

            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }

        /// <summary>
        /// Converts a Unity Color to an HTML hex string with leading #.
        /// </summary>
        public static string ColorToHex(Color color, bool includeAlpha = false)
        {
            return includeAlpha 
                ? $"#{ColorUtility.ToHtmlStringRGBA(color)}" 
                : $"#{ColorUtility.ToHtmlStringRGB(color)}";
        }

        #endregion
    }
}
