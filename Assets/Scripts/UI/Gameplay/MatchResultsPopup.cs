#pragma warning disable 0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Flipora.Core;
using Flipora.Gameplay;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// 16:9 Landscape Championship Podium &amp; Final Standings Results Page supporting 2..20+ players:
    /// Left sculpted 3D Gold/Silver/Bronze metallic pedestals + crown + prize showcase banner;
    /// Right Final Standings scrollable leaderboard + Rank/Coins/XP stat strip + PLAY AGAIN / LOBBY actions.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MatchResultsPopup : BasePopup
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _winnerText;
        [SerializeField] private TextMeshProUGUI _placementsText;
        [SerializeField] private Image _crownImage;
        [SerializeField] private Image _heroSpotImage;
        [SerializeField] private Image _heroCardBg;
        [SerializeField] private Image _prizeBannerBg;
        [SerializeField] private TextMeshProUGUI _statCoinsValue;
        [SerializeField] private TextMeshProUGUI _statXpValue;
        [SerializeField] private TextMeshProUGUI _statRankValue;
        [SerializeField] private TextMeshProUGUI _standingsHeaderText;
        [SerializeField] private Transform _standingsContentRoot;
        [SerializeField] private LayoutElement _standingsLayoutElement;
        [SerializeField] private GameObject[] _podiumRows;
        [SerializeField] private Image[] _podiumRowBgs;
        [SerializeField] private Image[] _podiumMedals;
        [SerializeField] private TextMeshProUGUI[] _podiumNames;
        [SerializeField] private TextMeshProUGUI[] _podiumStatus;
        [SerializeField] private GameObject[] _podiumStageSlots;
        [SerializeField] private Image[] _podiumStageAvatars;
        [SerializeField] private TextMeshProUGUI[] _podiumStageNames;
        [SerializeField] private Button _playAgainButton;
        [SerializeField] private Button _exitMenuButton;
        [SerializeField] private Button _closeButton;

        private Coroutine _entranceCoroutine;
        private Vector2 _crownBasePos;
        private bool _hasCrownBasePos;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            var field = typeof(BasePopup).GetField("_popupId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(this, PopupIds.MatchResults);

            if (_playAgainButton != null)
                _playAgainButton.onClick.AddListener(HandlePlayAgainClicked);

            if (_exitMenuButton != null)
                _exitMenuButton.onClick.AddListener(HandleExitToMenuClicked);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => Close());
        }

        protected override void OnShow(object args)
        {
            base.OnShow(args);
            PlayerData winner = args as PlayerData;

            bool isTeamWin = GameModeContext.IsTeamHumanAlly(winner);
            int winPrize = GameModeContext.GetWinCoinPrize();
            int humanRank = isTeamWin ? 1 : 2;
            int totalPlayers = 4;
            if (GameManager.Instance != null)
            {
                var preStandings = GameManager.Instance.GetRankedStandings();
                totalPlayers = Mathf.Max(2, preStandings.Count);
                for (int i = 0; i < preStandings.Count; i++)
                {
                    if (preStandings[i] != null && preStandings[i].IsHuman)
                    {
                        humanRank = preStandings[i].IsFinished ? preStandings[i].FinishRank : (i + 1);
                        break;
                    }
                }
            }
            int xpGain = GameModeContext.GetMatchXPReward(isTeamWin, humanRank, totalPlayers);
            string arenaCity = string.IsNullOrEmpty(GameModeContext.ModeDisplayName)
                ? "FLIPORA ARENA"
                : GameModeContext.ModeDisplayName.ToUpperInvariant();

            if (_crownImage != null)
            {
                _crownImage.gameObject.SetActive(true);
                if (!_hasCrownBasePos)
                {
                    _crownBasePos = _crownImage.rectTransform.anchoredPosition;
                    _hasCrownBasePos = true;
                }
            }

            if (_titleText != null)
            {
                string headline = isTeamWin
                    ? (GameModeContext.ActiveMode == MatchModeType.Team2v2 ? "TEAM VICTORY!" : "VICTORY!")
                    : "MATCH COMPLETE";
                _titleText.text = $"{headline}  •  {arenaCity}";
            }

            if (_prizeBannerBg != null)
            {
                _prizeBannerBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                    isTeamWin ? FliporaPremiumSkin.CardStyle.Emerald : FliporaPremiumSkin.CardStyle.NavyGold);
            }

            if (_winnerText != null)
            {
                _winnerText.text = isTeamWin
                    ? $"YOUR PRIZE:  +{GameModeContext.FormatIndianCoins(winPrize)} COINS  •  +{xpGain} XP"
                    : $"MATCH REWARD:  +{xpGain} XP  •  WIN TO EARN {GameModeContext.FormatIndianCoins(winPrize)}";
            }

            if (GameManager.Instance != null)
            {
                var players = GameManager.Instance.GetRankedStandings();

                // Populate sculpted 3D Podium slots (2P centered showdown vs 3+P classic 3-tier stage)
                bool isDuel = players.Count <= 2;
                float[] duelX = { 0.34f, 0.69f };
                float[] trioX = { 0.50f, 0.19f, 0.81f };
                if (_podiumStageSlots != null)
                {
                    for (int rankIdx = 0; rankIdx < _podiumStageSlots.Length; rankIdx++)
                    {
                        if (_podiumStageSlots[rankIdx] == null) continue;
                        bool visible = rankIdx < players.Count && players[rankIdx] != null;
                        _podiumStageSlots[rankIdx].SetActive(visible);
                        if (!visible) continue;

                        if (_podiumStageSlots[rankIdx].transform is RectTransform slotRt)
                        {
                            float ax = isDuel ? duelX[Mathf.Clamp(rankIdx, 0, 1)] : trioX[Mathf.Clamp(rankIdx, 0, 2)];
                            slotRt.anchorMin = slotRt.anchorMax = new Vector2(ax, 0.0f);
                            slotRt.anchoredPosition = new Vector2(0f, 128f);
                        }

                        PlayerData p = players[rankIdx];
                        if (_podiumStageNames != null && rankIdx < _podiumStageNames.Length && _podiumStageNames[rankIdx] != null)
                        {
                            _podiumStageNames[rankIdx].text = p.IsHuman ? $"{p.Name} (YOU)" : p.Name;
                        }
                        if (_podiumStageAvatars != null && rankIdx < _podiumStageAvatars.Length && _podiumStageAvatars[rankIdx] != null)
                        {
                            _podiumStageAvatars[rankIdx].sprite = LoadPodiumAvatar(p, rankIdx);
                        }
                    }

                    // Ensure #1 tallest center pedestal renders crisp in front of #2 and #3 edges
                    if (_podiumStageSlots.Length > 0 && _podiumStageSlots[0] != null)
                    {
                        _podiumStageSlots[0].transform.SetAsLastSibling();
                    }
                }

                if (_statCoinsValue != null)
                    _statCoinsValue.text = isTeamWin ? $"+{GameModeContext.FormatIndianCoins(winPrize)}" : "0 Coins";
                if (_statXpValue != null)
                    _statXpValue.text = $"+{xpGain} XP (Lv {GameModeContext.Level})";
                if (_statRankValue != null)
                    _statRankValue.text = $"#{humanRank} of {players.Count}";

                if (_standingsHeaderText != null)
                {
                    _standingsHeaderText.text = $"FINAL STANDINGS  •  {players.Count} PLAYERS";
                }

                if (_standingsContentRoot != null)
                {
                    PopulateDynamicStandingsList(_standingsContentRoot, players, winPrize);
                }
            }

            if (_entranceCoroutine != null) StopCoroutine(_entranceCoroutine);
            _entranceCoroutine = StartCoroutine(PlayEntranceRoutine());
        }

        private void Update()
        {
            if (_crownImage != null && _crownImage.gameObject.activeInHierarchy && _hasCrownBasePos)
            {
                float hover = Mathf.Sin(Time.unscaledTime * 3.2f) * 3.5f;
                _crownImage.rectTransform.anchoredPosition = _crownBasePos + new Vector2(0f, hover);
            }
        }

        private IEnumerator PlayEntranceRoutine()
        {
            if (_podiumStageSlots == null) yield break;
            int[] order = { 2, 1, 0 };
            foreach (int r in order)
            {
                if (r < _podiumStageSlots.Length && _podiumStageSlots[r] != null && _podiumStageSlots[r].activeSelf)
                {
                    _podiumStageSlots[r].transform.localScale = new Vector3(0.84f, 0.84f, 1f);
                }
            }

            foreach (int r in order)
            {
                if (r >= _podiumStageSlots.Length || _podiumStageSlots[r] == null || !_podiumStageSlots[r].activeSelf)
                    continue;

                Transform tr = _podiumStageSlots[r].transform;
                float dur = r == 0 ? 0.30f : 0.20f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float overshoot = r == 0 ? 1.07f : 1.03f;
                    float s = u < 0.72f
                        ? Mathf.Lerp(0.84f, overshoot, u / 0.72f)
                        : Mathf.Lerp(overshoot, 1f, (u - 0.72f) / 0.28f);
                    tr.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                tr.localScale = Vector3.one;
            }
        }

        private static Sprite LoadPodiumAvatar(PlayerData p, int fallbackIdx)
        {
            if (p != null && p.AvatarIndex >= 0) return GameModeContext.LoadAvatarByIndexOrName(p.AvatarIndex, p.Name);
            if (p != null && p.IsHuman) return GameModeContext.LoadAvatarByIndexOrName(GameModeContext.SelectedAvatarIndex, p.Name);
            return GameModeContext.LoadAvatarForPlayer(p?.Name, fallbackIdx);
        }

        private void HandlePlayAgainClicked()
        {
            Time.timeScale = 1f;

            if (GameManager.Instance != null && GameManager.Instance.IsOnlineMatch &&
                Flipora.Network.FliporaOnlineClient.Instance != null &&
                Flipora.Network.FliporaOnlineClient.Instance.IsConnected)
            {
                var btnTxt = _playAgainButton != null ? _playAgainButton.GetComponentInChildren<TextMeshProUGUI>() : null;
                if (btnTxt != null) btnTxt.text = "REMATCH SENT...";
                if (_playAgainButton != null) _playAgainButton.interactable = false;
                GameManager.Instance.RequestOnlineRematch();
                GameManager.Instance.OnMatchStarted -= HandleOnlineRematchClose;
                GameManager.Instance.OnMatchStarted += HandleOnlineRematchClose;
                return;
            }

            CloseThisPopup();

            if (GameModeContext.EntryFee > 0 && !GameModeContext.TrySpendCoins(GameModeContext.EntryFee))
            {
                if (GameModeContext.ActiveMode == MatchModeType.Team2v2) GameModeContext.SelectTeam2v2(0);
                else if (GameModeContext.SelectedPlayerCount == 2) GameModeContext.SelectDuel1v1(0);
                else if (GameModeContext.SelectedPlayerCount > 4) GameModeContext.SelectPrivateRoom(GameModeContext.PrivateRoomCode, GameModeContext.SelectedPlayerCount, 0);
                else GameModeContext.SelectClassic4P(0);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewMatch();
            }
        }

        private void HandleOnlineRematchClose()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnMatchStarted -= HandleOnlineRematchClose;
            if (_playAgainButton != null)
            {
                _playAgainButton.interactable = true;
                var btnTxt = _playAgainButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnTxt != null) btnTxt.text = "PLAY AGAIN";
            }
            CloseThisPopup();
        }

        private void HandleExitToMenuClicked()
        {
            if (_exitMenuButton != null) _exitMenuButton.interactable = false;
            if (_playAgainButton != null) _playAgainButton.interactable = false;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnMatchStarted -= HandleOnlineRematchClose;
            }
            GameManager.ExitToMainMenu(refundEntryFee: false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnMatchStarted -= HandleOnlineRematchClose;
            }
        }

        private static void PopulateDynamicStandingsList(Transform container, List<PlayerData> players, int winPrize)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);

            if (players == null) return;

            float rowH = players.Count > 6 ? 82f : 104f;
            string[] medalPaths =
            {
                "UI/Icon_Medal_1st",
                "UI/Icon_Medal_2nd",
                "UI/Icon_Medal_3rd",
                "UI/Icon_Medal_4th"
            };

            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null) continue;
                bool isRowWinner = i == 0;

                GameObject row = new GameObject($"Standing_Row_{i + 1}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.layer = 5;
                row.transform.SetParent(container, false);
                LayoutElement rLe = row.GetComponent<LayoutElement>();
                rLe.preferredHeight = rowH;
                rLe.minHeight = rowH;
                rLe.flexibleHeight = 0f;

                var rowStyle = isRowWinner
                    ? FliporaPremiumSkin.CardStyle.ActiveGold
                    : (p.IsHuman ? FliporaPremiumSkin.CardStyle.CobaltBlue : FliporaPremiumSkin.CardStyle.NavyGold);
                Image rBg = row.GetComponent<Image>();
                rBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(rowStyle);
                rBg.type = Image.Type.Sliced;
                rBg.color = Color.white;
                rBg.raycastTarget = false;

                Sprite medalSp = i < medalPaths.Length ? FliporaPremiumSkin.LoadSpriteSafe(medalPaths[i]) : null;
                if (medalSp != null)
                {
                    GameObject mGo = new GameObject("Medal", typeof(RectTransform), typeof(Image));
                    mGo.layer = 5; mGo.transform.SetParent(row.transform, false);
                    RectTransform mRt = mGo.GetComponent<RectTransform>();
                    mRt.anchorMin = mRt.anchorMax = new Vector2(0f, 0.5f);
                    mRt.anchoredPosition = new Vector2(44f, 0f);
                    mRt.sizeDelta = new Vector2(46f, 46f);
                    Image mImg = mGo.GetComponent<Image>();
                    mImg.sprite = medalSp; mImg.preserveAspect = true; mImg.raycastTarget = false;
                }
                else
                {
                    var rankTxt = CreateResultLabel(
                        row.transform, (i + 1).ToString(), 30f,
                        isRowWinner ? new Color(1f, 0.88f, 0.30f, 1f) : FliporaLandscapeKit.GoldAccent,
                        FontStyles.Bold, TextAlignmentOptions.Center);
                    SetResultRect(rankTxt.rectTransform, 0f, 0f, 0f, 1f, 18f, 4f, 70f, -4f);
                }

                // Circular Avatar Bust
                Image av = FliporaLandscapeKit.CreateCircularPortrait(
                    row.transform, "RowAv", LoadPodiumAvatar(p, i), rowH * 0.66f);
                RectTransform aRt = av.GetComponent<RectTransform>();
                aRt.anchorMin = aRt.anchorMax = new Vector2(0f, 0.5f);
                aRt.pivot = new Vector2(0f, 0.5f);
                aRt.anchoredPosition = new Vector2(82f, 0f);

                // Player Name + (YOU)
                string pLabel = p.IsHuman ? $"{p.Name} (YOU)" : p.Name;
                var nTmp = CreateResultLabel(
                    row.transform, pLabel, rowH >= 100f ? 26f : 22f,
                    Color.white,
                    FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                SetResultRect(nTmp.rectTransform, 0f, 0f, 0.60f, 1f, 168f, 4f, 0f, -4f);

                // Status / Coins Right
                string statusStr;
                Color statusCol;
                if (isRowWinner)
                {
                    statusStr = $"+{GameModeContext.FormatIndianCoins(winPrize)} Coins";
                    statusCol = new Color(0.42f, 0.98f, 0.62f, 1f);
                }
                else if (p.IsFinished || p.CardCount == 0)
                {
                    int displayRank = p.FinishRank > 0 ? p.FinishRank : (i + 1);
                    statusStr = $"Finished #{displayRank}";
                    statusCol = new Color(0.54f, 0.92f, 1f, 1f);
                }
                else
                {
                    statusStr = $"{p.CardCount} {(p.CardCount == 1 ? "Card" : "Cards")} Left";
                    statusCol = new Color(0.78f, 0.88f, 1f);
                }
                var sTmp = CreateResultLabel(
                    row.transform, statusStr, rowH >= 100f ? 23f : 19f,
                    statusCol, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
                SetResultRect(sTmp.rectTransform, 0.56f, 0f, 1f, 1f, 0f, 4f, -24f, -4f);
            }
        }

        public static MatchResultsPopup CreateDynamic(Transform parent)
        {
            Sprite crownSprite = FliporaUITheme.GetCrownVictorySprite() ?? FliporaPremiumSkin.LoadSpriteSafe("UI/Crown_Gold");
            Sprite coinSprite = FliporaPremiumSkin.LoadSpriteSafe("UI/Sprite_Coin");

            GameObject popupObj = new GameObject("Popup_MatchResults", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            popupObj.layer = 5;
            popupObj.SetActive(false);
            popupObj.transform.SetParent(parent, false);
            StretchRect(popupObj.GetComponent<RectTransform>(), 0f, 0f);
            Image scrimImg = popupObj.GetComponent<Image>();
            scrimImg.sprite = FliporaPremiumSkin.GetPageBackdropSprite();
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = true;

            // Celebratory stage bokeh glint overlay
            Sprite glintSp = FliporaPremiumSkin.GetVictoryStageGlintSprite();
            if (glintSp != null)
            {
                GameObject glintGO = new GameObject("Victory_Glints", typeof(RectTransform), typeof(Image));
                glintGO.layer = 5; glintGO.transform.SetParent(popupObj.transform, false);
                StretchRect(glintGO.GetComponent<RectTransform>(), 0f, 0f);
                Image gImg = glintGO.GetComponent<Image>();
                gImg.sprite = glintSp; gImg.preserveAspect = false; gImg.raycastTarget = false;
            }

            // Top Ribbon Banner ("VICTORY! • NEW DELHI")
            GameObject ribbon = new GameObject("Header_Ribbon", typeof(RectTransform), typeof(Image));
            ribbon.layer = 5; ribbon.transform.SetParent(popupObj.transform, false);
            RectTransform ribRt = ribbon.GetComponent<RectTransform>();
            ribRt.anchorMin = ribRt.anchorMax = new Vector2(0.5f, 1f);
            ribRt.pivot = new Vector2(0.5f, 1f);
            ribRt.anchoredPosition = new Vector2(0f, -20f);
            ribRt.sizeDelta = new Vector2(900f, 80f);
            Image ribBg = ribbon.GetComponent<Image>();
            ribBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.NavyGold);
            ribBg.type = Image.Type.Sliced;

            var titleTmp = CreateResultLabel(ribbon.transform, "VICTORY!", 34f, new Color(1f, 0.88f, 0.34f), FontStyles.Bold, TextAlignmentOptions.Center);
            StretchRect(titleTmp.rectTransform, 26f, 6f);

            // 2-Column Stage (Left: 3D Metallic Pedestals + Prize Showcase; Right: Standings + Stat Strip + Actions)
            GameObject stage = new GameObject("Results_Stage", typeof(RectTransform));
            stage.layer = 5; stage.transform.SetParent(popupObj.transform, false);
            RectTransform sRt = stage.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(46f, 30f); sRt.offsetMax = new Vector2(-46f, -116f);

            // LEFT COLUMN: Royal Championship Podium
            GameObject leftCol = new GameObject("Left_PodiumColumn", typeof(RectTransform));
            leftCol.layer = 5; leftCol.transform.SetParent(stage.transform, false);
            SetRectAnchored(leftCol.GetComponent<RectTransform>(), 0f, 0f, 0.47f, 1f, 0f, 0f, -14f, 0f);

            // Warm Royal Hero Spotlight behind #1
            GameObject spotGO = new GameObject("Hero_Spotlight", typeof(RectTransform), typeof(Image));
            spotGO.layer = 5; spotGO.transform.SetParent(leftCol.transform, false);
            RectTransform spRt = spotGO.GetComponent<RectTransform>();
            spRt.anchorMin = spRt.anchorMax = new Vector2(0.5f, 0.58f);
            spRt.sizeDelta = new Vector2(760f, 700f);
            Image spotImg = spotGO.GetComponent<Image>();
            spotImg.sprite = FliporaPremiumSkin.GetSpotlightGlowSprite();
            spotImg.color = new Color(1f, 0.82f, 0.28f, 0.48f);
            spotImg.raycastTarget = false;

            // Ground stage reflection oval under pedestals
            GameObject stageDisc = new GameObject("Stage_FloorReflection", typeof(RectTransform), typeof(Image));
            stageDisc.layer = 5; stageDisc.transform.SetParent(leftCol.transform, false);
            RectTransform sdRt = stageDisc.GetComponent<RectTransform>();
            sdRt.anchorMin = sdRt.anchorMax = new Vector2(0.5f, 0f);
            sdRt.pivot = new Vector2(0.5f, 0.5f);
            sdRt.anchoredPosition = new Vector2(0f, 168f);
            sdRt.sizeDelta = new Vector2(740f, 128f);
            Image sdImg = stageDisc.GetComponent<Image>();
            sdImg.sprite = FliporaPremiumSkin.GetSpotlightGlowSprite();
            sdImg.color = new Color(0.24f, 0.58f, 1.00f, 0.34f);
            sdImg.raycastTarget = false;

            GameObject podiumStageContainer = new GameObject("Podium_SlotsRoot", typeof(RectTransform));
            podiumStageContainer.layer = 5; podiumStageContainer.transform.SetParent(leftCol.transform, false);
            StretchRect(podiumStageContainer.GetComponent<RectTransform>(), 0f, 0f);

            // 3 Individual Sculpted Pedestal Slots (#1 Tall Gold Center, #2 Silver Left, #3 Bronze Right)
            var slotObjs = new GameObject[3];
            var slotAvatars = new Image[3];
            var slotNames = new TextMeshProUGUI[3];
            Image crownImg = null;

            float[] pedestalW = { 236f, 206f, 198f };
            float[] pedestalH = { 232f, 168f, 134f };
            float[] plaqueOffsetY = { 216f, 152f, 118f };
            float[] avSizes = { 188f, 148f, 140f };
            float[] trioAnchorX = { 0.50f, 0.19f, 0.81f };
            Color[] ringColors =
            {
                FliporaLandscapeKit.GoldAccent,
                new Color(0.84f, 0.90f, 0.98f, 1f),
                new Color(0.92f, 0.62f, 0.34f, 1f)
            };
            Color[] rankNumColors =
            {
                new Color(1.00f, 0.90f, 0.40f, 1f),
                new Color(0.90f, 0.95f, 1.00f, 1f),
                new Color(0.98f, 0.72f, 0.48f, 1f)
            };

            for (int r = 0; r < 3; r++)
            {
                GameObject sObj = new GameObject($"Podium_Rank_{r + 1}", typeof(RectTransform));
                sObj.layer = 5; sObj.transform.SetParent(podiumStageContainer.transform, false);
                RectTransform srRt = sObj.GetComponent<RectTransform>();
                srRt.anchorMin = srRt.anchorMax = new Vector2(trioAnchorX[r], 0f);
                srRt.pivot = new Vector2(0.5f, 0f);
                srRt.anchoredPosition = new Vector2(0f, 128f);
                srRt.sizeDelta = new Vector2(260f, plaqueOffsetY[r] + 54f + avSizes[r] + 76f);

                // A. Sculpted 3D Metallic Pedestal resting squarely at bottom of this rank slot
                GameObject pedGO = new GameObject($"Pedestal_{r + 1}", typeof(RectTransform), typeof(Image));
                pedGO.layer = 5; pedGO.transform.SetParent(sObj.transform, false);
                RectTransform pRt = pedGO.GetComponent<RectTransform>();
                pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0f);
                pRt.pivot = new Vector2(0.5f, 0f);
                pRt.anchoredPosition = Vector2.zero;
                pRt.sizeDelta = new Vector2(pedestalW[r], pedestalH[r]);
                Image pImg = pedGO.GetComponent<Image>();
                pImg.sprite = FliporaPremiumSkin.GetSculptedPedestalSprite(r + 1);
                pImg.preserveAspect = false;
                pImg.raycastTarget = false;

                var numTmp = CreateResultLabel(
                    pedGO.transform, (r + 1).ToString(), r == 0 ? 74f : (r == 1 ? 56f : 48f),
                    rankNumColors[r], FontStyles.Bold, TextAlignmentOptions.Center);
                SetResultRect(numTmp.rectTransform, 0f, 0.22f, 1f, 0.72f, 0f, 0f, 0f, 0f);
                numTmp.outlineWidth = 0.24f;
                numTmp.outlineColor = new Color32(12, 8, 4, 210);

                // B. Name Plaque seated right atop pedestal surface
                GameObject np = new GameObject("NamePlaque", typeof(RectTransform), typeof(Image));
                np.layer = 5; np.transform.SetParent(sObj.transform, false);
                RectTransform nRt = np.GetComponent<RectTransform>();
                nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0f);
                nRt.pivot = new Vector2(0.5f, 0f);
                nRt.anchoredPosition = new Vector2(0f, plaqueOffsetY[r]);
                nRt.sizeDelta = new Vector2(r == 0 ? 228f : 196f, 44f);
                Image npImg = np.GetComponent<Image>();
                npImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(
                    r == 0 ? FliporaPremiumSkin.CardStyle.ActiveGold : FliporaPremiumSkin.CardStyle.NavyGold);
                npImg.type = Image.Type.Sliced;

                var nTmp = CreateResultLabel(np.transform, $"#{r + 1}", r == 0 ? 21f : 19f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                StretchRect(nTmp.rectTransform, 10f, 4f);

                // C. Circular Avatar Bust resting directly above Name Plaque
                Image ring = FliporaLandscapeKit.CreateCircularPortrait(
                    sObj.transform, "Bust", FliporaLandscapeKit.LoadAvatarByIndex(r), avSizes[r], ringColors[r]);
                RectTransform rRt = ring.GetComponent<RectTransform>();
                rRt.anchorMin = rRt.anchorMax = new Vector2(0.5f, 0f);
                rRt.pivot = new Vector2(0.5f, 0f);
                rRt.anchoredPosition = new Vector2(0f, plaqueOffsetY[r] + 54f);

                var portrait = ring.transform.Find("Mask/Portrait")?.GetComponent<Image>() ?? ring;

                if (r == 0 && crownSprite != null)
                {
                    GameObject cr = new GameObject("Crown_Winner", typeof(RectTransform), typeof(Image));
                    cr.layer = 5; cr.transform.SetParent(ring.transform, false);
                    RectTransform crRt = cr.GetComponent<RectTransform>();
                    crRt.anchorMin = crRt.anchorMax = new Vector2(0.5f, 1f);
                    crRt.anchoredPosition = new Vector2(0f, 34f);
                    crRt.sizeDelta = new Vector2(114f, 78f);
                    crownImg = cr.GetComponent<Image>();
                    crownImg.sprite = crownSprite; crownImg.preserveAspect = true; crownImg.raycastTarget = false;
                }

                slotObjs[r] = sObj;
                slotAvatars[r] = portrait;
                slotNames[r] = nTmp;
            }

            // Bottom-Left Prize Showcase ("YOUR PRIZE: +5,000 COINS • +350 XP")
            GameObject prizeBanner = new GameObject("Prize_Banner", typeof(RectTransform), typeof(Image));
            prizeBanner.layer = 5; prizeBanner.transform.SetParent(leftCol.transform, false);
            RectTransform pbRt = prizeBanner.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.03f, 0f);
            pbRt.anchorMax = new Vector2(0.97f, 0f);
            pbRt.pivot = new Vector2(0.5f, 0f);
            pbRt.offsetMin = new Vector2(0f, 10f);
            pbRt.offsetMax = new Vector2(0f, 100f);
            Image pbImg = prizeBanner.GetComponent<Image>();
            pbImg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.Emerald);
            pbImg.type = Image.Type.Sliced;

            if (coinSprite != null)
            {
                GameObject pcGo = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
                pcGo.layer = 5; pcGo.transform.SetParent(prizeBanner.transform, false);
                RectTransform pcRt = pcGo.GetComponent<RectTransform>();
                pcRt.anchorMin = pcRt.anchorMax = new Vector2(0f, 0.5f);
                pcRt.anchoredPosition = new Vector2(44f, 0f);
                pcRt.sizeDelta = new Vector2(48f, 48f);
                Image pcImg = pcGo.GetComponent<Image>();
                pcImg.sprite = coinSprite; pcImg.preserveAspect = true; pcImg.raycastTarget = false;
            }

            var winnerTmp = CreateResultLabel(prizeBanner.transform, "YOUR PRIZE: +1,000 COINS • +100 XP", 26f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            SetResultRect(winnerTmp.rectTransform, 0f, 0f, 1f, 1f, coinSprite != null ? 74f : 18f, 6f, -18f, -6f);

            // RIGHT COLUMN: Standings + 3-Stat Strip + Play Again / Lobby Buttons
            GameObject rightCol = new GameObject("Right_StandingsColumn", typeof(RectTransform));
            rightCol.layer = 5; rightCol.transform.SetParent(stage.transform, false);
            SetRectAnchored(rightCol.GetComponent<RectTransform>(), 0.47f, 0f, 1f, 1f, 14f, 0f, 0f, 0f);

            GameObject standingsPanel = new GameObject("Standings_Well", typeof(RectTransform), typeof(Image));
            standingsPanel.layer = 5; standingsPanel.transform.SetParent(rightCol.transform, false);
            SetRectAnchored(standingsPanel.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 206f, 0f, 0f);
            Image stBg = standingsPanel.GetComponent<Image>();
            stBg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(FliporaPremiumSkin.CardStyle.GlassSapphire);
            stBg.type = Image.Type.Sliced;

            var stHeader = CreateResultLabel(standingsPanel.transform, "FINAL STANDINGS • 4 PLAYERS", 25f, new Color(1f, 0.86f, 0.34f), FontStyles.Bold, TextAlignmentOptions.Center);
            SetResultRect(stHeader.rectTransform, 0f, 1f, 1f, 1f, 24f, -62f, -24f, -10f);

            GameObject vp = new GameObject("Standings_Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            vp.layer = 5; vp.transform.SetParent(standingsPanel.transform, false);
            SetResultRect(vp.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 20f, 18f, -20f, -66f);
            vp.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.004f);

            ScrollRect sr = vp.GetComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true;
            sr.viewport = vp.GetComponent<RectTransform>();

            GameObject scContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            scContent.layer = 5; scContent.transform.SetParent(vp.transform, false);
            RectTransform scRt = scContent.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 1f); scRt.anchorMax = new Vector2(1f, 1f);
            scRt.pivot = new Vector2(0.5f, 1f);
            scRt.offsetMin = Vector2.zero; scRt.offsetMax = Vector2.zero;
            sr.content = scRt;

            VerticalLayoutGroup scVlg = scContent.GetComponent<VerticalLayoutGroup>();
            scVlg.spacing = 12f;
            scVlg.childAlignment = TextAnchor.UpperCenter;
            scVlg.childControlWidth = true; scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true; scVlg.childForceExpandHeight = false;
            scContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Middle Right: 3-Card Summary Stat Strip (Rank | Coins | XP)
            GameObject statsStrip = new GameObject("Stats_SummaryRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            statsStrip.layer = 5; statsStrip.transform.SetParent(rightCol.transform, false);
            SetRectAnchored(statsStrip.GetComponent<RectTransform>(), 0f, 0f, 1f, 0f, 0f, 114f, 0f, 194f);
            HorizontalLayoutGroup statsHlg = statsStrip.GetComponent<HorizontalLayoutGroup>();
            statsHlg.spacing = 12f;
            statsHlg.childControlWidth = true; statsHlg.childControlHeight = true;
            statsHlg.childForceExpandWidth = true; statsHlg.childForceExpandHeight = true;

            TextMeshProUGUI statRankVal = CreateStatCard(statsStrip.transform, "YOUR RANK", "#1 of 4", FliporaPremiumSkin.CardStyle.NavyGold, FliporaLandscapeKit.GoldAccent);
            TextMeshProUGUI statCoinsVal = CreateStatCard(statsStrip.transform, "COINS EARNED", "+1,000", FliporaPremiumSkin.CardStyle.NavyGold, new Color(0.45f, 0.98f, 0.64f));
            TextMeshProUGUI statXpVal = CreateStatCard(statsStrip.transform, "XP REWARD", "+350 XP", FliporaPremiumSkin.CardStyle.NavyGold, new Color(0.52f, 0.88f, 1f));

            // Bottom Right Buttons: PLAY AGAIN + LOBBY
            GameObject playAgainGO = FliporaPremiumSkin.CreateBeveledButton(
                rightCol.transform, "PLAY AGAIN", FliporaPremiumSkin.BtnStyle.Emerald, 520f, 90f, 27f, null);
            playAgainGO.name = "Btn_PlayAgain";
            SetRectAnchored(playAgainGO.GetComponent<RectTransform>(), 0f, 0f, 0.58f, 0f, 0f, 10f, -8f, 100f);

            GameObject mainMenuGO = FliporaPremiumSkin.CreateBeveledButton(
                rightCol.transform, "LOBBY", FliporaPremiumSkin.BtnStyle.Blue, 380f, 90f, 27f, null);
            mainMenuGO.name = "Btn_MainMenu";
            SetRectAnchored(mainMenuGO.GetComponent<RectTransform>(), 0.58f, 0f, 1f, 0f, 8f, 10f, 0f, 100f);

            var popupComp = popupObj.AddComponent<MatchResultsPopup>();
            popupComp._titleText = titleTmp;
            popupComp._winnerText = winnerTmp;
            popupComp._crownImage = crownImg;
            popupComp._heroSpotImage = spotImg;
            popupComp._prizeBannerBg = pbImg;
            popupComp._statRankValue = statRankVal;
            popupComp._statCoinsValue = statCoinsVal;
            popupComp._statXpValue = statXpVal;
            popupComp._standingsHeaderText = stHeader;
            popupComp._standingsContentRoot = scContent.transform;
            popupComp._podiumStageSlots = slotObjs;
            popupComp._podiumStageAvatars = slotAvatars;
            popupComp._podiumStageNames = slotNames;
            popupComp._playAgainButton = playAgainGO.GetComponent<Button>();
            popupComp._exitMenuButton = mainMenuGO.GetComponent<Button>();

            popupComp.Initialize();
            return popupComp;
        }

        private static TextMeshProUGUI CreateStatCard(Transform parent, string caption, string val, FliporaPremiumSkin.CardStyle style, Color valCol)
        {
            GameObject card = new GameObject($"Stat_{caption}", typeof(RectTransform), typeof(Image));
            card.layer = 5; card.transform.SetParent(parent, false);
            Image bg = card.GetComponent<Image>();
            bg.sprite = FliporaPremiumSkin.GetBeveledCardSprite(style);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            var capTmp = CreateResultLabel(card.transform, caption, 13f, new Color(0.76f, 0.84f, 0.96f), FontStyles.Bold, TextAlignmentOptions.Center);
            SetResultRect(capTmp.rectTransform, 0f, 0.56f, 1f, 1f, 8f, 0f, -8f, -6f);

            var valTmp = CreateResultLabel(card.transform, val, 22f, valCol, FontStyles.Bold, TextAlignmentOptions.Center);
            SetResultRect(valTmp.rectTransform, 0f, 0f, 1f, 0.62f, 8f, 6f, -8f, 0f);
            return valTmp;
        }

        private static TextMeshProUGUI CreateResultLabel(Transform parent, string txt, float fontSize, Color col, FontStyles style, TextAlignmentOptions align)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 5; go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            FliporaLandscapeKit.ApplyDefaultFont(tmp);
            tmp.text = txt;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = fontSize;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = align;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchRect(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetResultRect(RectTransform rt, float ax0, float ay0, float ax1, float ay1, float ox0, float oy0, float ox1, float oy1)
        {
            SetRectAnchored(rt, ax0, ay0, ax1, ay1, ox0, oy0, ox1, oy1);
        }

        private static void SetRectAnchored(RectTransform rt, float ax0, float ay0, float ax1, float ay1, float ox0, float oy0, float ox1, float oy1)
        {
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.offsetMin = new Vector2(ox0, oy0);
            rt.offsetMax = new Vector2(ox1, oy1);
        }
    }
}
