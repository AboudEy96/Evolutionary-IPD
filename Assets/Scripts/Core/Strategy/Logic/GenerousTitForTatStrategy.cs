using System;

namespace EvoIPD.Core
{
    // Generous Tit-for-Tat: mirrors the opponent's last move,
    // but forgives defection with a small probability to break retaliation loops.
    public class GenerousTitForTat : IStrategy
    {
        private readonly double _forgivenessRate;
        private readonly Random _rng;

        public string Name => $"GTFT({_forgivenessRate:0.##})";

        public GenerousTitForTat(double forgivenessRate = 0.1, Random rng = null)
        {
            if (forgivenessRate < 0.0 || forgivenessRate > 1.0)
                throw new ArgumentOutOfRangeException(nameof(forgivenessRate), "Must be between 0 and 1.");

            _forgivenessRate = forgivenessRate;
            _rng = rng ?? new Random();
        }

        public void Reset() { }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            // Cooperate on the opening round.
            if (round == 0)
                return Move.Cooperate;

            // If the opponent defected on the previous round, forgive probabilistically.
            if (oppHistory[round - 1] == Move.Defect)
            {
                return _rng.NextDouble() < _forgivenessRate
                    ? Move.Cooperate
                    : Move.Defect;
            }

            return Move.Cooperate;
        }
    }
}