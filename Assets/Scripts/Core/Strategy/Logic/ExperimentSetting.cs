using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace EvoIPD.Core
{
    // defines one experiment condition (e.g. Noise 5%, Short game, etc.) ---
    public class ExperimentSetting
    {
        public string Name { get; set; }
        public int PopulationSize { get; set; } = 100;
        public int RoundsPerMatch { get; set; } = 100;
        public int Generations { get; set; } = 200;
        public int MemoryDepth { get; set; } = 3;
        public double CrossoverRate { get; set; } = 0.7;
        public double MutationRate { get; set; } = 0.01;
        public int TournamentSize { get; set; } = 3;
        public int EliteCount { get; set; } = 2;
        public double Noise { get; set; } = 0.0;
        public Func<PayoffMatrix> PayoffFactory { get; set; } = () => new PayoffMatrix();
    }

    /// <summary>
    /// Runs repeated independent GA experiments and exports CSV files for analysis.
    /// </summary>
    public static class ExperimentRunner
    {
        // --- Default experiment suite covering noise levels and game lengths ---
        public static List<ExperimentSetting> CreateDefaultSuite(
            int populationSize = 100,
            int roundsPerMatch = 100,
            int generations = 200,
            int memoryDepth = 3,
            double crossoverRate = 0.7,
            double mutationRate = 0.01,
            int tournamentSize = 3,
            int eliteCount = 2)
        {
            ExperimentSetting Make(string name, double noise, int rounds) => new ExperimentSetting
            {
                Name = name,
                PopulationSize = populationSize,
                RoundsPerMatch = rounds,
                Generations = generations,
                MemoryDepth = memoryDepth,
                CrossoverRate = crossoverRate,
                MutationRate = mutationRate,
                TournamentSize = tournamentSize,
                EliteCount = eliteCount,
                Noise = noise
            };

            return new List<ExperimentSetting>
            {
                Make("Baseline_Noise0", 0.00, roundsPerMatch),
                Make("Noise_0.01",      0.01, roundsPerMatch),
                Make("Noise_0.05",      0.05, roundsPerMatch),
                Make("Noise_0.10",      0.10, roundsPerMatch),
                Make("ShortGame_20",    0.00, 20),
                Make("LongGame_200",    0.00, 200)
                // Optional temptation test (make sure PayoffMatrix satisfies 2*R > T + S):
                // new ExperimentSetting { Name = "Temptation_T4", PayoffFactory = () => /* your T=4 constructor */ new PayoffMatrix() }
            };
        }

        // runs all settings * runsPerSetting and writes 3 CSV files 
        public static void RunSuite(
            List<ExperimentSetting> settings,
            int runsPerSetting,
            int baseSeed,
            string outputDirectory,
            Action<string> onProgress = null)
        {
            if (settings == null || settings.Count == 0)
                throw new ArgumentException("Settings list cannot be empty.", nameof(settings));
            if (runsPerSetting <= 0)
                throw new ArgumentOutOfRangeException(nameof(runsPerSetting), "Must be > 0.");

            Directory.CreateDirectory(outputDirectory);

            string genPath = Path.Combine(outputDirectory, "generations.csv");
            string summaryPath = Path.Combine(outputDirectory, "summary.csv");
            string baselinePath = Path.Combine(outputDirectory, "baselines.csv");

            var inv = CultureInfo.InvariantCulture;

            using var genWriter = new StreamWriter(genPath, false, Encoding.UTF8);
            using var sumWriter = new StreamWriter(summaryPath, false, Encoding.UTF8);
            using var baseWriter = new StreamWriter(baselinePath, false, Encoding.UTF8);

            // CSV headers
            genWriter.WriteLine("Setting,Run,Seed,Generation,AvgFitness,BestFitness,MinFitness,CoopRate");
            sumWriter.WriteLine("Setting,Noise,Rounds,Runs,AvgFinalFitnessMean,AvgFinalFitnessStd,BestFitnessMean,BestFitnessStd,CoopRateMean,CoopRateStd,TopGenome");
            baseWriter.WriteLine("Setting,Run,Seed,Opponent,AgentAvgScore,OppAvgScore,AgentCoopRate,OppCoopRate");

            // execute each setting across independent seeded runs
            for (int sIdx = 0; sIdx < settings.Count; sIdx++)
            {
                ExperimentSetting setting = settings[sIdx];
                var finalAvgList = new List<double>(runsPerSetting);
                var finalBestList = new List<double>(runsPerSetting);
                var finalCoopList = new List<double>(runsPerSetting);

                double topBestOverall = double.MinValue;
                string topGenomeOverall = "";

                for (int run = 0; run < runsPerSetting; run++)
                {
                    int seed = baseSeed + (sIdx * 1000) + run;
                    onProgress?.Invoke($"Running {setting.Name} - Run {run + 1}/{runsPerSetting} (Seed {seed})");

                    var config = new EvolutionConfig
                    {
                        PopulationSize = setting.PopulationSize,
                        RoundsPerMatch = setting.RoundsPerMatch,
                        Generations = setting.Generations,
                        MemoryDepth = setting.MemoryDepth,
                        CrossoverRate = setting.CrossoverRate,
                        MutationRate = setting.MutationRate,
                        TournamentSize = setting.TournamentSize,
                        EliteCount = setting.EliteCount,
                        Noise = setting.Noise,
                        Seed = seed,
                        Payoff = setting.PayoffFactory()
                    };

                    var manager = new EvolutionManager(config);
                    IReadOnlyList<GenerationStats> history = manager.Run();

                    // write per-generation data
                    foreach (GenerationStats g in history)
                    {
                        genWriter.WriteLine(string.Format(
                            inv,
                            "{0},{1},{2},{3},{4:F4},{5:F4},{6:F4},{7:F4}",
                            Escape(setting.Name), run + 1, seed, g.Generation,
                            g.AvgFitness, g.BestFitness, g.MinFitness, g.CoopRate));
                    }

                    // record final generation metrics for mean/std summary
                    GenerationStats last = history[history.Count - 1];
                    finalAvgList.Add(last.AvgFitness);
                    finalBestList.Add(last.BestFitness);
                    finalCoopList.Add(last.CoopRate);

                    if (last.BestFitness > topBestOverall)
                    {
                        topBestOverall = last.BestFitness;
                        topGenomeOverall = last.BestGenomeBits;
                    }

                    // evaluate final best genome against classical baselines
                    var evalRng = new Random(seed + 500);
                    List<BaselineResult> baselineResults = manager.EvaluateAgainstBaselines(
                        manager.BestAgent.Strategy,
                        setting.RoundsPerMatch,
                        setting.Noise,
                        evalRng);

                    foreach (BaselineResult br in baselineResults)
                    {
                        baseWriter.WriteLine(string.Format(
                            inv,
                            "{0},{1},{2},{3},{4:F4},{5:F4},{6:F4},{7:F4}",
                            Escape(setting.Name), run + 1, seed, Escape(br.OpponentName),
                            br.AgentAvgScore, br.OppAvgScore, br.AgentCoopRate, br.OppCoopRate));
                    }
                }

                // write aggregated Mean & Sample StdDev row
                var (avgMean, avgStd) = ComputeMeanAndStd(finalAvgList);
                var (bestMean, bestStd) = ComputeMeanAndStd(finalBestList);
                var (coopMean, coopStd) = ComputeMeanAndStd(finalCoopList);

                sumWriter.WriteLine(string.Format(
                    inv,
                    "{0},{1:F2},{2},{3},{4:F4},{5:F4},{6:F4},{7:F4},{8:F4},{9:F4},{10}",
                    Escape(setting.Name), setting.Noise, setting.RoundsPerMatch, runsPerSetting,
                    avgMean, avgStd, bestMean, bestStd, coopMean, coopStd, topGenomeOverall));

                genWriter.Flush();
                sumWriter.Flush();
                baseWriter.Flush();
            }

            onProgress?.Invoke($"All experiments finished. CSV saved to: {outputDirectory}");
        }

        // mean and sample standard deviation (n - 1) 
        private static (double mean, double std) ComputeMeanAndStd(List<double> values)
        {
            if (values.Count == 0) return (0.0, 0.0);

            double sum = 0.0;
            foreach (double v in values) sum += v;
            double mean = sum / values.Count;

            if (values.Count == 1) return (mean, 0.0);

            double sumSq = 0.0;
            foreach (double v in values)
            {
                double diff = v - mean;
                sumSq += diff * diff;
            }

            return (mean, Math.Sqrt(sumSq / (values.Count - 1)));
        }

        // escape quotes for valid CSV 
        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains(",") || value.Contains("\""))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }
    }
}
