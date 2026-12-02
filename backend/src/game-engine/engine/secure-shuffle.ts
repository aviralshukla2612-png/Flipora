import * as crypto from 'crypto';
import { Card } from '../domain/card.types';

/**
 * Shuffles an array of cards in-place using Node.js crypto.randomInt (CSPRNG).
 * Produces an unbiased Fisher-Yates permutation.
 */
export function secureShuffle(cards: Card[]): void {
  for (let i = cards.length - 1; i > 0; i--) {
    const k = crypto.randomInt(0, i + 1);
    const temp = cards[i];
    cards[i] = cards[k];
    cards[k] = temp;
  }
}
