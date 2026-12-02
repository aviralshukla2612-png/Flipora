using System;
using System.Collections.Generic;

namespace Flipora.Gameplay
{
    public struct UnoChallengeResult
    {
        public bool Success;
        public int PenaltyCards;
        public string Message;
    }

    /// <summary>
    /// Manages UNO declarations, the 5-second challenge window, and penalty distribution.
    /// Uses centralized MatchRuleConfig for all durations and penalty values.
    /// </summary>
    public class UnoChallengeManager
    {
        private readonly MatchRuleConfig _config;

        public UnoChallengeManager(MatchRuleConfig config)
        {
            _config = config ?? UnityEngine.ScriptableObject.CreateInstance<MatchRuleConfig>();
        }

        public void OnPlayerCardPlayed(PlayerData player, bool declaredUno, float currentTime = 0f)
        {
            if (player.CardCount == 1)
            {
                if (declaredUno)
                {
                    player.UnoDeclared = true;
                    player.IsVulnerableToChallenge = false;
                    player.UnoChallengeExpiresAt = -1f;
                }
                else
                {
                    player.UnoDeclared = false;
                    player.IsVulnerableToChallenge = true;
                    player.UnoChallengeExpiresAt = currentTime + _config.UnoChallengeWindowSeconds;
                }
            }
            else
            {
                player.UnoDeclared = false;
                player.IsVulnerableToChallenge = false;
                player.UnoChallengeExpiresAt = -1f;
            }
        }

        /// <summary>
        /// Under official Mattel rules, the challenge window for forgetting UNO closes
        /// as soon as the next player begins their turn.
        /// </summary>
        public void CloseChallengeWindowsForNonCurrentPlayers(IReadOnlyList<PlayerData> players, int currentPlayerIndex)
        {
            if (players == null) return;
            for (int i = 0; i < players.Count; i++)
            {
                if (i != currentPlayerIndex && players[i].IsVulnerableToChallenge)
                {
                    players[i].IsVulnerableToChallenge = false;
                    players[i].UnoChallengeExpiresAt = -1f;
                }
            }
        }

        /// <summary>
        /// Allows a player to call UNO immediately after playing (if not yet challenged).
        /// </summary>
        public bool PlayerCallUno(PlayerData player)
        {
            if (player == null || player.CardCount != 1) return false;
            if (player.UnoDeclared) return true;

            player.UnoDeclared = true;
            player.IsVulnerableToChallenge = false;
            player.UnoChallengeExpiresAt = -1f;
            return true;
        }

        public UnoChallengeResult ChallengePlayer(PlayerData challenger, PlayerData target, DeckManager deckManager, float currentTime = 0f)
        {
            if (target.CardCount != 1)
            {
                return new UnoChallengeResult { Success = false, PenaltyCards = 0, Message = $"{target.Name} does not have 1 card!" };
            }

            if (target.UnoDeclared)
            {
                return new UnoChallengeResult { Success = false, PenaltyCards = 0, Message = $"{target.Name} already declared FLIP!" };
            }

            // Last-card rule: Can challenge if vulnerable (before next player began turn) and within expiry
            bool canChallenge = target.IsUnoChallengeable(currentTime);
            if (!canChallenge)
            {
                return new UnoChallengeResult { Success = false, PenaltyCards = 0, Message = $"Challenge window for {target.Name} has closed!" };
            }

            // Valid challenge! Target must draw 2 penalty cards
            int penalty = _config.UnoChallengePenaltyCards > 0 ? _config.UnoChallengePenaltyCards : 2;
            for (int i = 0; i < penalty; i++)
            {
                var card = deckManager.Draw();
                if (card != null) target.AddCard(card);
            }

            target.IsVulnerableToChallenge = false;
            target.UnoChallengeExpiresAt = -1f;
            return new UnoChallengeResult
            {
                Success = true,
                PenaltyCards = penalty,
                Message = $"CHALLENGE SUCCESSFUL! {target.Name} forgot to call FLIP! and drew {penalty} penalty cards!"
            };
        }

        public bool IsPlayerChallengeable(PlayerData target, float currentTime = 0f)
        {
            if (target == null || target.IsFinished) return false;
            return target.CardCount == 1 && !target.UnoDeclared && (target.IsVulnerableToChallenge || (target.UnoChallengeExpiresAt > 0f && currentTime <= target.UnoChallengeExpiresAt));
        }

        public int FindFirstChallengeableOpponent(IReadOnlyList<PlayerData> players, int challengerIndex, float currentTime = 0f)
        {
            if (players == null) return -1;
            for (int i = 0; i < players.Count; i++)
            {
                if (i != challengerIndex && IsPlayerChallengeable(players[i], currentTime))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
