import { Card, CardColor, CardType } from '../domain/card.types';
import { PlayerState } from '../domain/player-state';
import { MatchRuleConfig } from '../domain/match-rule-config';
import { TurnManager } from './turn-manager';
import { DeckManager } from './deck-manager';

export interface CardEffectResult {
  newActiveColor: CardColor;
  affectedPlayerIndex: number;
  penaltyCardsDrawn: number;
  nextPlayerIndex: number;
  description: string;
}

/**
 * Executes card special effects: Skip, Reverse, Draw Two, Wild, and Wild Draw Four.
 * Returns structured result and updates turn order and penalty card distributions.
 */
export class CardEffectResolver {
  public static resolve(
    playedCard: Card,
    chosenWildColor: CardColor,
    turnManager: TurnManager,
    deckManager: DeckManager,
    players: PlayerState[],
    _config: MatchRuleConfig,
  ): CardEffectResult {
    const result: CardEffectResult = {
      newActiveColor: playedCard.color === CardColor.Wild ? chosenWildColor : playedCard.color,
      affectedPlayerIndex: -1,
      penaltyCardsDrawn: 0,
      nextPlayerIndex: -1,
      description: '',
    };

    switch (playedCard.type) {
      case CardType.Number:
        result.nextPlayerIndex = turnManager.advanceTurn(1);
        result.description = `Normal play. Turn passed to player ${result.nextPlayerIndex}.`;
        break;

      case CardType.Skip: {
        const skippedPlayer = turnManager.getNextPlayerIndex(1);
        result.affectedPlayerIndex = skippedPlayer;
        result.nextPlayerIndex = turnManager.advanceTurn(2);
        result.description = `${players[skippedPlayer].name} was SKIPPED!`;
        break;
      }

      case CardType.Reverse: {
        turnManager.reverseDirection();
        if (turnManager.totalPlayers === 2) {
          // In 2 players, reverse acts like a skip
          result.nextPlayerIndex = turnManager.advanceTurn(2);
          result.description = 'REVERSE (2-Player: skipped opponent)!';
        } else {
          result.nextPlayerIndex = turnManager.advanceTurn(1);
          result.description = `REVERSE! Direction changed to ${turnManager.isClockwise ? 'Clockwise' : 'Counter-Clockwise'}.`;
        }
        break;
      }

      case CardType.DrawTwo: {
        const targetDraw2 = turnManager.getNextPlayerIndex(1);
        result.affectedPlayerIndex = targetDraw2;
        result.penaltyCardsDrawn = 2;
        for (let i = 0; i < 2; i++) {
          const card = deckManager.draw();
          if (card) players[targetDraw2].addCard(card);
        }
        // Next player drew 2 and loses their turn
        result.nextPlayerIndex = turnManager.advanceTurn(2);
        result.description = `${players[targetDraw2].name} drew 2 cards and was skipped!`;
        break;
      }

      case CardType.Wild:
        result.newActiveColor = chosenWildColor;
        result.nextPlayerIndex = turnManager.advanceTurn(1);
        result.description = `WILD! Active color changed to ${chosenWildColor}.`;
        break;

      case CardType.WildDrawFour: {
        result.newActiveColor = chosenWildColor;
        const targetDraw4 = turnManager.getNextPlayerIndex(1);
        result.affectedPlayerIndex = targetDraw4;
        result.penaltyCardsDrawn = 4;
        for (let i = 0; i < 4; i++) {
          const card = deckManager.draw();
          if (card) players[targetDraw4].addCard(card);
        }
        // Next player drew 4 and loses their turn
        result.nextPlayerIndex = turnManager.advanceTurn(2);
        result.description = `WILD DRAW FOUR! Active color: ${chosenWildColor}. ${players[targetDraw4].name} drew 4 cards and was skipped!`;
        break;
      }
    }

    return result;
  }
}
