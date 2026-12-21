    namespace EvoIPD.Core
    {
        public interface IStrategy
        {
            string Name { get; }
            Move Decide(int round, Move[] myHistory, Move[] oppHistory); // move to return what it's gonna decide
            void Reset();
        }
    }