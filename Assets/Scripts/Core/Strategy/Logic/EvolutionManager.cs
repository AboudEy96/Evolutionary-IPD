 using System;
using System.Collections.Generic;

namespace EvoIPD.Core
{
    // Settings for one evolutionary run 
    public class EvolutionConfig
    {
        public int PopulationSize { get; set; } = 100;
        public int RoundsPerMatch { get; set; } = 100;
        public int Generations { get; set; } = 200;
        public int MemoryDepth { get; set; } = 3;
        public double CrossoverRate { get; set; } = 0.7;
        public double MutationRate { get; set; } = 0.01;
        public int TournamentSize { get; set; } = 3;
        public int EliteCount { get; set; } = 2;
        public double Noise { get; set; } = 0.0;
        public int Seed { get; set; } = 42;
        public PayoffMatrix Payoff { get; set; } = new PayoffMatrix();
    }

    // one bot in the population 
    public class Agent
    {
        public GenomeStrategy Strategy { get; set; }
        public int TotalScore { get; set; }
        public int TotalCoop { get; set; }
        public int TotalMoves { get; set; }

        // average score per round (normalized between S and T)
        public double Fitness => TotalMoves > 0 ? (double)TotalScore / TotalMoves : 0.0;

        // cooperation ratio across all matches (0.0 to 1.0)
        public double CoopRate => TotalMoves > 0 ? (double)TotalCoop / TotalMoves : 0.0;

        public void ResetStats()
        {
            TotalScore = 0;
            TotalCoop = 0;
            TotalMoves = 0;
        }
    }

    // summary snapshot recorded after each generation 
    public class GenerationStats
    {
        public int Generation { get; set; }
        public double AvgFitness { get; set; }
        public double BestFitness { get; set; }
        public double MinFitness { get; set; }
        public double CoopRate { get; set; }
        public string BestGenomeBits { get; set; }
    }

    // result of testing the best evolved agent against one fixed baseline 
    public class BaselineResult
    {
        public string OpponentName { get; set; }
        public double AgentAvgScore { get; set; }
        public double OppAvgScore { get; set; }
        public double AgentCoopRate { get; set; }
        public double OppCoopRate { get; set; }
    }

    /// <summary>
    /// Runs the Genetic Algorithm over a population of GenomeStrategy agents
    /// </summary>
    public class EvolutionManager
    {
        private readonly EvolutionConfig _config;
        private readonly MatchRunner _runner;
        private readonly List<Agent> _population = new List<Agent>();
        private readonly List<GenerationStats> _history = new List<GenerationStats>();
        private Random _rng;

        public IReadOnlyList<Agent> Population => _population;
        public IReadOnlyList<GenerationStats> History => _history;
        public Agent BestAgent { get; private set; }
        public int CurrentGeneration { get; private set; }

        // constructor & validation 
        public EvolutionManager(EvolutionConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));

            if (_config.PopulationSize < 2)
                throw new ArgumentOutOfRangeException(nameof(config.PopulationSize), "Must be at least 2.");
            if (_config.RoundsPerMatch <= 0)
                throw new ArgumentOutOfRangeException(nameof(config.RoundsPerMatch), "Must be > 0.");
            if (_config.Generations <= 0)
                throw new ArgumentOutOfRangeException(nameof(config.Generations), "Must be > 0.");
            if (_config.TournamentSize < 1 || _config.TournamentSize > _config.PopulationSize)
                throw new ArgumentOutOfRangeException(nameof(config.TournamentSize), "Must be between 1 and PopulationSize.");
            if (_config.EliteCount < 0 || _config.EliteCount > _config.PopulationSize)
                throw new ArgumentOutOfRangeException(nameof(config.EliteCount), "Must be between 0 and PopulationSize.");
            if (_config.CrossoverRate < 0.0 || _config.CrossoverRate > 1.0)
                throw new ArgumentOutOfRangeException(nameof(config.CrossoverRate), "Must be between 0 and 1.");
            if (_config.MutationRate < 0.0 || _config.MutationRate > 1.0)
                throw new ArgumentOutOfRangeException(nameof(config.MutationRate), "Must be between 0 and 1.");
            if (_config.Noise < 0.0 || _config.Noise > 1.0)
                throw new ArgumentOutOfRangeException(nameof(config.Noise), "Must be between 0 and 1.");

