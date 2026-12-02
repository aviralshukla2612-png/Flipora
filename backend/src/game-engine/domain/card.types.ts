export enum CardColor {
  Red = 'RED',
  Yellow = 'YELLOW',
  Green = 'GREEN',
  Blue = 'BLUE',
  Wild = 'WILD',
}

export enum CardType {
  Number = 'NUMBER',
  Skip = 'SKIP',
  Reverse = 'REVERSE',
  DrawTwo = 'DRAW_TWO',
  Wild = 'WILD',
  WildDrawFour = 'WILD_DRAW_FOUR',
}

export interface Card {
  readonly id: string;
  readonly color: CardColor;
  readonly type: CardType;
  readonly numberValue: number; // 0-9 for Number cards, -1 for action/wild
  readonly pointValue: number; // Official scoring points (face value, 20 for action, 50 for wild)
}

export function getCardDisplayValue(card: Card): string {
  switch (card.type) {
    case CardType.Number:
      return card.numberValue.toString();
    case CardType.Skip:
      return 'SKIP';
    case CardType.Reverse:
      return 'REV';
    case CardType.DrawTwo:
      return '+2';
    case CardType.Wild:
      return 'WILD';
    case CardType.WildDrawFour:
      return '+4';
    default:
      return '?';
  }
}

export function formatCard(card: Card): string {
  return `${card.color}_${getCardDisplayValue(card)} (${card.id})`;
}
