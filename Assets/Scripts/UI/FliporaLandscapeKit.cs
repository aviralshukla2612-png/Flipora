#pragma warning disable 0649, 0169
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Core;

namespace Flipora.UI
{
    /// <summary>
    /// Shared 16:9 Landscape Royal Sapphire & Brushed-Gold UI component factory
    /// powering headers, currency capsules, masked oval casino tables, circular portraits,
    /// glowing audio sliders, green ON/OFF toggles, and perforated room tickets across all screens.
    /// </summary>
    public static class FliporaLandscapeKit
    {
        public static readonly Color GoldAccent = new Color(0.98f, 0.84f, 0.34f, 1f);
        public static readonly Color TextLight = new Color(0.96f, 0.98f, 1.00f, 1f);
        public static readonly Color TextMuted = new Color(0.68f, 0.80f, 0.96f, 0.92f);

        public static string GetHorizontalFeltResource(TableThemeType theme)
        {
            return theme switch
            {
                TableThemeType.CrimsonRoyal => "UI/GameUI/Table_Felt_H_Crimson",
                TableThemeType.WinterSapphire => "UI/GameUI/Table_Felt_H_Winter",
                TableThemeType.VegasGold => "UI/GameUI/Table_Felt_H_VegasGold",
                TableThemeType.MonteCarloVelvet => "UI/GameUI/Table_Felt_H_MonteCarlo",
                _ => "UI/GameUI/Table_Felt_H_Emerald"
            };
        }

        public static string GetTableShortLabel(TableThemeType theme)
        {
            return theme switch
            {
                TableThemeType.VegasGold => "Vegas Gold",
                TableThemeType.CrimsonRoyal => "Crimson",
                TableThemeType.MonteCarloVelvet => "Monte Carlo",
                TableThemeType.WinterSapphire => "Winter Frost",
                _ => "Emerald"
            };
        }

