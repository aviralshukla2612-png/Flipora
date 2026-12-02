import { PlayerState } from '../domain/player-state';
import { MatchRuleConfig } from '../domain/match-rule-config';
import { DeckManager } from './deck-manager';

export interface UnoChallengeResult {
  success: boolean;
  penaltyCards: number;
  message: string;
}

/**
 * Manages UNO declarations, the 5-second challenge window, and penalty distribution.
 * Uses centralized MatchRuleConfig for all durations and penalty values.
 */
export class UnoChallengeManager {
  private readonly _config: MatchRuleConfig;

  constructor(config: MatchRuleConfig) {
    this._config = config;
  }

  public onPlayerCardPlayed(player: PlayerState, declaredUno: boolean, currentTime: number): void {
    if (player.cardCount === 1) {
      if (declaredUno) {
        player.unoDeclared = true;
        player.unoChallengeExpiresAt = -1;
      } else {
        player.unoDeclared = false;
        player.unoChallengeExpiresAt = currentTime + this._config.unoChallengeWindowSeconds;
      }
    } else {
      player.unoDeclared = false;
      player.unoChallengeExpiresAt = -1;
    }
  }

  public challengePlayer(
    _challenger: PlayerState,
    target: PlayerState,
    deckManager: DeckManager,
    currentTime: number,
  ): UnoChallengeResult {
    if (target.cardCount !== 1) {
      return {
        success: false,
        penaltyCards: 0,
        message: `${target.name} does not have 1 card!`,
      };
    }

    if (target.unoDeclared) {
      return {
        success: false,
        penaltyCards: 0,
        message: `${target.name} already declared UNO!`,
      };
    }

    if (currentTime > target.unoChallengeExpiresAt) {
      return {
        success: false,
        penaltyCards: 0,
        message: `Challenge window for ${target.name} has expired!`,
      };
    }

    // Valid challenge! Target must draw penalty cards
    const penalty = this._config.unoChallengePenaltyCards;
    for (let i = 0; i < penalty; i++) {
      const card = deckManager.draw();
      if (card) target.addCard(card);
    }

    target.unoChallengeExpiresAt = -1;
    return {
      success: true,
      penaltyCards: penalty,
      message: `CHALLENGE SUCCESSFUL! ${target.name} forgot to call UNO and drew ${penalty} penalty cards!`,
    };
  }
}
