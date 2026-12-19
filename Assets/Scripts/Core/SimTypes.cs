using System;

namespace EvoIPD.Core
{
    public enum Move
    {
        Defect = 0,
        Cooperate = 1
    }

    public class PayoffMatrix
    {
        public int S = 0; // You loyal, opponent cheated
        public int P = 1; // Both cheated
        public int R = 3; // Both were loyal
        public int T = 5; // You cheated, opponent was loyal

        // R * 2 to make the loyalty between the 2 better than cheat
        public bool IsValid => T > R && R > P && P > S && (2 * R) > (T + S);

        public (int scoreA, int scoreB) Evaluate(Move a, Move b) => (a, b) switch
        {
            (Move.Cooperate, Move.Cooperate) => (R, R),
            (Move.Defect, Move.Cooperate) => (T, S),
            (Move.Cooperate, Move.Defect) => (S, T),
            (Move.Defect, Move.Defect) => (P, P),
            _ => throw new ArgumentOutOfRangeException()
        };

    }

    public struct MatchResult
    {
        public int ScoreA;
        public int ScoreB;
        public int CoopA;
        public int CoopB;
    }

    public class SimParams
    {
        public int PopSize = 100; // size of bots
        public int Rounds = 100; // how many rounds repeat
        public int Generations = 200; // how many generations will repeat
        public double Noise = 0.0; // random mistake 0% for now
        public double MutationRate = 0.02; // new player replace random gene 2%
        public int ElitismCount = 5; // best players to repeat next gen without changes
        public int TournamentSize = 3; // best one of 3
        public int MemoryDepth = 1; // memory last match
        public PayoffMatrix Payoffs = new PayoffMatrix();
    }
}