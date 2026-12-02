using System;
using System.Collections.Generic;

namespace Flipora.Gameplay
{
    public enum BotDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    /// <summary>
    /// Represents player state in a match, including hand cards, UNO declaration,
    /// challengeability window, and bot difficulty profile.
    /// </summary>
    public class PlayerData
    {
        public int SeatIndex { get; }
        public string Name { get; set; }
        public bool IsHuman { get; }
        public bool IsRemoteHuman { get; set; } = false;
        public int AvatarIndex { get; set; } = -1;
        public BotDifficulty Difficulty { get; set; } = BotDifficulty.Medium;
        public List<CardData> Hand { get; } = new List<CardData>();

        public bool UnoDeclared { get; set; }
        public bool IsVulnerableToChallenge { get; set; } = false;
        public float UnoChallengeExpiresAt { get; set; } = -1f;
        public int FinishRank { get; set; } = 0; // 0 = active, 1+ = finish order (#1, #2, ...)
        public bool IsFinished => FinishRank > 0;

        public int CardCount => Hand.Count;
        public bool IsUnoChallengeable(float currentTime = 0f) => !IsFinished && !UnoDeclared && CardCount == 1 && IsVulnerableToChallenge && (UnoChallengeExpiresAt <= 0f || currentTime <= UnoChallengeExpiresAt);

        public PlayerData(int seatIndex, string name, bool isHuman)
        {
            SeatIndex = seatIndex;
            Name = name;
            IsHuman = isHuman;
        }

        public void AddCard(CardData card)
        {
            if (card != null)
            {
                Hand.Add(card);
                // If player had 1 card and drew or received penalty, they are no longer at 1 card
                if (Hand.Count > 1)
                {
                    UnoDeclared = false;
                    IsVulnerableToChallenge = false;
                    UnoChallengeExpiresAt = -1f;
                }
            }
        }

        public bool RemoveCard(CardData card)
        {
            return Hand.Remove(card);
        }

        public bool HasCard(CardData card)
        {
            return Hand.Contains(card);
        }

        public void ClearHand()
        {
            Hand.Clear();
            UnoDeclared = false;
            IsVulnerableToChallenge = false;
            UnoChallengeExpiresAt = -1f;
            FinishRank = 0;
        }
    }
}
