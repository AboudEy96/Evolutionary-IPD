using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// Main menu: Play opens the simulation, CSV shows the experiment results.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameScene = "Game";

        [Header("Screens")]
        [SerializeField] private GameObject menuScreen;
        [SerializeField] private GameObject csvScreen;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button csvButton;
        [SerializeField] private Button backButton;

        private void Start()
        {
            playButton.onClick.AddListener(() => SceneManager.LoadScene(gameScene));
            csvButton.onClick.AddListener(() => ShowCsv(true));
            backButton.onClick.AddListener(() => ShowCsv(false));

            ShowCsv(false);
        }

        private void ShowCsv(bool show)
        {
            csvScreen.SetActive(show);
            menuScreen.SetActive(!show);
        }
    }
}
