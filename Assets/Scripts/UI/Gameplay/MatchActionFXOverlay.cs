#pragma warning disable 0649, 0169
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Audio;
using Flipora.Core;
using Flipora.Gameplay;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// UNO!-inspired table action visual effects, pre-match VS splash, and spoken voice callout controller.
    /// Dynamically builds overlays inside GameplayScreenView without requiring scene asset re-wiring.
    /// </summary>
    public class MatchActionFXOverlay : MonoBehaviour
    {
        private RectTransform _fxRoot;
        private readonly List<GameObject> _activeFxObjects = new List<GameObject>();
        private Vector2 _shakeOrigPos;
        private RectTransform _activeShakeTarget;
        private Coroutine _shakeCoroutine;

        // Voice Callout Clips (loaded via Resources/Audio so Android APK + Editor both work seamlessly)
        private AudioClip _sfxVoiceUno;
        private AudioClip _sfxVoiceReverse;
        private AudioClip _sfxVoiceSkip;
        private AudioClip _sfxVoiceDraw2;
        private AudioClip _sfxVoiceDraw4;
        private AudioClip _sfxVoiceWild;
        private AudioClip _sfxVoiceRed;
        private AudioClip _sfxVoiceBlue;
        private AudioClip _sfxVoiceGreen;
        private AudioClip _sfxVoiceYellow;

        // Match Impact & Outcome Clips
        private AudioClip _sfxVictoryFanfare;
        private AudioClip _sfxDefeatSting;
        private AudioClip _sfxCoinCascade;
        private AudioClip _sfxVsClash;
        private AudioClip _sfxTimerTick;

        // Fallbacks for core table SFX in runtime builds
        public AudioClip FallbackCardPlay { get; private set; }
        public AudioClip FallbackCardDraw { get; private set; }
        public AudioClip FallbackButtonClick { get; private set; }
        public AudioClip FallbackUnoCall => _sfxVoiceUno;

        private static Sprite _cachedRingSprite;
        private static Sprite _cachedDiscSprite;
        private static Sprite _cachedSunburstSprite;

        public void Initialize(Transform canvasRoot)
        {
            if (_fxRoot != null) return;

            GameObject layerObj = new GameObject("FX_ActionOverlayLayer", typeof(RectTransform));
            layerObj.transform.SetParent(canvasRoot, false);
            layerObj.transform.SetAsLastSibling();

            _fxRoot = layerObj.GetComponent<RectTransform>();
            _fxRoot.anchorMin = Vector2.zero;
            _fxRoot.anchorMax = Vector2.one;
            _fxRoot.offsetMin = Vector2.zero;
            _fxRoot.offsetMax = Vector2.zero;

            LoadAllAudioClips();
        }

        private static AudioClip EnsureClipLoaded(ref AudioClip cached, string resourcePath)
        {
            if (cached == null)
            {
                cached = Resources.Load<AudioClip>(resourcePath);
                if (cached == null)
                {
                    Debug.LogWarning($"[MatchActionFXOverlay] Missing audio resource at Resources/{resourcePath}");
                    return null;
                }
            }
            if (cached.loadState == AudioDataLoadState.Unloaded)
            {
                cached.LoadAudioData();
            }
            return cached;
        }

        private void LoadAllAudioClips()
        {
            EnsureClipLoaded(ref _sfxVoiceUno,       "Audio/SFX_Voice_Uno");
            EnsureClipLoaded(ref _sfxVoiceReverse,   "Audio/SFX_Voice_Reverse");
            EnsureClipLoaded(ref _sfxVoiceSkip,      "Audio/SFX_Voice_Skip");
            EnsureClipLoaded(ref _sfxVoiceDraw2,     "Audio/SFX_Voice_Draw2");
            EnsureClipLoaded(ref _sfxVoiceDraw4,     "Audio/SFX_Voice_Draw4");
            EnsureClipLoaded(ref _sfxVoiceWild,      "Audio/SFX_Voice_Wild");
            EnsureClipLoaded(ref _sfxVoiceRed,       "Audio/SFX_Voice_Red");
            EnsureClipLoaded(ref _sfxVoiceBlue,      "Audio/SFX_Voice_Blue");
            EnsureClipLoaded(ref _sfxVoiceGreen,     "Audio/SFX_Voice_Green");
            EnsureClipLoaded(ref _sfxVoiceYellow,    "Audio/SFX_Voice_Yellow");

            EnsureClipLoaded(ref _sfxVictoryFanfare, "Audio/SFX_Victory_Fanfare");
            EnsureClipLoaded(ref _sfxDefeatSting,    "Audio/SFX_Defeat_Sting");
            EnsureClipLoaded(ref _sfxCoinCascade,    "Audio/SFX_Coin_Cascade");
            EnsureClipLoaded(ref _sfxVsClash,        "Audio/SFX_VS_Clash");
            EnsureClipLoaded(ref _sfxTimerTick,      "Audio/SFX_Timer_Tick");

            FallbackCardPlay    = Resources.Load<AudioClip>("Audio/SFX_CardPlay");
            FallbackCardDraw    = Resources.Load<AudioClip>("Audio/SFX_CardDraw");
            FallbackButtonClick = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
        }

        private void OnDestroy()
        {
            CancelAllFX();
        }

        public void CancelAllFX()
        {
            StopAllCoroutines();
            _shakeCoroutine = null;
            if (_activeShakeTarget != null)
            {
                _activeShakeTarget.anchoredPosition = _shakeOrigPos;
                _activeShakeTarget = null;
            }

            for (int i = 0; i < _activeFxObjects.Count; i++)
            {
                if (_activeFxObjects[i] != null)
                {
                    Destroy(_activeFxObjects[i]);
                }
            }
            _activeFxObjects.Clear();
        }

        // ----------------------------------------------------------------------
        // 1. Pre-Match UNO-Style Diagonal VS Clash Intro
        // ----------------------------------------------------------------------

        public Coroutine PlayPreMatchVSIntro(IReadOnlyList<PlayerData> players, Action onComplete)
        {
            if (_fxRoot == null) Initialize(transform);
            _fxRoot.SetAsLastSibling();
            return StartCoroutine(PreMatchVSIntroRoutine(players, onComplete));
        }

        private IEnumerator PreMatchVSIntroRoutine(IReadOnlyList<PlayerData> players, Action onComplete)
        {
            Time.timeScale = 1f;
            GameObject overlay = CreateTrackedObject("VS_ClashIntro", _fxRoot);
            RectTransform rt = overlay.GetComponent<RectTransform>();
            StretchFill(rt);

            CanvasGroup cg = overlay.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = true;

            bool isTeamMode = GameModeContext.ActiveMode == MatchModeType.Team2v2;
            int totalCount = players != null ? players.Count : 0;
            bool isMultiPlayerFFA = !isTeamMode && totalCount >= 5;
            bool isFourWayFFA = !isTeamMode && totalCount == 4;
            bool isThreeWayFFA = !isTeamMode && totalCount == 3;

            List<RectTransform> animPods = new List<RectTransform>(Mathf.Max(4, totalCount));
            List<Vector2> animPodEnds = new List<Vector2>(Mathf.Max(4, totalCount));
            List<Vector2> animPodStarts = new List<Vector2>(Mathf.Max(4, totalCount));
            List<RectTransform> coinSourceRts = new List<RectTransform>(Mathf.Max(4, totalCount));
            RectTransform crimsonCurtainRt = null;
            Image flashBeamAura = null;

            if (isMultiPlayerFFA)
            {
                BuildMultiPlayerFFAArena(overlay.transform, players, animPods, animPodEnds, animPodStarts, coinSourceRts, out flashBeamAura);
            }
            else if (isFourWayFFA)
            {
                BuildFourWayFFAArena(overlay.transform, players, animPods, animPodEnds, animPodStarts, coinSourceRts, out flashBeamAura);
            }
            else if (isThreeWayFFA)
            {
                BuildThreeWayFFAArena(overlay.transform, players, animPods, animPodEnds, animPodStarts, coinSourceRts, out flashBeamAura);
            }
            else
            {
                BuildTwoWayDiagonalArena(overlay.transform, players, animPods, animPodEnds, animPodStarts, coinSourceRts, out crimsonCurtainRt, out flashBeamAura);
            }

            // Top Match Found + Coin Prize Pot Pill (mode & player-count dynamic)
            int winPrize = GameModeContext.GetWinCoinPrize();
            string prizeStr;
            if (isMultiPlayerFFA)
            {
                prizeStr = GameModeContext.EntryFee > 0
                    ? $"{totalCount}P BATTLE CLASH  •  PRIZE: +{winPrize:N0} COINS"
                    : $"{totalCount}P FREE-FOR-ALL  •  PRIZE: +{winPrize:N0}";
            }
            else if (isFourWayFFA)
            {
                prizeStr = GameModeContext.EntryFee > 0
                    ? $"4P FREE-FOR-ALL  •  PRIZE: +{winPrize:N0} COINS"
                    : $"CLASSIC 4P FREE-FOR-ALL  •  PRIZE: +{winPrize:N0}";
            }
            else if (isThreeWayFFA)
            {
                prizeStr = GameModeContext.EntryFee > 0
                    ? $"3P FREE-FOR-ALL  •  PRIZE: +{winPrize:N0} COINS"
                    : $"3P FREE-FOR-ALL  •  PRIZE: +{winPrize:N0}";
            }
            else
            {
                prizeStr = GameModeContext.EntryFee > 0
                    ? $"ONLINE MATCH FOUND  •  PRIZE: +{winPrize:N0} COINS"
                    : $"{GameModeContext.ModeDisplayName.ToUpper()}  •  REWARD: +{winPrize:N0}";
            }

            RectTransform headerPill = CreateBannerPill(overlay.transform, "HeaderPotPill", prizeStr,
                new Vector2(0.5f, 0.896f), new Vector2(650f, 62f),
                new Color(0.05f, 0.10f, 0.22f, 0.98f), new Color(1f, 0.88f, 0.36f, 1f), 20);
            Image hBg = headerPill.GetComponent<Image>();
            hBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            hBg.type = Image.Type.Sliced;
            hBg.color = Color.white;
            Outline hRim = headerPill.gameObject.AddComponent<Outline>();
            hRim.effectColor = new Color(0.98f, 0.78f, 0.22f, 0.92f);
            hRim.effectDistance = new Vector2(2f, -2f);

            // Center Starburst Glow + Giant VS Emblem Sprite (top-center header strip for 5+ FFA so no avatar is covered!)
            Vector2 vsAnchor = isMultiPlayerFFA ? new Vector2(0.5f, 0.808f) : new Vector2(0.5f, 0.5f);
            float auraSize = isMultiPlayerFFA ? 230f : 460f;
            float vsSize = isMultiPlayerFFA ? 142f : 280f;

            GameObject auraObj = new GameObject("VS_Aura", typeof(RectTransform), typeof(Image));
            auraObj.transform.SetParent(overlay.transform, false);
            RectTransform auraRt = auraObj.GetComponent<RectTransform>();
            auraRt.anchorMin = auraRt.anchorMax = vsAnchor;
            auraRt.sizeDelta = new Vector2(auraSize, auraSize);
            Image auraImg = auraObj.GetComponent<Image>();
            auraImg.sprite = GetGlowDiscSprite();
            auraImg.color = new Color(0.82f, 0.96f, 1f, 0.92f);
            auraImg.raycastTarget = false;

            GameObject vsBadgeObj = new GameObject("VS_Emblem", typeof(RectTransform), typeof(Image));
            vsBadgeObj.transform.SetParent(overlay.transform, false);
            RectTransform vsRt = vsBadgeObj.GetComponent<RectTransform>();
            vsRt.anchorMin = vsRt.anchorMax = vsAnchor;
            Sprite vsSprite = Resources.Load<Sprite>("UI/Arena/VS_Emblem_Clash");
            Image vsImg = vsBadgeObj.GetComponent<Image>();
            vsImg.raycastTarget = false;
            if (vsSprite != null)
            {
                vsImg.sprite = vsSprite;
                vsImg.preserveAspect = true;
                vsImg.color = Color.white;
                vsRt.sizeDelta = new Vector2(vsSize, vsSize);
            }
            else
            {
                vsImg.sprite = GetGlowDiscSprite();
                vsImg.color = new Color(0.08f, 0.12f, 0.28f, 0.95f);
                vsRt.sizeDelta = isMultiPlayerFFA ? new Vector2(130f, 82f) : new Vector2(200f, 130f);
                TextMeshProUGUI vsTxt = CreateLabel(vsBadgeObj.transform, "VS", isMultiPlayerFFA ? 44 : 78, new Color(1f, 0.84f, 0.16f, 1f));
                StretchFill(vsTxt.rectTransform);
                vsTxt.fontStyle = FontStyles.Bold | FontStyles.Italic;
            }

            // Center Pot Treasure Bowl + Sweeping 3D Ribbon (Option 2) placed beneath VS + Coin Flight Layer above
            Vector2 potAnchor = isMultiPlayerFFA
                ? new Vector2(0.5f, 0.112f)
                : (isThreeWayFFA ? new Vector2(0.5f, 0.730f) : new Vector2(0.5f, 0.215f));
            Vector2 potSize = isMultiPlayerFFA
                ? new Vector2(360f, 168f)
                : (isFourWayFFA
                    ? new Vector2(400f, 188f)
                    : (isThreeWayFFA ? new Vector2(420f, 196f) : new Vector2(468f, 220f)));

            RectTransform centerPotRt = CreateCenterPotBadge(
                overlay.transform, potAnchor, potSize,
                out TextMeshProUGUI potAmountTxt,
                out Image potGlowImg,
                out RectTransform potSunburstRt,
                out RectTransform potCoinImpactRt,
                out Image potGlintImg);
            centerPotRt.localScale = Vector3.zero;

            GameObject coinLayerObj = new GameObject("VS_CoinFlyLayer", typeof(RectTransform));
            coinLayerObj.transform.SetParent(overlay.transform, false);
            RectTransform coinLayerRt = coinLayerObj.GetComponent<RectTransform>();
            StretchFill(coinLayerRt);

            bool startClicked = false;
            bool exitClicked = false;
            Coroutine coinAnteCo = null;
            Button exitBtn = null;
            Button startBtn = null;
            RectTransform tapHint = null;

            void ExecuteVSExit()
            {
                if (startClicked || exitClicked) return;
                exitClicked = true;
                if (coinAnteCo != null)
                {
                    StopCoroutine(coinAnteCo);
                    coinAnteCo = null;
                }
                if (exitBtn != null) exitBtn.interactable = false;
                if (startBtn != null) startBtn.interactable = false;
                TextMeshProUGUI tapTmp = tapHint != null ? tapHint.GetComponentInChildren<TextMeshProUGUI>() : null;
                if (tapTmp != null) tapTmp.text = "RETURNING TO LOBBY...";

                AudioClip clickClip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
                if (clickClip != null) AudioManager.Instance?.PlayUI(clickClip);

                // Keep VS_ClashIntro opaque until 03_Gameplay unloads so the un-dealt VERSUS table never flashes underneath.
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.blocksRaycasts = true;
                }

                Flipora.Gameplay.GameManager.ExitToMainMenu(refundEntryFee: true);
            }

            // Top-Left Exit Button (FliporaPremiumSkin non-distorting 3D glossy Red CTA)
            GameObject exitBtnObj = FliporaPremiumSkin.CreateBeveledButton(
                overlay.transform, "< EXIT", FliporaPremiumSkin.BtnStyle.Red,
                164f, 62f, 22f,
                ExecuteVSExit);
            exitBtnObj.name = "Btn_ExitVS";
            RectTransform exitRt = exitBtnObj.GetComponent<RectTransform>();
            exitRt.anchorMin = exitRt.anchorMax = new Vector2(0f, 1f);
            exitRt.pivot = new Vector2(0f, 1f);
            exitRt.anchoredPosition = new Vector2(28f, -38f);
            exitBtn = exitBtnObj.GetComponent<Button>();

            // Bottom-Right Interactive "START MATCH" Emerald CTA Button (waits for user click!)
            GameObject startBtnObj = FliporaPremiumSkin.CreateBeveledButton(
                overlay.transform, "START MATCH", FliporaPremiumSkin.BtnStyle.Emerald,
                420f, 90f, 29f,
                () =>
                {
                    if (startClicked || exitClicked) return;
                    startClicked = true;
                    AudioClip clickClip = Resources.Load<AudioClip>("Audio/SFX_ButtonClick");
                    if (clickClip != null) AudioManager.Instance?.PlayUI(clickClip);
                });
            startBtnObj.name = "Btn_StartMatch";
            RectTransform readyPill = startBtnObj.GetComponent<RectTransform>();
            readyPill.anchorMin = readyPill.anchorMax = new Vector2(1f, 0f);
            readyPill.pivot = new Vector2(1f, 0f);
            readyPill.anchoredPosition = new Vector2(-48f, 38f);
            startBtn = startBtnObj.GetComponent<Button>();
            startBtn.interactable = false; // Enabled right after VS impact slam

            string footerCaption = isMultiPlayerFFA
                ? $"ROYALE GRID • {totalCount}/{totalCount} PLAYERS READY"
                : (isFourWayFFA || isThreeWayFFA)
                    ? $"{totalCount}P CLASH • {totalCount}/{totalCount} READY"
                    : (GameModeContext.ActiveMode == MatchModeType.Team2v2
                        ? $"{totalCount / 2}V{totalCount - totalCount / 2} TEAM CLASH • READY"
                        : "1V1 DUEL • PLAYERS READY");

            tapHint = CreateBannerPill(overlay.transform, "TapHint", footerCaption,
                new Vector2(0.025f, 0.045f), new Vector2(440f, 66f),
                new Color(0.04f, 0.10f, 0.24f, 0.94f), new Color(1f, 0.88f, 0.36f, 1f), 19);
            tapHint.anchorMin = tapHint.anchorMax = new Vector2(0f, 0f);
            tapHint.pivot = new Vector2(0f, 0f);
            tapHint.anchoredPosition = new Vector2(48f, 48f);
            Image thBg = tapHint.GetComponent<Image>();
            thBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            thBg.type = Image.Type.Sliced;
            thBg.color = Color.white;

            // Stage 1: Slide quadrants/teams or pop multi-player mosaic grid in (0.0s -> 0.28s)
            vsRt.localScale = Vector3.zero;
            if (isMultiPlayerFFA)
            {
                for (int i = 0; i < animPods.Count; i++)
                {
                    if (animPods[i] != null) animPods[i].localScale = Vector3.one * 0.5f;
                }
            }

            float s1 = 0f;
            while (s1 < 0.28f)
            {
                if (IsBackKeyPressed()) ExecuteVSExit();
                if (exitClicked) yield break;
                s1 += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(s1 / 0.28f);
                float ease = EaseOutQuad(u);
                cg.alpha = u;
                if (crimsonCurtainRt != null)
                {
                    crimsonCurtainRt.anchoredPosition = Vector2.Lerp(new Vector2(-420f, 240f), Vector2.zero, ease);
                }
                for (int i = 0; i < animPods.Count; i++)
                {
                    if (animPods[i] == null) continue;
                    if (isMultiPlayerFFA)
                    {
                        float wave = Mathf.Clamp01((u * 1.35f) - (i * 0.025f));
                        animPods[i].localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, EaseOutBack(wave));
                    }
                    else
                    {
                        animPods[i].anchoredPosition = Vector2.Lerp(animPodStarts[i], animPodEnds[i], ease);
                    }
                }
                yield return null;
            }
            if (exitClicked) yield break;
            cg.alpha = 1f;
            if (crimsonCurtainRt != null) crimsonCurtainRt.anchoredPosition = Vector2.zero;
            for (int i = 0; i < animPods.Count; i++)
            {
                if (animPods[i] == null) continue;
                if (isMultiPlayerFFA) animPods[i].localScale = Vector3.one;
                else animPods[i].anchoredPosition = animPodEnds[i];
            }

            // Stage 2: Giant VS Emblem Impact Slam + SFX_VS_Clash (0.26s -> 0.50s)
            AudioClip clashClip = EnsureClipLoaded(ref _sfxVsClash, "Audio/SFX_VS_Clash");
            if (clashClip != null)
            {
                AudioManager.Instance?.PlayVoice(clashClip);
            }

            float s2 = 0f;
            while (s2 < 0.24f)
            {
                if (IsBackKeyPressed()) ExecuteVSExit();
                if (exitClicked) yield break;
                s2 += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(s2 / 0.24f);
                float scale = Mathf.Lerp(2.9f, 1.0f, EaseOutBack(u));
                vsRt.localScale = new Vector3(scale, scale, 1f);
                auraRt.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.45f, u);
                if (flashBeamAura != null)
                {
                    flashBeamAura.color = new Color(0.32f, 0.92f, 1f, Mathf.Lerp(1f, 0.45f, u));
                }
                yield return null;
            }
            if (exitClicked) yield break;
            vsRt.localScale = Vector3.one;
            TriggerTableShake(rt, 9f, 0.16f);

            // Launch animated curved coin streams flying from every player's portrait card into CenterPotBadge!
            coinAnteCo = StartCoroutine(AnimateCoinsToCenterPotRoutine(
                coinLayerRt, centerPotRt, potSunburstRt, potCoinImpactRt, potAmountTxt, potGlowImg, potGlintImg, coinSourceRts, winPrize));

            // Stage 3: Live Animated Energy Pulse — Wait Until User Clicks START MATCH!
            startBtn.interactable = true;
            float hold = 0f;
            while (!startClicked)
            {
                if (IsBackKeyPressed()) ExecuteVSExit();
                if (exitClicked)
                {
                    if (coinAnteCo != null)
                    {
                        StopCoroutine(coinAnteCo);
                        coinAnteCo = null;
                    }
                    yield break;
                }
                hold += Time.unscaledDeltaTime;
                float pulse = 1f + Mathf.Sin(hold * 6f) * 0.04f;
                vsRt.localScale = new Vector3(pulse, pulse, 1f);
                auraRt.localScale = Vector3.one * (1.28f + Mathf.Sin(hold * 5f) * 0.14f);
                readyPill.localScale = Vector3.one * (1f + Mathf.Sin(hold * 7f) * 0.04f);
                yield return null;
            }
            if (coinAnteCo != null)
            {
                StopCoroutine(coinAnteCo);
                coinAnteCo = null;
            }
            exitBtn.interactable = false;
            startBtn.interactable = false;
            if (tapHint != null) tapHint.gameObject.SetActive(false);

            // Stage 4: Clean Sweep-Out into Arena Table (0.22s)
            float f = 0f;
            while (f < 0.22f)
            {
                f += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(f / 0.22f);
                cg.alpha = 1f - u;
                overlay.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, u);
                yield return null;
            }

            RemoveTracked(overlay);
            onComplete?.Invoke();
        }

        // ----------------------------------------------------------------------
        // 2. Card Action Table VFX + Voice Callouts
        // ----------------------------------------------------------------------

        public void PlayCardActionFX(
            PlayerData actor,
            CardData card,
            CardColor chosenColor,
            CardColor previousColor,
            Transform centralZone,
            RectTransform tableShakeRect,
            Vector3? nextTargetSeatWorldPos,
            bool currentIsClockwise = true,
            Color? arrowThemeColor = null)
        {
            if (_fxRoot == null || card == null) return;
            _fxRoot.SetAsLastSibling();

            Vector3 centerPos = centralZone != null ? centralZone.position : _fxRoot.position;
            Vector3 targetPos = nextTargetSeatWorldPos ?? centerPos;

            switch (card.Type)
            {
                case CardType.Reverse:
                    PlayVoiceSafe(ref _sfxVoiceReverse, "Audio/SFX_Voice_Reverse");
                    StartCoroutine(ReverseRingRoutine(centerPos, currentIsClockwise, arrowThemeColor));
                    break;

                case CardType.Skip:
                    PlayVoiceSafe(ref _sfxVoiceSkip, "Audio/SFX_Voice_Skip");
                    StartCoroutine(PenaltyPopRoutine(targetPos, "SKIPPED!", new Color(0.95f, 0.18f, 0.30f, 1f), shakeBurst: true));
                    break;

                case CardType.DrawTwo:
                    PlayVoiceSafe(ref _sfxVoiceDraw2, "Audio/SFX_Voice_Draw2");
                    StartCoroutine(PenaltyPopRoutine(targetPos, "+2 CARDS!", new Color(1f, 0.45f, 0.10f, 1f), shakeBurst: true));
                    TriggerTableShake(tableShakeRect, 8f, 0.20f);
                    break;

                case CardType.Wild:
                    PlayVoiceSafe(ref _sfxVoiceWild, "Audio/SFX_Voice_Wild");
                    StartCoroutine(ColorSplashRoutine(centerPos, chosenColor, speakColor: true, voiceDelay: 0.52f, scaleFactor: 1.15f));
                    break;

                case CardType.WildDrawFour:
                    PlayVoiceSafe(ref _sfxVoiceDraw4, "Audio/SFX_Voice_Draw4");
                    StartCoroutine(PenaltyPopRoutine(targetPos, "+4!!", new Color(0.96f, 0.18f, 0.56f, 1f), shakeBurst: true));
                    TriggerTableShake(tableShakeRect, 14f, 0.28f);
                    StartCoroutine(ColorSplashRoutine(centerPos, chosenColor, speakColor: true, voiceDelay: 0.58f, scaleFactor: 1.25f));
                    break;

                case CardType.Number:
                    // Announce spoken color callout whenever a number card shifts table color cleanly!
                    if (previousColor != CardColor.Wild && card.Color != CardColor.Wild && card.Color != previousColor)
                    {
                        StartCoroutine(ColorSplashRoutine(centerPos, card.Color, speakColor: true, voiceDelay: 0.06f, scaleFactor: 0.92f));
                    }
                    break;
            }
        }

        private static void PlayVoiceSafe(ref AudioClip field, string path)
        {
            AudioClip clip = EnsureClipLoaded(ref field, path);
            if (clip != null)
            {
                AudioManager.Instance?.PlayVoice(clip);
            }
        }

        public void PlayColorChangeFX(Vector3 centerPos, CardColor color, bool speakColor)
        {
            if (_fxRoot == null || color == CardColor.Wild) return;
            _fxRoot.SetAsLastSibling();
            StartCoroutine(ColorSplashRoutine(centerPos, color, speakColor: speakColor, voiceDelay: 0.02f, scaleFactor: 1.0f));
        }

        public void PlayUnoCalloutFX(Vector3 callerPos, string callerName)
        {
            if (_fxRoot == null) return;
            _fxRoot.SetAsLastSibling();
            PlayVoiceSafe(ref _sfxVoiceUno, "Audio/SFX_Voice_Uno");
            StartCoroutine(UnoShockwaveRoutine(callerPos, callerName));
        }

        public void PlayTurnTimerTick(int secondsRemaining)
        {
            AudioClip tick = EnsureClipLoaded(ref _sfxTimerTick, "Audio/SFX_Timer_Tick");
            if (tick == null) return;
            float pitch = 1.0f + Mathf.Clamp(5 - secondsRemaining, 0, 4) * 0.09f;
            AudioManager.Instance?.PlaySFX(tick, pitch);
        }

        public void PlayMatchOutcomeAudio(bool humanWon)
        {
            if (humanWon)
            {
                PlayVoiceSafe(ref _sfxVictoryFanfare, "Audio/SFX_Victory_Fanfare");
                AudioClip cascade = EnsureClipLoaded(ref _sfxCoinCascade, "Audio/SFX_Coin_Cascade");
                if (cascade != null) StartCoroutine(DelayedSFX(cascade, 0.34f));
            }
            else
            {
                PlayVoiceSafe(ref _sfxDefeatSting, "Audio/SFX_Defeat_Sting");
            }
        }

        public void PlayCoinRewardSound()
        {
            AudioClip cascade = EnsureClipLoaded(ref _sfxCoinCascade, "Audio/SFX_Coin_Cascade");
            if (cascade != null) AudioManager.Instance?.PlayUI(cascade);
        }

        private IEnumerator DelayedSFX(AudioClip clip, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (clip != null) AudioManager.Instance?.PlaySFX(clip);
        }

        // ----------------------------------------------------------------------
        // 3. Coroutine Visuals (Reverse Spin, Color Splash Wave, Penalty Pop, UNO Burst, Shake)
        // ----------------------------------------------------------------------

        private IEnumerator ReverseRingRoutine(Vector3 centerPos, bool isClockwise, Color? arrowThemeColor)
        {
            GameObject fxObj = CreateTrackedObject("FX_ReverseRing", _fxRoot);
            fxObj.transform.position = centerPos;
            CanvasGroup cg = fxObj.AddComponent<CanvasGroup>();

            // Rotating sculpted 3D orbital arrow ring (only appears when Reverse is played!)
            GameObject ringObj = new GameObject("SpinRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(fxObj.transform, false);
            RectTransform ringRt = ringObj.GetComponent<RectTransform>();
            Sprite orbitalSprite = Resources.Load<Sprite>("UI/Arena/FX_TurnArrowRing");
            ringRt.sizeDelta = orbitalSprite != null ? new Vector2(410f, 380f) : new Vector2(310f, 310f);
            Image ringImg = ringObj.GetComponent<Image>();
            ringImg.sprite = orbitalSprite != null ? orbitalSprite : GetRingSprite();
            ringImg.preserveAspect = true;
            ringImg.color = arrowThemeColor ?? new Color(0.18f, 0.92f, 0.98f, 1f);
            ringImg.raycastTarget = false;

            float dirSign = isClockwise ? 1f : -1f;

            RectTransform banner = CreateBannerPill(fxObj.transform, "ReverseBanner", "REVERSE!",
                new Vector2(0.5f, 0.5f), new Vector2(248f, 58f),
                new Color(0.06f, 0.14f, 0.32f, 0.96f), new Color(0.30f, 0.98f, 1f, 1f), 28);
            banner.anchoredPosition = new Vector2(0f, 128f);

            float dur = 0.92f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float spinAngle = (isClockwise ? -420f : 420f) * EaseOutQuad(u);
                ringRt.localRotation = Quaternion.Euler(0f, 0f, spinAngle);
                float ringScale = u < 0.25f
                    ? Mathf.Lerp(0.40f, 1.15f, EaseOutBack(u / 0.25f))
                    : Mathf.Lerp(1.15f, 1.02f, (u - 0.25f) / 0.75f);
                ringRt.localScale = new Vector3(dirSign * ringScale, ringScale, 1f);

                float bannerScale = u < 0.20f ? Mathf.Lerp(0.3f, 1.15f, EaseOutBack(u / 0.20f)) : 1.0f;
                banner.localScale = Vector3.one * bannerScale;
                cg.alpha = u > 0.68f ? Mathf.Lerp(1f, 0f, (u - 0.68f) / 0.32f) : 1f;
                yield return null;
            }

            RemoveTracked(fxObj);
        }

        private IEnumerator ColorSplashRoutine(Vector3 originPos, CardColor color, bool speakColor, float voiceDelay, float scaleFactor)
        {
            if (speakColor)
            {
                AudioClip vc = GetVoiceForColor(color);
                if (vc != null)
                {
                    if (voiceDelay > 0.01f)
                        StartCoroutine(DelayedVoice(vc, voiceDelay));
                    else
                        AudioManager.Instance?.PlayVoice(vc);
                }
            }

            Color fxColor = GetVibrantColor(color);
            GameObject fxObj = CreateTrackedObject($"FX_ColorSplash_{color}", _fxRoot);
            fxObj.transform.position = originPos;
            CanvasGroup cg = fxObj.AddComponent<CanvasGroup>();

            // Soft expanding glow wave
            GameObject waveObj = new GameObject("WaveDisc", typeof(RectTransform), typeof(Image));
            waveObj.transform.SetParent(fxObj.transform, false);
            RectTransform waveRt = waveObj.GetComponent<RectTransform>();
            waveRt.sizeDelta = new Vector2(180f * scaleFactor, 180f * scaleFactor);
            Image waveImg = waveObj.GetComponent<Image>();
            waveImg.sprite = GetGlowDiscSprite();
            waveImg.color = new Color(fxColor.r, fxColor.g, fxColor.b, 0.55f);
            waveImg.raycastTarget = false;

            // Crisp expanding outer shockwave ring
            GameObject ringObj = new GameObject("ShockRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(fxObj.transform, false);
            RectTransform ringRt = ringObj.GetComponent<RectTransform>();
            ringRt.sizeDelta = new Vector2(160f * scaleFactor, 160f * scaleFactor);
            Image ringImg = ringObj.GetComponent<Image>();
            ringImg.sprite = GetRingSprite();
            ringImg.color = fxColor;
            ringImg.raycastTarget = false;

            // Color name callout badge
            Color textColor = (color == CardColor.Yellow) ? new Color(0.14f, 0.09f, 0.01f, 1f) : Color.white;
            RectTransform badge = CreateBannerPill(fxObj.transform, "ColorPill", color.ToString().ToUpper() + "!",
                new Vector2(0.5f, 0.5f), new Vector2(200f, 52f), fxColor, textColor, 26);
            badge.anchoredPosition = new Vector2(0f, -92f);

            float dur = 0.68f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float waveScale = Mathf.Lerp(0.8f, 3.8f, EaseOutQuad(u));
                waveRt.localScale = Vector3.one * waveScale;
                ringRt.localScale = Vector3.one * Mathf.Lerp(0.75f, 4.3f, EaseOutQuad(u));

                float badgeScale = u < 0.25f ? Mathf.Lerp(0.4f, 1.15f, EaseOutBack(u / 0.25f)) : 1.0f;
                badge.localScale = Vector3.one * badgeScale;
                cg.alpha = u > 0.55f ? Mathf.Lerp(1f, 0f, (u - 0.55f) / 0.45f) : 1f;
                yield return null;
            }

            RemoveTracked(fxObj);
        }

        private IEnumerator PenaltyPopRoutine(Vector3 targetPos, string label, Color badgeColor, bool shakeBurst)
        {
            GameObject fxObj = CreateTrackedObject($"FX_Penalty_{label}", _fxRoot);
            fxObj.transform.position = targetPos;
            CanvasGroup cg = fxObj.AddComponent<CanvasGroup>();

            GameObject ringObj = new GameObject("PenaltyRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(fxObj.transform, false);
            RectTransform ringRt = ringObj.GetComponent<RectTransform>();
            ringRt.sizeDelta = new Vector2(150f, 150f);
            Image ringImg = ringObj.GetComponent<Image>();
            ringImg.sprite = GetRingSprite();
            ringImg.color = badgeColor;
            ringImg.raycastTarget = false;

            RectTransform pill = CreateBannerPill(fxObj.transform, "PenaltyPill", label,
                new Vector2(0.5f, 0.5f), new Vector2(210f, 56f), badgeColor, Color.white, 28);

            Vector3 startPos = pill.anchoredPosition;
            float dur = 0.85f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);

                ringRt.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.2f, EaseOutQuad(u));
                float s = u < 0.22f ? Mathf.Lerp(1.9f, 1.0f, EaseOutBack(u / 0.22f)) : 1.0f;
                pill.localScale = Vector3.one * s;

                float jitterX = shakeBurst && u < 0.28f ? Mathf.Sin(u * 90f) * 8f * (1f - u / 0.28f) : 0f;
                pill.anchoredPosition = startPos + new Vector3(jitterX, u * 36f, 0f);
                cg.alpha = u > 0.62f ? Mathf.Lerp(1f, 0f, (u - 0.62f) / 0.38f) : 1f;
                yield return null;
            }

            RemoveTracked(fxObj);
        }

        private IEnumerator UnoShockwaveRoutine(Vector3 callerPos, string callerName)
        {
            GameObject fxObj = CreateTrackedObject("FX_UnoShockwave", _fxRoot);
            fxObj.transform.position = callerPos;
            CanvasGroup cg = fxObj.AddComponent<CanvasGroup>();

            Color gold = new Color(1f, 0.82f, 0.14f, 1f);
            GameObject ringA = new GameObject("UnoRingA", typeof(RectTransform), typeof(Image));
            ringA.transform.SetParent(fxObj.transform, false);
            RectTransform rtA = ringA.GetComponent<RectTransform>();
            rtA.sizeDelta = new Vector2(180f, 180f);
            Image imgA = ringA.GetComponent<Image>();
            imgA.sprite = GetRingSprite();
            imgA.color = gold;
            imgA.raycastTarget = false;

            GameObject ringB = new GameObject("UnoRingB", typeof(RectTransform), typeof(Image));
            ringB.transform.SetParent(fxObj.transform, false);
            RectTransform rtB = ringB.GetComponent<RectTransform>();
            rtB.sizeDelta = new Vector2(140f, 140f);
            Image imgB = ringB.GetComponent<Image>();
            imgB.sprite = GetRingSprite();
            imgB.color = new Color(1f, 0.38f, 0.16f, 0.9f);
            imgB.raycastTarget = false;

            RectTransform unoPill = CreateBannerPill(fxObj.transform, "UnoBanner", "FLIP!!",
                new Vector2(0.5f, 0.5f), new Vector2(210f, 76f),
                new Color(0.95f, 0.72f, 0.08f, 1f), new Color(0.14f, 0.04f, 0.01f, 1f), 42);
            unoPill.localRotation = Quaternion.Euler(0f, 0f, -5f);

            float dur = 1.15f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                rtA.localScale = Vector3.one * Mathf.Lerp(0.7f, 4.4f, EaseOutQuad(u));
                float uB = Mathf.Clamp01((t - 0.10f) / (dur - 0.10f));
                rtB.localScale = Vector3.one * Mathf.Lerp(0.6f, 3.8f, EaseOutQuad(uB));

                float s = u < 0.20f ? Mathf.Lerp(0.3f, 1.28f, EaseOutBack(u / 0.20f))
                        : u < 0.35f ? Mathf.Lerp(1.28f, 1.0f, (u - 0.20f) / 0.15f)
                        : 1.0f;
                unoPill.localScale = Vector3.one * s;
                unoPill.anchoredPosition = new Vector2(0f, u * 44f);
                cg.alpha = u > 0.72f ? Mathf.Lerp(1f, 0f, (u - 0.72f) / 0.28f) : 1f;
                yield return null;
            }

            RemoveTracked(fxObj);
        }

        private void TriggerTableShake(RectTransform target, float intensity, float duration)
        {
            if (target == null) return;
            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                if (_activeShakeTarget != null)
                {
                    _activeShakeTarget.anchoredPosition = _shakeOrigPos;
                }
            }
            _activeShakeTarget = target;
            _shakeOrigPos = target.anchoredPosition;
            _shakeCoroutine = StartCoroutine(TableShakeRoutine(target, intensity, duration));
        }

        private IEnumerator TableShakeRoutine(RectTransform target, float intensity, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(t / duration);
                float dx = UnityEngine.Random.Range(-1f, 1f) * intensity * damper;
                float dy = UnityEngine.Random.Range(-1f, 1f) * intensity * damper;
                if (target != null)
                {
                    target.anchoredPosition = _shakeOrigPos + new Vector2(dx, dy);
                }
                yield return null;
            }
            if (target != null)
            {
                target.anchoredPosition = _shakeOrigPos;
            }
            _activeShakeTarget = null;
            _shakeCoroutine = null;
        }

        private static bool IsBackKeyPressed()
        {
            if (Flipora.UI.PopupManager.Instance != null && Flipora.UI.PopupManager.Instance.HasActivePopups)
            {
                return false;
            }
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape))
            {
                return true;
            }
