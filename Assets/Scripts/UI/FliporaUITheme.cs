using UnityEngine;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Central design tokens, color palette, and procedural UI sprite fallbacks
    /// ensuring FLIPORA modal dialogs, buttons, and HUD elements maintain consistent AAA casino luxury styling.
    /// </summary>
    public static class FliporaUITheme
    {
        // Colors
        public static readonly Color ScrimColor = new Color(0.01f, 0.03f, 0.07f, 0.84f);
        public static readonly Color DialogBgColor = new Color(0.05f, 0.09f, 0.16f, 0.98f);
        public static readonly Color DialogBorderColor = new Color(0.92f, 0.75f, 0.28f, 0.85f);
        public static readonly Color CardRowBgColor = new Color(0.08f, 0.14f, 0.24f, 0.85f);
        public static readonly Color GoldAccent = new Color(0.96f, 0.78f, 0.27f, 1.0f);
        public static readonly Color GoldSubtle = new Color(0.78f, 0.64f, 0.25f, 0.70f);
        public static readonly Color EmeraldAccent = new Color(0.08f, 0.62f, 0.34f, 1.0f);
        public static readonly Color EmeraldPressed = new Color(0.06f, 0.48f, 0.26f, 1.0f);
        public static readonly Color TrackBgColor = new Color(0.02f, 0.05f, 0.09f, 0.95f);
        public static readonly Color TextWhite = new Color(0.96f, 0.98f, 1.0f, 1.0f);
        public static readonly Color TextMuted = new Color(0.65f, 0.75f, 0.88f, 0.85f);

        // Cached Sprites
        private static Sprite s_roundedRect;
        private static Sprite s_capsule;
        private static Sprite s_circle;
        private static Sprite s_cardRed;
        private static Sprite s_cardYellow;
        private static Sprite s_cardGreen;
        private static Sprite s_cardBlue;
        private static Sprite s_cardWild;
        private static Sprite s_cardBack;
        private static Sprite s_crownVictory;
        private static readonly Sprite[] s_medals = new Sprite[4];
        private static Sprite s_panelArcadeDark;
        private static Sprite s_pillHeaderDark;
        private static Sprite s_btnArcadeEmerald;
        private static Sprite s_btnArcadeRed;
        private static Sprite s_btnArcadeBlue;
        private static Sprite s_btnArcadeGold;

        public static Sprite GetCardSuitSprite(Flipora.Gameplay.CardColor color)
        {
            switch (color)
            {
                case Flipora.Gameplay.CardColor.Red:
                    if (s_cardRed == null) s_cardRed = Resources.Load<Sprite>("UI/Cards/Card_Red");
                    return s_cardRed;
                case Flipora.Gameplay.CardColor.Yellow:
                    if (s_cardYellow == null) s_cardYellow = Resources.Load<Sprite>("UI/Cards/Card_Yellow");
                    return s_cardYellow;
                case Flipora.Gameplay.CardColor.Green:
                    if (s_cardGreen == null) s_cardGreen = Resources.Load<Sprite>("UI/Cards/Card_Green");
                    return s_cardGreen;
                case Flipora.Gameplay.CardColor.Blue:
                    if (s_cardBlue == null) s_cardBlue = Resources.Load<Sprite>("UI/Cards/Card_Blue");
                    return s_cardBlue;
                default:
                    if (s_cardWild == null) s_cardWild = Resources.Load<Sprite>("UI/Cards/Card_Wild");
                    return s_cardWild;
            }
        }

        public static Sprite GetCardBackSprite()
        {
            if (s_cardBack == null) s_cardBack = Resources.Load<Sprite>("UI/Cards/Card_Back_Flipora");
            return s_cardBack;
        }

        public static Sprite GetRoundedRectSprite()
        {
            if (s_roundedRect != null) return s_roundedRect;

            s_roundedRect = Resources.Load<Sprite>("UI/Sprite_Rounded_16");
            if (s_roundedRect == null)
            {
                s_roundedRect = CreateProceduralRoundedSprite(64, 64, 16);
            }
            return s_roundedRect;
        }

        public static Sprite GetCapsuleSprite()
        {
            if (s_capsule != null) return s_capsule;

            s_capsule = Resources.Load<Sprite>("UI/Sprite_Capsule");
            if (s_capsule == null)
            {
                s_capsule = CreateProceduralRoundedSprite(64, 32, 16);
            }
            return s_capsule;
        }

        public static Sprite GetCircleSprite()
        {
            if (s_circle != null) return s_circle;

            s_circle = Resources.Load<Sprite>("UI/Sprite_Circle");
            if (s_circle == null)
            {
                s_circle = CreateProceduralCircleSprite(64);
            }
            return s_circle;
        }

        public static Sprite GetCrownVictorySprite()
        {
            if (s_crownVictory == null) s_crownVictory = Resources.Load<Sprite>("UI/Icon_Crown_Victory");
            return s_crownVictory;
        }

        public static Sprite GetMedalSprite(int rankIndex)
        {
            if (rankIndex < 0 || rankIndex >= 4) return null;
            if (s_medals[rankIndex] == null)
            {
                string suffix = rankIndex switch { 0 => "1st", 1 => "2nd", 2 => "3rd", _ => "4th" };
                s_medals[rankIndex] = Resources.Load<Sprite>($"UI/Icon_Medal_{suffix}");
            }
            return s_medals[rankIndex];
        }

        public static Sprite GetPanelArcadeDarkSprite()
        {
            if (s_panelArcadeDark == null) s_panelArcadeDark = Resources.Load<Sprite>("UI/Panel_Arcade_Dark");
            return s_panelArcadeDark != null ? s_panelArcadeDark : GetRoundedRectSprite();
        }

        public static Sprite GetPillHeaderDarkSprite()
        {
            if (s_pillHeaderDark == null) s_pillHeaderDark = Resources.Load<Sprite>("UI/Pill_Header_Dark");
            return s_pillHeaderDark != null ? s_pillHeaderDark : GetRoundedRectSprite();
        }

        public static Sprite GetArcadeButtonSprite(string variant)
        {
            switch (variant)
            {
                case "EmeraldGold":
                    if (s_btnArcadeEmerald == null) s_btnArcadeEmerald = Resources.Load<Sprite>("UI/Btn_Arcade_EmeraldGold");
                    return s_btnArcadeEmerald != null ? s_btnArcadeEmerald : GetCapsuleSprite();
                case "Red":
                    if (s_btnArcadeRed == null) s_btnArcadeRed = Resources.Load<Sprite>("UI/Btn_Arcade_Red");
                    return s_btnArcadeRed != null ? s_btnArcadeRed : GetCapsuleSprite();
                case "Blue":
                    if (s_btnArcadeBlue == null) s_btnArcadeBlue = Resources.Load<Sprite>("UI/Btn_Arcade_Blue");
                    return s_btnArcadeBlue != null ? s_btnArcadeBlue : GetCapsuleSprite();
                case "Gold":
                    if (s_btnArcadeGold == null) s_btnArcadeGold = Resources.Load<Sprite>("UI/Btn_Arcade_Gold");
                    return s_btnArcadeGold != null ? s_btnArcadeGold : GetCapsuleSprite();
                default:
                    return GetCapsuleSprite();
            }
        }

        private static Sprite CreateProceduralRoundedSprite(int width, int height, int radius)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] colors = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = 0;
                    if (x < radius) dx = radius - x;
                    else if (x >= width - radius) dx = x - (width - radius - 1);

                    float dy = 0;
                    if (y < radius) dy = radius - y;
                    else if (y >= height - radius) dy = y - (height - radius - 1);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > radius)
                    {
                        colors[y * width + x] = Color.clear;
                    }
                    else if (dist > radius - 1f)
                    {
                        float alpha = Mathf.Clamp01(radius - dist);
                        colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        colors[y * width + x] = Color.white;
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateProceduralCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] colors = new Color[size * size];
            float center = (size - 1) / 2f;
            float radius = center;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist > radius)
                    {
                        colors[y * size + x] = Color.clear;
                    }
                    else if (dist > radius - 1f)
                    {
                        float alpha = Mathf.Clamp01(radius - dist);
                        colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        colors[y * size + x] = Color.white;
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
