using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

namespace PunRhyme.Workers.Handlers;

/// <summary>
/// Picks the best of the rhymes that passed the check ("rhymes" is mapped in the BPMN).
/// If even the best one scores too low, that is a business outcome, not a technical error:
/// it throws the BPMN error NO_APPROVED_PUN, which a boundary event in the process catches.
/// </summary>
public sealed class JudgeHandler(IJudge judge) : IJobHandler
{
    public const string NoApprovedPun = "NO_APPROVED_PUN";

    public string JobType => "judge";

    private sealed record Candidate(string Pun, string Rhyme);

    // MinScore is optional: start an instance with e.g. {"minScore": 11} to force the BPMN error.
    private sealed record Input(string Item, string Language, List<Candidate> Rhymes, int? MinScore);

    public async Task<object?> HandleAsync(ActivatedJob job, CancellationToken ct)
    {
        var input = job.GetVariables<Input>()!;
        var verdict = await judge.JudgeAsync(
            new RhymeRequest(input.Item, input.Language),
            input.Rhymes.Select(c => new RhymeCandidate(new PunCandidate(c.Pun), c.Rhyme)).ToList(),
            ct);

        var minScore = input.MinScore ?? RhymeRules.MinApprovedScore;
        var output = new
        {
            verdict = new { pun = verdict.Rhyme.Pun.Text, rhyme = verdict.Rhyme.Text, score = verdict.Score, reason = verdict.Reason },
        };

        if (!verdict.IsApproved(minScore))
        {
            throw new BpmnErrorException(
                NoApprovedPun,
                $"Best rhyme scored {verdict.Score}, needs at least {minScore}",
                variables: output);
        }

        return output;
    }
}
