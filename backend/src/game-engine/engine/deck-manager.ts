import { Card, CardType } from '../domain/card.types';
import { generateStandardDeck } from './deck-generator';
import { secureShuffle } from './secure-shuffle';
import { DotNetRandom, seededShuffle } from './seeded-shuffle';

/**
 * Manages the 108-card deck, shuffling (CSPRNG or deterministic), drawing,
 * and recycling the discard pile when the draw pile is depleted.
 */
export class DeckManager {
  private readonly _drawPile: Card[] = [];
  private readonly _discardPile: Card[] = [];
  private readonly _rng: DotNetRandom | null = null;

  constructor(seed?: number) {
    if (seed !== undefined) {
      this._rng = new DotNetRandom(seed);
    }
    this.generateStandardDeck();
  }

  public get drawPileCount(): number {
    return this._drawPile.length;
  }

  public get discardPileCount(): number {
    return this._discardPile.length;
  }

  public get topDiscard(): Card | null {
    return this._discardPile.length > 0 ? this._discardPile[this._discardPile.length - 1] : null;
  }

  public generateStandardDeck(): void {
    this._drawPile.length = 0;
    this._discardPile.length = 0;
    const cards = generateStandardDeck();
    this._drawPile.push(...cards);
  }

  public shuffle(): void {
    if (this._rng) {
      seededShuffle(this._drawPile, this._rng);
    } else {
      secureShuffle(this._drawPile);
    }
  }

  public draw(): Card | null {
    if (this._drawPile.length === 0) {
      this.recycleDiscardIntoDraw();
    }

    if (this._drawPile.length === 0) {
      // Edge case: all cards are held in hands
      return null;
    }

    return this._drawPile.pop() ?? null;
  }

  public dealHand(count: number): Card[] {
    const hand: Card[] = [];
    for (let i = 0; i < count; i++) {
      const card = this.draw();
      if (card) {
        hand.push(card);
      }
    }
    return hand;
  }

  public discard(card: Card | null | undefined): void {
    if (card) {
      this._discardPile.push(card);
    }
  }

  public initializeFirstDiscard(): Card | null {
    // Official Rule: Turn over top card of draw pile.
    // If it's a Wild Draw Four, return it to deck, shuffle, and draw again.
    while (true) {
      const card = this.draw();
      if (!card) return null;

      if (card.type === CardType.WildDrawFour) {
        this._drawPile.unshift(card);
        this.shuffle();
      } else {
        this.discard(card);
        return card;
      }
    }
  }

  public recycleDiscardIntoDraw(): void {
    if (this._discardPile.length <= 1) {
      return; // Cannot recycle if 0 or only 1 top card
    }

    // Preserve the top card on the discard pile
    const activeTop = this._discardPile.pop()!;

    // Move all remaining discard cards back into the draw pile
    this._drawPile.push(...this._discardPile);
    this._discardPile.length = 0;

    // Restore top discard
    this._discardPile.push(activeTop);

    // Shuffle newly recycled draw pile
    this.shuffle();
  }
}
