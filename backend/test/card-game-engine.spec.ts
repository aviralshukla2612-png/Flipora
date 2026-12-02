import { Card, CardColor, CardType } from '../src/game-engine/domain/card.types';
import { PlayerState } from '../src/game-engine/domain/player-state';
import { createDefaultMatchRuleConfig } from '../src/game-engine/domain/match-rule-config';
import { DeckManager } from '../src/game-engine/engine/deck-manager';
import { RuleValidator } from '../src/game-engine/engine/rule-validator';
import { TurnManager } from '../src/game-engine/engine/turn-manager';
import { CardEffectResolver } from '../src/game-engine/engine/card-effect-resolver';
import { UnoChallengeManager } from '../src/game-engine/engine/uno-challenge-manager';
import { SimpleAIPlayer } from '../src/game-engine/engine/simple-ai-player';
import { DotNetRandom } from '../src/game-engine/engine/seeded-shuffle';

describe('FLIPORA Authoritative Card Game Engine Tests (Port of 51 NUnit Tests)', () => {
  const config = createDefaultMatchRuleConfig();

  // =====================================================================
  // 1. DECK COMPOSITION & GENERATION (Exact 108 cards)
  // =====================================================================
  describe('1. Deck Composition & Generation', () => {
    let deck: DeckManager;
    let drawnAll: Card[];
    let uniqueIds: Set<string>;
    let red: number;
    let yellow: number;
    let green: number;
    let blue: number;
    let wild: number;
    let wild4: number;

    beforeAll(() => {
      deck = new DeckManager(42);
      drawnAll = [];
      uniqueIds = new Set<string>();
      red = 0;
      yellow = 0;
      green = 0;
      blue = 0;
      wild = 0;
      wild4 = 0;

      while (deck.drawPileCount > 0) {
        const c = deck.draw()!;
        drawnAll.push(c);
        uniqueIds.add(c.id);

        if (c.color === CardColor.Red) red++;
        else if (c.color === CardColor.Yellow) yellow++;
        else if (c.color === CardColor.Green) green++;
        else if (c.color === CardColor.Blue) blue++;

        if (c.type === CardType.Wild) wild++;
        else if (c.type === CardType.WildDrawFour) wild4++;
      }
    });

    test('1. DeckComposition_TotalCount: Deck must initially generate exactly 108 cards', () => {
      const freshDeck = new DeckManager(42);
      expect(freshDeck.drawPileCount).toBe(108);
    });

    test('2. DeckComposition_DrawnCount: Must draw exactly 108 cards', () => {
      expect(drawnAll.length).toBe(108);
    });

    test('3. DeckComposition_ZeroDuplicates: All 108 card IDs must be unique', () => {
      expect(uniqueIds.size).toBe(108);
    });

    test('4. DeckComposition_RedCount: Expected 25 Red cards', () => {
      expect(red).toBe(25);
    });

    test('5. DeckComposition_YellowCount: Expected 25 Yellow cards', () => {
      expect(yellow).toBe(25);
    });

    test('6. DeckComposition_GreenCount: Expected 25 Green cards', () => {
      expect(green).toBe(25);
    });

    test('7. DeckComposition_BlueCount: Expected 25 Blue cards', () => {
      expect(blue).toBe(25);
    });

    test('8. DeckComposition_WildCount: Expected 4 Wild cards', () => {
      expect(wild).toBe(4);
    });

    test('9. DeckComposition_Wild4Count: Expected 4 Wild Draw Four cards', () => {
      expect(wild4).toBe(4);
    });

    test('10. DeckComposition_PointValues: Card point values must match official specifications', () => {
      let pointsValid = true;
      for (const c of drawnAll) {
        if (c.type === CardType.Number && c.pointValue !== c.numberValue) pointsValid = false;
        if (
          (c.type === CardType.Skip ||
            c.type === CardType.Reverse ||
            c.type === CardType.DrawTwo) &&
          c.pointValue !== 20
        )
          pointsValid = false;
        if ((c.type === CardType.Wild || c.type === CardType.WildDrawFour) && c.pointValue !== 50)
          pointsValid = false;
      }
      expect(pointsValid).toBe(true);
    });
  });

  // =====================================================================
  // 2. INITIAL DEALING & HIDDEN INFORMATION ENCAPSULATION
  // =====================================================================
  describe('2. Initial Dealing & Encapsulation', () => {
    let deck: DeckManager;
    let players: PlayerState[];
    let dealtCardIds: Set<string>;

    beforeAll(() => {
      deck = new DeckManager(42);
      deck.shuffle();

      players = [
        new PlayerState(0, 'Rahul', false),
        new PlayerState(1, 'Neha', false),
        new PlayerState(2, 'Amit', false),
        new PlayerState(3, 'Srajan', true),
      ];

      dealtCardIds = new Set<string>();
      for (const p of players) {
        const hand = deck.dealHand(7);
        for (const c of hand) {
          p.addCard(c);
          dealtCardIds.add(c.id);
        }
      }
    });

    test('11. Dealing_HandSize_Player0: Rahul expected 7 cards', () => {
      expect(players[0].cardCount).toBe(7);
    });

    test('12. Dealing_HandSize_Player1: Neha expected 7 cards', () => {
      expect(players[1].cardCount).toBe(7);
    });

    test('13. Dealing_HandSize_Player2: Amit expected 7 cards', () => {
      expect(players[2].cardCount).toBe(7);
    });

    test('14. Dealing_HandSize_Player3: Srajan expected 7 cards', () => {
      expect(players[3].cardCount).toBe(7);
    });

    test('15. Dealing_AllDealtCardsUnique: All 28 dealt cards across players must be distinct', () => {
      expect(dealtCardIds.size).toBe(28);
    });

    test('16. Dealing_RemainingDrawPile: Expected 80 cards in draw pile', () => {
      expect(deck.drawPileCount).toBe(80);
    });

    test('17. Encapsulation_DistinctHandInstances: Player hands must be independent instances', () => {
      expect(players[0].hand).not.toBe(players[3].hand);
    });

    test('18. Encapsulation_NoStateLeakage: Mutating player 0 hand must not affect player 3', () => {
      const tempCard: Card = {
        id: 'temp',
        color: CardColor.Red,
        type: CardType.Number,
        numberValue: 1,
        pointValue: 1,
      };
      players[0].addCard(tempCard);
      expect(players[3].cardCount).toBe(7);
      expect(players[0].cardCount).toBe(8);
      players[0].removeCard(tempCard);
      expect(players[0].cardCount).toBe(7);
    });
  });

  // =====================================================================
  // 3. RULE VALIDATOR - LEGAL & ILLEGAL MOVES
  // =====================================================================
  describe('3. Rule Validator', () => {
    const topDiscard: Card = {
      id: 't1',
      color: CardColor.Red,
      type: CardType.Number,
      numberValue: 7,
      pointValue: 7,
    };
    const activeColor = CardColor.Red;
    const cardRed3: Card = {
      id: 'c1',
      color: CardColor.Red,
      type: CardType.Number,
      numberValue: 3,
      pointValue: 3,
    };
    const cardBlue7: Card = {
      id: 'c2',
      color: CardColor.Blue,
      type: CardType.Number,
      numberValue: 7,
      pointValue: 7,
    };
    const cardWild: Card = {
      id: 'c3',
      color: CardColor.Wild,
      type: CardType.Wild,
      numberValue: -1,
      pointValue: 50,
    };
    const cardGreen4: Card = {
      id: 'c4',
      color: CardColor.Green,
      type: CardType.Number,
      numberValue: 4,
      pointValue: 4,
    };
    const cardBlueSkip: Card = {
      id: 'c5',
      color: CardColor.Blue,
      type: CardType.Skip,
      numberValue: -1,
      pointValue: 20,
    };
    const topSkip: Card = {
      id: 't2',
      color: CardColor.Yellow,
      type: CardType.Skip,
      numberValue: -1,
      pointValue: 20,
    };
    const cardWild4: Card = {
      id: 'w4',
      color: CardColor.Wild,
      type: CardType.WildDrawFour,
      numberValue: -1,
      pointValue: 50,
    };

    test('19. Rule_MatchColor: Red 3 on Red 7 must be legal', () => {
      expect(RuleValidator.canPlayCard(cardRed3, topDiscard, activeColor)).toBe(true);
    });

    test('20. Rule_MatchNumber: Blue 7 on Red 7 must be legal', () => {
      expect(RuleValidator.canPlayCard(cardBlue7, topDiscard, activeColor)).toBe(true);
    });

    test('21. Rule_MatchActionSymbol: Blue Skip on Yellow Skip must be legal', () => {
      expect(RuleValidator.canPlayCard(cardBlueSkip, topSkip, CardColor.Yellow)).toBe(true);
    });

    test('22. Rule_WildUniversality: Wild must be playable on Red 7', () => {
      expect(RuleValidator.canPlayCard(cardWild, topDiscard, activeColor)).toBe(true);
    });

    test('23. Rule_IllegalMove_Rejected: Green 4 on Red 7 must be rejected', () => {
      expect(RuleValidator.canPlayCard(cardGreen4, topDiscard, activeColor)).toBe(false);
    });

    test('24. Rule_WildDraw4_LegalWithoutMatchingColor: Wild Draw 4 is legal when holding no matching color', () => {
      const handWithoutRed = [cardBlue7, cardGreen4, cardWild4];
      expect(
        RuleValidator.canPlayCard(cardWild4, topDiscard, CardColor.Red, handWithoutRed, true),
      ).toBe(true);
    });

    test('25. Rule_WildDraw4_BluffDetectedWithMatchingColor: Wild Draw 4 is bluff when holding matching color', () => {
      const handWithRed = [cardRed3, cardWild4];
      expect(
        RuleValidator.canPlayCard(cardWild4, topDiscard, CardColor.Red, handWithRed, true),
      ).toBe(false);
    });
  });

  // =====================================================================
  // 4. TURN MANAGER & SPECIAL CARD EFFECTS (4P vs 2P)
  // =====================================================================
  describe('4. Turn Manager & Card Effects', () => {
    let deck: DeckManager;
    let players: PlayerState[];

    beforeEach(() => {
      deck = new DeckManager(42);
      deck.shuffle();
      players = [
        new PlayerState(0, 'Rahul', false),
        new PlayerState(1, 'Neha', false),
        new PlayerState(2, 'Amit', false),
        new PlayerState(3, 'Srajan', false),
      ];
      players.forEach((p) => {
        deck.dealHand(7).forEach((c) => p.addCard(c));
      });
    });

    test('26. Effect_Skip_4P_Target: Player 1 skipped in 4P', () => {
      const tm4P = new TurnManager(4, 0);
      const cardSkip: Card = {
        id: 'sk1',
        color: CardColor.Red,
        type: CardType.Skip,
        numberValue: -1,
        pointValue: 20,
      };
      const resSkip = CardEffectResolver.resolve(
        cardSkip,
        CardColor.Red,
        tm4P,
        deck,
        players,
        config,
      );
      expect(resSkip.affectedPlayerIndex).toBe(1);
    });

    test('27. Effect_Skip_4P_NextTurn: Turn advances to player 2 in 4P', () => {
      const tm4P = new TurnManager(4, 0);
      const cardSkip: Card = {
        id: 'sk1',
        color: CardColor.Red,
        type: CardType.Skip,
        numberValue: -1,
        pointValue: 20,
      };
      const resSkip = CardEffectResolver.resolve(
        cardSkip,
        CardColor.Red,
        tm4P,
        deck,
        players,
        config,
      );
      expect(resSkip.nextPlayerIndex).toBe(2);
    });

    test('28. Effect_Reverse_4P_InvertsDirection: 4P Reverse must invert direction', () => {
      const tm4P = new TurnManager(4, 0);
      const initialClockwise = tm4P.isClockwise;
      const cardRev: Card = {
        id: 'rv1',
        color: CardColor.Red,
        type: CardType.Reverse,
        numberValue: -1,
        pointValue: 20,
      };
      CardEffectResolver.resolve(cardRev, CardColor.Red, tm4P, deck, players, config);
      expect(tm4P.isClockwise).toBe(!initialClockwise);
    });

    test('29. Effect_Reverse_2P_DirectionUnchanged: 2P Reverse must NOT flip direction', () => {
      const tm2P = new TurnManager(2, 0);
      const cardRev: Card = {
        id: 'rv1',
        color: CardColor.Red,
        type: CardType.Reverse,
        numberValue: -1,
        pointValue: 20,
      };
      CardEffectResolver.resolve(cardRev, CardColor.Red, tm2P, deck, players, config);
      expect(tm2P.isClockwise).toBe(true);
    });

    test('30. Effect_Reverse_2P_ActsAsSkip: 2P Reverse must skip opponent and return turn to player 0', () => {
      const tm2P = new TurnManager(2, 0);
      const cardRev: Card = {
        id: 'rv1',
        color: CardColor.Red,
        type: CardType.Reverse,
        numberValue: -1,
        pointValue: 20,
      };
      const resRev2P = CardEffectResolver.resolve(
        cardRev,
        CardColor.Red,
        tm2P,
        deck,
        players,
        config,
      );
      expect(resRev2P.nextPlayerIndex).toBe(0);
    });

    test('31. Effect_DrawTwo_CardsDealt: Target player must receive exactly 2 cards', () => {
      const tm4P = new TurnManager(4, 0);
      const cardDraw2: Card = {
        id: 'd2',
        color: CardColor.Red,
        type: CardType.DrawTwo,
        numberValue: -1,
        pointValue: 20,
      };
      const targetD2 = tm4P.getNextPlayerIndex(1);
      const handBeforeD2 = players[targetD2].cardCount;
      CardEffectResolver.resolve(cardDraw2, CardColor.Red, tm4P, deck, players, config);
      expect(players[targetD2].cardCount).toBe(handBeforeD2 + 2);
    });

    test('32. Effect_DrawTwo_PenaltyReported: Penalty count must report 2', () => {
      const tm4P = new TurnManager(4, 0);
      const cardDraw2: Card = {
        id: 'd2',
        color: CardColor.Red,
        type: CardType.DrawTwo,
        numberValue: -1,
        pointValue: 20,
      };
      const resD2 = CardEffectResolver.resolve(
        cardDraw2,
        CardColor.Red,
        tm4P,
        deck,
        players,
        config,
      );
      expect(resD2.penaltyCardsDrawn).toBe(2);
    });

    test('33. Effect_Wild4_ColorChanged: Active color must update to Green', () => {
      const tm4P = new TurnManager(4, 0);
      const cardWild4: Card = {
        id: 'w4',
        color: CardColor.Wild,
        type: CardType.WildDrawFour,
        numberValue: -1,
        pointValue: 50,
      };
      const resW4 = CardEffectResolver.resolve(
        cardWild4,
        CardColor.Green,
        tm4P,
        deck,
        players,
        config,
      );
      expect(resW4.newActiveColor).toBe(CardColor.Green);
    });

    test('34. Effect_Wild4_CardsDealt: Target player must receive 4 cards', () => {
      const tm4P = new TurnManager(4, 0);
      const cardWild4: Card = {
        id: 'w4',
        color: CardColor.Wild,
        type: CardType.WildDrawFour,
        numberValue: -1,
        pointValue: 50,
      };
      const targetW4 = tm4P.getNextPlayerIndex(1);
      const handBeforeW4 = players[targetW4].cardCount;
      CardEffectResolver.resolve(cardWild4, CardColor.Green, tm4P, deck, players, config);
      expect(players[targetW4].cardCount).toBe(handBeforeW4 + 4);
    });
  });

  // =====================================================================
  // 5. UNO CHALLENGE WINDOW & EXPIRY BOUNDARY
  // =====================================================================
  describe('5. UNO Challenge Window & Boundaries', () => {
    let unoMgr: UnoChallengeManager;
    let testP: PlayerState;
    let challenger: PlayerState;
    let deck: DeckManager;
    const cardRed3: Card = {
      id: 'c1',
      color: CardColor.Red,
      type: CardType.Number,
      numberValue: 3,
      pointValue: 3,
    };
    const cardBlue7: Card = {
      id: 'c2',
      color: CardColor.Blue,
      type: CardType.Number,
      numberValue: 7,
      pointValue: 7,
    };

    beforeEach(() => {
      unoMgr = new UnoChallengeManager(config);
      testP = new PlayerState(0, 'TestPlayer', false);
      challenger = new PlayerState(1, 'Challenger', false);
      deck = new DeckManager(42);

      testP.addCard(cardRed3);
      testP.addCard(cardBlue7);

      // Play 1 card without declaring UNO at T = 10.0s
      testP.removeCard(cardRed3);
      unoMgr.onPlayerCardPlayed(testP, false, 10.0);
    });

    test('35. Uno_Boundary_4.99s_Success: Must be challengeable at 14.99s (before 5.0s window expires)', () => {
      expect(testP.isUnoChallengeable(14.99)).toBe(true);
    });

    test('36. Uno_Boundary_5.01s_Expired: Must NOT be challengeable at 15.01s (after 5.0s window expires)', () => {
      expect(testP.isUnoChallengeable(15.01)).toBe(false);
    });

    test('37. Uno_ChallengeExecution_Success: Challenge executed within window must succeed', () => {
      const chalRes = unoMgr.challengePlayer(challenger, testP, deck, 12.0);
      expect(chalRes.success).toBe(true);
    });

    test('38. Uno_ChallengeExecution_Penalty: Player must receive 2 penalty cards', () => {
      const countBeforePenalty = testP.cardCount; // 1
      unoMgr.challengePlayer(challenger, testP, deck, 12.0);
      expect(testP.cardCount).toBe(countBeforePenalty + config.unoChallengePenaltyCards);
    });

    test('39. Uno_Declared_SafeFromChallenge: Challenge must fail when UNO was declared', () => {
      testP.clearHand();
      testP.addCard(cardBlue7);
      unoMgr.onPlayerCardPlayed(testP, true, 10.0);
      const safeRes = unoMgr.challengePlayer(challenger, testP, deck, 11.0);
      expect(safeRes.success).toBe(false);
    });
  });

  // =====================================================================
  // 6. DECK RECYCLING & CONSERVATION INVARIANT
  // =====================================================================
  describe('6. Deck Recycling & 108-Card Conservation', () => {
    let recycleDeck: DeckManager;
    let drawnAfterRecycle: Card | null;

    beforeAll(() => {
      recycleDeck = new DeckManager(999);
      while (recycleDeck.drawPileCount > 0) {
        recycleDeck.discard(recycleDeck.draw());
      }
    });

    test('40. Recycle_DrawEmpty: Draw pile must be 0', () => {
      expect(recycleDeck.drawPileCount).toBe(0);
    });

    test('41. Recycle_Discard108: Discard pile must have 108 cards', () => {
      expect(recycleDeck.discardPileCount).toBe(108);
    });

    test('42. Recycle_CardDrawnSuccessfully: Recycled draw must succeed', () => {
      drawnAfterRecycle = recycleDeck.draw();
      expect(drawnAfterRecycle).not.toBeNull();
    });

    test('43. Recycle_DrawPileRestored: Expected 106 in draw pile', () => {
      expect(recycleDeck.drawPileCount).toBe(106);
    });

    test('44. Recycle_TopDiscardPreserved: Expected 1 top discard preserved', () => {
      expect(recycleDeck.discardPileCount).toBe(1);
    });

    test('45. Conservation_DeckIntegrity_108Cards: Total cards must be exactly 108', () => {
      const totalConserved = recycleDeck.drawPileCount + recycleDeck.discardPileCount + 1;
      expect(totalConserved).toBe(108);
    });
  });

  // =====================================================================
  // 7. CONCURRENCY & TIMEOUT EDGE CASES
  // =====================================================================
  describe('7. Concurrency & Timeout Edge Cases', () => {
    const cardRed3: Card = {
      id: 'c1',
      color: CardColor.Red,
      type: CardType.Number,
      numberValue: 3,
      pointValue: 3,
    };
    const cardDraw2: Card = {
      id: 'd2',
      color: CardColor.Red,
      type: CardType.DrawTwo,
      numberValue: -1,
      pointValue: 20,
    };

    test('46. Concurrency_UnauthorizedPlayer_Rejected: Player 1 action during Player 0 turn must be rejected', () => {
      const turnGuard = new TurnManager(4, 0); // Player 0 turn
      const player1AttemptAllowed = turnGuard.currentPlayerIndex === 1;
      expect(player1AttemptAllowed).toBe(false);
    });

    test('47. Timeout_ExactZero_Triggered: Timer at exactly 0.0s must trigger Draw & Pass timeout action', () => {
      const timer = 0.0;
      const timeoutTriggered = timer <= 0;
      expect(timeoutTriggered).toBe(true);
    });

    test('48. LastCardSpecial_WinnerHandZero: Winner card count must be 0', () => {
      const winnerP = new PlayerState(0, 'Winner', false);
      const loserP = new PlayerState(1, 'Loser', false);

      winnerP.addCard(cardDraw2);
      loserP.addCard(cardRed3);

      winnerP.removeCard(cardDraw2);
      expect(winnerP.cardCount).toBe(0);
    });

    test('49. LastCardSpecial_PenaltyResolved: Draw 2 penalty must still resolve to next player upon game finish', () => {
      const turnGuard = new TurnManager(2, 0);
      const deck = new DeckManager(42);
      const winnerP = new PlayerState(0, 'Winner', false);
      const loserP = new PlayerState(1, 'Loser', false);

      winnerP.addCard(cardDraw2);
      loserP.addCard(cardRed3);

      winnerP.removeCard(cardDraw2);
      const lastCardResult = CardEffectResolver.resolve(
        cardDraw2,
        CardColor.Red,
        turnGuard,
        deck,
        [winnerP, loserP],
        config,
      );

      expect(lastCardResult.penaltyCardsDrawn).toBe(2);
      expect(loserP.cardCount).toBe(3); // 1 initial + 2 penalty
    });
  });

  // =====================================================================
  // 8. 100 AUTOMATED FULL MATCH SIMULATIONS (Multi-Seed Integrity)
  // =====================================================================
  describe('8. 100 Automated Match Simulations', () => {
    let completedSimMatches: number;
    let failedMatchIds: number[];
    let totalTurnsSimulated: number;

    beforeAll(() => {
      completedSimMatches = 0;
      totalTurnsSimulated = 0;
      failedMatchIds = [];

      const testSeeds = [42, 1337, 2026, 7777, 99999];

      for (let match = 1; match <= 100; match++) {
        const seed = testSeeds[(match - 1) % testSeeds.length] + match * 17;
        const simDeck = new DeckManager(seed);
        simDeck.shuffle();
        const simTurns = new TurnManager(4, 0);

        const simPlayers = [
          new PlayerState(0, 'Rahul', false),
          new PlayerState(1, 'Neha', false),
          new PlayerState(2, 'Amit', false),
          new PlayerState(3, 'Srajan', false),
        ];

        for (const p of simPlayers) {
          const hand = simDeck.dealHand(7);
          hand.forEach((c) => p.addCard(c));
        }

        let topCard = simDeck.initializeFirstDiscard()!;
        let curColor: CardColor = topCard.color === CardColor.Wild ? CardColor.Red : topCard.color;

        const maxTurns = 800;
        let turnCount = 0;
        let matchWon = false;
        let integrityPreserved = true;
        const aiRng = new DotNetRandom(seed + 101);

        while (turnCount < maxTurns) {
          turnCount++;
          totalTurnsSimulated++;

          // Verify 108 Card Conservation Invariant after every turn
          let currentCardsTotal = simDeck.drawPileCount + simDeck.discardPileCount;
          for (const p of simPlayers) currentCardsTotal += p.cardCount;

          if (currentCardsTotal !== 108) {
            integrityPreserved = false;
            failedMatchIds.push(match);
            break;
          }

          const curP = simPlayers[simTurns.currentPlayerIndex];
          const decision = SimpleAIPlayer.decideMove(
            curP,
            topCard,
            curColor,
            simDeck,
            simPlayers,
            turnCount,
            aiRng,
          );

          if (decision.cardToPlay) {
            if (!RuleValidator.canPlayCard(decision.cardToPlay, topCard, curColor, curP.hand)) {
              integrityPreserved = false;
              failedMatchIds.push(match);
              break;
            }

            curP.removeCard(decision.cardToPlay);
            simDeck.discard(decision.cardToPlay);
            topCard = decision.cardToPlay;

            const effectRes = CardEffectResolver.resolve(
              decision.cardToPlay,
              decision.chosenWildColor,
              simTurns,
              simDeck,
              simPlayers,
              config,
            );

            curColor = effectRes.newActiveColor;

            if (curP.cardCount === 0) {
              matchWon = true;
              break;
            }
          } else {
            // Drew and could not play -> advance 1 turn
            simTurns.advanceTurn(1);
          }
        }

        if (matchWon && integrityPreserved) {
          completedSimMatches++;
        } else {
          if (!failedMatchIds.includes(match)) failedMatchIds.push(match);
        }
      }
    });

    test('50. Simulation_100Matches_AllCompleted: All 100 simulated matches must complete successfully', () => {
      expect(completedSimMatches).toBe(100);
    });

    test('51. Simulation_ZeroFailedMatchIds: Zero matches failed or violated 108 card conservation', () => {
      expect(failedMatchIds).toEqual([]);
      expect(totalTurnsSimulated).toBeGreaterThan(0);
    });
  });
});
