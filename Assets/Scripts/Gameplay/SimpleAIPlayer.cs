using System;
using System.Collections.Generic;

namespace Flipora.Gameplay
{
    public struct AIMoveDecision
    {
        public bool DrewCard;
        public CardData CardToPlay;
        public CardColor ChosenWildColor;
        public bool DeclaredUno;
        public int ChallengedPlayerIndex; // -1 if no challenge
    }

    /// <summary>
    /// Intelligent rule-based opponent AI supporting Easy, Medium, and Hard difficulty levels.
    /// Strictly plays legal moves, evaluates board state without peeking at hidden opponent hands,
    /// declares UNO, and opportunistic challenges.
    /// </summary>
    public static class SimpleAIPlayer
    {
        private static readonly System.Random s_random = new System.Random();

        public static AIMoveDecision DecideMove(
            PlayerData aiPlayer,
            CardData topDiscard,
            CardColor activeColor,
            DeckManager deckManager,
            IReadOnlyList<PlayerData> allPlayers,
            float currentTime,
            TurnManager turnManager = null,
            System.Random rngOverride = null)
        {
            var rng = rngOverride ?? s_random;
            BotDifficulty difficulty = aiPlayer?.Difficulty ?? BotDifficulty.Medium;

            AIMoveDecision decision = new AIMoveDecision
            {
                DrewCard = false,
                CardToPlay = null,
                ChosenWildColor = CardColor.Red,
                DeclaredUno = false,
                ChallengedPlayerIndex = -1
            };

            // 1. Opportunistic UNO challenge based on difficulty
            float challengeChance = difficulty switch
            {
                BotDifficulty.Easy => 0.35f,
                BotDifficulty.Medium => 0.70f,
                BotDifficulty.Hard => 0.95f,
                _ => 0.70f
            };

            for (int i = 0; i < allPlayers.Count; i++)
            {
                if (i != aiPlayer.SeatIndex && allPlayers[i] != null && !allPlayers[i].IsFinished && allPlayers[i].IsUnoChallengeable(currentTime))
                {
                    if (rng.NextDouble() < challengeChance)
                    {
                        decision.ChallengedPlayerIndex = i;
                        break;
                    }
                }
            }

            // 2. Find playable cards in hand
            var playable = RuleValidator.GetPlayableCards(aiPlayer.Hand, topDiscard, activeColor);

            if (playable.Count > 0)
            {
                decision.CardToPlay = SelectCardByDifficulty(difficulty, playable, aiPlayer.Hand, topDiscard, activeColor, allPlayers, aiPlayer.SeatIndex, turnManager, rng);
            }
            else
            {
                // Must draw a card
                decision.DrewCard = true;
                var drawn = deckManager.Draw();
                if (drawn != null)
                {
                    aiPlayer.AddCard(drawn);
                    // Check if drawn card can be played immediately
                    if (RuleValidator.CanPlayCard(drawn, topDiscard, activeColor, aiPlayer.Hand))
                    {
                        decision.CardToPlay = drawn;
                    }
                }
            }

            // 3. If playing a card, decide Wild color and UNO declaration
            if (decision.CardToPlay != null)
            {
                if (decision.CardToPlay.Color == CardColor.Wild)
                {
                    decision.ChosenWildColor = DetermineWildColor(difficulty, aiPlayer.Hand, rng);
                }

                // UNO declaration chance based on difficulty
                float unoChance = difficulty switch
                {
                    BotDifficulty.Easy => 0.60f,
                    BotDifficulty.Medium => 0.85f,
                    BotDifficulty.Hard => 0.98f,
                    _ => 0.85f
                };

                // If playing this card leaves 1 card in hand, declare UNO
                if (aiPlayer.CardCount - 1 == 1)
                {
                    decision.DeclaredUno = rng.NextDouble() < unoChance;
                }
            }

            return decision;
        }

        private static CardData SelectCardByDifficulty(
            BotDifficulty difficulty,
            List<CardData> playable,
            List<CardData> hand,
            CardData topDiscard,
            CardColor activeColor,
            IReadOnlyList<PlayerData> allPlayers,
            int botSeatIndex,
            TurnManager turnManager,
            System.Random rng)
        {
            if (playable.Count == 1) return playable[0];

            switch (difficulty)
            {
                case BotDifficulty.Easy:
                    // 40% chance to pick a random legal card, otherwise simple high card
                    if (rng.NextDouble() < 0.40)
                    {
                        return playable[rng.Next(playable.Count)];
                    }
                    return SelectMediumCard(playable);

                case BotDifficulty.Hard:
                    return SelectHardCard(playable, hand, topDiscard, activeColor, allPlayers, botSeatIndex, turnManager);

                case BotDifficulty.Medium:
                default:
                    return SelectMediumCard(playable);
            }
        }

        private static CardData SelectMediumCard(List<CardData> playable)
        {
            CardData bestAction = null;
            CardData bestNumber = null;
            CardData bestWild = null;

            foreach (var card in playable)
            {
                if (card.Type == CardType.DrawTwo || card.Type == CardType.Skip || card.Type == CardType.Reverse)
                {
                    if (bestAction == null || card.PointValue > bestAction.PointValue)
                        bestAction = card;
                }
                else if (card.Type == CardType.Number)
                {
                    if (bestNumber == null || card.NumberValue > bestNumber.NumberValue)
                        bestNumber = card;
                }
                else if (card.Color == CardColor.Wild)
                {
                    if (bestWild == null || card.Type == CardType.Wild) // Prefer basic Wild before Wild+4
                        bestWild = card;
                }
            }

            if (bestAction != null) return bestAction;
            if (bestNumber != null) return bestNumber;
            return bestWild ?? playable[0];
        }

