using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Flipora.UI
{
    /// <summary>
    /// Procedural AAA mobile game 9-slice UI skin generator producing sculpted 3D gold-beveled cards,
    /// glossy multi-stop pill buttons, royal radial spotlight backdrops, progress fills, and corner ribbons
    /// aligned with FLIPORA's approved UNO! Mobile / 8 Ball Pool / Royal Match / Carrom Pool visual system.
    /// </summary>
    public static class FliporaPremiumSkin
    {
        public enum CardStyle
        {
            NavyGold,
            GlassSapphire,
            ActiveGold,
            HeaderBar,
            CobaltBlue,
            RoyalPurple,
            TealCyan,
            AmberGold,
            Emerald,
            Crimson,
            SlateDone,
            RecessedWell
        }

        public enum BtnStyle
        {
            Emerald,
            Gold,
            Blue,
            Red,
            Amber,
            DarkSlate,
            GooglePearl
        }

        private static Sprite s_backdropSprite;
        private static Sprite s_spotlightSprite;
        private static Sprite s_leftFadeSprite;
        private static Sprite s_ribbonRedSprite;
        private static Sprite s_ribbonGoldSprite;
        private static Sprite s_ribbonEmeraldSprite;
        private static readonly Dictionary<CardStyle, Sprite> s_cardCache = new Dictionary<CardStyle, Sprite>();
        private static readonly Dictionary<BtnStyle, Sprite> s_btnCache = new Dictionary<BtnStyle, Sprite>();
        private static readonly Dictionary<string, Sprite> s_loadedResourceSprites = new Dictionary<string, Sprite>();
        private static Sprite s_unoOrbIdleSprite;
        private static Sprite s_unoOrbActiveSprite;
        private static Sprite s_victorySparklesSprite;
        private static Sprite s_progressPillSprite;
        private static Sprite s_levelShieldSprite;
        private static readonly Sprite[] s_pedestalSprites = new Sprite[3];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSkinStatics()
        {
            s_backdropSprite = null;
            s_spotlightSprite = null;
            s_leftFadeSprite = null;
            s_ribbonRedSprite = null;
            s_ribbonGoldSprite = null;
            s_ribbonEmeraldSprite = null;
            s_unoOrbIdleSprite = null;
            s_unoOrbActiveSprite = null;
            s_victorySparklesSprite = null;
            s_progressPillSprite = null;
            s_levelShieldSprite = null;
            Array.Clear(s_pedestalSprites, 0, s_pedestalSprites.Length);
            s_cardCache.Clear();
            s_btnCache.Clear();
            s_loadedResourceSprites.Clear();
        }

        public static Sprite LoadSpriteSafe(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (s_loadedResourceSprites.TryGetValue(resourcePath, out Sprite cached) && cached != null)
                return cached;

            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
            if (sp != null) s_loadedResourceSprites[resourcePath] = sp;
            return sp;
        }

        public static Sprite GetPageBackdropSprite()
        {
            if (s_backdropSprite != null) return s_backdropSprite;

            const int w = 240;
            const int h = 135;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];

            Color cTopCenter = new Color(0.082f, 0.235f, 0.545f, 1f);
            Color cMid = new Color(0.032f, 0.098f, 0.285f, 1f);
            Color cCorner = new Color(0.015f, 0.042f, 0.135f, 1f);
            Color cWarmBeam = new Color(1.0f, 0.80f, 0.38f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 bottom -> 1 top
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) - 0.5f;
                    float radial = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 1.15f + (ny - 0.62f) * (ny - 0.62f) * 1.1f));
                    Color col = Color.Lerp(cTopCenter, cMid, Mathf.SmoothStep(0f, 0.65f, radial));
                    col = Color.Lerp(col, cCorner, Mathf.SmoothStep(0.55f, 1.1f, radial));

                    // Soft warm stage spotlight beams descending from upper-left & upper-right
                    float beamLeft = Mathf.Clamp01(1f - Mathf.Abs((nx + 0.18f) - (ny - 1f) * 0.22f) / 0.14f) * Mathf.Clamp01(ny * 1.15f);
                    float beamRight = Mathf.Clamp01(1f - Mathf.Abs((nx - 0.18f) + (ny - 1f) * 0.22f) / 0.14f) * Mathf.Clamp01(ny * 1.15f);
                    float beam = Mathf.Max(beamLeft * beamLeft, beamRight * beamRight) * 0.14f;
                    col = Color.Lerp(col, cWarmBeam, beam);

                    // Subtle arched stage floor below horizon (ny ~ 0.24 - 0.65 * nx^2)
                    float horizon = 0.24f - nx * nx * 0.22f;
                    float lineDist = Mathf.Abs(ny - horizon);
                    if (lineDist < 0.008f)
                    {
                        float rimA = (1f - lineDist / 0.008f) * 0.35f;
                        col = Color.Lerp(col, new Color(0.55f, 0.82f, 1f, 1f), rimA);
                    }
                    else if (ny < horizon)
                    {
                        float floorT = Mathf.Clamp01((horizon - ny) / 0.24f);
                        col = Color.Lerp(col, new Color(0.025f, 0.105f, 0.32f, 1f), floorT * 0.45f);
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            s_backdropSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return s_backdropSprite;
        }

        public static Sprite GetSpotlightGlowSprite()
        {
            if (s_spotlightSprite != null) return s_spotlightSprite;
            const int sz = 96;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[sz * sz];
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * sz + x] = new Color(1f, 1f, 1f, d * d * d);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            s_spotlightSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return s_spotlightSprite;
        }

        public static Sprite GetLeftDarkFadeSprite()
        {
            if (s_leftFadeSprite != null) return s_leftFadeSprite;
            const int w = 64;
            Texture2D tex = new Texture2D(w, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * 2];
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float a = Mathf.Lerp(0.95f, 0f, Mathf.Pow(t, 1.35f));
                Color c = new Color(0.03f, 0.07f, 0.18f, a);
                px[x] = c;
                px[w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            s_leftFadeSprite = Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f), 100f);
            return s_leftFadeSprite;
        }

        public static Sprite GetBeveledCardSprite(CardStyle style)
        {
            if (s_cardCache.TryGetValue(style, out Sprite cached) && cached != null)
                return cached;

            GetCardPalette(style, out Color topCol, out Color botCol, out Color rimTop, out Color rimBot, out Color innerSheen, out int radius, out int borderPx);
            Sprite sp = BuildNineSliceBevelPanel(96, 96, radius, borderPx, topCol, botCol, rimTop, rimBot, innerSheen, isButton: false);
            s_cardCache[style] = sp;
            return sp;
        }

        public static Sprite GetGlossyButtonSprite(BtnStyle style)
        {
            if (s_btnCache.TryGetValue(style, out Sprite cached) && cached != null)
                return cached;

            GetBtnPalette(style, out Color topCol, out Color botCol, out Color rimTop, out Color rimBot, out Color innerSheen);
            Sprite sp = BuildNineSliceBevelPanel(128, 68, 22, 3, topCol, botCol, rimTop, rimBot, innerSheen, isButton: true);
            s_btnCache[style] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp 9-sliced white rounded horizontal progress pill with glossy top sheen.
        /// Safely stretches to any progress-bar width/height without pinching into a sharp left needle.
        /// </summary>
        public static Sprite GetProgressPillSprite()
        {
            if (s_progressPillSprite != null) return s_progressPillSprite;

            const int w = 96;
            const int h = 32;
            const int r = 13;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float shade = Mathf.Lerp(0.76f, 1.0f, Mathf.SmoothStep(0.05f, 0.90f, ny));
                float sheen = Mathf.Exp(-Mathf.Pow((ny - 0.78f) / 0.16f, 2f)) * 0.28f;
                float val = Mathf.Clamp01(shade + sheen);
                for (int x = 0; x < w; x++)
                {
                    float dist = SignedRoundedBoxDist(x, y, w, h, r);
                    float aa = Mathf.Clamp01(0.7f - dist);
                    px[y * w + x] = aa > 0.01f ? new Color(val, val, val, aa) : Color.clear;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            s_progressPillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 6f, 16f, 6f));
            return s_progressPillSprite;
        }

        /// <summary>
        /// Deep royal sapphire hexagonal shield crest with beveled gold border for high-contrast LV badges.
        /// </summary>
        public static Sprite GetLevelShieldSprite()
        {
            if (s_levelShieldSprite != null) return s_levelShieldSprite;

            const int sz = 96;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[sz * sz];

            Color goldTop = new Color(1.00f, 0.90f, 0.42f, 1f);
            Color goldBot = new Color(0.78f, 0.48f, 0.06f, 1f);
            Color navyTop = new Color(0.11f, 0.25f, 0.58f, 1f);
            Color navyBot = new Color(0.03f, 0.09f, 0.24f, 1f);

            for (int y = 0; y < sz; y++)
            {
                float ny = y / (float)(sz - 1); // 0 bottom -> 1 top
                for (int x = 0; x < sz; x++)
                {
                    // Symmetric pentagonal heraldic shield centered horizontally around 47.5
                    float dx = Mathf.Abs(x - 47.5f);
                    float topHalfW = 36f;
                    // Straight sides for upper 56%, tapering cleanly to bottom apex at y=8
                    float maxHalfW;
                    float dyTop = (sz - 9f) - y;
                    if (dyTop < 0f)
                    {
                        maxHalfW = -1f;
                    }
                    else if (ny >= 0.42f)
                    {
                        maxHalfW = topHalfW;
                    }
                    else
                    {
                        float tSlope = Mathf.Clamp01((ny - 0.08f) / (0.42f - 0.08f));
                        maxHalfW = topHalfW * tSlope;
                    }

                    // Euclidean-ish distance inside shield boundary
                    float edgeDist;
                    if (ny >= 0.42f)
                    {
                        float dSide = topHalfW - dx;
                        float dTop = (sz - 9f) - y;
                        edgeDist = Mathf.Min(dSide, dTop);
                    }
                    else
                    {
                        float slopeBotDist = (y - (8f + (dx / topHalfW) * (0.34f * sz))) * 0.78f;
                        float dSide = topHalfW - dx;
                        edgeDist = Mathf.Min(dSide, slopeBotDist);
                    }

                    if (edgeDist < -1.5f)
                    {
                        px[y * sz + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01((edgeDist + 1.0f) * 0.85f);
                    if (edgeDist < 6.0f)
                    {
                        // Outer crisp gold bevel border
                        Color gCol = Color.Lerp(goldBot, goldTop, Mathf.SmoothStep(0.10f, 0.90f, ny));
                        gCol.a = aa;
                        px[y * sz + x] = gCol;
                    }
                    else if (edgeDist < 8.5f)
                    {
                        // Dark inner groove separating gold rim and royal interior
                        px[y * sz + x] = new Color(0.02f, 0.05f, 0.14f, aa);
                    }
                    else
                    {
                        // Rich deep sapphire core with soft upper sheen
                        Color core = Color.Lerp(navyBot, navyTop, Mathf.SmoothStep(0.15f, 0.90f, ny));
                        float sheen = Mathf.Exp(-Mathf.Pow((ny - 0.78f) / 0.16f, 2f)) * 0.18f;
                        core = Color.Lerp(core, new Color(0.45f, 0.75f, 1f, 1f), sheen);
                        core.a = aa;
                        px[y * sz + x] = core;
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            s_levelShieldSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return s_levelShieldSprite;
        }

        /// <summary>
        /// Generates an individual sculpted 3D metallic championship pedestal for rank 1 (Gold), 2 (Silver), or 3 (Bronze)
        /// with multi-stop cylindrical specular sheen, beveled top rim, royal inset panel, and grounded floor shadow.
        /// </summary>
        public static Sprite GetSculptedPedestalSprite(int rank)
        {
            int idx = Mathf.Clamp(rank - 1, 0, 2);
            if (s_pedestalSprites[idx] != null) return s_pedestalSprites[idx];

            const int w = 240;
            const int h = 230;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];

            Color bodyLight, bodyMid, bodyDark, rimHi, rimDark, capTop, capRim, insetCol;
            if (idx == 0) // Royal Gold (#1)
            {
                bodyLight = new Color(1.00f, 0.89f, 0.42f, 1f);
                bodyMid = new Color(0.89f, 0.62f, 0.14f, 1f);
                bodyDark = new Color(0.52f, 0.30f, 0.04f, 1f);
                rimHi = new Color(1.00f, 0.97f, 0.78f, 1f);
                rimDark = new Color(0.62f, 0.38f, 0.05f, 1f);
                capTop = new Color(1.00f, 0.85f, 0.32f, 1f);
                capRim = new Color(1.00f, 0.96f, 0.72f, 1f);
                insetCol = new Color(0.18f, 0.12f, 0.04f, 0.55f);
            }
            else if (idx == 1) // Polished Silver-Platinum (#2)
            {
                bodyLight = new Color(0.90f, 0.95f, 1.00f, 1f);
                bodyMid = new Color(0.62f, 0.72f, 0.86f, 1f);
                bodyDark = new Color(0.30f, 0.40f, 0.56f, 1f);
                rimHi = new Color(0.98f, 0.99f, 1.00f, 1f);
                rimDark = new Color(0.38f, 0.48f, 0.64f, 1f);
                capTop = new Color(0.84f, 0.91f, 0.99f, 1f);
                capRim = new Color(0.96f, 0.99f, 1.00f, 1f);
                insetCol = new Color(0.08f, 0.14f, 0.26f, 0.48f);
            }
            else // Warm Rose-Bronze (#3)
            {
                bodyLight = new Color(0.96f, 0.68f, 0.44f, 1f);
                bodyMid = new Color(0.76f, 0.43f, 0.22f, 1f);
                bodyDark = new Color(0.42f, 0.20f, 0.08f, 1f);
                rimHi = new Color(1.00f, 0.86f, 0.70f, 1f);
                rimDark = new Color(0.48f, 0.24f, 0.10f, 1f);
                capTop = new Color(0.90f, 0.58f, 0.34f, 1f);
                capRim = new Color(0.99f, 0.82f, 0.64f, 1f);
                insetCol = new Color(0.18f, 0.08f, 0.03f, 0.50f);
            }

            float cx = w * 0.5f;
            float rx = w * 0.40f;          // cylinder half-width
            float baseRx = w * 0.45f;      // stepped base skirt half-width
            float ry = 24f;                // ellipse vertical radius
            float topCy = h - 36f;         // top cap center Y
            float botCy = 40f;             // bottom foot center Y
            float skirtTopCy = 58f;        // stepped base collar top

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx);

                    // 1. Grounded elliptical drop shadow under pedestal
                    float shDx = dx / (w * 0.48f);
                    float shDy = (y - 26f) / 22f;
                    float shD = Mathf.Sqrt(shDx * shDx + shDy * shDy);
                    Color outCol = Color.clear;
                    if (shD < 1f)
                    {
                        float sAlpha = Mathf.Pow(1f - shD, 1.8f) * 0.58f;
                        outCol = new Color(0.01f, 0.02f, 0.08f, sAlpha);
                    }

                    // 2. Stepped lower base plinth (from botCy to skirtTopCy)
                    float nxSkirt = dx / baseRx;
                    if (Mathf.Abs(nxSkirt) <= 1f)
                    {
                        float curveY = Mathf.Sqrt(Mathf.Max(0f, 1f - nxSkirt * nxSkirt)) * (ry * 1.05f);
                        float skBot = botCy - curveY;
                        float skTop = skirtTopCy - curveY * 0.85f;
                        if (y >= skBot && y <= skTop)
                        {
                            float specT = Mathf.Clamp01(0.5f - nxSkirt * 0.55f);
                            float glint = Mathf.Exp(-Mathf.Pow((nxSkirt + 0.36f) / 0.22f, 2f));
                            Color col = Color.Lerp(bodyDark, bodyMid, specT);
                            col = Color.Lerp(col, rimHi, glint * 0.48f);
                            float lipT = (y - skBot) / Mathf.Max(1f, skTop - skBot);
                            if (lipT > 0.80f) col = Color.Lerp(col, rimHi, 0.42f);
                            else if (lipT < 0.14f) col = Color.Lerp(col, rimDark * 0.65f, 0.6f);
                            col.a = Mathf.Clamp01(Mathf.Min(y - skBot, baseRx - Mathf.Abs(dx)) * 0.7f);
                            outCol = Color.Lerp(outCol, col, col.a);
                        }
                    }

                    // 3. Main fluted metallic cylinder column
                    float nx = dx / rx;
                    if (Mathf.Abs(nx) <= 1f)
                    {
                        float curveY = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx)) * ry;
                        float colBot = botCy + 10f - curveY;
                        float colTop = topCy - curveY;
                        float colTopRimBot = colTop - 12f;

                        if (y >= colBot && y <= colTop)
                        {
                            float tY = (y - colBot) / Mathf.Max(1f, colTop - colBot);
                            // Cylindrical metallic specular reflection band
                            float mainBand = Mathf.Exp(-Mathf.Pow((nx + 0.34f) / 0.24f, 2f));
                            float backRim = Mathf.Exp(-Mathf.Pow((nx - 0.76f) / 0.14f, 2f)) * 0.42f;
                            float shadeT = Mathf.Clamp01(0.50f - nx * 0.48f);
                            Color col = Color.Lerp(bodyDark, bodyMid, shadeT);
                            col = Color.Lerp(col, bodyLight, Mathf.Clamp01(mainBand * 0.88f + backRim));

                            // Upper bevel collar ring right below top platform cap
                            if (y >= colTopRimBot)
                            {
                                float ringT = (y - colTopRimBot) / 12f;
                                Color rCol = Color.Lerp(rimDark, rimHi, Mathf.SmoothStep(0f, 0.85f, ringT));
                                col = Color.Lerp(col, rCol, 0.82f);
                            }
                            else if (tY > 0.18f && tY < 0.82f && Mathf.Abs(nx) < 0.56f)
                            {
                                // Recessed front royal plaque well
                                float edgeX = (0.56f - Mathf.Abs(nx)) * rx;
                                float edgeY = Mathf.Min(tY - 0.18f, 0.82f - tY) * (colTop - colBot);
                                float edgeMin = Mathf.Min(edgeX, edgeY);
                                if (edgeMin < 3.5f)
                                {
                                    col = Color.Lerp(rimHi, col, edgeMin / 3.5f);
                                }
                                else
                                {
                                    col = Color.Lerp(col, insetCol, insetCol.a);
                                }
                            }

                            float edgeAA = Mathf.Clamp01((rx - Mathf.Abs(dx)) * 0.65f);
                            col.a = edgeAA;
                            outCol = Color.Lerp(outCol, col, col.a);
                        }
                    }

                    // 4. Elliptical top cap platform
                    float capDx = dx / (rx + 4f);
                    float capDy = (y - topCy) / (ry + 2f);
                    float capD = Mathf.Sqrt(capDx * capDx + capDy * capDy);
                    if (capD <= 1.02f)
                    {
                        float aa = Mathf.Clamp01((1.02f - capD) * 42f);
                        float innerCap = capD / 0.86f;
                        Color topC;
                        if (innerCap > 1f)
                        {
                            float rShade = Mathf.Clamp01((capDy * 0.5f + 0.5f));
                            topC = Color.Lerp(rimDark, capRim, rShade);
                        }
                        else
                        {
                            float radialT = Mathf.Clamp01(innerCap);
                            topC = Color.Lerp(Color.Lerp(capTop, rimHi, 0.35f), capTop * 0.88f, radialT);
                            // Crisp inner gold/silver track ring
                            if (Mathf.Abs(innerCap - 0.78f) < 0.045f)
                            {
                                topC = Color.Lerp(topC, rimHi, 0.65f);
                            }
                        }
                        topC.a = aa;
                        outCol = Color.Lerp(outCol, topC, topC.a);
                    }

                    px[y * w + x] = outCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            s_pedestalSprites[idx] = sp;
            return sp;
        }

        /// <summary>
        /// Soft golden celebratory bokeh / light-glint overlay for victory screens.
        /// </summary>
        public static Sprite GetVictoryStageGlintSprite()
        {
            if (s_victorySparklesSprite != null) return s_victorySparklesSprite;
            const int w = 256;
            const int h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];

            var rng = new System.Random(2026);
            for (int b = 0; b < 32; b++)
            {
                float bx = (float)rng.NextDouble() * w;
                float by = (0.18f + (float)rng.NextDouble() * 0.78f) * h;
                float br = 4f + (float)rng.NextDouble() * 14f;
                bool gold = rng.NextDouble() < 0.72;
                Color col = gold ? new Color(1f, 0.86f, 0.36f, 1f) : new Color(0.56f, 0.86f, 1f, 1f);
                float maxA = 0.08f + (float)rng.NextDouble() * 0.14f;

                int x0 = Mathf.Max(0, Mathf.FloorToInt(bx - br));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(bx + br));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(by - br));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(by + br));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by)) / br;
                        if (d < 1f)
                        {
                            float a = Mathf.Pow(1f - d, 1.8f) * maxA;
                            Color dst = px[y * w + x];
                            px[y * w + x] = new Color(
                                Mathf.Max(dst.r, col.r),
                                Mathf.Max(dst.g, col.g),
                                Mathf.Max(dst.b, col.b),
                                Mathf.Clamp01(dst.a + a));
                        }
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            s_victorySparklesSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return s_victorySparklesSprite;
        }

        public static Sprite GetGlossyOrbButtonSprite(bool activeHighlight)
        {
            if (activeHighlight && s_unoOrbActiveSprite != null) return s_unoOrbActiveSprite;
            if (!activeHighlight && s_unoOrbIdleSprite != null) return s_unoOrbIdleSprite;

            const int sz = 144;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[sz * sz];

            float half = sz * 0.5f;
            float outerR = half - 4f;
            float rimThickness = 7.5f;
            float innerR = outerR - rimThickness;

            Color cCoreTop = activeHighlight ? new Color(1.00f, 0.36f, 0.14f, 1f) : new Color(0.88f, 0.14f, 0.22f, 1f);
            Color cCoreBot = activeHighlight ? new Color(0.76f, 0.06f, 0.08f, 1f) : new Color(0.46f, 0.04f, 0.10f, 1f);
            Color cRimTop = activeHighlight ? new Color(1.00f, 0.96f, 0.62f, 1f) : new Color(1.00f, 0.86f, 0.34f, 1f);
            Color cRimBot = activeHighlight ? new Color(0.86f, 0.48f, 0.04f, 1f) : new Color(0.64f, 0.34f, 0.04f, 1f);

            for (int y = 0; y < sz; y++)
            {
                float ny = y / (float)(sz - 1);
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half + 0.5f);
                    float dy = (y - half + 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r > outerR + 3.5f)
                    {
                        px[y * sz + x] = Color.clear;
                        continue;
                    }

                    // Soft outer ambient shadow / glow aura
                    if (r > outerR)
                    {
                        float t = 1f - Mathf.Clamp01((r - outerR) / 3.5f);
                        Color aura = activeHighlight ? new Color(1f, 0.72f, 0.18f, t * 0.55f) : new Color(0.02f, 0.04f, 0.12f, t * 0.45f);
                        px[y * sz + x] = aura;
                        continue;
                    }

                    // Gleaming 3D gold rim
                    if (r >= innerR)
                    {
                        float rimT = Mathf.Clamp01((dy / outerR) * 0.5f + 0.5f);
                        Color rim = Color.Lerp(cRimBot, cRimTop, rimT);
                        float midDist = Mathf.Abs((r - innerR) - rimThickness * 0.5f) / (rimThickness * 0.5f);
                        rim = Color.Lerp(rim * 1.12f, rim * 0.76f, midDist * 0.5f);
                        rim.a = 1f;
                        px[y * sz + x] = rim;
                        continue;
                    }

                    // Glossy dome interior + curved top specular highlight
                    float normR = Mathf.Clamp01(r / innerR);
                    float domeY = Mathf.Clamp01((dy / innerR) * 0.5f + 0.5f);
                    Color core = Color.Lerp(cCoreBot, cCoreTop, Mathf.SmoothStep(0.05f, 0.92f, domeY));

                    // Warm amber center glow on active UNO/Challenge
                    if (activeHighlight)
                    {
                        float centerGlow = Mathf.Pow(1f - normR, 1.8f);
                        core = Color.Lerp(core, new Color(1f, 0.78f, 0.18f, 1f), centerGlow * 0.48f);
                    }

                    // Smooth elliptical glass highlight across upper hemisphere
                    float specDx = dx / (innerR * 0.62f);
                    float specDy = (dy - innerR * 0.40f) / (innerR * 0.24f);
                    float specD = specDx * specDx + specDy * specDy;
                    if (specD < 1f)
                    {
                        float spec = Mathf.Pow(1f - specD, 1.5f) * 0.44f;
                        core = Color.Lerp(core, Color.white, spec);
                    }

                    // Crisp dark vignette right inside gold rim for 3D bevel depth
                    if (innerR - r < 4f)
                    {
                        core = Color.Lerp(core * 0.55f, core, Mathf.Clamp01((innerR - r) / 4f));
                        core.a = 1f;
                    }

                    px[y * sz + x] = core;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            if (activeHighlight) s_unoOrbActiveSprite = sp;
            else s_unoOrbIdleSprite = sp;
            return sp;
        }

        public static Sprite GetCornerRibbonSprite(string variant)
        {
            switch (variant)
            {
                case "Gold":
                    if (s_ribbonGoldSprite == null)
                        s_ribbonGoldSprite = BuildCornerRibbonSprite(new Color(1f, 0.72f, 0.14f, 1f), new Color(0.88f, 0.42f, 0.04f, 1f));
                    return s_ribbonGoldSprite;
                case "Emerald":
                    if (s_ribbonEmeraldSprite == null)
                        s_ribbonEmeraldSprite = BuildCornerRibbonSprite(new Color(0.22f, 0.90f, 0.48f, 1f), new Color(0.06f, 0.56f, 0.24f, 1f));
                    return s_ribbonEmeraldSprite;
                default:
                    if (s_ribbonRedSprite == null)
                        s_ribbonRedSprite = BuildCornerRibbonSprite(new Color(0.98f, 0.24f, 0.30f, 1f), new Color(0.68f, 0.06f, 0.14f, 1f));
                    return s_ribbonRedSprite;
            }
        }

        public static GameObject CreateBeveledButton(
            Transform parent,
            string label,
            BtnStyle style,
            float width,
            float height,
            float fontSize,
            Action onClick)
        {
            GameObject go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            Image img = go.GetComponent<Image>();
            img.sprite = GetGlossyButtonSprite(style);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Color txtColor = (style == BtnStyle.Gold || style == BtnStyle.Amber || style == BtnStyle.GooglePearl)
                ? new Color(0.08f, 0.14f, 0.28f, 1f)
                : Color.white;

            GameObject lblGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.layer = 5;
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(14f, 8f);
            lrt.offsetMax = new Vector2(-14f, -6f);

            TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = txtColor;
            tmp.raycastTarget = false;
            if (txtColor == Color.white)
            {
                tmp.outlineWidth = 0.16f;
                tmp.outlineColor = new Color32(8, 16, 36, 220);
            }

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.82f, 0.86f, 0.92f, 1f);
            cb.disabledColor = new Color(0.65f, 0.70f, 0.80f, 0.85f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }

        public static void AttachCornerRibbon(Transform cardParent, string ribbonText, string variant)
        {
            GameObject rib = new GameObject($"Ribbon_{ribbonText}", typeof(RectTransform), typeof(Image));
            rib.layer = 5;
            rib.transform.SetParent(cardParent, false);
            RectTransform rt = rib.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(-4f, 4f);
            rt.sizeDelta = new Vector2(128f, 128f);

            Image img = rib.GetComponent<Image>();
            img.sprite = GetCornerRibbonSprite(variant);
            img.raycastTarget = false;

            GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.layer = 5;
            txtGo.transform.SetParent(rib.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(-13f, 13f);
            trt.sizeDelta = new Vector2(142f, 40f);
            trt.localRotation = Quaternion.Euler(0f, 0f, 45f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = ribbonText;
            tmp.fontSize = 19f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 20f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(25, 8, 4, 240);
            tmp.raycastTarget = false;
        }

        private static void GetCardPalette(
            CardStyle style,
            out Color topCol,
            out Color botCol,
            out Color rimTop,
            out Color rimBot,
            out Color innerSheen,
            out int radius,
            out int borderPx)
        {
            radius = 22;
            borderPx = 4;
            switch (style)
            {
                case CardStyle.HeaderBar:
                    topCol = new Color(0.08f, 0.20f, 0.48f, 1f);
                    botCol = new Color(0.04f, 0.10f, 0.27f, 1f);
                    rimTop = new Color(0.28f, 0.52f, 0.94f, 0.7f);
                    rimBot = new Color(0.96f, 0.78f, 0.26f, 0.95f);
                    innerSheen = new Color(0.25f, 0.48f, 0.95f, 0.25f);
                    radius = 0;
                    borderPx = 0;
                    break;
                case CardStyle.CobaltBlue:
                    topCol = new Color(0.11f, 0.38f, 0.84f, 1f);
                    botCol = new Color(0.04f, 0.16f, 0.48f, 1f);
                    rimTop = new Color(1f, 0.88f, 0.42f, 1f);
                    rimBot = new Color(0.64f, 0.38f, 0.06f, 1f);
                    innerSheen = new Color(0.45f, 0.80f, 1f, 0.28f);
                    break;
                case CardStyle.RoyalPurple:
                    topCol = new Color(0.42f, 0.16f, 0.78f, 1f);
                    botCol = new Color(0.19f, 0.06f, 0.44f, 1f);
                    rimTop = new Color(1f, 0.88f, 0.42f, 1f);
                    rimBot = new Color(0.62f, 0.36f, 0.06f, 1f);
                    innerSheen = new Color(0.84f, 0.55f, 1f, 0.25f);
                    break;
                case CardStyle.TealCyan:
                    topCol = new Color(0.05f, 0.50f, 0.66f, 1f);
                    botCol = new Color(0.02f, 0.22f, 0.35f, 1f);
                    rimTop = new Color(0.46f, 0.92f, 1f, 1f);
                    rimBot = new Color(0.08f, 0.46f, 0.64f, 1f);
                    innerSheen = new Color(0.45f, 0.96f, 1f, 0.28f);
                    break;
                case CardStyle.AmberGold:
                    topCol = new Color(0.95f, 0.68f, 0.14f, 1f);
                    botCol = new Color(0.62f, 0.32f, 0.04f, 1f);
                    rimTop = new Color(1f, 0.96f, 0.72f, 1f);
                    rimBot = new Color(0.66f, 0.38f, 0.04f, 1f);
                    innerSheen = new Color(1f, 0.96f, 0.75f, 0.40f);
                    break;
                case CardStyle.Emerald:
                    topCol = new Color(0.08f, 0.58f, 0.32f, 1f);
                    botCol = new Color(0.03f, 0.26f, 0.14f, 1f);
                    rimTop = new Color(1f, 0.88f, 0.42f, 1f);
                    rimBot = new Color(0.10f, 0.52f, 0.22f, 1f);
                    innerSheen = new Color(0.38f, 1f, 0.66f, 0.25f);
                    break;
                case CardStyle.Crimson:
                    topCol = new Color(0.72f, 0.11f, 0.24f, 1f);
                    botCol = new Color(0.34f, 0.04f, 0.12f, 1f);
                    rimTop = new Color(1f, 0.88f, 0.44f, 1f);
                    rimBot = new Color(0.62f, 0.36f, 0.06f, 1f);
                    innerSheen = new Color(1f, 0.45f, 0.55f, 0.25f);
                    break;
                case CardStyle.SlateDone:
                    topCol = new Color(0.18f, 0.26f, 0.40f, 1f);
                    botCol = new Color(0.10f, 0.15f, 0.25f, 1f);
                    rimTop = new Color(0.45f, 0.82f, 0.62f, 0.85f);
                    rimBot = new Color(0.16f, 0.34f, 0.26f, 0.95f);
                    innerSheen = new Color(0.60f, 0.82f, 1f, 0.14f);
                    break;
                case CardStyle.RecessedWell:
                    topCol = new Color(0.024f, 0.055f, 0.140f, 1f);
                    botCol = new Color(0.042f, 0.095f, 0.220f, 1f);
                    rimTop = new Color(0.14f, 0.26f, 0.48f, 0.80f);
                    rimBot = new Color(0.86f, 0.68f, 0.22f, 0.65f);
                    innerSheen = new Color(0f, 0f, 0f, 0f);
                    radius = 18;
                    borderPx = 2;
                    break;
                case CardStyle.GlassSapphire:
                    topCol = new Color(0.068f, 0.165f, 0.405f, 0.94f);
                    botCol = new Color(0.030f, 0.075f, 0.210f, 0.96f);
                    rimTop = new Color(0.98f, 0.85f, 0.42f, 0.92f);
                    rimBot = new Color(0.58f, 0.40f, 0.10f, 0.95f);
                    innerSheen = new Color(0.38f, 0.65f, 1f, 0.16f);
                    radius = 24;
                    borderPx = 3;
                    break;
                case CardStyle.ActiveGold:
                    topCol = new Color(0.115f, 0.255f, 0.565f, 0.98f);
                    botCol = new Color(0.048f, 0.118f, 0.310f, 0.98f);
                    rimTop = new Color(1f, 0.94f, 0.58f, 1f);
                    rimBot = new Color(0.92f, 0.64f, 0.10f, 1f);
                    innerSheen = new Color(1f, 0.92f, 0.55f, 0.25f);
                    radius = 24;
                    borderPx = 5;
                    break;
                default: // NavyGold
                    topCol = new Color(0.085f, 0.195f, 0.445f, 1f);
                    botCol = new Color(0.036f, 0.086f, 0.220f, 1f);
                    rimTop = new Color(1f, 0.90f, 0.46f, 1f);
                    rimBot = new Color(0.68f, 0.42f, 0.07f, 1f);
                    innerSheen = new Color(0.32f, 0.58f, 1f, 0.22f);
                    break;
            }
        }

        private static void GetBtnPalette(
            BtnStyle style,
            out Color topCol,
            out Color botCol,
            out Color rimTop,
            out Color rimBot,
            out Color innerSheen)
        {
            switch (style)
            {
                case BtnStyle.Gold:
                    topCol = new Color(1f, 0.86f, 0.30f, 1f);
                    botCol = new Color(0.86f, 0.50f, 0.05f, 1f);
                    rimTop = new Color(1f, 0.97f, 0.78f, 1f);
                    rimBot = new Color(0.55f, 0.28f, 0.02f, 1f);
                    innerSheen = new Color(1f, 0.98f, 0.84f, 0.45f);
                    break;
                case BtnStyle.Amber:
                    topCol = new Color(1f, 0.72f, 0.16f, 1f);
                    botCol = new Color(0.82f, 0.36f, 0.03f, 1f);
                    rimTop = new Color(1f, 0.92f, 0.56f, 1f);
                    rimBot = new Color(0.52f, 0.20f, 0.01f, 1f);
                    innerSheen = new Color(1f, 0.95f, 0.72f, 0.38f);
                    break;
                case BtnStyle.Blue:
                    topCol = new Color(0.22f, 0.66f, 1f, 1f);
                    botCol = new Color(0.06f, 0.30f, 0.78f, 1f);
                    rimTop = new Color(0.72f, 0.92f, 1f, 1f);
                    rimBot = new Color(0.03f, 0.14f, 0.44f, 1f);
                    innerSheen = new Color(0.78f, 0.95f, 1f, 0.36f);
                    break;
                case BtnStyle.Red:
                    topCol = new Color(0.98f, 0.26f, 0.34f, 1f);
                    botCol = new Color(0.64f, 0.06f, 0.14f, 1f);
                    rimTop = new Color(1f, 0.82f, 0.46f, 1f);
                    rimBot = new Color(0.38f, 0.03f, 0.08f, 1f);
                    innerSheen = new Color(1f, 0.75f, 0.78f, 0.32f);
                    break;
                case BtnStyle.DarkSlate:
                    topCol = new Color(0.14f, 0.25f, 0.48f, 1f);
                    botCol = new Color(0.07f, 0.13f, 0.28f, 1f);
                    rimTop = new Color(0.56f, 0.74f, 0.98f, 0.85f);
                    rimBot = new Color(0.04f, 0.07f, 0.16f, 1f);
                    innerSheen = new Color(0.45f, 0.68f, 1f, 0.22f);
                    break;
                case BtnStyle.GooglePearl:
                    topCol = new Color(0.98f, 0.99f, 1.00f, 1f);
                    botCol = new Color(0.84f, 0.88f, 0.95f, 1f);
                    rimTop = new Color(1f, 0.92f, 0.56f, 1f);
                    rimBot = new Color(0.74f, 0.50f, 0.10f, 1f);
                    innerSheen = new Color(1f, 1f, 1f, 0.55f);
                    break;
                default: // Emerald
                    topCol = new Color(0.18f, 0.88f, 0.42f, 1f);
                    botCol = new Color(0.05f, 0.50f, 0.20f, 1f);
                    rimTop = new Color(1f, 0.90f, 0.48f, 1f);
                    rimBot = new Color(0.62f, 0.38f, 0.04f, 1f);
                    innerSheen = new Color(0.76f, 1f, 0.82f, 0.36f);
                    break;
            }
        }

        private static Sprite BuildNineSliceBevelPanel(
            int width,
            int height,
            int radius,
            int borderPx,
            Color topCol,
            Color botCol,
            Color rimTop,
            Color rimBot,
            Color innerSheen,
            bool isButton)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1); // 0 bottom -> 1 top
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (float)(width - 1);
                    float distOut = SignedRoundedBoxDist(x, y, width, height, radius);

                    if (distOut > 0f)
                    {
                        float aa = Mathf.Clamp01(1f - distOut);
                        px[y * width + x] = aa > 0.01f ? new Color(rimBot.r, rimBot.g, rimBot.b, aa * 0.5f) : Color.clear;
                        continue;
                    }

                    float insideDepth = -distOut; // >= 0 inside shape

                    // 3D Bottom shadow lip thicker at bottom for tactile button feel
                    int effBorder = isButton && ny < 0.22f ? borderPx + 3 : borderPx;

                    if (borderPx > 0 && insideDepth < effBorder)
                    {
                        Color rim = Color.Lerp(rimBot, rimTop, Mathf.SmoothStep(0.15f, 0.90f, ny));
                        // crisp specular metallic gleam on top bevel
                        if (ny > 0.82f)
                        {
                            rim = Color.Lerp(rim, Color.white, 0.30f);
                        }
                        px[y * width + x] = rim;
                        continue;
                    }

                    // Body Gradient + Radial subtle center highlight + Top glossy sheen
                    Color body = Color.Lerp(botCol, topCol, Mathf.SmoothStep(0.05f, 0.92f, ny));
                    float centerDist = Mathf.Abs(nx - 0.5f) * 2f;
                    float sheenWeight = isButton
                        ? (ny > 0.52f ? Mathf.SmoothStep(0.52f, 0.92f, ny) * (1f - centerDist * 0.25f) : 0f)
                        : (ny > 0.68f ? Mathf.SmoothStep(0.68f, 0.96f, ny) * (1f - centerDist * 0.35f) * 0.55f : 0f);

                    body = Color.Lerp(body, new Color(innerSheen.r, innerSheen.g, innerSheen.b, 1f), sheenWeight * innerSheen.a);

                    // Soft dark inner rim transition right next to border
                    if (borderPx > 0 && insideDepth < effBorder + 2f)
                    {
                        body = Color.Lerp(body * 0.72f, body, (insideDepth - effBorder) * 0.5f);
                        body.a = 1f;
                    }

                    px[y * width + x] = body;
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            int b = Mathf.Max(2, radius + 4);
            Vector4 border = radius > 0 ? new Vector4(b, b, b, b) : Vector4.zero;
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static float SignedRoundedBoxDist(int x, int y, int width, int height, int r)
        {
            if (r <= 0) return -99f;
            float cx = 0f;
            if (x < r) cx = r - x;
            else if (x > width - 1 - r) cx = x - (width - 1 - r);

            float cy = 0f;
            if (y < r) cy = r - y;
            else if (y > height - 1 - r) cy = y - (height - 1 - r);

            if (cx == 0f && cy == 0f)
            {
                float dLeft = x;
                float dRight = width - 1 - x;
                float dBot = y;
                float dTop = height - 1 - y;
                return -Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBot, dTop));
            }

            return Mathf.Sqrt(cx * cx + cy * cy) - r;
        }

        private static Sprite BuildCornerRibbonSprite(Color cLight, Color cDark)
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[sz * sz];

            // Diagonal strip spanning top-left corner: y - x between bandMin & bandMax (y=sz-1 is top)
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    // Distance along top-left diagonal: top-left corner is (x=0, y=sz-1)
                    float d = (sz - 1 - y) + x;
                    if (d >= 42f && d <= 86f)
                    {
                        float t = (d - 42f) / 44f;
                        float edge = Mathf.Min(d - 42f, 86f - d);
                        float aa = Mathf.Clamp01(edge);
                        Color col = Color.Lerp(cLight, cDark, t);
                        if (edge < 2.2f) col = Color.Lerp(col, new Color(1f, 0.92f, 0.62f, 1f), 0.7f);
                        col.a = aa;
                        px[y * sz + x] = col;
                    }
                    else
                    {
                        px[y * sz + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