#endif
            return false;
        }

        // ----------------------------------------------------------------------
        // 4. Helpers & Procedural Crisp Sprites
        // ----------------------------------------------------------------------

        private IEnumerator DelayedVoice(AudioClip clip, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (clip != null) AudioManager.Instance?.PlayVoice(clip);
        }

        private AudioClip GetVoiceForColor(CardColor c)
        {
            return c switch
            {
                CardColor.Red => EnsureClipLoaded(ref _sfxVoiceRed, "Audio/SFX_Voice_Red"),
                CardColor.Blue => EnsureClipLoaded(ref _sfxVoiceBlue, "Audio/SFX_Voice_Blue"),
                CardColor.Green => EnsureClipLoaded(ref _sfxVoiceGreen, "Audio/SFX_Voice_Green"),
                CardColor.Yellow => EnsureClipLoaded(ref _sfxVoiceYellow, "Audio/SFX_Voice_Yellow"),
                _ => null
            };
        }

        private static Color GetVibrantColor(CardColor c)
        {
            return c switch
            {
                CardColor.Red => new Color(0.95f, 0.16f, 0.28f, 1f),
                CardColor.Yellow => new Color(1.00f, 0.78f, 0.10f, 1f),
                CardColor.Green => new Color(0.10f, 0.80f, 0.40f, 1f),
                CardColor.Blue => new Color(0.12f, 0.56f, 1.00f, 1f),
                _ => new Color(0.85f, 0.75f, 1f, 1f)
            };
        }

        private GameObject CreateTrackedObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            _activeFxObjects.Add(go);
            return go;
        }

        private void RemoveTracked(GameObject go)
        {
            if (go == null) return;
            _activeFxObjects.Remove(go);
            Destroy(go);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color col)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateBannerPill(
            Transform parent, string name, string text,
            Vector2 anchorCenter, Vector2 size, Color bgCol, Color textCol, float fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.sizeDelta = size;
            Image bg = go.GetComponent<Image>();
            bg.color = bgCol;
            bg.raycastTarget = false;

            TextMeshProUGUI lbl = CreateLabel(go.transform, text, fontSize, textCol);
            StretchFill(lbl.rectTransform, 8f, 4f);
            lbl.fontStyle = FontStyles.Bold;
            return rt;
        }

        private struct QuadrantTheme
        {
            public string Key;
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector2 PodAnchor;
            public Vector2 SlideStartOffset;
            public Color BaseColor;
            public Color GlowColor;
            public Color RimColor;
            public FliporaPremiumSkin.CardStyle CardFrameStyle;
        }

        private void BuildFourWayFFAArena(
            Transform parent,
            IReadOnlyList<PlayerData> players,
            List<RectTransform> animPods,
            List<Vector2> animPodEnds,
            List<Vector2> animPodStarts,
            List<RectTransform> coinSourceRts,
            out Image flashBeamAura)
        {
            // Order human P1 cleanly into Top-Left Crimson slot, followed by 3 rivals across Blue/Green/Gold
            List<PlayerData> ordered = new List<PlayerData>(4);
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && players[i].IsHuman) ordered.Add(players[i]);
                }
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && !players[i].IsHuman) ordered.Add(players[i]);
                }
            }

            QuadrantTheme[] themes = new QuadrantTheme[]
            {
                new QuadrantTheme
                {
                    Key = "Quad_Crimson_TL",
                    AnchorMin = new Vector2(0f, 0.5f),
                    AnchorMax = new Vector2(0.5f, 1f),
                    PodAnchor = new Vector2(0.42f, 0.44f),
                    SlideStartOffset = new Vector2(-340f, 220f),
                    BaseColor = new Color(0.76f, 0.08f, 0.22f, 1f),
                    GlowColor = new Color(1f, 0.36f, 0.52f, 0.42f),
                    RimColor = new Color(1f, 0.85f, 0.24f, 1f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.AmberGold
                },
                new QuadrantTheme
                {
                    Key = "Quad_Cobalt_TR",
                    AnchorMin = new Vector2(0.5f, 0.5f),
                    AnchorMax = new Vector2(1f, 1f),
                    PodAnchor = new Vector2(0.58f, 0.44f),
                    SlideStartOffset = new Vector2(340f, 220f),
                    BaseColor = new Color(0.06f, 0.30f, 0.78f, 1f),
                    GlowColor = new Color(0.32f, 0.70f, 1f, 0.45f),
                    RimColor = new Color(0.76f, 0.88f, 1f, 0.98f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.CobaltBlue
                },
                new QuadrantTheme
                {
                    Key = "Quad_Emerald_BL",
                    AnchorMin = new Vector2(0f, 0f),
                    AnchorMax = new Vector2(0.5f, 0.5f),
                    PodAnchor = new Vector2(0.42f, 0.56f),
                    SlideStartOffset = new Vector2(-340f, -220f),
                    BaseColor = new Color(0.05f, 0.52f, 0.32f, 1f),
                    GlowColor = new Color(0.28f, 0.94f, 0.60f, 0.42f),
                    RimColor = new Color(0.45f, 0.96f, 0.66f, 0.98f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.Emerald
                },
                new QuadrantTheme
                {
                    Key = "Quad_Purple_BR",
                    AnchorMin = new Vector2(0.5f, 0f),
                    AnchorMax = new Vector2(1f, 0.5f),
                    PodAnchor = new Vector2(0.58f, 0.56f),
                    SlideStartOffset = new Vector2(340f, -220f),
                    BaseColor = new Color(0.34f, 0.08f, 0.52f, 1f),
                    GlowColor = new Color(0.84f, 0.42f, 1f, 0.42f),
                    RimColor = new Color(1f, 0.86f, 0.30f, 0.98f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.RoyalPurple
                }
            };

            for (int i = 0; i < themes.Length; i++)
            {
                PlayerData pd = i < ordered.Count ? ordered[i] : null;
                CreateFFASuitQuadrant(parent, themes[i], pd, i, animPods, animPodEnds, animPodStarts, coinSourceRts);
            }

            // Full-Stretch Golden Lightning Cross Beams
            RectTransform horizAura = CreatePanel("HorizBeamAura", parent, new Color(1f, 0.84f, 0.24f, 0.58f));
            horizAura.anchorMin = new Vector2(0f, 0.5f);
            horizAura.anchorMax = new Vector2(1f, 0.5f);
            horizAura.offsetMin = new Vector2(-40f, -18f);
            horizAura.offsetMax = new Vector2(40f, 18f);

            RectTransform horizCore = CreatePanel("HorizBeamCore", parent, new Color(1f, 0.98f, 0.82f, 1f));
            horizCore.anchorMin = new Vector2(0f, 0.5f);
            horizCore.anchorMax = new Vector2(1f, 0.5f);
            horizCore.offsetMin = new Vector2(-40f, -4f);
            horizCore.offsetMax = new Vector2(40f, 4f);

            RectTransform vertAura = CreatePanel("VertBeamAura", parent, new Color(1f, 0.84f, 0.24f, 0.58f));
            vertAura.anchorMin = new Vector2(0.5f, 0f);
            vertAura.anchorMax = new Vector2(0.5f, 1f);
            vertAura.offsetMin = new Vector2(-18f, -40f);
            vertAura.offsetMax = new Vector2(18f, 40f);
            flashBeamAura = vertAura.GetComponent<Image>();

            RectTransform vertCore = CreatePanel("VertBeamCore", parent, new Color(0.98f, 1f, 1f, 1f));
            vertCore.anchorMin = new Vector2(0.5f, 0f);
            vertCore.anchorMax = new Vector2(0.5f, 1f);
            vertCore.offsetMin = new Vector2(-4f, -40f);
            vertCore.offsetMax = new Vector2(4f, 40f);
        }

        private static void CreateFFASuitQuadrant(
            Transform parent,
            QuadrantTheme theme,
            PlayerData p,
            int slotIdx,
            List<RectTransform> animPods,
            List<Vector2> animPodEnds,
            List<Vector2> animPodStarts,
            List<RectTransform> coinSourceRts)
        {
            RectTransform quad = CreatePanel(theme.Key, parent, theme.BaseColor);
            quad.anchorMin = theme.AnchorMin;
            quad.anchorMax = theme.AnchorMax;
            quad.offsetMin = Vector2.zero;
            quad.offsetMax = Vector2.zero;

            // Soft radial suit highlight directly behind player pod
            GameObject spotObj = new GameObject("SuitSpotlight", typeof(RectTransform), typeof(Image));
            spotObj.transform.SetParent(quad, false);
            RectTransform spotRt = spotObj.GetComponent<RectTransform>();
            spotRt.anchorMin = spotRt.anchorMax = theme.PodAnchor;
            spotRt.sizeDelta = new Vector2(440f, 440f);
            Image spotImg = spotObj.GetComponent<Image>();
            spotImg.sprite = GetGlowDiscSprite();
            spotImg.color = theme.GlowColor;
            spotImg.raycastTarget = false;

            if (p == null) return;

            GameObject podObj = new GameObject($"FFAPod_{p.Name}", typeof(RectTransform));
            podObj.transform.SetParent(quad, false);
            RectTransform podRt = podObj.GetComponent<RectTransform>();
            podRt.anchorMin = podRt.anchorMax = theme.PodAnchor;
            podRt.sizeDelta = new Vector2(236f, 224f);
            podRt.anchoredPosition = Vector2.zero;

            // Sculpted Rounded Portrait Box
            GameObject frameObj = new GameObject("AvatarFrame", typeof(RectTransform), typeof(Image));
            frameObj.transform.SetParent(podObj.transform, false);
            RectTransform fRt = frameObj.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = new Vector2(0.5f, 1f);
            fRt.pivot = new Vector2(0.5f, 1f);
            fRt.anchoredPosition = new Vector2(0f, -4f);
            fRt.sizeDelta = new Vector2(154f, 154f);

            Image fImg = frameObj.GetComponent<Image>();
            fImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(theme.CardFrameStyle);
            fImg.type = Image.Type.Sliced;
            fImg.color = Color.white;
            fImg.raycastTarget = false;
            Outline fOl = frameObj.AddComponent<Outline>();
            fOl.effectColor = theme.RimColor;
            fOl.effectDistance = new Vector2(3f, -3f);

            GameObject portObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portObj.transform.SetParent(frameObj.transform, false);
            RectTransform pRt = portObj.GetComponent<RectTransform>();
            StretchFill(pRt, 8f, 8f);
            Image pImg = portObj.GetComponent<Image>();
            Sprite avSprite = LoadAvatarForName(p.Name, slotIdx);
            if (avSprite != null)
            {
                pImg.sprite = avSprite;
                pImg.preserveAspect = false;
                pImg.color = Color.white;
            }
            else
            {
                pImg.color = theme.BaseColor * 0.65f;
            }
            pImg.raycastTarget = false;

            // Sleek Dark Gold-Trimmed Nameplate Underneath
            GameObject pillObj = new GameObject("NamePill", typeof(RectTransform), typeof(Image));
            pillObj.transform.SetParent(podObj.transform, false);
            RectTransform nRt = pillObj.GetComponent<RectTransform>();
            nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0f);
            nRt.pivot = new Vector2(0.5f, 0f);
            nRt.anchoredPosition = new Vector2(0f, 8f);
            nRt.sizeDelta = new Vector2(214f, 44f);

            Image nBg = pillObj.GetComponent<Image>();
            nBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.HeaderBar);
            nBg.type = Image.Type.Sliced;
            nBg.color = new Color(0.95f, 0.96f, 1f, 0.96f);
            nBg.raycastTarget = false;

            string displayName = string.IsNullOrEmpty(p.Name) ? $"P{slotIdx + 1}" : p.Name.ToUpperInvariant();
            TextMeshProUGUI nameTxt = CreateLabel(pillObj.transform, displayName, 20f, Color.white);
            StretchFill(nameTxt.rectTransform, 10f, 4f);
            nameTxt.fontStyle = FontStyles.Bold;

            if (p.IsHuman)
            {
                GameObject youTag = new GameObject("YouBadge", typeof(RectTransform), typeof(Image));
                youTag.transform.SetParent(pillObj.transform, false);
                RectTransform yRt = youTag.GetComponent<RectTransform>();
                yRt.anchorMin = yRt.anchorMax = new Vector2(1f, 1f);
                yRt.pivot = new Vector2(0.88f, 0.25f);
                yRt.anchoredPosition = new Vector2(4f, 4f);
                yRt.sizeDelta = new Vector2(68f, 28f);

                Image yBg = youTag.GetComponent<Image>();
                yBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                yBg.type = Image.Type.Sliced;
                yBg.color = Color.white;
                yBg.raycastTarget = false;

                TextMeshProUGUI yTxt = CreateLabel(youTag.transform, "YOU", 14f, new Color(0.16f, 0.08f, 0f, 1f));
                StretchFill(yTxt.rectTransform, 6f, 2f);
                yTxt.fontStyle = FontStyles.Bold;
            }

            animPods.Add(podRt);
            animPodEnds.Add(Vector2.zero);
            animPodStarts.Add(theme.SlideStartOffset);
            coinSourceRts?.Add(podRt);
        }

        private static List<PlayerData> OrderHumanFirst(IReadOnlyList<PlayerData> players)
        {
            List<PlayerData> ordered = new List<PlayerData>(players != null ? players.Count : 0);
            if (players == null) return ordered;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].IsHuman) ordered.Add(players[i]);
            }
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && !players[i].IsHuman) ordered.Add(players[i]);
            }
            return ordered;
        }

        private void BuildThreeWayFFAArena(
            Transform parent,
            IReadOnlyList<PlayerData> players,
            List<RectTransform> animPods,
            List<Vector2> animPodEnds,
            List<Vector2> animPodStarts,
            List<RectTransform> coinSourceRts,
            out Image flashBeamAura)
        {
            List<PlayerData> ordered = OrderHumanFirst(players);
            QuadrantTheme[] threeThemes = new QuadrantTheme[]
            {
                new QuadrantTheme
                {
                    Key = "Tri_Crimson_TL",
                    AnchorMin = new Vector2(0f, 0.5f),
                    AnchorMax = new Vector2(0.5f, 1f),
                    PodAnchor = new Vector2(0.5f, 0.40f),
                    SlideStartOffset = new Vector2(-280f, 220f),
                    BaseColor = new Color(0.82f, 0.08f, 0.25f, 1f),
                    GlowColor = new Color(1f, 0.36f, 0.52f, 0.42f),
                    RimColor = new Color(1f, 0.85f, 0.24f, 1f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.AmberGold
                },
                new QuadrantTheme
                {
                    Key = "Tri_Cobalt_TR",
                    AnchorMin = new Vector2(0.5f, 0.5f),
                    AnchorMax = new Vector2(1f, 1f),
                    PodAnchor = new Vector2(0.5f, 0.40f),
                    SlideStartOffset = new Vector2(280f, 220f),
                    BaseColor = new Color(0.07f, 0.35f, 0.82f, 1f),
                    GlowColor = new Color(0.32f, 0.70f, 1f, 0.45f),
                    RimColor = new Color(0.76f, 0.88f, 1f, 0.98f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.CobaltBlue
                },
                new QuadrantTheme
                {
                    Key = "Tri_Emerald_Bot",
                    AnchorMin = new Vector2(0f, 0f),
                    AnchorMax = new Vector2(1f, 0.5f),
                    PodAnchor = new Vector2(0.5f, 0.58f),
                    SlideStartOffset = new Vector2(0f, -260f),
                    BaseColor = new Color(0.06f, 0.58f, 0.34f, 1f),
                    GlowColor = new Color(0.28f, 0.94f, 0.60f, 0.42f),
                    RimColor = new Color(0.45f, 0.96f, 0.66f, 0.98f),
                    CardFrameStyle = FliporaPremiumSkin.CardStyle.Emerald
                }
            };

            for (int i = 0; i < threeThemes.Length; i++)
            {
                PlayerData pd = i < ordered.Count ? ordered[i] : null;
                CreateFFASuitQuadrant(parent, threeThemes[i], pd, i, animPods, animPodEnds, animPodStarts, coinSourceRts);
            }

            RectTransform horizAura = CreatePanel("HorizBeamAura", parent, new Color(0.24f, 0.88f, 1f, 0.55f));
            horizAura.anchorMin = new Vector2(0f, 0.5f);
            horizAura.anchorMax = new Vector2(1f, 0.5f);
            horizAura.offsetMin = new Vector2(-40f, -18f);
            horizAura.offsetMax = new Vector2(40f, 18f);
            flashBeamAura = horizAura.GetComponent<Image>();

            RectTransform horizCore = CreatePanel("HorizBeamCore", parent, new Color(0.98f, 1f, 1f, 1f));
            horizCore.anchorMin = new Vector2(0f, 0.5f);
            horizCore.anchorMax = new Vector2(1f, 0.5f);
            horizCore.offsetMin = new Vector2(-40f, -4f);
            horizCore.offsetMax = new Vector2(40f, 4f);

            RectTransform topVertAura = CreatePanel("TopVertBeamAura", parent, new Color(0.24f, 0.88f, 1f, 0.50f));
            topVertAura.anchorMin = new Vector2(0.5f, 0.5f);
            topVertAura.anchorMax = new Vector2(0.5f, 1f);
            topVertAura.offsetMin = new Vector2(-18f, 0f);
            topVertAura.offsetMax = new Vector2(18f, 40f);

            RectTransform topVertCore = CreatePanel("TopVertBeamCore", parent, new Color(0.98f, 1f, 1f, 1f));
            topVertCore.anchorMin = new Vector2(0.5f, 0.5f);
            topVertCore.anchorMax = new Vector2(0.5f, 1f);
            topVertCore.offsetMin = new Vector2(-4f, 0f);
            topVertCore.offsetMax = new Vector2(4f, 40f);
        }

        private void BuildMultiPlayerFFAArena(
            Transform parent,
            IReadOnlyList<PlayerData> players,
            List<RectTransform> animPods,
            List<Vector2> animPodEnds,
            List<Vector2> animPodStarts,
            List<RectTransform> coinSourceRts,
            out Image flashBeamAura)
        {
            List<PlayerData> ordered = OrderHumanFirst(players);
            int total = ordered.Count;

            // Rich Royal Sapphire Full-Bleed Backdrop + Dual Energy Glow
            GameObject bgObj = new GameObject("RoyaleBackdrop", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(parent, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            StretchFill(bgRt);
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // Subtle ambient Crimson / Cobalt / Emerald / Gold edge glow accents
            GameObject centerSpot = new GameObject("RoyaleSpotlight", typeof(RectTransform), typeof(Image));
            centerSpot.transform.SetParent(parent, false);
            RectTransform spotRt = centerSpot.GetComponent<RectTransform>();
            spotRt.anchorMin = spotRt.anchorMax = new Vector2(0.5f, 0.48f);
            spotRt.sizeDelta = new Vector2(1150f, 1150f);
            Image spotImg = centerSpot.GetComponent<Image>();
            spotImg.sprite = GetGlowDiscSprite();
            spotImg.color = new Color(0.18f, 0.54f, 1f, 0.30f);
            spotImg.raycastTarget = false;

            // Glowing Top VS Header Divider Band (anchorY = 0.808 so zero faces are obscured!)
            RectTransform topBeamAura = CreatePanel("TopVsBeamAura", parent, new Color(0.24f, 0.88f, 1f, 0.52f));
            topBeamAura.anchorMin = new Vector2(0f, 0.808f);
            topBeamAura.anchorMax = new Vector2(1f, 0.808f);
            topBeamAura.offsetMin = new Vector2(-40f, -12f);
            topBeamAura.offsetMax = new Vector2(40f, 12f);
            flashBeamAura = topBeamAura.GetComponent<Image>();

            RectTransform topBeamCore = CreatePanel("TopVsBeamCore", parent, new Color(0.96f, 0.99f, 1f, 0.98f));
            topBeamCore.anchorMin = new Vector2(0f, 0.808f);
            topBeamCore.anchorMax = new Vector2(1f, 0.808f);
            topBeamCore.offsetMin = new Vector2(-40f, -3f);
            topBeamCore.offsetMax = new Vector2(40f, 3f);

            // Dynamic Responsive Grid Region (y = 0.165 .. 0.745, supports 5..20 fit-screen + ScrollRect if >20)
            bool useScroll = total > 20;
            Transform gridContentParent;

            GameObject arenaRegion = new GameObject("DynamicArenaGridRegion", typeof(RectTransform));
            arenaRegion.transform.SetParent(parent, false);
            RectTransform regRt = arenaRegion.GetComponent<RectTransform>();
            regRt.anchorMin = new Vector2(0.025f, 0.165f);
            regRt.anchorMax = new Vector2(0.975f, 0.748f);
            regRt.offsetMin = Vector2.zero;
            regRt.offsetMax = Vector2.zero;

            if (useScroll)
            {
                arenaRegion.AddComponent<RectMask2D>();
                ScrollRect sr = arenaRegion.AddComponent<ScrollRect>();
                sr.horizontal = false;
                sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Elastic;

                GameObject scContent = new GameObject("ScrollContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                scContent.transform.SetParent(arenaRegion.transform, false);
                RectTransform scRt = scContent.GetComponent<RectTransform>();
                scRt.anchorMin = new Vector2(0f, 1f);
                scRt.anchorMax = new Vector2(1f, 1f);
                scRt.pivot = new Vector2(0.5f, 1f);
                scRt.anchoredPosition = Vector2.zero;
                scRt.sizeDelta = new Vector2(0f, 0f);
                scContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                sr.content = scRt;
                gridContentParent = scContent.transform;
            }
            else
            {
                VerticalLayoutGroup vlgRoot = arenaRegion.AddComponent<VerticalLayoutGroup>();
                vlgRoot.childAlignment = TextAnchor.MiddleCenter;
                vlgRoot.childControlWidth = true;
                vlgRoot.childControlHeight = false;
                vlgRoot.childForceExpandWidth = true;
                vlgRoot.childForceExpandHeight = false;
                gridContentParent = arenaRegion.transform;
            }

            int cols = total <= 6 ? 3 : (total <= 12 ? 4 : 5);
            int rows = Mathf.CeilToInt(total / (float)cols);
            int fitRows = Mathf.Min(rows, 4);

            float spacingX = cols >= 5 ? 16f : 22f;
            float spacingY = fitRows >= 4 ? 14f : 18f;
            const float availW = 1660f;
            const float availH = 630f;

            float cardW = Mathf.Floor((availW - spacingX * (cols - 1)) / cols);
            float cardH = Mathf.Min(cardW * 0.92f, Mathf.Floor((availH - spacingY * (fitRows - 1)) / fitRows));
            cardH = Mathf.Max(cardH, 134f);

            VerticalLayoutGroup stackVlg = gridContentParent.GetComponent<VerticalLayoutGroup>();
            if (stackVlg != null)
            {
                stackVlg.spacing = spacingY;
                stackVlg.padding = new RectOffset(0, 0, useScroll ? 12 : 4, useScroll ? 18 : 4);
                stackVlg.childAlignment = useScroll ? TextAnchor.UpperCenter : TextAnchor.MiddleCenter;
                stackVlg.childControlWidth = true;
                stackVlg.childControlHeight = false;
                stackVlg.childForceExpandWidth = true;
                stackVlg.childForceExpandHeight = false;
            }

            FliporaPremiumSkin.CardStyle[] suitCycle =
            {
                FliporaPremiumSkin.CardStyle.Crimson,
                FliporaPremiumSkin.CardStyle.CobaltBlue,
                FliporaPremiumSkin.CardStyle.Emerald,
                FliporaPremiumSkin.CardStyle.AmberGold
            };
            Color[] rimCycle =
            {
                new Color(1f, 0.85f, 0.24f, 1f),
                new Color(0.68f, 0.88f, 1f, 0.98f),
                new Color(0.45f, 0.96f, 0.66f, 0.98f),
                new Color(1f, 0.86f, 0.30f, 0.98f)
            };

            float avatarSz = Mathf.Clamp(Mathf.Min(cardW * 0.60f, cardH - 76f), 78f, 184f);
            float pillH = cardH < 215f ? 34f : 40f;
            float nameFontSize = cols >= 4 ? 16f : (cols == 3 ? 18f : 22f);

            int cursor = 0;
            for (int r = 0; r < rows; r++)
            {
                int rowCount = Mathf.Min(cols, total - cursor);
                GameObject rowObj = new GameObject($"ArenaRow_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                rowObj.transform.SetParent(gridContentParent, false);
                rowObj.GetComponent<RectTransform>().sizeDelta = new Vector2(availW, cardH);

                HorizontalLayoutGroup rHlg = rowObj.GetComponent<HorizontalLayoutGroup>();
                rHlg.spacing = spacingX;
                rHlg.childAlignment = TextAnchor.MiddleCenter;
                rHlg.childControlWidth = false;
                rHlg.childControlHeight = false;

                for (int c = 0; c < rowCount; c++)
                {
                    PlayerData p = ordered[cursor];
                    int suitIdx = p.IsHuman ? 0 : (cursor % suitCycle.Length);
                    var cardStyle = suitCycle[suitIdx];
                    Color rimCol = p.IsHuman ? new Color(1f, 0.86f, 0.24f, 1f) : rimCycle[suitIdx];

                    GameObject cardObj = new GameObject($"ArenaCard_{cursor}_{p.Name}", typeof(RectTransform), typeof(Image));
                    cardObj.transform.SetParent(rowObj.transform, false);
                    RectTransform cRt = cardObj.GetComponent<RectTransform>();
                    cRt.sizeDelta = new Vector2(cardW, cardH);

                    Image cBg = cardObj.GetComponent<Image>();
                    cBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(cardStyle);
                    cBg.type = Image.Type.Sliced;
                    cBg.color = Color.white;
                    cBg.raycastTarget = false;

                    // Inner Portrait Frame
                    GameObject fObj = new GameObject("AvatarFrame", typeof(RectTransform), typeof(Image));
                    fObj.transform.SetParent(cardObj.transform, false);
                    RectTransform fRt = fObj.GetComponent<RectTransform>();
                    fRt.anchorMin = fRt.anchorMax = new Vector2(0.5f, 1f);
                    fRt.pivot = new Vector2(0.5f, 1f);
                    fRt.anchoredPosition = new Vector2(0f, -14f);
                    fRt.sizeDelta = new Vector2(avatarSz, avatarSz);

                    Image fImg = fObj.GetComponent<Image>();
                    fImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(p.IsHuman ? FliporaPremiumSkin.CardStyle.AmberGold : FliporaPremiumSkin.CardStyle.NavyGold);
                    fImg.type = Image.Type.Sliced;
                    fImg.color = Color.white;
                    fImg.raycastTarget = false;
                    Outline fOl = fObj.AddComponent<Outline>();
                    fOl.effectColor = rimCol;
                    fOl.effectDistance = new Vector2(2.5f, -2.5f);

                    GameObject portObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                    portObj.transform.SetParent(fObj.transform, false);
                    StretchFill(portObj.GetComponent<RectTransform>(), 6f, 6f);
                    Image pImg = portObj.GetComponent<Image>();
                    Sprite avSprite = LoadAvatarForName(p.Name, cursor);
                    if (avSprite != null)
                    {
                        pImg.sprite = avSprite;
                        pImg.preserveAspect = false;
                        pImg.color = Color.white;
                    }
                    else
                    {
                        pImg.color = rimCol * 0.45f;
                    }
                    pImg.raycastTarget = false;

                    // Dark Nameplate Pill at Bottom of Card
                    GameObject pillObj = new GameObject("NamePill", typeof(RectTransform), typeof(Image));
                    pillObj.transform.SetParent(cardObj.transform, false);
                    RectTransform nRt = pillObj.GetComponent<RectTransform>();
                    nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0f);
                    nRt.pivot = new Vector2(0.5f, 0f);
                    nRt.anchoredPosition = new Vector2(0f, 12f);
                    nRt.sizeDelta = new Vector2(cardW - 22f, pillH);

                    Image nBg = pillObj.GetComponent<Image>();
                    nBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.HeaderBar);
                    nBg.type = Image.Type.Sliced;
                    nBg.color = new Color(0.95f, 0.96f, 1f, 0.96f);
                    nBg.raycastTarget = false;

                    string displayName = string.IsNullOrEmpty(p.Name) ? $"P{cursor + 1}" : p.Name.ToUpperInvariant();
                    TextMeshProUGUI nameTxt = CreateLabel(pillObj.transform, displayName, nameFontSize, Color.white);
                    StretchFill(nameTxt.rectTransform, 8f, 3f);
                    nameTxt.fontStyle = FontStyles.Bold;

                    if (p.IsHuman)
                    {
                        GameObject youTag = new GameObject("YouBadge", typeof(RectTransform), typeof(Image));
                        youTag.transform.SetParent(cardObj.transform, false);
                        RectTransform yRt = youTag.GetComponent<RectTransform>();
                        yRt.anchorMin = yRt.anchorMax = new Vector2(1f, 1f);
                        yRt.pivot = new Vector2(1f, 1f);
                        yRt.anchoredPosition = new Vector2(-8f, -8f);
                        yRt.sizeDelta = new Vector2(58f, 24f);

                        Image yBg = youTag.GetComponent<Image>();
                        yBg.sprite = FliporaPremiumSkin.GetGlossyButtonSprite(FliporaPremiumSkin.BtnStyle.Gold);
                        yBg.type = Image.Type.Sliced;
                        yBg.color = Color.white;
                        yBg.raycastTarget = false;

                        TextMeshProUGUI yTxt = CreateLabel(youTag.transform, "YOU", 13f, new Color(0.16f, 0.08f, 0f, 1f));
                        StretchFill(yTxt.rectTransform, 4f, 1f);
                        yTxt.fontStyle = FontStyles.Bold;
                    }

                    animPods.Add(cRt);
                    animPodEnds.Add(Vector2.zero);
                    animPodStarts.Add(Vector2.zero);
                    coinSourceRts?.Add(cRt);
                    cursor++;
                }
            }
        }

        private void BuildTwoWayDiagonalArena(
            Transform parent,
            IReadOnlyList<PlayerData> players,
            List<RectTransform> animPods,
            List<Vector2> animPodEnds,
            List<Vector2> animPodStarts,
            List<RectTransform> coinSourceRts,
            out RectTransform crimsonRt,
            out Image flashBeamAura)
        {
            // Base Layer: Solid Opaque Electric Cobalt-Royal Blue
            RectTransform cobaltBg = CreatePanel("CobaltBg", parent, new Color(0.05f, 0.30f, 0.78f, 1.0f));
            StretchFill(cobaltBg);

            // Diagonal Left-Top Crimson Curtain rotated -30 deg around right edge at screen center
            GameObject crimsonObj = new GameObject("DiagonalCrimsonHalf", typeof(RectTransform), typeof(Image));
            crimsonObj.transform.SetParent(parent, false);
            crimsonRt = crimsonObj.GetComponent<RectTransform>();
            crimsonRt.anchorMin = crimsonRt.anchorMax = new Vector2(0.5f, 0.5f);
            crimsonRt.pivot = new Vector2(1f, 0.5f);
            crimsonRt.sizeDelta = new Vector2(2600f, 3400f);
            crimsonRt.localRotation = Quaternion.Euler(0f, 0f, -30f);
            Image crimsonImg = crimsonObj.GetComponent<Image>();
            crimsonImg.color = new Color(0.82f, 0.08f, 0.28f, 1.0f);
            crimsonImg.raycastTarget = false;

            // Horizontal Energy Glow Beam + Crisp White Line
            RectTransform horizAura = CreatePanel("HorizBeamAura", parent, new Color(0.24f, 0.86f, 1f, 0.45f));
            horizAura.anchorMin = horizAura.anchorMax = new Vector2(0.5f, 0.5f);
            horizAura.sizeDelta = new Vector2(1600f, 32f);

            RectTransform horizCore = CreatePanel("HorizBeamCore", parent, new Color(0.96f, 0.99f, 1f, 0.98f));
            horizCore.anchorMin = horizCore.anchorMax = new Vector2(0.5f, 0.5f);
            horizCore.sizeDelta = new Vector2(1600f, 8f);

            // Diagonal Laser Seam aligned cleanly with the -30 deg split edge
            RectTransform diagAura = CreatePanel("DiagBeamAura", parent, new Color(0.24f, 0.86f, 1f, 0.55f));
            diagAura.anchorMin = diagAura.anchorMax = new Vector2(0.5f, 0.5f);
            diagAura.sizeDelta = new Vector2(40f, 2400f);
            diagAura.localRotation = Quaternion.Euler(0f, 0f, -30f);
            flashBeamAura = diagAura.GetComponent<Image>();

            RectTransform diagCore = CreatePanel("DiagBeamCore", parent, new Color(0.98f, 1f, 1f, 1f));
            diagCore.anchorMin = diagCore.anchorMax = new Vector2(0.5f, 0.5f);
            diagCore.sizeDelta = new Vector2(10f, 2400f);
            diagCore.localRotation = Quaternion.Euler(0f, 0f, -30f);

            // Split participants: Local Player/Team (Crimson Upper-Left) vs Opponents (Cobalt Lower-Right)
            List<PlayerData> localTeam = new List<PlayerData>();
            List<PlayerData> rivalTeam = new List<PlayerData>();
            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    var p = players[i];
                    if (p == null) continue;
                    if (GameModeContext.IsTeamHumanAlly(p))
                        localTeam.Add(p);
                    else
                        rivalTeam.Add(p);
                }
            }

            bool isLargeTeams = localTeam.Count > 3 || rivalTeam.Count > 3;
            Vector2 allyCenter = isLargeTeams ? new Vector2(0.28f, 0.56f) : new Vector2(0.27f, 0.58f);
            Vector2 rivalCenter = isLargeTeams ? new Vector2(0.72f, 0.44f) : new Vector2(0.73f, 0.42f);

            if (GameModeContext.ActiveMode == MatchModeType.Team2v2)
            {
                CreateBannerPill(parent, "AllyTeamTag", $"YOUR TEAM ({localTeam.Count}P)", new Vector2(allyCenter.x, 0.80f), new Vector2(220f, 34f),
                    new Color(0.35f, 0.04f, 0.14f, 0.92f), new Color(1f, 0.88f, 0.42f, 1f), 15);
                CreateBannerPill(parent, "RivalTeamTag", $"RIVAL TEAM ({rivalTeam.Count}P)", new Vector2(rivalCenter.x, 0.415f), new Vector2(220f, 34f),
                    new Color(0.04f, 0.14f, 0.38f, 0.92f), new Color(0.76f, 0.92f, 1f, 1f), 15);
            }

            RectTransform allyRow = PopulateTeamRow(parent, "AllyTeamRow", localTeam, allyCenter, coinSourceRts);
            RectTransform rivalRow = PopulateTeamRow(parent, "RivalTeamRow", rivalTeam, rivalCenter, coinSourceRts);

            Vector2 allyEnd = allyRow.anchoredPosition;
            Vector2 rivalEnd = rivalRow.anchoredPosition;
            animPods.Add(allyRow);
            animPodEnds.Add(allyEnd);
            animPodStarts.Add(allyEnd + new Vector2(-380f, 0f));

            animPods.Add(rivalRow);
            animPodEnds.Add(rivalEnd);
            animPodStarts.Add(rivalEnd + new Vector2(380f, 0f));
        }

        private RectTransform PopulateTeamRow(Transform parent, string name, List<PlayerData> members, Vector2 anchorCenter, List<RectTransform> coinSourceRts)
        {
            GameObject rowObj = new GameObject(name, typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rt = rowObj.GetComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;

            int count = members != null ? members.Count : 0;
            bool multiRow = count > 3;
            int cols = multiRow ? Mathf.Min(4, Mathf.CeilToInt(count / 2f)) : Mathf.Max(1, count);
            float cardSize = count > 6 ? 78f : (count > 3 ? 90f : (count > 2 ? 104f : (count == 2 ? 136f : 172f)));
            float slotW = cardSize + 24f;
            float slotH = cardSize + 52f;

            if (multiRow)
            {
                int rowCount = Mathf.CeilToInt(count / (float)cols);
                rt.sizeDelta = new Vector2(cols * (slotW + 10f), rowCount * (slotH + 10f));
                GridLayoutGroup glg = rowObj.AddComponent<GridLayoutGroup>();
                glg.cellSize = new Vector2(slotW, slotH);
                glg.spacing = new Vector2(10f, 10f);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = cols;
                glg.childAlignment = TextAnchor.MiddleCenter;
            }
            else
            {
                rt.sizeDelta = new Vector2(600f, slotH + 10f);
                HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = count > 2 ? 12f : 22f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
            }

            Sprite roundedFrame = Resources.Load<Sprite>("UI/Sprite_Rounded_16");
            Sprite pillBgSprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.HeaderBar);

            for (int i = 0; i < count; i++)
            {
                var p = members[i];
                GameObject slotObj = new GameObject($"VSSlot_{p.Name}", typeof(RectTransform));
                slotObj.transform.SetParent(rowObj.transform, false);
                RectTransform slotRt = slotObj.GetComponent<RectTransform>();
                slotRt.sizeDelta = new Vector2(slotW, slotH);
                coinSourceRts?.Add(slotRt);

                // Glossy Metallic Bevel Portrait Box
                GameObject frameObj = new GameObject("AvatarFrame", typeof(RectTransform), typeof(Image));
                frameObj.transform.SetParent(slotObj.transform, false);
                RectTransform fRt = frameObj.GetComponent<RectTransform>();
                fRt.anchorMin = fRt.anchorMax = new Vector2(0.5f, 1f);
                fRt.pivot = new Vector2(0.5f, 1f);
                fRt.anchoredPosition = Vector2.zero;
                fRt.sizeDelta = new Vector2(cardSize, cardSize);

                Image fImg = frameObj.GetComponent<Image>();
                if (roundedFrame != null) { fImg.sprite = roundedFrame; fImg.type = Image.Type.Sliced; }
                bool isFriendly = GameModeContext.IsTeamHumanAlly(p);
                fImg.color = isFriendly ? new Color(0.09f, 0.07f, 0.18f, 0.96f) : new Color(0.05f, 0.13f, 0.28f, 0.96f);
                fImg.raycastTarget = false;
                Outline fOl = frameObj.AddComponent<Outline>();
                fOl.effectColor = p.IsHuman
                    ? new Color(1f, 0.84f, 0.22f, 1f)
                    : (isFriendly ? new Color(0.22f, 0.92f, 0.72f, 1f) : new Color(0.78f, 0.88f, 1f, 0.95f));
                fOl.effectDistance = new Vector2(3f, -3f);

                // Inner Avatar Portrait
                GameObject portObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                portObj.transform.SetParent(frameObj.transform, false);
                RectTransform pRt = portObj.GetComponent<RectTransform>();
                StretchFill(pRt, 5f, 5f);
                Image pImg = portObj.GetComponent<Image>();
                Sprite avSprite = LoadAvatarForName(p.Name, i);
                if (avSprite != null)
                {
                    pImg.sprite = avSprite;
                    pImg.preserveAspect = false;
                    pImg.color = Color.white;
                }
                else
                {
                    pImg.color = isFriendly ? new Color(0.45f, 0.08f, 0.24f, 1f) : new Color(0.06f, 0.24f, 0.52f, 1f);
                }
                pImg.raycastTarget = false;

                // Dark Translucent Pill Nameplate Underneath
                GameObject pillObj = new GameObject("NamePill", typeof(RectTransform), typeof(Image));
                pillObj.transform.SetParent(slotObj.transform, false);
                RectTransform nRt = pillObj.GetComponent<RectTransform>();
                nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0f);
                nRt.pivot = new Vector2(0.5f, 0f);
                nRt.anchoredPosition = new Vector2(0f, 2f);
                nRt.sizeDelta = new Vector2(cardSize + 20f, count == 1 ? 42f : 36f);

                Image nBg = pillObj.GetComponent<Image>();
                nBg.sprite = pillBgSprite;
                nBg.type = Image.Type.Sliced;
                nBg.color = new Color(0.95f, 0.96f, 1f, 0.96f);
                nBg.raycastTarget = false;

                string display = p.IsHuman ? $"{p.Name}" : (isFriendly ? $"{p.Name} (Ally)" : p.Name);
                TextMeshProUGUI nameTxt = CreateLabel(pillObj.transform, display, count == 1 ? 21 : (members.Count > 2 ? 16 : 18), Color.white);
                StretchFill(nameTxt.rectTransform, 6f, 2f);
                nameTxt.fontStyle = FontStyles.Bold;
            }
            return rt;
        }

        private static string FormatPotValueRichText(int coins)
        {
            string numStr = coins > 0 ? $"+{GameModeContext.FormatIndianCoins(coins)}" : "+0";
            return $"{numStr} <size=84%>COINS</size>";
        }

        private RectTransform CreateCenterPotBadge(
            Transform parent,
            Vector2 anchorCenter,
            Vector2 size,
            out TextMeshProUGUI amountText,
            out Image glowImg,
            out RectTransform potSunburstRt,
            out RectTransform potCoinImpactRt,
            out Image glintOverlayImg)
        {
            // Floating sculpted centerpiece container (zero boxy outer rectangle!)
            GameObject potObj = new GameObject("VS_CenterPotBadge", typeof(RectTransform));
            potObj.transform.SetParent(parent, false);
            RectTransform potRt = potObj.GetComponent<RectTransform>();
            potRt.anchorMin = potRt.anchorMax = anchorCenter;
            potRt.pivot = new Vector2(0.5f, 0.5f);
            potRt.sizeDelta = size;

            // 1. Warm radial golden spotlight behind bowl & ribbon
            GameObject glowObj = new GameObject("Pot_Glow", typeof(RectTransform), typeof(Image));
            glowObj.transform.SetParent(potObj.transform, false);
            RectTransform glowRt = glowObj.GetComponent<RectTransform>();
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.56f);
            glowRt.sizeDelta = new Vector2(size.x * 1.45f, size.y * 1.65f);
            glowImg = glowObj.GetComponent<Image>();
            glowImg.sprite = GetGlowDiscSprite();
            glowImg.color = new Color(1f, 0.78f, 0.22f, 0.54f);
            glowImg.raycastTarget = false;

            // 2. Rotating radial golden sunburst rays beaming behind the coin bowl
            GameObject raysObj = new GameObject("Pot_SunburstRays", typeof(RectTransform), typeof(Image));
            raysObj.transform.SetParent(potObj.transform, false);
            potSunburstRt = raysObj.GetComponent<RectTransform>();
            potSunburstRt.anchorMin = potSunburstRt.anchorMax = new Vector2(0.5f, 0.66f);
            potSunburstRt.pivot = new Vector2(0.5f, 0.5f);
            float raySz = size.y * 1.38f;
            potSunburstRt.sizeDelta = new Vector2(raySz, raySz);
            Image raysImg = raysObj.GetComponent<Image>();
            raysImg.sprite = GetSunburstSprite();
            raysImg.color = new Color(1f, 0.88f, 0.36f, 0.50f);
            raysImg.raycastTarget = false;

            // 3. Overflowing 3D Royal Sapphire & Gold Coin Treasure Bowl behind top of ribbon
            Sprite coinPotArt = FliporaPremiumSkin.LoadSpriteSafe("UI/Arena/Icon_PrizePot_Coins")
                ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Store/Store_Coins_Pile")
                ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Icons/Icon_Coin_Stack")
                ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");

            GameObject bowlObj = new GameObject("Pot_TreasureBowl", typeof(RectTransform), typeof(Image));
            bowlObj.transform.SetParent(potObj.transform, false);
            potCoinImpactRt = bowlObj.GetComponent<RectTransform>();
            potCoinImpactRt.anchorMin = potCoinImpactRt.anchorMax = new Vector2(0.5f, 0.67f);
            potCoinImpactRt.pivot = new Vector2(0.5f, 0.5f);
            float bowlSz = size.y * 0.84f;
            potCoinImpactRt.sizeDelta = new Vector2(bowlSz, bowlSz);
            Image bowlImg = bowlObj.GetComponent<Image>();
            bowlImg.sprite = coinPotArt != null ? coinPotArt : GetGlowDiscSprite();
            bowlImg.preserveAspect = true;
            bowlImg.color = coinPotArt != null ? Color.white : new Color(1f, 0.82f, 0.16f, 1f);
            bowlImg.raycastTarget = false;

            // 4. Twinkling celebratory sparkles over top of the overflowing coin heap
            GameObject glintObj = new GameObject("Pot_BowlSparkles", typeof(RectTransform), typeof(Image));
            glintObj.transform.SetParent(potObj.transform, false);
            RectTransform glRt = glintObj.GetComponent<RectTransform>();
            glRt.anchorMin = glRt.anchorMax = new Vector2(0.5f, 0.77f);
            glRt.sizeDelta = new Vector2(bowlSz * 1.25f, bowlSz * 0.65f);
            glintOverlayImg = glintObj.GetComponent<Image>();
            Sprite stageGlint = FliporaPremiumSkin.GetVictoryStageGlintSprite();
            glintOverlayImg.sprite = stageGlint != null ? stageGlint : GetGlowDiscSprite();
            glintOverlayImg.preserveAspect = false;
            glintOverlayImg.color = new Color(1f, 0.94f, 0.52f, 0.34f);
            glintOverlayImg.raycastTarget = false;

            // 5. Foreground Sweeping 3D Swallowtail Gold & Royal-Sapphire Ribbon Scroll
            Sprite ribbonArt = FliporaPremiumSkin.LoadSpriteSafe("UI/Arena/Banner_PrizePot_Ribbon");
            GameObject ribbonObj = new GameObject("Pot_RibbonFront", typeof(RectTransform), typeof(Image));
            ribbonObj.transform.SetParent(potObj.transform, false);
            RectTransform ribRt = ribbonObj.GetComponent<RectTransform>();
            ribRt.anchorMin = ribRt.anchorMax = new Vector2(0.5f, 0.34f);
            ribRt.pivot = new Vector2(0.5f, 0.5f);
            float ribW = size.x;
            float ribH = ribW * (321f / 768f);
            ribRt.sizeDelta = new Vector2(ribW, ribH);

            Image ribImg = ribbonObj.GetComponent<Image>();
            ribImg.raycastTarget = false;
            if (ribbonArt != null)
            {
                ribImg.sprite = ribbonArt;
                ribImg.preserveAspect = true;
                ribImg.color = Color.white;
            }
            else
            {
                ribImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.ActiveGold);
                ribImg.type = Image.Type.Sliced;
                ribImg.color = Color.white;
            }

            // 6. Top Integrated Gold Crest Caption ("MATCH PRIZE") aligned inside upper gold lip
            float hdrFont = size.x >= 430f ? 17f : 14f;
            TextMeshProUGUI subLbl = CreateLabel(ribbonObj.transform, "MATCH PRIZE", hdrFont, new Color(0.24f, 0.09f, 0.01f, 1f));
            RectTransform subRt = subLbl.rectTransform;
            subRt.anchorMin = new Vector2(0.34f, 0.77f);
            subRt.anchorMax = new Vector2(0.66f, 0.95f);
            subRt.offsetMin = new Vector2(6f, 1f);
            subRt.offsetMax = new Vector2(-6f, -1f);
            subLbl.fontSizeMin = 11f;
            subLbl.fontSizeMax = hdrFont;
            subLbl.alignment = TextAlignmentOptions.Center;
            subLbl.fontStyle = FontStyles.Bold;
            subLbl.outlineWidth = 0.08f;
            subLbl.outlineColor = new Color32(255, 240, 175, 170);

            // 7. Chunky Warm Cream-to-Gold Gradient Coin Prize Readout centered in front sapphire ribbon face
            float numFont = size.x >= 440f ? 34f : (size.x >= 400f ? 30f : 26f);
            amountText = CreateLabel(ribbonObj.transform, FormatPotValueRichText(0), numFont, Color.white);
            RectTransform amtRt = amountText.rectTransform;
            amtRt.anchorMin = new Vector2(0.18f, 0.28f);
            amtRt.anchorMax = new Vector2(0.82f, 0.72f);
            amtRt.offsetMin = new Vector2(10f, 2f);
            amtRt.offsetMax = new Vector2(-10f, -2f);
            amountText.fontSizeMin = 15f;
            amountText.fontSizeMax = numFont;
            amountText.alignment = TextAlignmentOptions.Center;
            amountText.fontStyle = FontStyles.Bold;
            amountText.enableVertexGradient = true;
            amountText.colorGradient = new VertexGradient(
                new Color(1f, 0.99f, 0.93f, 1f),
                new Color(1f, 0.99f, 0.93f, 1f),
                new Color(1f, 0.85f, 0.38f, 1f),
                new Color(1f, 0.85f, 0.38f, 1f));
            amountText.outlineWidth = 0.28f;
            amountText.outlineColor = new Color32(6, 14, 42, 255);

            return potRt;
        }

        private IEnumerator AnimateCoinsToCenterPotRoutine(
            RectTransform coinLayerRt,
            RectTransform centerPotRt,
            RectTransform potSunburstRt,
            RectTransform potCoinImpactRt,
            TextMeshProUGUI potAmountTxt,
            Image potGlowImg,
            Image potGlintImg,
            List<RectTransform> sourceRts,
            int targetWinPrize)
        {
            if (coinLayerRt == null || centerPotRt == null) yield break;
            Canvas.ForceUpdateCanvases();

            // 1. Pop CenterPotBadge into center cleanly
            float popT = 0f;
            const float popDur = 0.22f;
            while (popT < popDur)
            {
                if (centerPotRt == null) yield break;
                popT += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(popT / popDur);
                centerPotRt.localScale = Vector3.one * EaseOutBack(u);
                if (potSunburstRt != null) potSunburstRt.localRotation = Quaternion.Euler(0f, 0f, popT * 12f);
                yield return null;
            }
            if (centerPotRt != null) centerPotRt.localScale = Vector3.one;

            // Play gold coin cascade chime cleanly as money starts flying
            AudioClip coinClip = EnsureClipLoaded(ref _sfxCoinCascade, "Audio/SFX_Coin_Cascade");
            if (coinClip != null) AudioManager.Instance?.PlayUI(coinClip);

            RectTransform targetRt = potCoinImpactRt != null ? potCoinImpactRt : centerPotRt;
            Vector2 targetLocal = coinLayerRt.InverseTransformPoint(targetRt.TransformPoint(targetRt.rect.center + Vector2.up * (targetRt.rect.height * 0.08f)));
            Sprite coinSprite = Resources.Load<Sprite>("UI/Sprite_Coin");
            Sprite glintSprite = FliporaPremiumSkin.GetVictoryStageGlintSprite();

            // 2. Collect world->local launch origins for every player portrait pod
            var startPoints = new List<Vector2>();
            if (sourceRts != null)
            {
                for (int i = 0; i < sourceRts.Count; i++)
                {
                    if (sourceRts[i] == null) continue;
                    Vector3 wp = sourceRts[i].TransformPoint(sourceRts[i].rect.center);
                    startPoints.Add(coinLayerRt.InverseTransformPoint(wp));
                }
            }
            if (startPoints.Count == 0)
            {
                startPoints.Add(new Vector2(-460f, 60f));
                startPoints.Add(new Vector2(460f, -60f));
            }

            int coinsPerSeat = startPoints.Count <= 4 ? 10 : (startPoints.Count <= 10 ? 5 : 3);
            int totalCoins = startPoints.Count * coinsPerSeat;

            var coinRts = new List<RectTransform>(totalCoins);
            var coinImgs = new List<Image>(totalCoins);
            var p0List = new List<Vector2>(totalCoins);
            var ctrlList = new List<Vector2>(totalCoins);
            var delayList = new List<float>(totalCoins);
            var spinSpeedList = new List<float>(totalCoins);
            var landedFlags = new bool[totalCoins];

            const float flightDur = 0.62f;
            const float maxStagger = 0.48f;

            for (int s = 0; s < startPoints.Count; s++)
            {
                Vector2 src = startPoints[s];
                for (int k = 0; k < coinsPerSeat; k++)
                {
                    GameObject cObj = new GameObject($"FlyCoin_{s}_{k}", typeof(RectTransform), typeof(Image));
                    cObj.transform.SetParent(coinLayerRt, false);
                    RectTransform cRt = cObj.GetComponent<RectTransform>();
                    cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
                    cRt.pivot = new Vector2(0.5f, 0.5f);
                    float cSz = UnityEngine.Random.Range(34f, 44f);
                    cRt.sizeDelta = new Vector2(cSz, cSz);
                    Vector2 scatterStart = src + new Vector2(UnityEngine.Random.Range(-34f, 34f), UnityEngine.Random.Range(-28f, 28f));
                    cRt.anchoredPosition = scatterStart;
                    cRt.localScale = Vector3.zero;

                    Image cImg = cObj.GetComponent<Image>();
                    cImg.sprite = coinSprite != null ? coinSprite : GetGlowDiscSprite();
                    cImg.preserveAspect = true;
                    cImg.color = coinSprite != null ? Color.white : new Color(1f, 0.84f, 0.18f, 1f);
                    cImg.raycastTarget = false;

                    // Subtle glint highlight child for extra sparkle during flight
                    if (glintSprite != null)
                    {
                        GameObject gObj = new GameObject("Glint", typeof(RectTransform), typeof(Image));
                        gObj.transform.SetParent(cObj.transform, false);
                        RectTransform gRt = gObj.GetComponent<RectTransform>();
                        gRt.anchorMin = gRt.anchorMax = new Vector2(0.75f, 0.78f);
                        gRt.sizeDelta = new Vector2(18f, 18f);
                        Image gImg = gObj.GetComponent<Image>();
                        gImg.sprite = glintSprite;
                        gImg.color = new Color(1f, 0.96f, 0.72f, 0.90f);
                        gImg.raycastTarget = false;
                    }

                    Vector2 mid = (scatterStart + targetLocal) * 0.5f;
                    Vector2 toCenter = targetLocal - scatterStart;
                    Vector2 perp = toCenter.sqrMagnitude > 1f
                        ? new Vector2(-toCenter.y, toCenter.x).normalized
                        : Vector2.up;
                    float arcLift = UnityEngine.Random.Range(95f, 210f);
                    float sideSway = UnityEngine.Random.Range(-110f, 110f);
                    Vector2 ctrl = mid + Vector2.up * arcLift + perp * sideSway;

                    float waveFrac = (k / (float)Mathf.Max(1, coinsPerSeat - 1)) * maxStagger;
                    float seatJitter = (s % 2 == 0 ? 0f : 0.04f) + UnityEngine.Random.Range(0f, 0.06f);

                    coinRts.Add(cRt);
                    coinImgs.Add(cImg);
                    p0List.Add(scatterStart);
                    ctrlList.Add(ctrl);
                    delayList.Add(waveFrac + seatJitter);
                    spinSpeedList.Add(UnityEngine.Random.Range(9f, 15f));
                }
            }

            // 3. Animate Quadratic Bezier trajectories + rolling pot value + arrival burst rings
            float totalDur = maxStagger + flightDur + 0.14f;
            float elapsed = 0f;
            int landedCount = 0;
            float potPunchTimer = 0f;

            while (elapsed < totalDur)
            {
                if (coinLayerRt == null || centerPotRt == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                int newlyLanded = 0;

                for (int i = 0; i < coinRts.Count; i++)
                {
                    if (landedFlags[i] || coinRts[i] == null) continue;
                    float localT = (elapsed - delayList[i]) / flightDur;
                    if (localT < 0f)
                    {
                        coinRts[i].localScale = Vector3.zero;
                        continue;
                    }

                    if (localT >= 1f)
                    {
                        landedFlags[i] = true;
                        landedCount++;
                        newlyLanded++;
                        Destroy(coinRts[i].gameObject);
                        continue;
                    }

                    // Smooth accelerating ease into the pot + 3D Y-axis coin-flip shimmer
                    float ease = localT < 0.25f
                        ? Mathf.Lerp(0f, 0.22f, localT / 0.25f)
                        : Mathf.Lerp(0.22f, 1f, Mathf.Pow((localT - 0.22f) / 0.78f, 1.35f));
                    float inv = 1f - ease;
                    Vector2 pos = (inv * inv * p0List[i]) + (2f * inv * ease * ctrlList[i]) + (ease * ease * targetLocal);
                    coinRts[i].anchoredPosition = pos;

                    float scalePop = localT < 0.14f
                        ? Mathf.Lerp(0.2f, 1.15f, localT / 0.14f)
                        : (localT > 0.85f ? Mathf.Lerp(1.0f, 0.45f, (localT - 0.85f) / 0.15f) : 1.0f);
                    float flipX = Mathf.Cos(elapsed * spinSpeedList[i] + i) * 0.72f + 0.28f;
                    coinRts[i].localScale = new Vector3(scalePop * (flipX >= 0f ? Mathf.Max(0.28f, flipX) : Mathf.Min(-0.28f, flipX)), scalePop, 1f);
                    coinRts[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 6f + i) * 24f);
                }

                if (newlyLanded > 0)
                {
                    potPunchTimer = 0.16f;
                    if (landedCount == 1 || landedCount == coinRts.Count || (landedCount % Mathf.Max(4, totalCoins / 4) == 0))
                    {
                        StartCoroutine(SpawnPotImpactRingRoutine(coinLayerRt, targetLocal));
                    }
                }

                float frac = totalCoins > 0 ? Mathf.Clamp01(landedCount / (float)totalCoins) : 1f;
                int shownPot = Mathf.RoundToInt(targetWinPrize * frac);
                if (potAmountTxt != null)
                {
                    potAmountTxt.text = FormatPotValueRichText(shownPot);
                }

                if (potPunchTimer > 0f)
                {
                    potPunchTimer -= Time.unscaledDeltaTime;
                    float pu = Mathf.Clamp01(potPunchTimer / 0.16f);
                    float ps = 1f + 0.11f * Mathf.Sin(pu * Mathf.PI);
                    centerPotRt.localScale = new Vector3(ps, ps, 1f);
                    if (potCoinImpactRt != null)
                    {
                        float bowlPunch = 1f + 0.16f * Mathf.Sin(pu * Mathf.PI);
                        potCoinImpactRt.localScale = new Vector3(bowlPunch, bowlPunch, 1f);
                    }
                    if (potGlowImg != null) potGlowImg.color = new Color(1f, 0.86f, 0.28f, 0.48f + 0.34f * pu);
                    if (potGlintImg != null) potGlintImg.color = new Color(1f, 0.92f, 0.50f, 0.24f + 0.32f * pu);
                }
                else
                {
                    centerPotRt.localScale = Vector3.one;
                    if (potCoinImpactRt != null) potCoinImpactRt.localScale = Vector3.one;
                    if (potGlowImg != null) potGlowImg.color = new Color(1f, 0.78f, 0.22f, 0.54f);
                    if (potGlintImg != null) potGlintImg.color = new Color(1f, 0.94f, 0.52f, 0.34f);
                }
                if (potSunburstRt != null)
                {
                    potSunburstRt.localRotation = Quaternion.Euler(0f, 0f, elapsed * 12f);
                }

                yield return null;
            }

            // Ensure final locked pot value & celebratory gold shock ring
            if (potAmountTxt != null)
                potAmountTxt.text = FormatPotValueRichText(targetWinPrize);
            if (potCoinImpactRt != null)
                potCoinImpactRt.localScale = Vector3.one;
            if (centerPotRt != null)
            {
                centerPotRt.localScale = Vector3.one;
                StartCoroutine(SpawnPotImpactRingRoutine(coinLayerRt, targetLocal, bigBurst: true));
            }

            // 4. Gentle idle golden pot shimmer + rotating sunburst while awaiting user click on START MATCH
            float idle = 0f;
            float baseSpin = elapsed * 12f;
            while (centerPotRt != null)
            {
                idle += Time.unscaledDeltaTime;
                float breathe = 1f + Mathf.Sin(idle * 4.0f) * 0.025f;
                centerPotRt.localScale = new Vector3(breathe, breathe, 1f);
                if (potSunburstRt != null)
                    potSunburstRt.localRotation = Quaternion.Euler(0f, 0f, baseSpin + idle * 10f);
                if (potGlowImg != null)
                    potGlowImg.color = new Color(1f, 0.82f, 0.24f, 0.46f + 0.16f * Mathf.Sin(idle * 4.0f));
                if (potGlintImg != null)
                    potGlintImg.color = new Color(1f, 0.94f, 0.52f, 0.28f + 0.16f * Mathf.Sin(idle * 5.2f));
                yield return null;
            }
        }

        private IEnumerator SpawnPotImpactRingRoutine(RectTransform parent, Vector2 localPos, bool bigBurst = false)
        {
            if (parent == null) yield break;
            GameObject ringObj = new GameObject("PotImpactRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(parent, false);
            RectTransform rt = ringObj.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localPos;
            rt.sizeDelta = bigBurst ? new Vector2(190f, 190f) : new Vector2(130f, 130f);

            Image img = ringObj.GetComponent<Image>();
            img.sprite = GetRingSprite();
            img.color = new Color(1f, 0.86f, 0.24f, 0.85f);
            img.raycastTarget = false;

            float dur = bigBurst ? 0.42f : 0.28f;
            float t = 0f;
            while (t < dur)
            {
                if (ringObj == null) yield break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float scale = Mathf.Lerp(0.45f, bigBurst ? 2.6f : 1.75f, EaseOutQuad(u));
                rt.localScale = new Vector3(scale, scale * 0.65f, 1f);
                img.color = new Color(1f, 0.86f, 0.24f, Mathf.Lerp(0.85f, 0f, u));
                yield return null;
            }
            if (ringObj != null) Destroy(ringObj);
        }

        private static Sprite LoadAvatarForName(string playerName, int idx)
        {
            return GameModeContext.LoadAvatarForPlayer(playerName, idx);
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string txt, float size, Color col)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = txt;
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = size;
            tmp.color = col;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFill(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private static Sprite GetRingSprite()
        {
            if (_cachedRingSprite != null) return _cachedRingSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float outer = half - 3f;
            float inner = outer - 12f;
            Color[] cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f;
                    if (d >= inner && d <= outer)
                    {
                        float mid = (inner + outer) * 0.5f;
                        float halfW = (outer - inner) * 0.5f;
                        a = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(d - mid) / halfW, 2.2f));
                    }
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            _cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _cachedRingSprite;
        }

        private static Sprite GetGlowDiscSprite()
        {
            if (_cachedDiscSprite != null) return _cachedDiscSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            Color[] cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float norm = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    float a = Mathf.Clamp01(1f - norm);
                    a = a * a;
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            _cachedDiscSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _cachedDiscSprite;
        }

        private static Sprite GetSunburstSprite()
        {
            if (_cachedSunburstSprite != null) return _cachedSunburstSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            Color[] cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    if (r >= 1f)
                    {
                        cols[y * size + x] = Color.clear;
                        continue;
                    }
                    float radial = Mathf.Pow(1f - r, 1.45f);
                    float ang = Mathf.Atan2(dy, dx);
                    float rays = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * 14f), 2.2f);
                    float core = Mathf.Clamp01(1f - r * 2.2f);
                    float a = Mathf.Clamp01(radial * (0.28f + 0.72f * rays) + core * 0.35f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            _cachedSunburstSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _cachedSunburstSprite;
        }
    }
}
