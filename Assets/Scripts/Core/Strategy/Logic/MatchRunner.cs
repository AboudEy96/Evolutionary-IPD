using System;

namespace EvoIPD.Core
{
    public class MatchRunner
    {
        private readonly PayoffMatrix _payoff;
        
        public MatchRunner(PayoffMatrix payoff)
        {
            if (payoff == null)
                throw new ArgumentNullException(nameof(payoff));

            if (!payoff.IsValid)
                throw new ArgumentException(
                    "PayoffMatrix must be T > R > P > S (2 * R) > (T + S)",
                    nameof(payoff));

            _payoff = payoff;
        }
        
        public MatchResult PlayMatch(IStrategy playerA, IStrategy playerB, int rounds, double noise = 0.0, Random rng = null)
        {
            if (noise < 0.0 || noise > 1.0)
                throw new ArgumentOutOfRangeException(nameof(noise), "noise must be between 0 and 1.");

            if (noise > 0.0 && rng == null)
                rng = new Random();

            // reset data first time on match start
            playerA.Reset();
            playerB.Reset();
            
            // get moves history of each player
            Move[] historyA = new Move[rounds];
            Move[] historyB = new Move[rounds];

            MatchResult result = new MatchResult();

            for (int round = 0; round < rounds; round++)
            {
                // decide
                Move moveA = playerA.Decide(round, historyA, historyB);
                Move moveB = playerB.Decide(round, historyB, historyA);

                if (noise > 0.0)
                {
                    if (rng.NextDouble() < noise) moveA = Flip(moveA);
                    if (rng.NextDouble() < noise) moveB = Flip(moveB);
                }

                historyA[round] = moveA;
                historyB[round] = moveB;

                // collect score
                var (scoreA, scoreB) = _payoff.Evaluate(moveA, moveB);
                result.ScoreA += scoreA;
                result.ScoreB += scoreB;

                // cooperate counter
                if (moveA == Move.Cooperate) result.CoopA++;
                if (moveB == Move.Cooperate) result.CoopB++;
            }

            return result;
        }

        private static Move Flip(Move move) =>
            move == Move.Cooperate ? Move.Defect : Move.Cooperate;

    }
}
