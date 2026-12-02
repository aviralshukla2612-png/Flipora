import { Card, CardColor, CardType } from '../domain/card.types';
import { PlayerState } from '../domain/player-state';
import { MatchRuleConfig, createDefaultMatchRuleConfig } from '../domain/match-rule-config';
import { DeckManager } from './deck-manager';
import { TurnManager } from './turn-manager';
import { RuleValidator } from './rule-validator';
import { CardEffectResolver, CardEffectResult } from './card-effect-resolver';
import { UnoChallengeManager, UnoChallengeResult } from './uno-challenge-manager';

export enum MatchPhase {
  Waiting = 'WAITING',
  Starting = 'STARTING',
  TurnActive = 'TURN_ACTIVE',
  ResolvingEffect = 'RESOLVING_EFFECT',
  MatchEnded = 'MATCH_ENDED',
  Aborted = 'ABORTED',
}

export class MatchStateMachine {
  public readonly matchId: string;
  public readonly players: PlayerState[] = [];
  public readonly config: MatchRuleConfig;
  public readonly deck: DeckManager;
  public readonly turnManager: TurnManager;
  public readonly unoManager: UnoChallengeManager;

  public phase: MatchPhase = MatchPhase.Waiting;
  public activeColor: CardColor = CardColor.Red;
  public topDiscard: Card | null = null;
  public winner: PlayerState | null = null;
  public turnCount: number = 0;
  public version: number = 1;

  constructor(
    matchId: string,
    playerNames: string[],
    seed?: number,
    config: MatchRuleConfig = createDefaultMatchRuleConfig(),
  ) {
    this.matchId = matchId;
    this.config = config;
    this.deck = new DeckManager(seed);
    this.turnManager = new TurnManager(playerNames.length, 0);
    this.unoManager = new UnoChallengeManager(config);

    playerNames.forEach((name, idx) => {
      this.players.push(new PlayerState(idx, name, idx === 3)); // Seat 3 default human
    });
  }

  public startMatch(): void {
    this.deck.shuffle();
    this.players.forEach((p) => p.clearHand());

    // Deal starting hands
    for (const player of this.players) {
      const hand = this.deck.dealHand(this.config.startingHandSize);
      hand.forEach((card) => player.addCard(card));
    }

    // Initialize first discard
    const firstDiscard = this.deck.initializeFirstDiscard();
    if (!firstDiscard) {
      throw new Error('Failed to initialize first discard card');
    }

    this.topDiscard = firstDiscard;
    this.activeColor = firstDiscard.color === CardColor.Wild ? CardColor.Red : firstDiscard.color;
    this.phase = MatchPhase.TurnActive;
    this.version = 1;
  }

  public playCard(
    playerIndex: number,
    cardId: string,
    chosenWildColor: CardColor = CardColor.Red,
    declaredUno: boolean = false,
    currentTime: number = 0,
  ): { success: boolean; error?: string; effectResult?: CardEffectResult } {
    if (this.phase !== MatchPhase.TurnActive) {
      return { success: false, error: 'Match is not in active turn phase' };
    }

    if (playerIndex !== this.turnManager.currentPlayerIndex) {
      return { success: false, error: `Not player ${playerIndex}'s turn` };
    }

    const player = this.players[playerIndex];
    const card = player.hand.find((c) => c.id === cardId);
    if (!card) {
      return { success: false, error: 'Card not in player hand' };
    }

    if (!RuleValidator.canPlayCard(card, this.topDiscard, this.activeColor, player.hand)) {
      return { success: false, error: 'Illegal move' };
    }

    // Remove from hand, discard
    player.removeCard(card);
    this.deck.discard(card);
    this.topDiscard = card;
    this.turnCount++;
    this.version++;

    // Evaluate UNO state transition atomically
    this.unoManager.onPlayerCardPlayed(player, declaredUno, currentTime);

    // Check win condition
    if (player.cardCount === 0) {
      this.winner = player;
      this.phase = MatchPhase.MatchEnded;

      // Special rule: If winning card is Draw 2 or Wild Draw 4, penalty must still resolve
      if (card.type === CardType.DrawTwo || card.type === CardType.WildDrawFour) {
        const lastEffect = CardEffectResolver.resolve(
          card,
          chosenWildColor,
          this.turnManager,
          this.deck,
          this.players,
          this.config,
        );
        return { success: true, effectResult: lastEffect };
      }

      return { success: true };
    }

    // Resolve card effects
    const effectResult = CardEffectResolver.resolve(
      card,
      chosenWildColor,
      this.turnManager,
      this.deck,
      this.players,
      this.config,
    );

    this.activeColor = effectResult.newActiveColor;
    return { success: true, effectResult };
  }

  public drawCard(playerIndex: number): {
    success: boolean;
    drawnCard: Card | null;
    error?: string;
  } {
    if (this.phase !== MatchPhase.TurnActive) {
      return { success: false, drawnCard: null, error: 'Match is not in active turn phase' };
    }

    if (playerIndex !== this.turnManager.currentPlayerIndex) {
      return { success: false, drawnCard: null, error: `Not player ${playerIndex}'s turn` };
    }

    const player = this.players[playerIndex];
    const card = this.deck.draw();
    if (card) {
      player.addCard(card);
    }
    this.version++;
    return { success: true, drawnCard: card };
  }

  public passTurn(playerIndex: number): {
    success: boolean;
    nextPlayerIndex: number;
    error?: string;
  } {
    if (playerIndex !== this.turnManager.currentPlayerIndex) {
      return { success: false, nextPlayerIndex: -1, error: `Not player ${playerIndex}'s turn` };
    }

    const nextIndex = this.turnManager.advanceTurn(1);
    this.version++;
    return { success: true, nextPlayerIndex: nextIndex };
  }

  public handleTimeout(_currentTime: number = 0): { action: string; nextPlayerIndex: number } {
    const curPlayerIdx = this.turnManager.currentPlayerIndex;
    this.drawCard(curPlayerIdx);
    const passRes = this.passTurn(curPlayerIdx);
    return { action: 'DRAW_AND_PASS', nextPlayerIndex: passRes.nextPlayerIndex };
  }

  public challengeUno(
    challengerIndex: number,
    targetIndex: number,
    currentTime: number,
  ): UnoChallengeResult {
    const challenger = this.players[challengerIndex];
    const target = this.players[targetIndex];
    const res = this.unoManager.challengePlayer(challenger, target, this.deck, currentTime);
    if (res.success) {
      this.version++;
    }
    return res;
  }

  /**
   * Card conservation invariant check:
   * Total cards across draw pile + discard pile + all player hands MUST equal exactly 108.
   */
  public verifyCardConservation(): { isConserved: boolean; totalCards: number } {
    let total = this.deck.drawPileCount + this.deck.discardPileCount;
    for (const p of this.players) {
      total += p.cardCount;
    }
    return { isConserved: total === 108, totalCards: total };
  }
}
