using System;
using TMPro;
using UnityEngine;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Supported typography scale variants across FLIPORA screens.
    /// </summary>
    public enum TypographyVariant
    {
        Display,
        Heading1,
        Heading2,
        Heading3,
        BodyLarge,
        BodyRegular,
        Caption,
        Button,
        CardNumber
    }

    /// <summary>
    /// Encapsulates style properties for a typography token.
    /// </summary>
    [Serializable]
    public struct TypographyStyle
    {
        public float FontSize;
        public FontStyles FontStyle;
        public float LineSpacing;
        public float CharacterSpacing;

        public TypographyStyle(float fontSize, FontStyles fontStyle = FontStyles.Normal, float lineSpacing = 0f, float characterSpacing = 0f)
        {
            FontSize = fontSize;
            FontStyle = fontStyle;
            LineSpacing = lineSpacing;
            CharacterSpacing = characterSpacing;
        }

        /// <summary>
        /// Applies the typography properties directly to a TextMeshPro component.
        /// </summary>
        public void ApplyTo(TMP_Text target)
        {
            if (target == null) return;
            target.fontSize = FontSize;
            target.fontStyle = FontStyle;
            target.lineSpacing = LineSpacing;
            target.characterSpacing = CharacterSpacing;
        }
    }

    /// <summary>
    /// Typography definitions and sizing constants for TextMeshPro.
    /// Architectural standard:
    /// - Headings: Poppins (Bold/SemiBold)
    /// - Body / Captions: Inter (Regular/Medium)
    /// - Gracefully defaults to Unity TextMeshPro default font until custom font assets are licensed & imported.
    /// </summary>
    public static class FliporaTypography
    {
        #region Point Size Constants

        public const float SizeDisplay = 56f;
        public const float SizeHeading1 = 40f;
        public const float SizeHeading2 = 32f;
        public const float SizeHeading3 = 24f;
        public const float SizeBodyLarge = 20f;
        public const float SizeBodyRegular = 16f;
        public const float SizeCaption = 12f;
        public const float SizeButton = 18f;
        public const float SizeCardNumber = 48f;

        #endregion

        #region Predefined Styles

        public static readonly TypographyStyle DisplayStyle = new TypographyStyle(SizeDisplay, FontStyles.Bold, 0f, 0f);
        public static readonly TypographyStyle Heading1Style = new TypographyStyle(SizeHeading1, FontStyles.Bold, 0f, 0f);
        public static readonly TypographyStyle Heading2Style = new TypographyStyle(SizeHeading2, FontStyles.Bold, 0f, 0f);
        public static readonly TypographyStyle Heading3Style = new TypographyStyle(SizeHeading3, FontStyles.Bold, 0f, 0f);
        public static readonly TypographyStyle BodyLargeStyle = new TypographyStyle(SizeBodyLarge, FontStyles.Normal, 2f, 0f);
        public static readonly TypographyStyle BodyRegularStyle = new TypographyStyle(SizeBodyRegular, FontStyles.Normal, 2f, 0f);
        public static readonly TypographyStyle CaptionStyle = new TypographyStyle(SizeCaption, FontStyles.Normal, 0f, 0f);
        public static readonly TypographyStyle ButtonStyle = new TypographyStyle(SizeButton, FontStyles.Bold, 0f, 0.5f);
        public static readonly TypographyStyle CardNumberStyle = new TypographyStyle(SizeCardNumber, FontStyles.Bold, 0f, 0f);

        #endregion

        /// <summary>
        /// Retrieves the defined style for a given typography variant.
        /// </summary>
        public static TypographyStyle GetStyle(TypographyVariant variant)
        {
            return variant switch
            {
                TypographyVariant.Display => DisplayStyle,
                TypographyVariant.Heading1 => Heading1Style,
                TypographyVariant.Heading2 => Heading2Style,
                TypographyVariant.Heading3 => Heading3Style,
                TypographyVariant.BodyLarge => BodyLargeStyle,
                TypographyVariant.BodyRegular => BodyRegularStyle,
                TypographyVariant.Caption => CaptionStyle,
                TypographyVariant.Button => ButtonStyle,
                TypographyVariant.CardNumber => CardNumberStyle,
                _ => BodyRegularStyle
            };
        }

        /// <summary>
        /// Helper to apply a typography variant directly to a TMP_Text component.
        /// </summary>
        public static void Apply(TMP_Text target, TypographyVariant variant)
        {
            GetStyle(variant).ApplyTo(target);
        }
    }
}
