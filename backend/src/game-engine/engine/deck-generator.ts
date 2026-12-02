import { Card, CardColor, CardType } from '../domain/card.types';

export function generateStandardDeck(): Card[] {
  const cards: Card[] = [];
  const standardColors = [CardColor.Red, CardColor.Yellow, CardColor.Green, CardColor.Blue];
  let cardUid = 1;

  for (const col of standardColors) {
    // One '0' card per color (PointValue 0)
    cards.push({
      id: `card_${cardUid++}_${col}_0`,
      color: col,
      type: CardType.Number,
      numberValue: 0,
      pointValue: 0,
    });

    // Two of each '1' through '9' per color
    for (let num = 1; num <= 9; num++) {
      cards.push({
        id: `card_${cardUid++}_${col}_${num}_a`,
        color: col,
        type: CardType.Number,
        numberValue: num,
        pointValue: num,
      });
      cards.push({
        id: `card_${cardUid++}_${col}_${num}_b`,
        color: col,
        type: CardType.Number,
        numberValue: num,
        pointValue: num,
      });
    }

    // Two Skip cards per color (PointValue 20)
    cards.push({
      id: `card_${cardUid++}_${col}_skip_a`,
      color: col,
      type: CardType.Skip,
      numberValue: -1,
      pointValue: 20,
    });
    cards.push({
      id: `card_${cardUid++}_${col}_skip_b`,
      color: col,
      type: CardType.Skip,
      numberValue: -1,
      pointValue: 20,
    });

    // Two Reverse cards per color (PointValue 20)
    cards.push({
      id: `card_${cardUid++}_${col}_rev_a`,
      color: col,
      type: CardType.Reverse,
      numberValue: -1,
      pointValue: 20,
    });
    cards.push({
      id: `card_${cardUid++}_${col}_rev_b`,
      color: col,
      type: CardType.Reverse,
      numberValue: -1,
      pointValue: 20,
    });

    // Two Draw Two cards per color (PointValue 20)
    cards.push({
      id: `card_${cardUid++}_${col}_draw2_a`,
      color: col,
      type: CardType.DrawTwo,
      numberValue: -1,
      pointValue: 20,
    });
    cards.push({
      id: `card_${cardUid++}_${col}_draw2_b`,
      color: col,
      type: CardType.DrawTwo,
      numberValue: -1,
      pointValue: 20,
    });
  }

  // Four Wild cards (PointValue 50)
  for (let i = 1; i <= 4; i++) {
    cards.push({
      id: `card_${cardUid++}_wild_${i}`,
      color: CardColor.Wild,
      type: CardType.Wild,
      numberValue: -1,
      pointValue: 50,
    });
  }

  // Four Wild Draw Four cards (PointValue 50)
  for (let i = 1; i <= 4; i++) {
    cards.push({
      id: `card_${cardUid++}_wild4_${i}`,
      color: CardColor.Wild,
      type: CardType.WildDrawFour,
      numberValue: -1,
      pointValue: 50,
    });
  }

  if (cards.length !== 108) {
    throw new Error(`Standard deck must contain exactly 108 cards, but generated ${cards.length}!`);
  }

  return cards;
}
