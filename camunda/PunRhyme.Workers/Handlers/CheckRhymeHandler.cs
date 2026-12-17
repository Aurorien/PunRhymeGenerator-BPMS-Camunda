using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

namespace PunRhyme.Workers.Handlers;

/// <summary>
/// Runs once per pun inside the multi-instance subprocess. Its output, "candidate", is the
/// subprocess's output element: the engine collects one per pun into "candidates".
/// </summary>
public sealed class CheckRhymeHandler(IRhymeChecker checker) : IJobHandler
{
    public string JobType => "check-rhyme";

    private sealed record Input(string Item, string Language, string Pun, string Rhyme);

    public Task<object?> HandleAsync(ActivatedJob job, CancellationToken ct)
    {
        var input = job.GetVariables<Input>()!;
        var result = checker.Check(
            new RhymeRequest(input.Item, input.Language),
            new RhymeCandidate(new PunCandidate(input.Pun), input.Rhyme));
        return Task.FromResult<object?>(new
        {
            candidate = new { pun = input.Pun, rhyme = input.Rhyme, passed = result.Passed, problems = result.Problems },
        });
    }
}
