using System;
using System.Collections.Generic;
using EvoIPD.Core;
using UnityEngine;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// Puts one robot on every hexagon and shows the population on them.
    /// Robot number i always shows agent number i.
    /// </summary>
    public class ArenaVisualizer : MonoBehaviour
    {
        [SerializeField] private RobotView robotPrefab;
        [SerializeField] private Transform spots; // one child per hexagon, ordered from the center outwards

        private readonly List<RobotView> _robots = new List<RobotView>();

        public int SpotCount => spots.childCount;
        public event Action<int> RobotClicked; // gives the robot number

        private void Awake()
        {
            foreach (Transform spot in spots)
            {
                RobotView robot = Instantiate(robotPrefab, spot.position, spot.rotation, transform);
                int number = _robots.Count;
                robot.Clicked += () => RobotClicked?.Invoke(number);
                _robots.Add(robot);
            }
        }

        public Vector3 GetRobotPosition(int number) => _robots[number].transform.position;

        public void ShowNewborns()
        {
            foreach (RobotView robot in _robots)
                robot.ShowNewborn();
        }

        public void HideAll()
        {
            foreach (RobotView robot in _robots)
                robot.Hide();
        }

        // lowScore gives the smallest robot, highScore gives the biggest one
        public void ShowResults(IReadOnlyList<Agent> agents, float lowScore, float highScore)
        {
            for (int i = 0; i < _robots.Count; i++)
            {
                float score = Mathf.InverseLerp(lowScore, highScore, (float)agents[i].Fitness);
                _robots[i].ShowResult(score, (float)agents[i].CoopRate);
            }
        }
    }
}
