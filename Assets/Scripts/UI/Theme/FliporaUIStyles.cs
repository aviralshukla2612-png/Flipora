using System;
using UnityEngine;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Style configuration token for buttons and interactive controls.
    /// </summary>
    [Serializable]
    public struct ButtonStyleConfig
    {
        public Color BackgroundColor;
        public Color TextColor;
        public Color BorderColor;
        public float BorderThickness;
        public float CornerRadius;
        public float Height;

        public ButtonStyleConfig(Color bg, Color text, Color border, float borderThickness, float cornerRadius, float height)
        {
            BackgroundColor = bg;
            TextColor = text;
            BorderColor = border;
            BorderThickness = borderThickness;
            CornerRadius = cornerRadius;
            Height = height;
        }
    }

    /// <summary>
    /// Style configuration token for surface containers, cards, and modal popups.
    /// </summary>
    [Serializable]
    public struct ContainerStyleConfig
    {
        public Color SurfaceColor;
        public Color BorderColor;
        public float BorderThickness;
        public float CornerRadius;
        public float Padding;

        public ContainerStyleConfig(Color surface, Color border, float borderThickness, float cornerRadius, float padding)
        {
            SurfaceColor = surface;
            BorderColor = border;
            BorderThickness = borderThickness;
            CornerRadius = cornerRadius;
            Padding = padding;
        }
    }

    /// <summary>
    /// Reusable UI style definitions based on the FLIPORA palette and design tokens.
    /// </summary>
    public static class FliporaUIStyles
    {
        #region Buttons

        /// <summary>
        /// Primary CTA (Play, Confirm, Purchase): Emerald Green background with white text.
        /// </summary>
        public static ButtonStyleConfig GetPrimaryButton(FliporaPalette palette)
        {
            return new ButtonStyleConfig(
                bg: palette.EmeraldGreen,
                text: palette.PrimaryText,
                border: Color.clear,
                borderThickness: 0f,
                cornerRadius: FliporaTokens.RadiusMedium,
                height: FliporaTokens.ButtonHeightMedium
            );
        }

        /// <summary>
        /// Secondary Button (Options, Back, Cancel): Royal Blue background with white text.
        /// </summary>
        public static ButtonStyleConfig GetSecondaryButton(FliporaPalette palette)
        {
            return new ButtonStyleConfig(
                bg: palette.RoyalBlue,
                text: palette.PrimaryText,
                border: Color.clear,
                borderThickness: 0f,
                cornerRadius: FliporaTokens.RadiusMedium,
                height: FliporaTokens.ButtonHeightMedium
            );
        }

        /// <summary>
        /// Outlined Button (Filters, Secondary actions): Transparent background with Cyan border and text.
        /// </summary>
        public static ButtonStyleConfig GetOutlinedButton(FliporaPalette palette)
        {
            return new ButtonStyleConfig(
                bg: Color.clear,
                text: palette.Cyan,
                border: palette.Cyan,
                borderThickness: FliporaTokens.BorderMedium,
                cornerRadius: FliporaTokens.RadiusMedium,
                height: FliporaTokens.ButtonHeightMedium
            );
        }

        #endregion

        #region Containers & Panels

        /// <summary>
        /// Game Card container styling: Midnight blue surface with boundary border.
        /// </summary>
        public static ContainerStyleConfig GetGameCardContainer(FliporaPalette palette, bool isSelected = false)
        {
            return new ContainerStyleConfig(
                surface: palette.Surface,
                border: isSelected ? palette.Gold : palette.Border,
                borderThickness: isSelected ? FliporaTokens.BorderThick : FliporaTokens.BorderMedium,
                cornerRadius: FliporaTokens.RadiusMedium,
                padding: FliporaTokens.PaddingSmall
            );
        }

        /// <summary>
        /// Modal popup container styling: Midnight blue surface, Cyan accent border, 24px corner radius.
        /// </summary>
        public static ContainerStyleConfig GetPopupContainer(FliporaPalette palette)
        {
            return new ContainerStyleConfig(
                surface: palette.Surface,
                border: palette.BorderAccent,
                borderThickness: FliporaTokens.BorderMedium,
                cornerRadius: FliporaTokens.RadiusLarge,
                padding: FliporaTokens.PaddingLarge
            );
        }

        /// <summary>
        /// Player info panel container: Midnight blue surface with subtle border.
        /// </summary>
        public static ContainerStyleConfig GetPlayerInfoPanel(FliporaPalette palette)
        {
            return new ContainerStyleConfig(
                surface: palette.Surface,
                border: palette.Border,
                borderThickness: FliporaTokens.BorderThin,
                cornerRadius: FliporaTokens.RadiusMedium,
                padding: FliporaTokens.PaddingSmall
            );
        }

        #endregion

        #region Navigation & Headers

        /// <summary>
        /// Returns navigation item color depending on active/inactive state.
        /// </summary>
        public static Color GetNavigationItemColor(FliporaPalette palette, bool isActive)
        {
            return isActive ? palette.Cyan : palette.SecondaryText;
        }

        /// <summary>
        /// Section header styling.
        /// </summary>
        public static (Color TextColor, Color AccentColor) GetSectionHeaderColors(FliporaPalette palette)
        {
            return (palette.PrimaryText, palette.Gold);
        }

        #endregion
    }
}
