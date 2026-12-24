using System.Collections.Generic;
using EvoIPD.Core;
using TMPro;
using UnityEngine;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// While the simulation is paused, click a robot to see its statistics in a box next to it.
    /// </summary>
    public class RobotInfoPanel : MonoBehaviour
    {
        [SerializeField] private SimulationController simulation;
        [SerializeField] private ArenaVisualizer arena;
        [SerializeField] private RectTransform box;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Transform marker; // yellow circle under the selected robot
        [SerializeField] private float robotHeight = 1.5f; // the box starts at the middle of the robot

        private const int Nobody = -1;
        private int _selected = Nobody;
        private int _selectedGeneration;

        private void Start()
        {
            arena.RobotClicked += OnRobotClicked;
            Close();
        }

        private void OnDestroy()
        {
            arena.RobotClicked -= OnRobotClicked;
        }

        // close the box after Resume, or after we skip to another generation
        private void Update()
        {
            if (_selected == Nobody) return;

            if (!simulation.IsPaused || simulation.Generation != _selectedGeneration)
                Close();
        }

        private void OnRobotClicked(int number)
        {
            if (!simulation.IsPaused) return;

            // second click on the same robot closes the box
            if (number == _selected)
            {
                Close();
                return;
            }

            _selected = number;
            _selectedGeneration = simulation.Generation;
            infoText.text = Describe(simulation.Population[number]);
            PlaceBox(arena.GetRobotPosition(number));
            box.gameObject.SetActive(true);

            marker.position = arena.GetRobotPosition(number);
            marker.gameObject.SetActive(true);
        }

        private void Close()
        {
            _selected = Nobody;
            box.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
        }

        private string Describe(Agent agent)
        {
            string title = $"<b>Robot {agent.Strategy.Name}</b>\n";

            if (!simulation.ResultsShown)
                return title + "Newborn, did not play yet";

            // gene 1 = everybody cooperated, then the opponent cheated in the last round
            bool cheatsBack = agent.Strategy.ToBitString()[1] == '1';

            return title +
                   $"Rank: {GetRank(agent)} / {simulation.Population.Count}\n" +
                   $"Average score: {agent.Fitness:F2}\n" +
                   $"Cooperation: {agent.CoopRate * 100:F0}%\n" +
                   $"If cheated: {(cheatsBack ? "cheats back" : "forgives")}";
        }

        // 1 = best score
        private int GetRank(Agent agent)
        {
            int rank = 1;
            foreach (Agent other in simulation.Population)
            {
                if (other.Fitness > agent.Fitness)
                    rank++;
            }
            return rank;
        }

        // next to the robot, always towards the middle of the screen so it never goes outside
        private void PlaceBox(Vector3 robotPosition)
        {
            Vector3 screen = Camera.main.WorldToScreenPoint(robotPosition + Vector3.up * robotHeight);
            bool onRight = screen.x > Screen.width / 2f;
            bool onTop = screen.y > Screen.height / 2f;

            box.pivot = new Vector2(onRight ? 1f : 0f, onTop ? 1f : 0f);

            float gap = Screen.width * 0.04f; // do not cover the robot itself
            box.position = new Vector3(screen.x + (onRight ? -gap : gap), screen.y, 0f);
        }
    }
}
