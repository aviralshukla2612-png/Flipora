using System;

namespace Flipora.Gameplay
{
    /// <summary>
    /// Coordinates turn rotation, player skipping, and direction reversal.
    /// Supports both 4-player classic table and 2-player duel rules.
    /// </summary>
    public class TurnManager
    {
        public int TotalPlayers { get; }
        public int CurrentPlayerIndex { get; private set; }
        public bool IsClockwise { get; private set; } = true;

        private Func<int, bool> _isSeatActive;

        public event Action<int, bool> OnTurnChanged;
        public event Action<bool> OnDirectionChanged;

        public TurnManager(int totalPlayers = 4, int startingPlayer = 0)
        {
            TotalPlayers = totalPlayers;
            CurrentPlayerIndex = startingPlayer;
            IsClockwise = true;
        }

        public void SetActiveSeatPredicate(Func<int, bool> isSeatActive)
        {
            _isSeatActive = isSeatActive;
        }

        public bool IsSeatActive(int index)
        {
            if (index < 0 || index >= TotalPlayers) return false;
            return _isSeatActive == null || _isSeatActive(index);
        }

        public int GetActivePlayerCount()
        {
            if (_isSeatActive == null) return TotalPlayers;
            int active = 0;
            for (int i = 0; i < TotalPlayers; i++)
            {
                if (_isSeatActive(i)) active++;
            }
            return active;
        }

        public int GetNextPlayerIndex(int steps = 1)
        {
            if (TotalPlayers <= 0) return 0;
            if (_isSeatActive == null)
            {
                int dir = IsClockwise ? 1 : -1;
                int next = (CurrentPlayerIndex + (dir * steps)) % TotalPlayers;
                if (next < 0) next += TotalPlayers;
                return next;
            }

            if (GetActivePlayerCount() <= 0) return CurrentPlayerIndex;
            if (steps <= 0) return IsSeatActive(CurrentPlayerIndex) ? CurrentPlayerIndex : GetNextPlayerIndex(1);

            int direction = IsClockwise ? 1 : -1;
            int idx = CurrentPlayerIndex;
            int moved = 0;
            int guard = 0;
            int maxGuard = TotalPlayers * (steps + 2);
            while (moved < steps && guard++ < maxGuard)
            {
                idx = ((idx + direction) % TotalPlayers + TotalPlayers) % TotalPlayers;
                if (IsSeatActive(idx)) moved++;
            }
            return idx;
        }

        public int AdvanceTurn(int steps = 1)
        {
            CurrentPlayerIndex = GetNextPlayerIndex(steps);
            OnTurnChanged?.Invoke(CurrentPlayerIndex, IsClockwise);
            return CurrentPlayerIndex;
        }

        public void ReverseDirection()
        {
            if (GetActivePlayerCount() <= 2)
            {
                // Official 2-Player rule: Reverse acts like a Skip card (turn remains with player)
                return;
            }

            IsClockwise = !IsClockwise;
            OnDirectionChanged?.Invoke(IsClockwise);
        }

        public void SetCurrentPlayer(int index)
        {
            CurrentPlayerIndex = index % TotalPlayers;
            OnTurnChanged?.Invoke(CurrentPlayerIndex, IsClockwise);
        }

        public void SyncState(int currentPlayerIndex, bool isClockwise)
        {
            bool dirChanged = IsClockwise != isClockwise;
            IsClockwise = isClockwise;
            if (dirChanged) OnDirectionChanged?.Invoke(IsClockwise);
            CurrentPlayerIndex = TotalPlayers > 0 ? ((currentPlayerIndex % TotalPlayers) + TotalPlayers) % TotalPlayers : 0;
            OnTurnChanged?.Invoke(CurrentPlayerIndex, IsClockwise);
        }
    }
}
