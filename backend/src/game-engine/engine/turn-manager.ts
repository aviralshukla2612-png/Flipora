/**
 * Coordinates turn rotation, player skipping, and direction reversal.
 * Supports both 4-player classic table and 2-player duel rules.
 */
export class TurnManager {
  public readonly totalPlayers: number;
  public currentPlayerIndex: number;
  public isClockwise: boolean = true;

  constructor(totalPlayers: number = 4, startingPlayer: number = 0) {
    this.totalPlayers = totalPlayers;
    this.currentPlayerIndex = startingPlayer;
    this.isClockwise = true;
  }

  public getNextPlayerIndex(steps: number = 1): number {
    const direction = this.isClockwise ? 1 : -1;
    let next = (this.currentPlayerIndex + direction * steps) % this.totalPlayers;
    if (next < 0) next += this.totalPlayers;
    return next;
  }

  public advanceTurn(steps: number = 1): number {
    this.currentPlayerIndex = this.getNextPlayerIndex(steps);
    return this.currentPlayerIndex;
  }

  public reverseDirection(): void {
    if (this.totalPlayers === 2) {
      // Official 2-Player rule: Reverse acts like a Skip card (turn remains with player)
      return;
    }

    this.isClockwise = !this.isClockwise;
  }

  public setCurrentPlayer(index: number): void {
    this.currentPlayerIndex = index % this.totalPlayers;
  }
}
