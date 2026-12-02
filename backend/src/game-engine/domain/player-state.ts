import { Card } from './card.types';

export class PlayerState {
  public readonly seatIndex: number;
  public readonly name: string;
  public readonly isHuman: boolean;
  public readonly hand: Card[] = [];

  public unoDeclared: boolean = false;
  public unoChallengeExpiresAt: number = -1;

  constructor(seatIndex: number, name: string, isHuman: boolean = false) {
    this.seatIndex = seatIndex;
    this.name = name;
    this.isHuman = isHuman;
  }

  public get cardCount(): number {
    return this.hand.length;
  }

  public isUnoChallengeable(currentTime: number): boolean {
    return !this.unoDeclared && this.cardCount === 1 && currentTime <= this.unoChallengeExpiresAt;
  }

  public addCard(card: Card | null | undefined): void {
    if (card) {
      this.hand.push(card);
      // If player had 1 card and drew or received penalty, they are no longer at 1 card
      if (this.hand.length > 1) {
        this.unoDeclared = false;
        this.unoChallengeExpiresAt = -1;
      }
    }
  }

  public removeCard(card: Card | string): boolean {
    const id = typeof card === 'string' ? card : card.id;
    const index = this.hand.findIndex((c) => c.id === id);
    if (index !== -1) {
      this.hand.splice(index, 1);
      return true;
    }
    return false;
  }

  public hasCard(card: Card | string): boolean {
    const id = typeof card === 'string' ? card : card.id;
    return this.hand.some((c) => c.id === id);
  }

  public clearHand(): void {
    this.hand.length = 0;
    this.unoDeclared = false;
    this.unoChallengeExpiresAt = -1;
  }
}
