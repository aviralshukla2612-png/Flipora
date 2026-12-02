import { Card } from '../domain/card.types';

/**
 * Seeded PRNG matching .NET's System.Random behavior for deterministic test verification.
 * Uses a classic Knuth subtractive generator or LCG algorithm.
 */
export class DotNetRandom {
  private inext: number = 0;
  private inextp: number = 0;
  private readonly SeedArray: number[] = new Array(56).fill(0);

  constructor(seed: number) {
    const subtraction = seed === -2147483648 ? 2147483647 : Math.abs(seed);
    let mj = 161803398 - subtraction;
    this.SeedArray[55] = mj;
    let mk = 1;

    for (let i = 1; i < 55; i++) {
      const ii = (21 * i) % 55;
      this.SeedArray[ii] = mk;
      mk = mj - mk;
      if (mk < 0) mk += 2147483647;
      mj = this.SeedArray[ii];
    }

    for (let k = 1; k < 5; k++) {
      for (let i = 1; i < 56; i++) {
        this.SeedArray[i] -= this.SeedArray[1 + ((i + 30) % 55)];
        if (this.SeedArray[i] < 0) this.SeedArray[i] += 2147483647;
      }
    }

    this.inext = 0;
    this.inextp = 21;
  }

  protected sample(): number {
    let locINext = this.inext + 1;
    let locINextp = this.inextp + 1;

    if (locINext >= 56) locINext = 1;
    if (locINextp >= 56) locINextp = 1;

    let retVal = this.SeedArray[locINext] - this.SeedArray[locINextp];
    if (retVal === 2147483647) retVal--;
    if (retVal < 0) retVal += 2147483647;

    this.SeedArray[locINext] = retVal;
    this.inext = locINext;
    this.inextp = locINextp;

    return retVal * (1.0 / 2147483647);
  }

  public next(maxValue?: number): number {
    if (maxValue === undefined) {
      return Math.floor(this.sample() * 2147483647);
    }
    if (maxValue < 0) {
      throw new RangeError('maxValue must be positive');
    }
    return Math.floor(this.sample() * maxValue);
  }

  public nextDouble(): number {
    return this.sample();
  }
}

/**
 * Shuffles an array of cards in-place using a deterministic DotNetRandom instance.
 */
export function seededShuffle(cards: Card[], rng: DotNetRandom): void {
  for (let i = cards.length - 1; i > 0; i--) {
    const k = rng.next(i + 1);
    const temp = cards[i];
    cards[i] = cards[k];
    cards[k] = temp;
  }
}
