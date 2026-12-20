using System;

namespace EvoIPD.Core
{
    public class AlwaysCooperate : IStartegy
    {
        public string Name => "Always-Cooperate";
        public void Reset() { }
        public Move Decide(int round, Move[] myHistory, Move[] oppHistory) => Move.Cooperate;
    }
    
    public class AlwaysDefect : IStartegy
    {
        public string Name => "Always-Defect";
        public void Reset() { }
        public Move Decide(int round, Move[] myHistory, Move[] oppHistory) => Move.Defect;
    }
    
    public class TitForTat : IStartegy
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
}
