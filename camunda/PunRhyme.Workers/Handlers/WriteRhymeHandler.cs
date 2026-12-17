using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

namespace PunRhyme.Workers.Handlers;

/// <summary>Runs once per pun, in parallel, inside the multi-instance subprocess.</summary>
public sealed class WriteRhymeHandler(IRhymeWriter writer) : IJobHandler
{
    public string JobType => "write-rhyme";

    private sealed record Input(string Item, string Language, string Pun);

    public async Task<object?> HandleAsync(ActivatedJob job, CancellationToken ct)
    {
        var input = job.GetVariables<Input>()!;
        var rhyme = await writer.WriteAsync(
            new RhymeRequest(input.Item, input.Language),
            new PunCandidate(input.Pun),
            ct);
        return new { rhyme = rhyme.Text };
    }
}
