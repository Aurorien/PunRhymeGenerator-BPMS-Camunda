using Camunda.Orchestration.Sdk;

namespace PunRhyme.Workers.Handlers;

/// <summary>
/// One handler per BPMN job type. A handler only reads variables, calls Core and returns
/// the output variables. Returning completes the job; throwing fails it (retries - 1).
/// </summary>
public interface IJobHandler
{
    string JobType { get; }

    Task<object?> HandleAsync(ActivatedJob job, CancellationToken ct);
}
