#pragma warning disable 0649, 0169
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Flipora.UI.Gameplay
{
    /// <summary>
    /// Manages the player's fanned hand of cards.
    /// Positions and rotates cards along an arc with 176 px envelope and selection lift.
    /// </summary>
    public class PlayerHandView : MonoBehaviour
    {
        [SerializeField] internal List<CardView> _cards = new List<CardView>();

        public event Action<CardView> OnCardSelected;
        public event Action<CardView> OnCardPlayRequested;

        public CardView SelectedCard { get; private set; }
        public Flipora.Gameplay.CardData SelectedCardData => SelectedCard?.BoundData;
        public IReadOnlyList<CardView> Cards => _cards;

        private readonly HashSet<CardView> _registeredCards = new HashSet<CardView>();

        private void Awake()
        {
            // Immediately hide initial editor placeholder cards at runtime and register clicks idempotently
            ClearHand();
            RegisterCards();
        }

        public void ClearHand()
        {
            ClearSelection();
            foreach (var card in _cards)
            {
                if (card != null)
                {
                    card.SetSelected(false);
                    card.SetPlayableHighlight(false, false);
                    card.gameObject.SetActive(false);
                }
            }
        }

        public void HideAllCards() => ClearHand();

        public void PrepareForDeal(int expectedCount)
        {
            ClearHand();
            EnsureCardPoolSize(expectedCount);
        }

        public void EnsureCardPoolSize(int requiredCount)
        {
            while (_cards.Count < requiredCount && _cards.Count > 0)
            {
                var template = _cards[0];
                if (template != null)
                {
                    var newCardObj = Instantiate(template.gameObject, template.transform.parent);
                    newCardObj.name = $"Card_Dynamic_{_cards.Count}";
                    newCardObj.SetActive(false);
                    var newCardView = newCardObj.GetComponent<CardView>();
                    if (newCardView != null)
                    {
                        newCardView.SetSelected(false);
                        newCardView.SetPlayableHighlight(false, false);
                        RegisterCard(newCardView);
                        _cards.Add(newCardView);
                    }
                    else
                    {
                        Destroy(newCardObj);
                        break;
                    }
                }
                else
                {
                    break;
                }
            }
        }

        public void RevealDealtCard(int index, Flipora.Gameplay.CardData data)
        {
            if (data == null || index < 0) return;
            EnsureCardPoolSize(index + 1);

            if (index < _cards.Count && _cards[index] != null)
            {
                var card = _cards[index];
                card.gameObject.SetActive(true);
                card.SetupFromData(data);
                card.SetPlayableHighlight(false, false);
            }

            RecalculateFanning(Mathf.Min(index + 1, _cards.Count));
        }

        public void RevealCardAt(int index, Flipora.Gameplay.CardData cardData, int currentVisibleCount = -1)
        {
            if (cardData == null || index < 0) return;
            EnsureCardPoolSize(index + 1);

            if (index < _cards.Count && _cards[index] != null)
            {
                var card = _cards[index];
                card.gameObject.SetActive(true);
                card.SetupFromData(cardData);
                card.SetPlayableHighlight(false, false);
            }

            int visibleCount = currentVisibleCount > 0 ? currentVisibleCount : (index + 1);
            RecalculateFanning(Mathf.Min(visibleCount, _cards.Count));
        }

        private void Start()
        {
            RegisterCards();
        }

        public void PopulateCards(IReadOnlyList<Flipora.Gameplay.CardData> handCards)
        {
            ClearSelection();
            if (handCards == null) return;

            int count = handCards.Count;
            EnsureCardPoolSize(count);

            // Activate or deactivate card objects to match hand count
            for (int i = 0; i < _cards.Count; i++)
            {
                if (i < count)
                {
                    _cards[i].gameObject.SetActive(true);
                    _cards[i].SetupFromData(handCards[i]);
                }
                else
                {
                    _cards[i].gameObject.SetActive(false);
                }
            }

            RecalculateFanning(Mathf.Min(count, _cards.Count));
        }

        public void RecalculateFanning(int activeCount)
        {
            if (activeCount <= 0) return;

            // Generous, breathable card spacing so numerals, symbols, and actions are clearly readable
            float cardSpacing = (activeCount <= 1) ? 0f : Mathf.Clamp(760f / (activeCount - 1), 95f, 120f);
            float totalWidth = (activeCount - 1) * cardSpacing;
            float stepX = cardSpacing;
            float startX = -totalWidth / 2f;
            float mid = (activeCount - 1) / 2f;

            for (int i = 0; i < activeCount; i++)
            {
                var card = _cards[i];
                if (card == null) continue;

                // Ensure clean left-to-right stacking order
                card.transform.SetSiblingIndex(i);

                float norm = (activeCount > 1) ? (i - mid) / mid : 0f;
                float rot = -norm * 4.5f; // Gentle 4.5 deg subtle fanning rotation
                float posX = startX + (i * stepX);
                float posY = -Mathf.Abs(norm) * 8f; // Subtle 8px natural card arc

                RectTransform rect = card.transform as RectTransform;
                if (rect != null)
                {
                    Vector2 basePos = new Vector2(posX, posY);
                    card.SetOriginalTransform(basePos, rot);
                    rect.anchoredPosition = basePos;
                    rect.localEulerAngles = new Vector3(0f, 0f, rot);
                }
            }

            // If a card is currently selected, bring it to the very front and preserve selection lift
            if (SelectedCard != null)
            {
                SelectedCard.transform.SetAsLastSibling();
                SelectedCard.SetSelected(true);
            }
        }

        private void RegisterCard(CardView card)
        {
            if (card != null && _registeredCards.Add(card))
            {
                card.OnCardClicked += HandleCardClicked;
            }
        }

        public void RegisterCards()
        {
            foreach (var card in _cards)
            {
                RegisterCard(card);
            }
        }

        private void HandleCardClicked(CardView clickedCard)
        {
            if (SelectedCard == clickedCard)
            {
                // Double-tap on selected card -> Trigger direct play to table!
                OnCardPlayRequested?.Invoke(clickedCard);
                return;
            }

            // Deselect previous card and restore its sibling index
            if (SelectedCard != null)
            {
                SelectedCard.SetSelected(false);
                int prevIdx = _cards.IndexOf(SelectedCard);
                if (prevIdx >= 0) SelectedCard.transform.SetSiblingIndex(prevIdx);
            }

            SelectedCard = clickedCard;
            SelectedCard.SetSelected(true);
            SelectedCard.transform.SetAsLastSibling(); // Bring selected card to front!

            OnCardSelected?.Invoke(SelectedCard);
        }

        public void ClearSelection()
        {
            if (SelectedCard != null)
            {
                SelectedCard.SetSelected(false);
                int idx = _cards.IndexOf(SelectedCard);
                if (idx >= 0) SelectedCard.transform.SetSiblingIndex(idx);
                SelectedCard = null;
            }
        }

        public void UpdatePlayableHighlights(Flipora.Gameplay.CardData topDiscard, Flipora.Gameplay.CardColor activeColor, bool isHumanTurn)
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card != null && card.gameObject.activeSelf && card.BoundData != null)
                {
                    bool isPlayable = isHumanTurn && topDiscard != null &&
                        Flipora.Gameplay.RuleValidator.CanPlayCard(card.BoundData, topDiscard, activeColor, null, true);
                    card.SetPlayableHighlight(isPlayable, isHumanTurn);
                }
            }
        }
    }
}
