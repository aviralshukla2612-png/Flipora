import { MatchStateMachine, MatchPhase } from '../src/game-engine/engine/match-state-machine';
import { CardColor } from '../src/game-engine/domain/card.types';

describe('MatchStateMachine Unit Tests', () => {
  it('should initialize and start match with dealt hands and first discard', () => {
    const sm = new MatchStateMachine('match-123', ['Rahul', 'Neha', 'Amit', 'Srajan'], 42);
    expect(sm.phase).toBe(MatchPhase.Waiting);

    sm.startMatch();
    expect(sm.phase).toBe(MatchPhase.TurnActive);
    expect(sm.topDiscard).not.toBeNull();
    expect(sm.players.length).toBe(4);
    sm.players.forEach((p) => expect(p.cardCount).toBe(7));
    expect(sm.verifyCardConservation().isConserved).toBe(true);
  });

  it('should handle timeout with Draw and Pass', () => {
    const sm = new MatchStateMachine('match-123', ['Rahul', 'Neha', 'Amit', 'Srajan'], 42);
    sm.startMatch();
    const curSeat = sm.turnManager.currentPlayerIndex;
    const handBefore = sm.players[curSeat].cardCount;

    const timeoutRes = sm.handleTimeout(15.0);
    expect(timeoutRes.action).toBe('DRAW_AND_PASS');
    expect(sm.players[curSeat].cardCount).toBe(handBefore + 1);
    expect(sm.turnManager.currentPlayerIndex).not.toBe(curSeat);
    expect(sm.verifyCardConservation().isConserved).toBe(true);
  });

  it('should reject card play from inactive player', () => {
    const sm = new MatchStateMachine('match-123', ['Rahul', 'Neha', 'Amit', 'Srajan'], 42);
    sm.startMatch();
    const curSeat = sm.turnManager.currentPlayerIndex;
    const wrongSeat = (curSeat + 1) % 4;

    const card = sm.players[wrongSeat].hand[0];
    const res = sm.playCard(wrongSeat, card.id, CardColor.Red);
    expect(res.success).toBe(false);
    expect(res.error).toContain(`Not player ${wrongSeat}'s turn`);
  });
});
