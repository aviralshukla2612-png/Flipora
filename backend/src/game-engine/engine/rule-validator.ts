import { Card, CardColor, CardType } from '../domain/card.types';

/**
 * Pure functional rules validator for FLIPORA card legality.
 * Determines whether a card can be legally played onto the discard pile.
 */
export class RuleValidator {
  public static canPlayCard(
    card: Card | null | undefined,
    topDiscard: Card | null | undefined,
    activeColor: CardColor,
    playerHand?: Card[],
    checkWildDrawFourBluff: boolean = false,
  ): boolean {
    if (!card || !topDiscard) {
      return false;
    }

    // 1. Wild cards are universally playable
    if (card.type === CardType.Wild) {
      return true;
    }

    if (card.type === CardType.WildDrawFour) {
      if (!checkWildDrawFourBluff || !playerHand) {
        return true;
      }

      // Strict official rule: Can only play Wild Draw Four if holding no cards matching active color
      for (const handCard of playerHand) {
        if (handCard.id !== card.id && handCard.color === activeColor) {
          return false; // Bluffing: player holds a card of active color
        }
      }
      return true;
    }

    // 2. Matching active color is always legal
    if (card.color === activeColor) {
      return true;
    }

    // 3. Matching face number is legal (e.g., Yellow 7 on Red 7)
    if (
      card.type === CardType.Number &&
      topDiscard.type === CardType.Number &&
      card.numberValue === topDiscard.numberValue
    ) {
      return true;
    }

    // 4. Matching action symbol is legal (e.g., Blue Skip on Red Skip, Green +2 on Yellow +2)
    if (card.type !== CardType.Number && card.type === topDiscard.type) {
      return true;
    }

    return false;
  }

  public static getPlayableCards(
    hand: Card[] | null | undefined,
    topDiscard: Card | null | undefined,
    activeColor: CardColor,
  ): Card[] {
    const validCards: Card[] = [];
    if (!hand || !topDiscard) return validCards;

    for (const card of hand) {
      if (this.canPlayCard(card, topDiscard, activeColor, hand)) {
        validCards.push(card);
      }
    }
    return validCards;
  }
}
