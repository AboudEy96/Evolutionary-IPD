using System.Collections;
using System.Collections.Generic;
using EvoIPD.Core;
using TMPro;
using UnityEngine;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// Runs the genetic algorithm step by step and shows every step on the arena.
    /// The algorithm itself is in EvolutionManager, here we only control the timing.
    /// </summary>
    public class SimulationController : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private ArenaVisualizer arena;
        [SerializeField] private TMP_Text statusText;

        [Header("Playback")]
        [Range(0.1f, 2f)] [SerializeField] private float stepTime = 0.5f; // can be changed while playing

        [Header("Genetic Algorithm")]
        [SerializeField] private int generations = 100;
        [SerializeField] private int roundsPerMatch = 100;
        [Range(1, 4)] [SerializeField] private int memoryDepth = 3;
        [Range(0f, 1f)] [SerializeField] private float crossoverRate = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float mutationRate = 0.01f;
        [SerializeField] private int tournamentSize = 3;
        [SerializeField] private int eliteCount = 2;
        [Range(0f, 1f)] [SerializeField] private float noise = 0f;
        [SerializeField] private int seed = 42;

        private readonly PayoffMatrix _payoff = new PayoffMatrix();
        private EvolutionManager _manager;

        // the buttons on the screen use these two
        public bool IsPaused { get; set; }
        public bool StopEachGeneration { get; set; }

        // the robot info panel reads these
        public IReadOnlyList<Agent> Population => _manager.Population;
        public int Generation => _manager.CurrentGeneration;
        public bool ResultsShown { get; private set; } // false while the robots are leaving or newborn

        private void Start()
        {
            StartSimulation();
        }

        // right click on the component while playing to restart with new values
        [ContextMenu("Restart Simulation")]
        public void StartSimulation()
        {
            StopAllCoroutines();
            IsPaused = false;
            ResultsShown = false;
            _manager = new EvolutionManager(CreateConfig());
            StartCoroutine(PlayFromStart());
        }

        // calculate without animation until the target, then show its result and pause
        public void SkipToGeneration(int target)
        {
            StopAllCoroutines();
            target = Mathf.Clamp(target, 0, generations - 1);

            // the algorithm can't go back, so start again (same seed = same results)
            bool notPlayedYet = _manager.History.Count == 0;
            if (notPlayedYet || target < _manager.CurrentGeneration)
            {
                _manager.Initialize();
                _manager.EvaluateCurrentGeneration();
            }

            while (_manager.CurrentGeneration < target)
                _manager.AdvanceGeneration();

            ShowResults();
            IsPaused = true;
            StartCoroutine(PlayNextGenerations());
        }

        private IEnumerator PlayFromStart()
        {
            // generation 0: random robots
            _manager.Initialize();
            arena.ShowNewborns();
            yield return Wait(stepTime);

            _manager.EvaluateCurrentGeneration();
            ShowResults();
            yield return WaitAfterResults();

            yield return PlayNextGenerations();
        }

        private IEnumerator PlayNextGenerations()
        {
            while (_manager.CurrentGeneration < generations - 1)
            {
                yield return WaitWhilePaused();

                // 1. the old generation leaves
                ResultsShown = false;
                arena.HideAll();
                yield return Wait(stepTime);

                // 2. their children take the places (select + crossover + mutate, then play the matches)
                _manager.AdvanceGeneration();
                arena.ShowNewborns();
                yield return Wait(stepTime);

                // 3. show how each robot behaved and how much it scored
                ShowResults();
                yield return WaitAfterResults();
            }
        }

        private IEnumerator WaitAfterResults()
        {
            yield return Wait(stepTime * 2f);

            if (StopEachGeneration)
                IsPaused = true;
        }

        // like WaitForSeconds, but the time stops while we are paused
        private IEnumerator Wait(float seconds)
        {
            float passed = 0f;
            while (passed < seconds)
            {
                yield return null;
                if (!IsPaused)
                    passed += Time.deltaTime;
            }
        }

        private IEnumerator WaitWhilePaused()
        {
            while (IsPaused)
                yield return null;
        }

        // show the last generation that was played
        private void ShowResults()
        {
            GenerationStats stats = _manager.History[_manager.CurrentGeneration];

            // P = everyone cheats, R = everyone cooperates
            arena.ShowResults(_manager.Population, _payoff.P, _payoff.R);
            ResultsShown = true;

            statusText.text =
                $"Generation {stats.Generation} / {generations - 1}\n" +
                $"Cooperation: {stats.CoopRate * 100f:F0}%\n" +
                $"Average score: {stats.AvgFitness:F2}\n" +
                $"Best score: {stats.BestFitness:F2}";
        }

        private EvolutionConfig CreateConfig()
        {
            return new EvolutionConfig
            {
                PopulationSize = arena.SpotCount, // one robot per hexagon
                RoundsPerMatch = roundsPerMatch,
                Generations = generations,
                MemoryDepth = memoryDepth,
                CrossoverRate = crossoverRate,
                MutationRate = mutationRate,
                TournamentSize = tournamentSize,
                EliteCount = eliteCount,
                Noise = noise,
                Seed = seed,
                Payoff = _payoff
            };
        }
    }
}
