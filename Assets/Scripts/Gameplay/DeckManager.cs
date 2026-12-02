using System;
using System.Collections.Generic;

namespace Flipora.Gameplay
{
    /// <summary>
    /// Manages the 108-card deck generation, Fisher-Yates shuffle, draw operations,
    /// and recycling of the discard pile when the draw deck is depleted.
    /// </summary>
    public class DeckManager
    {
        private readonly List<CardData> _drawPile = new List<CardData>();
        private readonly List<CardData> _discardPile = new List<CardData>();
        private readonly System.Random _random;

        public int DrawPileCount => _drawPile.Count;
        public int DiscardPileCount => _discardPile.Count;
        public CardData TopDiscard => _discardPile.Count > 0 ? _discardPile[_discardPile.Count - 1] : null;

        public DeckManager(int? seed = null, int playerCount = 4)
        {
            _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            int deckCount = Math.Max(1, (int)Math.Ceiling((Math.Max(2, playerCount) * 8 + 24) / 108.0));
            GenerateStandardDeck(deckCount);
        }

        public void GenerateStandardDeck()
        {
            GenerateStandardDeck(1);
        }

        public void GenerateStandardDeck(int deckCount)
        {
            _drawPile.Clear();
            _discardPile.Clear();

            CardColor[] standardColors = new[] { CardColor.Red, CardColor.Yellow, CardColor.Green, CardColor.Blue };
            int cardUid = 1;
            int copies = Math.Max(1, deckCount);

            for (int d = 0; d < copies; d++)
            {
                foreach (var col in standardColors)
                {
                    // One '0' card per color
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_0", col, CardType.Number, 0, 0));

                    // Two of each '1' through '9' per color
                    for (int num = 1; num <= 9; num++)
                    {
                        _drawPile.Add(new CardData($"card_{cardUid++}_{col}_{num}_a", col, CardType.Number, num, num));
                        _drawPile.Add(new CardData($"card_{cardUid++}_{col}_{num}_b", col, CardType.Number, num, num));
                    }

                    // Two Skip cards per color
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_skip_a", col, CardType.Skip, -1, 20));
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_skip_b", col, CardType.Skip, -1, 20));

                    // Two Reverse cards per color
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_rev_a", col, CardType.Reverse, -1, 20));
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_rev_b", col, CardType.Reverse, -1, 20));

                    // Two Draw Two cards per color
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_draw2_a", col, CardType.DrawTwo, -1, 20));
                    _drawPile.Add(new CardData($"card_{cardUid++}_{col}_draw2_b", col, CardType.DrawTwo, -1, 20));
                }

                // Four Wild cards
                for (int i = 1; i <= 4; i++)
                {
                    _drawPile.Add(new CardData($"card_{cardUid++}_wild_{i}", CardColor.Wild, CardType.Wild, -1, 50));
                }

                // Four Wild Draw Four cards
                for (int i = 1; i <= 4; i++)
                {
                    _drawPile.Add(new CardData($"card_{cardUid++}_wild4_{i}", CardColor.Wild, CardType.WildDrawFour, -1, 50));
                }
            }

            if (copies == 1 && _drawPile.Count != 108)
            {
                throw new InvalidOperationException($"Standard deck must contain exactly 108 cards, but generated {_drawPile.Count}!");
            }
        }

        public void Shuffle()
        {
            // Fisher-Yates shuffle
            for (int i = _drawPile.Count - 1; i > 0; i--)
            {
                int k = _random.Next(i + 1);
                var temp = _drawPile[i];
                _drawPile[i] = _drawPile[k];
                _drawPile[k] = temp;
            }
        }

        public CardData Draw()
        {
            if (_drawPile.Count == 0)
            {
                RecycleDiscardIntoDraw();
            }

            if (_drawPile.Count == 0)
            {
                // Edge case: all cards are held in hands
                return null;
            }

            CardData card = _drawPile[_drawPile.Count - 1];
            _drawPile.RemoveAt(_drawPile.Count - 1);
            return card;
        }

        public List<CardData> DealHand(int count)
        {
            var hand = new List<CardData>(count);
            for (int i = 0; i < count; i++)
            {
                var card = Draw();
                if (card != null)
                {
                    hand.Add(card);
                }
            }
            return hand;
        }

        public void Discard(CardData card)
        {
            if (card != null)
            {
                _discardPile.Add(card);
            }
        }

        public void ConfigureOnlineSync(CardData topDiscard, int estimatedDrawCount = 60)
        {
            _drawPile.Clear();
            _discardPile.Clear();
            if (topDiscard != null) _discardPile.Add(topDiscard);
            for (int i = 0; i < Math.Max(1, estimatedDrawCount); i++)
            {
                _drawPile.Add(new CardData($"sync_ph_{i}", CardColor.Red, CardType.Number, 0, 0));
            }
        }

        public void SetTopDiscardForSync(CardData card, int drawPileCount = -1)
        {
            if (card != null) _discardPile.Add(card);
            if (drawPileCount >= 0)
            {
                while (_drawPile.Count > drawPileCount) _drawPile.RemoveAt(_drawPile.Count - 1);
                while (_drawPile.Count < drawPileCount) _drawPile.Add(new CardData($"sync_ph_{_drawPile.Count}", CardColor.Red, CardType.Number, 0, 0));
            }
        }

        public CardData InitializeFirstDiscard()
        {
            // Official Rule: Turn over top card of draw pile.
            // If it's a Wild Draw Four, return it to deck, shuffle, and draw again.
            while (true)
            {
                CardData card = Draw();
                if (card == null) return null;

                if (card.Type == CardType.WildDrawFour)
                {
                    _drawPile.Insert(0, card);
                    Shuffle();
                }
                else
                {
                    Discard(card);
                    return card;
                }
            }
        }

        private void RecycleDiscardIntoDraw()
        {
            if (_discardPile.Count <= 1)
                return; // Nothing to recycle, keep top discard card

            CardData topCard = _discardPile[_discardPile.Count - 1];
            _discardPile.RemoveAt(_discardPile.Count - 1);

            _drawPile.AddRange(_discardPile);
            _discardPile.Clear();
            _discardPile.Add(topCard);

            Shuffle();
        }
    }
}
