using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

namespace PunRhyme.Workers.Handlers;

public sealed class GeneratePunsHandler(IPunGenerator generator) : IJobHandler
{
    public string JobType => "generate-puns";

    private sealed record Input(string Item, string Language);

    public async Task<object?> HandleAsync(ActivatedJob job, CancellationToken ct)
    {
        var input = job.GetVariables<Input>()!;
        var puns = await generator.GenerateAsync(new RhymeRequest(input.Item, input.Language), ct);
        return new { puns = puns.Select(p => p.Text).ToList() };
    }
}
