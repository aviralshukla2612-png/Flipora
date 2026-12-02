import { Card, CardColor } from '../domain/card.types';
import { PlayerState } from '../domain/player-state';
import { DeckManager } from './deck-manager';
import { RuleValidator } from './rule-validator';
import { DotNetRandom } from './seeded-shuffle';

export interface AIMoveDecision {
  drewCard: boolean;
  cardToPlay: Card | null;
  chosenWildColor: CardColor;
  declaredUno: boolean;
  challengedPlayerIndex: number; // -1 if no challenge
}

/**
 * Automated test opponent AI that strictly plays legal moves, chooses optimal wild colors,
 * declares UNO, and challenges opponents who miss their declaration.
 */
export class SimpleAIPlayer {
  public static decideMove(
    aiPlayer: PlayerState,
    topDiscard: Card,
    activeColor: CardColor,
    deckManager: DeckManager,
    allPlayers: PlayerState[],
    currentTime: number,
    rng?: DotNetRandom,
  ): AIMoveDecision {
    const decision: AIMoveDecision = {
      drewCard: false,
      cardToPlay: null,
      chosenWildColor: CardColor.Red,
      declaredUno: false,
      challengedPlayerIndex: -1,
    };

    const getRandom = () => (rng ? rng.nextDouble() : Math.random());

    // 1. Opportunistic UNO challenge: Check if any other player is challengeable
    for (let i = 0; i < allPlayers.length; i++) {
      if (i !== aiPlayer.seatIndex && allPlayers[i].isUnoChallengeable(currentTime)) {
        // 70% chance to notice and challenge
        if (getRandom() < 0.7) {
          decision.challengedPlayerIndex = i;
          break;
        }
      }
    }

    // 2. Find playable cards in hand
    const playable = RuleValidator.getPlayableCards(aiPlayer.hand, topDiscard, activeColor);

    if (playable.length > 0) {
      decision.cardToPlay = this.selectBestCard(playable);
    } else {
      // Must draw a card
      decision.drewCard = true;
      const drawn = deckManager.draw();
      if (drawn) {
        aiPlayer.addCard(drawn);
        // Check if drawn card can be played immediately
        if (RuleValidator.canPlayCard(drawn, topDiscard, activeColor, aiPlayer.hand)) {
          decision.cardToPlay = drawn;
        }
      }
    }

    // 3. If playing a card, decide Wild color and UNO declaration
    if (decision.cardToPlay) {
      if (decision.cardToPlay.color === CardColor.Wild) {
        decision.chosenWildColor = this.determineBestColor(aiPlayer.hand);
      }

      // If playing this card leaves 1 card in hand, declare UNO (85% chance)
      if (aiPlayer.cardCount - 1 === 1) {
        decision.declaredUno = getRandom() < 0.85;
      }
    }

    return decision;
  }

  private static selectBestCard(playable: Card[]): Card {
    // Priority:
    // 1. Action cards (+2, Skip, Reverse) to attack opponents
    // 2. High point number cards
    // 3. Normal number cards
    // 4. Wild cards (save for emergencies)
    return [...playable].sort((a, b) => {
      const getPriority = (c: Card) => {
        if (c.color === CardColor.Wild) return 1; // lowest priority
        if (c.pointValue === 20) return 4; // action card highest priority
        return 2 + c.pointValue / 10; // higher number higher priority
      };
      return getPriority(b) - getPriority(a);
    })[0];
  }

  private static determineBestColor(hand: Card[]): CardColor {
    const counts = {
      [CardColor.Red]: 0,
      [CardColor.Yellow]: 0,
      [CardColor.Green]: 0,
      [CardColor.Blue]: 0,
    };

    for (const card of hand) {
      if (card.color !== CardColor.Wild && counts[card.color] !== undefined) {
        counts[card.color]++;
      }
    }

    let maxColor = CardColor.Red;
    let maxCount = -1;

    for (const [col, count] of Object.entries(counts)) {
      if (count > maxCount) {
        maxCount = count;
        maxColor = col as CardColor;
      }
    }

    return maxColor;
  }
}