        public static void ApplyDefaultFont(TextMeshProUGUI tmp)
        {
            if (tmp == null) return;
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Creates a full-bleed Royal Midnight Sapphire backdrop with warm overhead spotlight glow.
        /// </summary>
        public static Image CreateSapphireBackdrop(Transform parent, string objectName = "Backdrop_RoyalSapphire")
        {
            GameObject bgGo = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            bgGo.layer = 5;
            bgGo.transform.SetParent(parent, false);
            bgGo.transform.SetAsFirstSibling();

            RectTransform rt = bgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = bgGo.GetComponent<Image>();
            img.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        private static Sprite s_verticalDarkFade;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> s_roundedSprites = new System.Collections.Generic.Dictionary<int, Sprite>();

        public static Sprite GetVerticalDarkFadeSprite()
        {
            if (s_verticalDarkFade != null) return s_verticalDarkFade;
            const int h = 96;
            Texture2D tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 bottom -> 1 top
                float a = Mathf.Clamp01(Mathf.Pow(1f - ny, 1.7f)) * 0.94f;
                Color c = new Color(0.018f, 0.045f, 0.135f, a);
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            s_verticalDarkFade = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
            return s_verticalDarkFade;
        }

        public static Sprite GetRoundedRectSprite(int radius = 22)
        {
            radius = Mathf.Clamp(radius, 4, 30);
            if (s_roundedSprites.TryGetValue(radius, out Sprite cached) && cached != null) return cached;
            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[sz * sz];
            float r = radius;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - r));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - (sz - 1) * 0.5f) - ((sz - 1) * 0.5f - r));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.8f);
                    px[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
            s_roundedSprites[radius] = sp;
            return sp;
        }

        /// <summary>
        /// Builds the unified 16:9 top header bar: &lt; Back button + Sapphire-Gold Title Plaque left,
        /// Coin/Gem capsules + Settings/Profile utility buttons right.
        /// </summary>
        public static RectTransform CreateTopHeaderStrip(
            Transform parent,
            string title,
            Action onBack,
            out TextMeshProUGUI coinsText,
            out TextMeshProUGUI gemsText,
            Action onCoinsPlus = null,
            Action onGemsPlus = null,
            Action onSettingsOrUtility = null,
            string extraBadgeText = null,
            string extraBtnLabel = null,
            Action onExtraBtn = null,
            bool showGems = false)
        {
            GameObject header = new GameObject("TopHeader_Bar", typeof(RectTransform));
            header.layer = 5;
            header.transform.SetParent(parent, false);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -18f);
            hRt.sizeDelta = new Vector2(0f, 92f);

            // Back round button
            CreateRoundIconButton(header.transform, "Btn_Back", new Vector2(64f, -46f), 68f,
                FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Icon_Back_Chevron"), onBack, isLeftAnchor: true);

            // Title plaque pill
            float plaqueW = Mathf.Clamp(220f + title.Length * 18f, 320f, 580f);
            GameObject plaque = new GameObject("Title_Plaque", typeof(RectTransform), typeof(Image));
            plaque.layer = 5;
            plaque.transform.SetParent(header.transform, false);
            RectTransform pRt = plaque.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0f, 0.5f);
            pRt.pivot = new Vector2(0f, 0.5f);
            pRt.anchoredPosition = new Vector2(114f, 0f);
            pRt.sizeDelta = new Vector2(plaqueW, 64f);
            Image pImg = plaque.GetComponent<Image>();
            pImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            pImg.type = Image.Type.Sliced;
            pImg.raycastTarget = false;

            GameObject titleGo = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.layer = 5;
            titleGo.transform.SetParent(plaque.transform, false);
            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(20f, 4f);
            tRt.offsetMax = new Vector2(-20f, -4f);
            TextMeshProUGUI tTmp = titleGo.GetComponent<TextMeshProUGUI>();
            ApplyDefaultFont(tTmp);
            tTmp.text = title;
            tTmp.fontSize = 30f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.enableAutoSizing = true;
            tTmp.fontSizeMin = 18f;
            tTmp.fontSizeMax = 30f;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = Color.white;
            tTmp.outlineWidth = 0.2f;
            tTmp.outlineColor = new Color32(6, 16, 44, 240);
            tTmp.raycastTarget = false;

            if (!string.IsNullOrEmpty(extraBadgeText))
            {
                GameObject badge = new GameObject("Header_ModeBadge", typeof(RectTransform), typeof(Image));
                badge.layer = 5;
                badge.transform.SetParent(header.transform, false);
                RectTransform bRt = badge.GetComponent<RectTransform>();
                bRt.anchorMin = bRt.anchorMax = new Vector2(0f, 0.5f);
                bRt.pivot = new Vector2(0f, 0.5f);
                bRt.anchoredPosition = new Vector2(128f + plaqueW, 0f);
                bRt.sizeDelta = new Vector2(180f, 46f);
                Image bImg = badge.GetComponent<Image>();
                bImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.RecessedWell);
                bImg.type = Image.Type.Sliced;

                GameObject btGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                btGo.layer = 5;
                btGo.transform.SetParent(badge.transform, false);
                RectTransform btr = btGo.GetComponent<RectTransform>();
                btr.anchorMin = Vector2.zero; btr.anchorMax = Vector2.one;
                btr.offsetMin = new Vector2(10f, 2f); btr.offsetMax = new Vector2(-10f, -2f);
                TextMeshProUGUI btTmp = btGo.GetComponent<TextMeshProUGUI>();
                ApplyDefaultFont(btTmp);
                btTmp.text = extraBadgeText;
                btTmp.fontSize = 20f;
                btTmp.fontStyle = FontStyles.Bold;
                btTmp.alignment = TextAlignmentOptions.Center;
                btTmp.color = GoldAccent;
            }

            // Right cluster
            float rx = -34f;
            if (!string.IsNullOrEmpty(extraBtnLabel) && onExtraBtn != null)
            {
                GameObject extraBtn = FliporaPremiumSkin.CreateBeveledButton(
                    header.transform, extraBtnLabel, FliporaPremiumSkin.BtnStyle.Emerald, 196f, 56f, 21f, onExtraBtn);
                RectTransform eRt = extraBtn.GetComponent<RectTransform>();
                eRt.anchorMin = eRt.anchorMax = new Vector2(1f, 0.5f);
                eRt.pivot = new Vector2(1f, 0.5f);
                eRt.anchoredPosition = new Vector2(rx, 0f);
                rx -= 212f;
            }
            else if (onSettingsOrUtility != null)
            {
                CreateRoundIconButton(header.transform, "Btn_HeaderUtility", new Vector2(rx - 32f, -46f), 64f,
                    FliporaPremiumSkin.LoadSpriteSafe("UI/Icon_Settings"), onSettingsOrUtility, isLeftAnchor: false);
                rx -= 80f;
            }

            if (showGems || onGemsPlus != null || !string.IsNullOrEmpty(extraBtnLabel))
            {
                gemsText = CreateCurrencyCounter(header.transform, "Gems_Capsule", new Vector2(rx, 0f), 192f,
                    FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Sprite_Gem"),
                    GameModeContext.Gems.ToString("N0"), onGemsPlus);
                rx -= 208f;
            }
            else
            {
                gemsText = null;
            }

            coinsText = CreateCurrencyCounter(header.transform, "Coins_Capsule", new Vector2(rx, 0f), 252f,
                FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin"),
                GameModeContext.FormatIndianCoins(GameModeContext.Coins), onCoinsPlus);

            return hRt;
        }

        public static Button CreateRoundIconButton(
            Transform parent,
            string name,
            Vector2 pos,
            float diameter,
            Sprite iconSprite,
            Action onClick,
            bool isLeftAnchor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            float ax = isLeftAnchor ? 0f : 1f;
            rt.anchorMin = rt.anchorMax = new Vector2(ax, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(diameter, diameter);

            Image bg = go.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.DarkSlate);
            bg.type = Image.Type.Sliced;

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0.98f, 0.82f, 0.34f, 0.92f);
            ol.effectDistance = new Vector2(2f, -2f);

            if (iconSprite != null)
            {
                GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                ic.layer = 5;
                ic.transform.SetParent(go.transform, false);
                RectTransform iRt = ic.GetComponent<RectTransform>();
                iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
                iRt.sizeDelta = new Vector2(diameter * 0.58f, diameter * 0.58f);
                Image iImg = ic.GetComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            Button btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        public static TextMeshProUGUI CreateCurrencyCounter(
            Transform parent,
            string name,
            Vector2 rightAnchorPos,
            float width,
            Sprite icon,
            string initialValue,
            Action onPlusClick)
        {
            GameObject pill = new GameObject(name, typeof(RectTransform), typeof(Image));
            pill.layer = 5;
            pill.transform.SetParent(parent, false);
            RectTransform pRt = pill.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0.5f);
            pRt.pivot = new Vector2(1f, 0.5f);
            pRt.anchoredPosition = rightAnchorPos;
            pRt.sizeDelta = new Vector2(width, 54f);
            Image pImg = pill.GetComponent<Image>();
            pImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            pImg.type = Image.Type.Sliced;

            if (icon != null)
            {
                GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                ic.layer = 5;
                ic.transform.SetParent(pill.transform, false);
                RectTransform iRt = ic.GetComponent<RectTransform>();
                iRt.anchorMin = iRt.anchorMax = new Vector2(0f, 0.5f);
                iRt.anchoredPosition = new Vector2(26f, 0f);
                iRt.sizeDelta = new Vector2(36f, 36f);
                Image iImg = ic.GetComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            GameObject valGo = new GameObject("Txt_Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGo.layer = 5;
            valGo.transform.SetParent(pill.transform, false);
            RectTransform vRt = valGo.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = new Vector2(48f, 2f);
            vRt.offsetMax = new Vector2(onPlusClick != null ? -46f : -14f, -2f);
            TextMeshProUGUI vTmp = valGo.GetComponent<TextMeshProUGUI>();
            ApplyDefaultFont(vTmp);
            vTmp.text = initialValue;
            vTmp.fontSize = 23f;
            vTmp.fontStyle = FontStyles.Bold;
            vTmp.enableAutoSizing = true;
            vTmp.fontSizeMin = 15f;
            vTmp.fontSizeMax = 24f;
            vTmp.alignment = TextAlignmentOptions.Center;
            vTmp.color = Color.white;
            vTmp.raycastTarget = false;

            if (onPlusClick != null)
            {
                GameObject plusGo = new GameObject("Btn_Plus", typeof(RectTransform), typeof(Image), typeof(Button));
                plusGo.layer = 5;
                plusGo.transform.SetParent(pill.transform, false);
                RectTransform plRt = plusGo.GetComponent<RectTransform>();
                plRt.anchorMin = plRt.anchorMax = new Vector2(1f, 0.5f);
                plRt.anchoredPosition = new Vector2(-22f, 0f);
                plRt.sizeDelta = new Vector2(34f, 34f);
                Image plImg = plusGo.GetComponent<Image>();
                plImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                plImg.type = Image.Type.Sliced;

                GameObject plTxt = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                plTxt.layer = 5;
                plTxt.transform.SetParent(plusGo.transform, false);
                RectTransform ptRt = plTxt.GetComponent<RectTransform>();
                ptRt.anchorMin = Vector2.zero; ptRt.anchorMax = Vector2.one;
                ptRt.offsetMin = Vector2.zero; ptRt.offsetMax = Vector2.zero;
                TextMeshProUGUI pTmp = plTxt.GetComponent<TextMeshProUGUI>();
                ApplyDefaultFont(pTmp);
                pTmp.text = "+";
                pTmp.fontSize = 24f;
                pTmp.fontStyle = FontStyles.Bold;
                pTmp.alignment = TextAlignmentOptions.Center;
                pTmp.color = new Color(0.14f, 0.08f, 0.01f, 1f);
                pTmp.raycastTarget = false;

                plusGo.GetComponent<Button>().onClick.AddListener(() => onPlusClick?.Invoke());
            }

            return vTmp;
        }

        /// <summary>
        /// Renders the unified 16:9 oval brushed-gold casino table with an alpha-masked horizontal felt inside.
        /// Works cleanly both full-screen in Gameplay and as miniature felt previews in Settings / Private Room / City Tour.
        /// </summary>
        public static RectTransform CreateOvalTableComposite(
            Transform parent,
            string name,
            TableThemeType theme,
            Vector2 size,
            bool showMiniCardAccent = false)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = size;

            // 1. Oval Felt Mask container
            GameObject maskGo = new GameObject("Felt_Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.layer = 5;
            maskGo.transform.SetParent(root.transform, false);
            RectTransform mRt = maskGo.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
            mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;
            Image mImg = maskGo.GetComponent<Image>();
            mImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Table_Oval_Mask_16x9")
                          ?? Flipora.UI.Gameplay.FliporaUITheme.GetRoundedRectSprite();
            mImg.type = Image.Type.Simple;
            mImg.preserveAspect = false;
            mImg.raycastTarget = false;
            maskGo.GetComponent<Mask>().showMaskGraphic = false;

            // Felt Artwork
            GameObject feltGo = new GameObject("Felt_Artwork", typeof(RectTransform), typeof(Image));
            feltGo.layer = 5;
            feltGo.transform.SetParent(maskGo.transform, false);
            RectTransform fRt = feltGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            Image feltImg = feltGo.GetComponent<Image>();
            feltImg.sprite = FliporaPremiumSkin.LoadSpriteSafe(GetHorizontalFeltResource(theme));
            feltImg.type = Image.Type.Simple;
            feltImg.preserveAspect = false;
            feltImg.color = theme == TableThemeType.WinterSapphire ? new Color(0.84f, 0.92f, 1f, 1f) : Color.white;
            feltImg.raycastTarget = false;

            // Optional mini card fan accent for preview cards
            if (showMiniCardAccent)
            {
                Sprite cBack = FliporaPremiumSkin.LoadSpriteSafe("UI/Cards/Card_Back_Flipora");
                Sprite cRed = FliporaPremiumSkin.LoadSpriteSafe("UI/Cards/Card_Red");
                Sprite cWild = FliporaPremiumSkin.LoadSpriteSafe("UI/Cards/Card_Wild");
                float cardW = size.y * 0.25f;
                float cardH = cardW * 1.42f;
                Sprite[] fan = { cBack, cRed, cWild };
                float[] angles = { 12f, 0f, -14f };
                float[] offsets = { -cardW * 0.45f, 0f, cardW * 0.45f };
                for (int i = 0; i < fan.Length; i++)
                {
                    if (fan[i] == null) continue;
                    GameObject cGo = new GameObject($"MiniCard_{i}", typeof(RectTransform), typeof(Image));
                    cGo.layer = 5;
                    cGo.transform.SetParent(maskGo.transform, false);
                    RectTransform crt = cGo.GetComponent<RectTransform>();
                    crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.44f);
                    crt.anchoredPosition = new Vector2(offsets[i], 0f);
                    crt.sizeDelta = new Vector2(cardW, cardH);
                    crt.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                    Image cImg = cGo.GetComponent<Image>();
                    cImg.sprite = fan[i];
                    cImg.preserveAspect = true;
                    cImg.raycastTarget = false;
                }
            }

            // 2. Brushed Gold Oval Rim Overlay
            GameObject rimGo = new GameObject("Oval_Gold_Rim", typeof(RectTransform), typeof(Image));
            rimGo.layer = 5;
            rimGo.transform.SetParent(root.transform, false);
            RectTransform rRt = rimGo.GetComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            Image rImg = rimGo.GetComponent<Image>();
            rImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/GameUI/Table_Oval_Rim_16x9");
            rImg.type = Image.Type.Simple;
            rImg.preserveAspect = false;
            rImg.color = Color.white;
            rImg.raycastTarget = false;

            return rootRt;
        }

        public static void UpdateOvalTableTheme(RectTransform ovalRoot, TableThemeType theme, bool showTableOverlay = false)
        {
            if (ovalRoot == null) return;
            Transform feltMask = ovalRoot.Find("Felt_Mask");
            Transform rim = ovalRoot.Find("Oval_Gold_Rim");
            Transform felt = ovalRoot.Find("Felt_Mask/Felt_Artwork");
            Transform roomArtwork = ovalRoot.Find("Room_Backdrop");

            if (roomArtwork != null)
            {
                Image raImg = roomArtwork.GetComponent<Image>();
                if (raImg != null)
                {
                    Sprite bg = FliporaPremiumSkin.LoadSpriteSafe(GameModeContext.GetArenaBackdropResourcePath(theme));
                    if (bg != null) raImg.sprite = bg;
                }
            }

            if (!showTableOverlay)
            {
                // Seamless full-world arena mode: let Arena_Bg_* floor shine cleanly without a pasted yellow-gold poker table
                if (felt != null) felt.gameObject.SetActive(false);
                if (rim != null) rim.gameObject.SetActive(false);
                if (feltMask != null)
                {
                    var maskComp = feltMask.GetComponent<Mask>();
                    if (maskComp != null) maskComp.enabled = false;
                    var maskImg = feltMask.GetComponent<Image>();
                    if (maskImg != null) maskImg.enabled = false;
                }
                return;
            }

            if (feltMask != null)
            {
                feltMask.gameObject.SetActive(true);
                var maskComp = feltMask.GetComponent<Mask>();
                if (maskComp != null) maskComp.enabled = true;
                var maskImg = feltMask.GetComponent<Image>();
                if (maskImg != null) maskImg.enabled = true;
            }
            if (felt != null) felt.gameObject.SetActive(true);
            if (rim != null) rim.gameObject.SetActive(true);

            if (felt != null)
            {
                Image img = felt.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = FliporaPremiumSkin.LoadSpriteSafe(GetHorizontalFeltResource(theme));
                    img.color = theme == TableThemeType.WinterSapphire ? new Color(0.88f, 0.95f, 1f, 1f) : Color.white;
                }
            }

            if (rim != null)
            {
                Image rimImg = rim.GetComponent<Image>();
                if (rimImg != null)
                {
                    rimImg.color = theme == TableThemeType.WinterSapphire
                        ? new Color(0.84f, 0.94f, 1f, 1f)
                        : Color.white;
                }
            }
        }

        /// <summary>
        /// Creates a masked circular player portrait wrapped inside a brushed-gold ring.
        /// </summary>
        public static Image CreateCircularPortrait(
            Transform parent,
            string name,
            Sprite avatarSprite,
            float size,
            Color? ringTint = null)
        {
            GameObject frame = new GameObject(name, typeof(RectTransform), typeof(Image));
            frame.layer = 5;
            frame.transform.SetParent(parent, false);
            RectTransform fRt = frame.GetComponent<RectTransform>();
            fRt.sizeDelta = new Vector2(size, size);

            Image frameImg = frame.GetComponent<Image>();
            frameImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Avatar_Gold_Ring")
                              ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            frameImg.color = ringTint ?? GoldAccent;
            frameImg.raycastTarget = false;

            GameObject maskGo = new GameObject("Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.layer = 5;
            maskGo.transform.SetParent(frame.transform, false);
            RectTransform mRt = maskGo.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
            float inset = Mathf.Max(4f, size * 0.06f);
            mRt.offsetMin = new Vector2(inset, inset);
            mRt.offsetMax = new Vector2(-inset, -inset);
            Image mImg = maskGo.GetComponent<Image>();
            mImg.sprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Circle");
            mImg.raycastTarget = false;
            maskGo.GetComponent<Mask>().showMaskGraphic = false;

            GameObject portGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portGo.layer = 5;
            portGo.transform.SetParent(maskGo.transform, false);
            RectTransform pRt = portGo.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero; pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            Image pImg = portGo.GetComponent<Image>();
            pImg.sprite = avatarSprite;
            pImg.preserveAspect = true;
            pImg.raycastTarget = false;

            return frameImg;
        }

        public static Sprite LoadAvatarByIndex(int idx)
        {
            if (idx == 0) return FliporaPremiumSkin.LoadSpriteSafe("UI/Avatars/Avatar_Srajan");
            var roster = Flipora.Core.GameModeContext.FemaleRoster;
            int rIdx = Mathf.Abs(idx - 1) % roster.Length;
            return FliporaPremiumSkin.LoadSpriteSafe(roster[rIdx].AvatarPath);
        }

        public static Button CreatePillToggle(Transform parent, string label, bool initialState, Action<bool> onChanged)
        {
            GameObject btnGo = new GameObject($"Toggle_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.layer = 5;
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(118f, 48f);

            Image bg = btnGo.GetComponent<Image>();
            bg.type = Image.Type.Sliced;

            GameObject txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.layer = 5;
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f); trt.offsetMax = new Vector2(-8f, -2f);
            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            ApplyDefaultFont(tmp);
            tmp.fontSize = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            GameObject knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.layer = 5;
            knobGo.transform.SetParent(btnGo.transform, false);
            RectTransform kRt = knobGo.GetComponent<RectTransform>();
            kRt.sizeDelta = new Vector2(36f, 36f);
            Image kImg = knobGo.GetComponent<Image>();
            kImg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
            kImg.type = Image.Type.Sliced;
            kImg.raycastTarget = false;

            bool state = initialState;
            void RefreshVisual()
            {
                bg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(
                    state ? FliporaPremiumSkin.BtnStyle.Emerald : FliporaPremiumSkin.BtnStyle.DarkSlate);
                tmp.text = state ? "ON" : "OFF";
                trt.offsetMin = state ? new Vector2(8f, 2f) : new Vector2(44f, 2f);
                trt.offsetMax = state ? new Vector2(-44f, -2f) : new Vector2(-8f, -2f);
                kRt.anchorMin = kRt.anchorMax = new Vector2(state ? 1f : 0f, 0.5f);
                kRt.anchoredPosition = new Vector2(state ? -24f : 24f, 0f);
            }

            RefreshVisual();
            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                state = !state;
                RefreshVisual();
                onChanged?.Invoke(state);
            });
            return btn;
        }
    }
}
