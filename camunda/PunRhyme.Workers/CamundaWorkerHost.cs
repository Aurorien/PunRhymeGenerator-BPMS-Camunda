using Camunda.Orchestration.Sdk;
using PunRhyme.Workers.Handlers;

namespace PunRhyme.Workers;

/// <summary>Deploys the BPMN files at startup, then runs one worker per job type until shutdown.</summary>
public sealed class CamundaWorkerHost(
    CamundaClient client,
    IEnumerable<IJobHandler> handlers,
    ILogger<CamundaWorkerHost> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bpmnFiles = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "processes"), "*.bpmn");
        var deployment = await client.DeployResourcesFromFilesAsync(bpmnFiles, ct: stoppingToken);
        foreach (var process in deployment.Processes)
        {
            logger.LogInformation("Deployed {ProcessId} v{Version}", process.ProcessDefinitionId, process.ProcessDefinitionVersion);
        }

        foreach (var handler in handlers)
        {
            // LLM calls can be slow, so the job lock is generous.
            client.CreateJobWorker(
                new JobWorkerConfig { JobType = handler.JobType, JobTimeoutMs = 60_000 },
                WithRetryBackOff(handler));
            logger.LogInformation("Worker started for {JobType}", handler.JobType);
        }

        await client.RunWorkersAsync(ct: stoppingToken);
    }

    /// <summary>
    /// Technical errors (Gemini down, bad key, timeouts) fail the job with retries - 1 and a back-off,
    /// so Camunda tries again later. At 0 retries Camunda raises an incident, visible in Operate.
    /// A BpmnErrorException is a business outcome, not a technical error, and is passed through untouched.
    /// </summary>
    private JobHandler WithRetryBackOff(IJobHandler handler) => async (job, ct) =>
    {
        try
        {
            return await handler.HandleAsync(job, ct);
        }
        catch (Exception e) when (e is not BpmnErrorException and not JobFailureException and not OperationCanceledException)
        {
            var retriesLeft = Math.Max(job.Retries - 1, 0);
            logger.LogWarning("{JobType} failed, {Retries} retries left: {Error}", handler.JobType, retriesLeft, e.Message);
            throw new JobFailureException(e.Message, retries: retriesLeft, retryBackOffMs: RetryBackOffMs);
        }
    };

    private const long RetryBackOffMs = 10_000;
}