            _runner = new MatchRunner(_config.Payoff);
            _rng = new Random(_config.Seed);
        }

        // initialize generation 0 with random binary genomes 
        public void Initialize()
        {
            _rng = new Random(_config.Seed);
            _population.Clear();
            _history.Clear();
            BestAgent = null;
            CurrentGeneration = 0;

            for (int i = 0; i < _config.PopulationSize; i++)
            {
                _population.Add(new Agent
                {
                    Strategy = GenomeStrategy.CreateRandom(_config.MemoryDepth, _rng, $"G0-A{i}")
                });
            }
        }

        // run a full headless evolution (gen 0 .. Generations-1)
        public IReadOnlyList<GenerationStats> Run()
        {
            Initialize();
            EvaluateCurrentGeneration();

            for (int g = 1; g < _config.Generations; g++)
            {
                EvolveNextGeneration();
                EvaluateCurrentGeneration();
            }

            return _history;
        }

        // helper for Unity live mode: advance one generation and evaluate it 
        public GenerationStats AdvanceGeneration()
        {
            EvolveNextGeneration();
            return EvaluateCurrentGeneration();
        }

        // round-robin tournament to compute fitness and cooperation stats 
        public GenerationStats EvaluateCurrentGeneration()
        {
            foreach (Agent agent in _population)
                agent.ResetStats();

            int count = _population.Count;
            int rounds = _config.RoundsPerMatch;

            // each pair plays once; scores and cooperation counts are credited to both sides
            for (int i = 0; i < count; i++)
            {
                Agent a = _population[i];
                for (int j = i + 1; j < count; j++)
                {
                    Agent b = _population[j];
                    MatchResult res = _runner.PlayMatch(a.Strategy, b.Strategy, rounds, _config.Noise, _rng);

                    a.TotalScore += res.ScoreA;
                    a.TotalCoop += res.CoopA;
                    a.TotalMoves += rounds;

                    b.TotalScore += res.ScoreB;
                    b.TotalCoop += res.CoopB;
                    b.TotalMoves += rounds;
                }
            }

            // Aggregate generation metrics
            double sumFitness = 0.0;
            double bestFitness = double.MinValue;
            double minFitness = double.MaxValue;
            long totalCoop = 0;
            long totalMoves = 0;
            Agent best = _population[0];

            foreach (Agent agent in _population)
            {
                double f = agent.Fitness;
                sumFitness += f;
                totalCoop += agent.TotalCoop;
                totalMoves += agent.TotalMoves;

                if (f > bestFitness)
                {
                    bestFitness = f;
                    best = agent;
                }
                if (f < minFitness)
                {
                    minFitness = f;
                }
            }

            BestAgent = best;

            var stats = new GenerationStats
            {
                Generation = CurrentGeneration,
                AvgFitness = sumFitness / count,
                BestFitness = bestFitness,
                MinFitness = minFitness,
                CoopRate = totalMoves > 0 ? (double)totalCoop / totalMoves : 0.0,
                BestGenomeBits = best.Strategy.ToBitString()
            };

            _history.Add(stats);
            return stats;
        }

        // Build next generation via Elitism + Tournament Selection + Crossover + Mutation 
        private void EvolveNextGeneration()
        {
            var nextGen = new List<Agent>(_config.PopulationSize);
            int nextGenNumber = CurrentGeneration + 1;

            // Elitism: copy top agents unchanged into the next generation
            if (_config.EliteCount > 0)
            {
                var sorted = new List<Agent>(_population);
                sorted.Sort((x, y) => y.Fitness.CompareTo(x.Fitness));

                for (int i = 0; i < _config.EliteCount; i++)
                {
                    bool[] eliteGenes = sorted[i].Strategy.CloneGenes();
                    nextGen.Add(new Agent
                    {
                        Strategy = new GenomeStrategy(eliteGenes, _config.MemoryDepth, $"G{nextGenNumber}-E{i}")
                    });
                }
            }

            // Fill remaining slots with offspring
            while (nextGen.Count < _config.PopulationSize)
            {
                Agent parentA = TournamentSelect();
                Agent parentB = TournamentSelect();

                bool[] childGenes = Crossover(parentA.Strategy.CloneGenes(), parentB.Strategy.CloneGenes());
                Mutate(childGenes);

                nextGen.Add(new Agent
                {
                    Strategy = new GenomeStrategy(childGenes, _config.MemoryDepth, $"G{nextGenNumber}-A{nextGen.Count}")
                });
            }

            _population.Clear();
            _population.AddRange(nextGen);
            CurrentGeneration = nextGenNumber;
        }

        // Pick the highest-fitness agent out of k random candidates 
        private Agent TournamentSelect()
        {
            Agent best = _population[_rng.Next(_population.Count)];

            for (int i = 1; i < _config.TournamentSize; i++)
            {
                Agent candidate = _population[_rng.Next(_population.Count)];
                if (candidate.Fitness > best.Fitness)
                    best = candidate;
            }

            return best;
        }

        // Single-point crossover (modifies and returns parentA buffer) 
        private bool[] Crossover(bool[] genesA, bool[] genesB)
        {
            if (_rng.NextDouble() >= _config.CrossoverRate || genesA.Length < 2)
                return genesA;

            int cut = _rng.Next(1, genesA.Length);
            for (int i = cut; i < genesA.Length; i++)
                genesA[i] = genesB[i];

            return genesA;
        }

        // Bit-flip mutation applied independently to each bit
        private void Mutate(bool[] genes)
        {
            for (int i = 0; i < genes.Length; i++)
            {
                if (_rng.NextDouble() < _config.MutationRate)
                    genes[i] = !genes[i];
            }
        }

        // benchmark a trained genome against all classical strategies ---
        public List<BaselineResult> EvaluateAgainstBaselines(
            GenomeStrategy agent,
            int rounds,
            double noise = 0.0,
            Random rng = null)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            Random evalRng = rng ?? _rng;

            IStrategy[] baselines =
            {
                new AlwaysCooperate(),
                new AlwaysDefect(),
                new TitForTat(),
                new GrimTrigger(),
                new Pavlov(),
                new GenerousTitForTat(0.1, evalRng),
                new RandomStrategy(evalRng)
                new GenerousTitForTat(0.1, evalRng)

                
            };

            var results = new List<BaselineResult>(baselines.Length);
            foreach (IStrategy opp in baselines)
            {
                MatchResult res = _runner.PlayMatch(agent, opp, rounds, noise, evalRng);
                results.Add(new BaselineResult
                {
                    OpponentName = opp.Name,
                    AgentAvgScore = (double)res.ScoreA / rounds,
                    OppAvgScore = (double)res.ScoreB / rounds,
                    AgentCoopRate = (double)res.CoopA / rounds,
                    OppCoopRate = (double)res.CoopB / rounds
                });
            }

            return results;
        }
    }
}
