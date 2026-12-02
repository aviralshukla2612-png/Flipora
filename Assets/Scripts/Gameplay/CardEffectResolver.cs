using System;
using System.Collections.Generic;

namespace Flipora.Gameplay
{
    public struct CardEffectResult
    {
        public CardColor NewActiveColor;
        public int AffectedPlayerIndex;
        public int PenaltyCardsDrawn;
        public int NextPlayerIndex;
        public string Description;
    }

    /// <summary>
    /// Executes card special effects: Skip, Reverse, Draw Two, Wild, and Wild Draw Four.
    /// Returns structured result and updates turn order and penalty card distributions.
    /// </summary>
    public static class CardEffectResolver
    {
        public static CardEffectResult Resolve(
            CardData playedCard,
            CardColor chosenWildColor,
            TurnManager turnManager,
            DeckManager deckManager,
            IReadOnlyList<PlayerData> players,
            MatchRuleConfig config)
        {
            CardEffectResult result = new CardEffectResult
            {
                NewActiveColor = playedCard.Color == CardColor.Wild ? chosenWildColor : playedCard.Color,
                AffectedPlayerIndex = -1,
                PenaltyCardsDrawn = 0,
                NextPlayerIndex = -1,
                Description = string.Empty
            };

            switch (playedCard.Type)
            {
                case CardType.Number:
                    result.NextPlayerIndex = turnManager.AdvanceTurn(1);
                    result.Description = $"Normal play. Turn passed to player {result.NextPlayerIndex}.";
                    break;

                case CardType.Skip:
                    int skippedPlayer = turnManager.GetNextPlayerIndex(1);
                    result.AffectedPlayerIndex = skippedPlayer;
                    result.NextPlayerIndex = turnManager.AdvanceTurn(2);
                    result.Description = $"{players[skippedPlayer].Name} was SKIPPED!";
                    break;

                case CardType.Reverse:
                    turnManager.ReverseDirection();
                    if (turnManager.GetActivePlayerCount() <= 2)
                    {
                        // In 2 active players, reverse acts like a skip
                        result.NextPlayerIndex = turnManager.AdvanceTurn(2);
                        result.Description = "REVERSE (2-Player: skipped opponent)!";
                    }
                    else
                    {
                        result.NextPlayerIndex = turnManager.AdvanceTurn(1);
                        result.Description = $"REVERSE! Direction changed to {(turnManager.IsClockwise ? "Clockwise" : "Counter-Clockwise")}.";
                    }
                    break;

                case CardType.DrawTwo:
                    int targetDraw2 = turnManager.GetNextPlayerIndex(1);
                    result.AffectedPlayerIndex = targetDraw2;
                    result.PenaltyCardsDrawn = 2;
                    for (int i = 0; i < 2; i++)
                    {
                        var card = deckManager.Draw();
                        if (card != null) players[targetDraw2].AddCard(card);
                    }
                    // Next player drew 2 and loses their turn
                    result.NextPlayerIndex = turnManager.AdvanceTurn(2);
                    result.Description = $"{players[targetDraw2].Name} drew 2 cards and was skipped!";
                    break;

                case CardType.Wild:
                    result.NewActiveColor = chosenWildColor;
                    result.NextPlayerIndex = turnManager.AdvanceTurn(1);
                    result.Description = $"WILD! Active color changed to {chosenWildColor}.";
                    break;

                case CardType.WildDrawFour:
                    result.NewActiveColor = chosenWildColor;
                    int targetDraw4 = turnManager.GetNextPlayerIndex(1);
                    result.AffectedPlayerIndex = targetDraw4;
                    result.PenaltyCardsDrawn = 4;
                    for (int i = 0; i < 4; i++)
                    {
                        var card = deckManager.Draw();
                        if (card != null) players[targetDraw4].AddCard(card);
                    }
                    // Next player drew 4 and loses their turn
                    result.NextPlayerIndex = turnManager.AdvanceTurn(2);
                    result.Description = $"WILD DRAW FOUR! Active color: {chosenWildColor}. {players[targetDraw4].Name} drew 4 cards and was skipped!";
                    break;
            }

            return result;
        }
    }
}
