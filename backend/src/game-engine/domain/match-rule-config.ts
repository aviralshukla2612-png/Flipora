export enum TimeoutActionType {
  DrawAndPass = 'DRAW_AND_PASS',
  AutoPlayLowest = 'AUTO_PLAY_LOWEST',
}

export interface MatchRuleConfig {
  startingHandSize: number;
  totalDeckSize: number;
  turnDurationSeconds: number;
  warningThresholdSeconds: number;
  criticalThresholdSeconds: number;
  timeoutAction: TimeoutActionType;
  unoChallengeWindowSeconds: number;
  unoChallengePenaltyCards: number;
  falseChallengePenaltyCards: number;
  allowWildDrawFourBluffChallenge: boolean;
  stackingEnabled: boolean;
  jumpInEnabled: boolean;
}

export function createDefaultMatchRuleConfig(): MatchRuleConfig {
  return {
    startingHandSize: 7,
    totalDeckSize: 108,
    turnDurationSeconds: 15.0,
    warningThresholdSeconds: 5.0,
    criticalThresholdSeconds: 3.0,
    timeoutAction: TimeoutActionType.DrawAndPass,
    unoChallengeWindowSeconds: 5.0,
    unoChallengePenaltyCards: 2,
    falseChallengePenaltyCards: 2,
    allowWildDrawFourBluffChallenge: false,
    stackingEnabled: false,
    jumpInEnabled: false,
  };
}
