namespace EvoIPD.Core
{
    public interface IStartegy
    {
        string Name { get; }
        void Decide(int round, Move myLast, Move oppLast);
        void Reset();
    }
}