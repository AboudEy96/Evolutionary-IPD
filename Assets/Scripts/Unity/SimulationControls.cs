using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// Connects the buttons on the screen to the SimulationController.
    /// </summary>
    public class SimulationControls : MonoBehaviour
    {
        [SerializeField] private SimulationController simulation;

        [Header("Pause / Resume")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private TMP_Text pauseLabel;

        [Header("Stop at every generation")]
        [SerializeField] private Toggle stopToggle;

        [Header("Skip to generation")]
        [SerializeField] private TMP_InputField generationInput;
        [SerializeField] private Button skipButton;

        [Header("Back to main menu")]
        [SerializeField] private Button menuButton;
        [SerializeField] private string menuScene = "MainMenu";

        private void Start()
        {
            simulation.StopEachGeneration = stopToggle.isOn;

            pauseButton.onClick.AddListener(TogglePause);
            stopToggle.onValueChanged.AddListener(isOn => simulation.StopEachGeneration = isOn);
            skipButton.onClick.AddListener(Skip);
            generationInput.onSubmit.AddListener(text => Skip()); // Enter key
            menuButton.onClick.AddListener(() => SceneManager.LoadScene(menuScene));
        }

        private void Update()
        {
            pauseLabel.text = simulation.IsPaused ? "Resume" : "Pause";
        }

        private void TogglePause()
        {
            simulation.IsPaused = !simulation.IsPaused;
        }

        private void Skip()
        {
            if (int.TryParse(generationInput.text, out int generation))
                simulation.SkipToGeneration(generation);
        }
    }
}
