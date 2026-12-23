namespace EvoIPD.Core
{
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