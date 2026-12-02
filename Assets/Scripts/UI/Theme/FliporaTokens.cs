using UnityEngine;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Reusable design tokens for layout spacing, corner radii, borders, and touch sizing.
    /// Based on an 8-point grid system.
    /// </summary>
    public static class FliporaTokens
    {
        #region Spacing (8-point Grid)

        public const float Space4 = 4f;
        public const float Space8 = 8f;   // Base grid unit
        public const float Space12 = 12f;
        public const float Space16 = 16f; // Standard component margin
        public const float Space24 = 24f; // Section padding
        public const float Space32 = 32f; // Large section gap
        public const float Space40 = 40f;
        public const float Space48 = 48f; // Standard touch target size
        public const float Space64 = 64f; // Screen edge hero spacing

        #endregion

        #region Sizing & Touch Targets

        /// <summary>
        /// Minimum interactive touch target dimension (48x48) per mobile HIG.
        /// </summary>
        public const float MinTouchTarget = 48f;

        // Button Heights
        public const float ButtonHeightSmall = 40f;
        public const float ButtonHeightMedium = 48f; // Default button height
        public const float ButtonHeightLarge = 56f;  // Hero CTA button height

        // Icon Sizes
        public const float IconSizeSmall = 20f;
        public const float IconSizeMedium = 24f;     // Default UI icon
        public const float IconSizeLarge = 32f;      // Navigation bar / tab icon
        public const float IconSizeHero = 48f;       // Reward / Badge hero icon

        // Corner Radius
        public const float RadiusSmall = 8f;         // Badges, small chips, tooltips
        public const float RadiusMedium = 16f;       // Buttons, game cards, dialog inputs
        public const float RadiusLarge = 24f;        // Modal popups, main surface panels
        public const float RadiusPill = 999f;        // Circular buttons, pill tabs

        // Border Thickness
        public const float BorderThin = 1f;          // Subdued dividers, inactive borders
        public const float BorderMedium = 2f;        // Standard button / card borders
        public const float BorderThick = 4f;         // Selected / focused card highlight

        // Panel Padding
        public const float PaddingSmall = 12f;
        public const float PaddingStandard = 16f;
        public const float PaddingLarge = 24f;

        #endregion

        #region Card Layout Dimensions (Reference at 1080x1920)

        // Standard aspect ratio for game cards: ~1 : 1.4
        public static readonly Vector2 CardMini = new Vector2(64f, 90f);     // Other players' small hand display
        public static readonly Vector2 CardHand = new Vector2(120f, 168f);   // Local player hand card
        public static readonly Vector2 CardArena = new Vector2(160f, 224f);  // Discard / active play pile card

        #endregion
    }
}
