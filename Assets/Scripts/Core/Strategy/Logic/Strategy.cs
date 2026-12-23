using System;

namespace EvoIPD.Core
{
    public class AlwaysCooperate : IStrategy
    {
        public string Name => "Always-Cooperate";
        public void Reset() { }
        public Move Decide(int round, Move[] myHistory, Move[] oppHistory) => Move.Cooperate;
    }
    
    public class AlwaysDefect : IStrategy
    {
        public string Name => "Always-Defect";
        public void Reset() { }
        public Move Decide(int round, Move[] myHistory, Move[] oppHistory) => Move.Defect;
    }
    
    public class TitForTat : IStrategy
    {

        public string Name => "Tit-For-Tat";
        
        public void Reset() { }


        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            // if we are in first round make it always cooperate else make it TitForTat
            if (round == 0)
                return Move.Cooperate;
            
            return oppHistory[round - 1];
        }
    }
    
// grim if someone cheats i will always cheater.
    public class GrimTrigger : IStrategy
    {
        private bool _betrayed;

        public string Name => "Grim-Trigger";

        public void Reset()
        {
            _betrayed = false;
        }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            if (round == 0)
                return Move.Cooperate;

            if (oppHistory[round - 1] == Move.Defect)
                _betrayed = true;

            return _betrayed ? Move.Defect : Move.Cooperate;
        }
    }

 // Pavlov if may last strategy same as opponent last strategy cooperate, if it was different defect
    public class Pavlov : IStrategy
    {
        public string Name => "Pavlov";

        public void Reset() { }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            // first round cooperate
            if (round == 0)
                return Move.Cooperate;
            
            
            return myHistory[round - 1] == oppHistory[round - 1]
                ? Move.Cooperate
                : Move.Defect;
        }
    }

 // random 50% cooperate and 50% defect
    public class RandomStrategy : IStrategy
    {
        private readonly Random _rng;

        public string Name => "Random";

        public RandomStrategy(Random rng = null)
        {
            _rng = rng != null ? rng : new Random();
        }

        public void Reset() { }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            return _rng.NextDouble() < 0.5 ? Move.Cooperate : Move.Defect;
        }
    }
        // SoftMajority cooperates on round 0 and whenever opponent's total cooperations >= total defections
    public class SoftMajority : IStrategy
    {
        private int _oppCoopCount;
        private int _oppDefectCount;

        public string Name => "Soft-Majority";

        public void Reset()
        {
            _oppCoopCount = 0;
            _oppDefectCount = 0;
        }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            if (round == 0)
                return Move.Cooperate;

            if (oppHistory[round - 1] == Move.Cooperate)
                _oppCoopCount++;
            else
                _oppDefectCount++;

            return _oppCoopCount >= _oppDefectCount
                ? Move.Cooperate
                : Move.Defect;
        }
    }
}