        private static CardData SelectHardCard(
            List<CardData> playable,
            List<CardData> hand,
            CardData topDiscard,
            CardColor activeColor,
            IReadOnlyList<PlayerData> allPlayers,
            int botSeatIndex,
            TurnManager turnManager)
        {
            int totalPlayers = allPlayers?.Count ?? 4;
            bool isClockwise = turnManager?.IsClockwise ?? true;
            int direction = isClockwise ? 1 : -1;

            int nextSeat = (turnManager != null)
                ? turnManager.GetNextPlayerIndex(1)
                : ((botSeatIndex + direction) % totalPlayers + totalPlayers) % totalPlayers;

            int prevSeat = ((botSeatIndex - direction) % totalPlayers + totalPlayers) % totalPlayers;
            if (allPlayers != null && allPlayers.Count > 1)
            {
                for (int s = 1; s < allPlayers.Count; s++)
                {
                    int candidate = ((botSeatIndex - direction * s) % totalPlayers + totalPlayers) % totalPlayers;
                    if (allPlayers[candidate] != null && !allPlayers[candidate].IsFinished)
                    {
                        prevSeat = candidate;
                        break;
                    }
                }
            }

            int activeCount = turnManager != null ? turnManager.GetActivePlayerCount() : totalPlayers;
            int nextPlayerCardCount = (allPlayers != null && nextSeat < allPlayers.Count) ? allPlayers[nextSeat].CardCount : 7;
            int prevPlayerCardCount = (allPlayers != null && prevSeat < allPlayers.Count) ? allPlayers[prevSeat].CardCount : 7;

            // CRITICAL THREAT: Next player is near winning (<= 2 cards)
            if (nextPlayerCardCount <= 2)
            {
                // 1. Attack next player with Draw Two or Wild Draw Four
                foreach (var c in playable)
                {
                    if (c.Type == CardType.DrawTwo) return c;
                }
                foreach (var c in playable)
                {
                    if (c.Type == CardType.WildDrawFour) return c;
                }
                // 2. Skip next player
                foreach (var c in playable)
                {
                    if (c.Type == CardType.Skip) return c;
                }
                // 3. Reverse direction away from next player (if 3+ active players and prev player is less dangerous)
                if (activeCount > 2 && prevPlayerCardCount > nextPlayerCardCount)
                {
                    foreach (var c in playable)
                    {
                        if (c.Type == CardType.Reverse) return c;
                    }
                }
            }

            // Normal Strategic Play:
            // Prefer color that bot holds the most of to build momentum
            CardColor bestSuit = DetermineBestColor(hand);

            CardData bestColorAction = null;
            CardData bestColorNumber = null;
            CardData otherAction = null;
            CardData otherNumber = null;
            CardData wildCard = null;
            CardData wild4Card = null;

            foreach (var card in playable)
            {
                if (card.Color == CardColor.Wild)
                {
                    if (card.Type == CardType.Wild) wildCard = card;
                    else wild4Card = card;
                    continue;
                }

                bool matchesBestSuit = card.Color == bestSuit;

                if (card.Type == CardType.DrawTwo || card.Type == CardType.Skip || card.Type == CardType.Reverse)
                {
                    if (matchesBestSuit)
                    {
                        if (bestColorAction == null || card.PointValue > bestColorAction.PointValue)
                            bestColorAction = card;
                    }
                    else
                    {
                        if (otherAction == null || card.PointValue > otherAction.PointValue)
                            otherAction = card;
                    }
                }
                else if (card.Type == CardType.Number)
                {
                    if (matchesBestSuit)
                    {
                        if (bestColorNumber == null || card.NumberValue > bestColorNumber.NumberValue)
                            bestColorNumber = card;
                    }
                    else
                    {
                        if (otherNumber == null || card.NumberValue > otherNumber.NumberValue)
                            otherNumber = card;
                    }
                }
            }

            // Priority chain for Hard bot:
            // 1. Color action matching best suit
            if (bestColorAction != null) return bestColorAction;
            // 2. High number card matching best suit
            if (bestColorNumber != null) return bestColorNumber;
            // 3. Other action cards
            if (otherAction != null) return otherAction;
            // 4. Other number cards (high to low points)
            if (otherNumber != null) return otherNumber;
            // 5. Basic Wild
            if (wildCard != null) return wildCard;
            // 6. Wild Draw 4 (held until last unless forced)
            if (wild4Card != null) return wild4Card;

            return playable[0];
        }

        private static CardColor DetermineWildColor(BotDifficulty difficulty, List<CardData> hand, System.Random rng)
        {
            if (difficulty == BotDifficulty.Easy && rng.NextDouble() < 0.35)
            {
                // Easy bot occasionally picks a random color from hand
                var colors = new List<CardColor>();
                foreach (var c in hand)
                {
                    if (c.Color != CardColor.Wild && !colors.Contains(c.Color)) colors.Add(c.Color);
                }
                if (colors.Count > 0) return colors[rng.Next(colors.Count)];
            }

            return DetermineBestColor(hand);
        }

        public static CardColor DetermineBestColor(List<CardData> hand)
        {
            int red = 0, yellow = 0, green = 0, blue = 0;
            foreach (var card in hand)
            {
                switch (card.Color)
                {
                    case CardColor.Red: red++; break;
                    case CardColor.Yellow: yellow++; break;
                    case CardColor.Green: green++; break;
                    case CardColor.Blue: blue++; break;
                }
            }

            int max = red;
            CardColor best = CardColor.Red;

            if (yellow > max) { max = yellow; best = CardColor.Yellow; }
            if (green > max) { max = green; best = CardColor.Green; }
            if (blue > max) { max = blue; best = CardColor.Blue; }

            return best;
        }
    }
}
