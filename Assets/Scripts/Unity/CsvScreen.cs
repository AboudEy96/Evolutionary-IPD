using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using EvoIPD.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// Runs the experiments in the background and shows summary.csv as a table.
    /// </summary>
    public class CsvScreen : MonoBehaviour
    {
        [Header("Experiments")]
        [SerializeField] private int runsPerExperiment = 10;
        [SerializeField] private int seed = 42;

        [Header("UI")]
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text tableText;
        [SerializeField] private Button runButton;
        [SerializeField] private Button openFolderButton;

        // what we show from summary.csv: title, column number in the file, position on the screen (%)
        private readonly (string title, int column, int position)[] _columns =
        {
            ("Experiment", 0, 0),
            ("Noise", 1, 30),
            ("Rounds", 2, 42),
            ("Average score", 4, 54),
            ("Best score", 6, 72),
            ("Cooperation", 8, 86)
        };
        private const int RunsColumn = 3;
        private const int CooperationColumn = 8;

        private string _resultsFolder;
        private string _workFolder;
        private Task _experiments;

        // shared with the background thread
        private volatile string _progress;
        private volatile bool _cancelled;

        private void Awake()
        {
            _resultsFolder = Path.Combine(Application.persistentDataPath, "EvoIPD_Results");
            _workFolder = Path.Combine(Application.temporaryCachePath, "EvoIPD_Running");

            runButton.onClick.AddListener(StartExperiments);
            openFolderButton.onClick.AddListener(() => Application.OpenURL(new Uri(_resultsFolder).AbsoluteUri));

            ShowTable();
        }

        private void OnDestroy()
        {
            _cancelled = true;
        }

        // --- run the experiments ---

        private void StartExperiments()
        {
            runButton.interactable = false;
            _progress = "Starting...";
            _experiments = Task.Run(RunExperiments);
        }

        // background thread: no Unity API here
        private void RunExperiments()
        {
            ExperimentRunner.RunSuite(
                ExperimentRunner.CreateDefaultSuite(), runsPerExperiment, seed, _workFolder, ReportProgress);

            // replace the old results only after everything finished
            Directory.CreateDirectory(_resultsFolder);
            foreach (string file in Directory.GetFiles(_workFolder, "*.csv"))
                File.Copy(file, Path.Combine(_resultsFolder, Path.GetFileName(file)), true);
        }

        private void ReportProgress(string message)
        {
            if (_cancelled)
                throw new OperationCanceledException(); // we left the menu, stop working

            _progress = message;
        }

        private void Update()
        {
            if (_experiments == null) return;

            messageText.text = _progress;
            if (!_experiments.IsCompleted) return;

            runButton.interactable = true;
            if (_experiments.IsFaulted)
                messageText.text = "Error: " + _experiments.Exception.GetBaseException().Message;
            else
                ShowTable();

            _experiments = null;
        }

        // --- show the results ---

        private void ShowTable()
        {
            string path = Path.Combine(_resultsFolder, "summary.csv");
            bool hasResults = File.Exists(path);
            openFolderButton.interactable = hasResults;

            if (!hasResults)
            {
                messageText.text = "No results yet. Press Run to start the experiments.";
                tableText.text = "";
                return;
            }

            string[] lines = File.ReadAllLines(path);
            var table = new StringBuilder();

            // titles
            foreach (var (title, _, position) in _columns)
                table.Append($"<pos={position}%><b>{title}</b>");
            table.AppendLine();

            // one row for each experiment (line 0 is the CSV header)
            string runs = "";
            for (int i = 1; i < lines.Length; i++)
            {
                string[] cells = lines[i].Split(',');
                runs = cells[RunsColumn];

                foreach (var (_, column, position) in _columns)
                    table.Append($"<pos={position}%>{FormatCell(column, cells[column])}");
                table.AppendLine();
            }

            messageText.text = $"Last generation of each experiment, average of {runs} runs";
            tableText.text = table.ToString();
        }

        // the file has 0.9512, we show 95%
        private string FormatCell(int column, string value)
        {
            if (column != CooperationColumn) return value;

            double rate = double.Parse(value, CultureInfo.InvariantCulture);
            return $"{rate * 100:F0}%";
        }
    }
}
