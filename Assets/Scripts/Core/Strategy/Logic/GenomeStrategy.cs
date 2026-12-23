using System;

namespace EvoIPD.Core
{
    /// <summary>
    /// Strategy encoded as a binary genome 0 = Cooperate, 1 = Defect
    /// maps the last m rounds of both players moves to the next decision
    /// </summary>
    public class GenomeStrategy : IStrategy
    {
        private readonly bool[] _genes;
        private readonly int _memoryDepth;
        private readonly int _tableSize;

        public string Name { get; }
        public int MemoryDepth => _memoryDepth;
        public int GenomeLength => _genes.Length;

        public static int GetRequiredLength(int memoryDepth)
        {
            if (memoryDepth < 1 || memoryDepth > 4)
                throw new ArgumentOutOfRangeException(nameof(memoryDepth), "Depth must be between 1 and 4.");

            int tableSize = 1 << (2 * memoryDepth); // 2^(2*m)
            int preGameBits = 2 * memoryDepth;
            return tableSize + preGameBits;
        }

        public GenomeStrategy(bool[] genes, int memoryDepth = 3, string name = null)
        {
            if (genes == null)
                throw new ArgumentNullException(nameof(genes));
            int requiredLength = GetRequiredLength(memoryDepth);
            if (genes.Length != requiredLength)
                throw new ArgumentException(
                    $"Expected genome length {requiredLength} for memory depth {memoryDepth}, got {genes.Length}.",
                    nameof(genes));

            // store a copy so external mutations don't affect this strategy
            _genes = (bool[])genes.Clone();
            _memoryDepth = memoryDepth;
            _tableSize = 1 << (2 * memoryDepth);
            Name = name ?? $"Genome-M{memoryDepth}";
        }

        public static GenomeStrategy CreateRandom(int memoryDepth, Random rng, string name = null)
        {
            if (rng == null)
                throw new ArgumentNullException(nameof(rng));

            int length = GetRequiredLength(memoryDepth);
            bool[] genes = new bool[length];

            for (int i = 0; i < length; i++)
                genes[i] = rng.Next(2) == 1;

            return new GenomeStrategy(genes, memoryDepth, name);
        }

        public bool[] CloneGenes() => (bool[])_genes.Clone();

        public string ToBitString()
        {
            char[] bits = new char[_genes.Length];
            for (int i = 0; i < _genes.Length; i++)
                bits[i] = _genes[i] ? '1' : '0';

            return new string(bits);
        }

        public void Reset() { }

        public Move Decide(int round, Move[] myHistory, Move[] oppHistory)
        {
            int index = 0;

            // encode the last m rounds from oldest to newest into a lookup index
            for (int i = 0; i < _memoryDepth; i++)
            {
                int targetRound = round - _memoryDepth + i;
                int myBit;
                int oppBit;

                if (targetRound < 0)
                {
                    // read pre-game memory bits stored after the lookup table
                    int preIndex = _memoryDepth + targetRound;
                    int offset = _tableSize + (preIndex * 2);
                    myBit = _genes[offset] ? 1 : 0;
                    oppBit = _genes[offset + 1] ? 1 : 0;
                }
                else
                {
                    myBit = myHistory[targetRound] == Move.Defect ? 1 : 0;
                    oppBit = oppHistory[targetRound] == Move.Defect ? 1 : 0;
                }

                index = (index << 2) | (myBit << 1) | oppBit;
            }

            return _genes[index] ? Move.Defect : Move.Cooperate;
        }
    }
}
