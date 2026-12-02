using System;
using UnityEngine;

namespace Flipora.Gameplay
{
    public enum CardColor
    {
        Red = 0,
        Yellow = 1,
        Green = 2,
        Blue = 3,
        Wild = 4
    }

    public enum CardType
    {
        Number = 0,
        Skip = 1,
        Reverse = 2,
        DrawTwo = 3,
        Wild = 4,
        WildDrawFour = 5
    }

    [Serializable]
    public class CardData : IEquatable<CardData>
    {
        public string Id;
        public CardColor Color;
        public CardType Type;
        public int NumberValue; // 0-9 for Number cards, -1 for action/wild
        public int PointValue;  // Official scoring points (face value, 20 for action, 50 for wild)

        public CardData(string id, CardColor color, CardType type, int numberValue, int pointValue)
        {
            Id = id;
            Color = color;
            Type = type;
            NumberValue = numberValue;
            PointValue = pointValue;
        }

        public string GetDisplayValue()
        {
            return Type switch
            {
                CardType.Number => NumberValue.ToString(),
                CardType.Skip => "SKIP",
                CardType.Reverse => "REV",
                CardType.DrawTwo => "+2",
                CardType.Wild => "WILD",
                CardType.WildDrawFour => "+4",
                _ => "?"
            };
        }

        public bool Equals(CardData other)
        {
            if (other == null) return false;
            return Id == other.Id;
        }

        public override bool Equals(object obj) => Equals(obj as CardData);
        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString()
        {
            return $"{Color}_{GetDisplayValue()} ({Id})";
        }
    }
}
