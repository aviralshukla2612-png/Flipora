using System.Collections.Generic;

namespace Flipora.Gameplay
{
    /// <summary>
    /// Pure functional rules validator for FLIPORA card legality.
    /// Determines whether a card can be legally played onto the discard pile.
    /// </summary>
    public static class RuleValidator
    {
        public static bool CanPlayCard(CardData card, CardData topDiscard, CardColor activeColor, IReadOnlyList<CardData> playerHand = null, bool checkWildDrawFourBluff = false)
        {
            if (card == null || topDiscard == null)
                return false;

            // 1. Wild cards are universally playable
            if (card.Type == CardType.Wild)
                return true;

            if (card.Type == CardType.WildDrawFour)
            {
                if (!checkWildDrawFourBluff || playerHand == null)
                    return true;

                // Strict Mattel rule: Can only play Wild Draw Four if holding no cards matching active color or regular Wild
                foreach (var handCard in playerHand)
                {
                    if (handCard != card && (handCard.Color == activeColor || handCard.Type == CardType.Wild))
                        return false; // Bluffing: player holds active color or regular Wild
                }
                return true;
            }

            // 2. Matching active color is always legal
            if (card.Color == activeColor)
                return true;

            // 3. Matching face number is legal (e.g., Yellow 7 on Red 7)
            if (card.Type == CardType.Number && topDiscard.Type == CardType.Number && card.NumberValue == topDiscard.NumberValue)
                return true;

            // 4. Matching action symbol is legal (e.g., Blue Skip on Red Skip, Green +2 on Yellow +2)
            if (card.Type != CardType.Number && card.Type == topDiscard.Type)
                return true;

            return false;
        }

        public static List<CardData> GetPlayableCards(IReadOnlyList<CardData> hand, CardData topDiscard, CardColor activeColor)
        {
            var validCards = new List<CardData>();
            if (hand == null || topDiscard == null) return validCards;

            foreach (var card in hand)
            {
                if (CanPlayCard(card, topDiscard, activeColor, hand))
                {
                    validCards.Add(card);
                }
            }
            return validCards;
        }
    }
}
