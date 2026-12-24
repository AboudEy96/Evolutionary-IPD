using EvoIPD.Core;
using UnityEngine;

public class MatchTest : MonoBehaviour
{
    [SerializeField] private int rounds = 10;

    private void Start()
    {
        var payoff = new PayoffMatrix();
        var runner = new MatchRunner(payoff);

        RunAndLog(runner, new AlwaysCooperate(), new AlwaysDefect());
        RunAndLog(runner, new TitForTat(), new AlwaysDefect());
        RunAndLog(runner, new TitForTat(), new AlwaysCooperate());
        RunAndLog(runner, new SuspiciousTitForTat(), new TitForTat());
        RunAndLog(runner, new SuspiciousTitForTat(), new AlwaysCooperate());
        RunAndLog(runner, new GenerousTitForTat(0.1), new AlwaysDefect());
        RunAndLog(runner, new GenerousTitForTat(0.1), new GrimTrigger());
    }

    private void RunAndLog(MatchRunner runner, IStrategy a, IStrategy b)
    {
        MatchResult res = runner.PlayMatch(a, b, rounds);
        Debug.Log(
            $"{a.Name} vs {b.Name} ({rounds} rounds) => " +
            $"Score: {res.ScoreA} - {res.ScoreB} | Coop: {res.CoopA} - {res.CoopB}");
    }
}
