using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCamundaClient(builder.Configuration.GetSection("Camunda"));

var app = builder.Build();

// How long a request waits for the process to finish. A run is a few Gemini calls, and the
// process may loop up to 3 times. Kept below HttpClient's default 100 s timeout.
const long ProcessTimeoutMs = 90_000;

// Starts generate-rhyme and waits for it to end, then returns the judged rhyme.
// Responses:
//   200 { rhyme, pun, score, reason, processInstanceKey }
//   422 { outcome: "noRhymePassed" | "noApprovedPun", processInstanceKey }  (business outcome, process ended)
//   504 { outcome: "timeout" }      (still running, or stuck on an incident: see Operate)
//   503 { outcome: "camundaUnavailable" }
app.MapPost("/rhymes", async (RhymeRequest request, CamundaClient camunda, ILogger<Program> log, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Item))
    {
        return Results.BadRequest(new { error = "item is required" });
    }

    CreateProcessInstanceResult instance;
    try
    {
        instance = await camunda.CreateProcessInstanceAsync(
            new ProcessInstanceCreationInstructionById
            {
                ProcessDefinitionId = ProcessDefinitionId.AssumeExists("generate-rhyme"),
                Variables = new { item = request.Item, language = request.Language ?? "en" },
                AwaitCompletion = true,
                RequestTimeout = ProcessTimeoutMs,
                FetchVariables = ["verdict"],
            },
            ct);
    }
    catch (HttpSdkException e) when (e.Status == StatusCodes.Status504GatewayTimeout)
    {
        log.LogWarning("generate-rhyme did not finish within {Timeout} ms; check Operate for incidents", ProcessTimeoutMs);
        return Results.Json(new { outcome = "timeout" }, statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Exception e) when (e is HttpRequestException or HttpSdkException)
    {
        log.LogError(e, "Could not start generate-rhyme");
        return Results.Json(new { outcome = "camundaUnavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    var processInstanceKey = instance.ProcessInstanceKey.ToString();
    var verdict = instance.Variables.DeserializeAs<VerdictResult>()?.Verdict;

    // The process ends in one of three end events. "Rhyme judged" and "No approved pun" both
    // keep the verdict; only an approved score means it ended at "Rhyme judged".
    if (verdict is null)
    {
        return Results.UnprocessableEntity(new { outcome = "noRhymePassed", processInstanceKey });
    }
    if (verdict.Score < RhymeRules.MinApprovedScore)
    {
        return Results.UnprocessableEntity(new { outcome = "noApprovedPun", processInstanceKey });
    }

    return Results.Ok(new { verdict.Rhyme, verdict.Pun, verdict.Score, verdict.Reason, processInstanceKey });
});

app.Run();

internal sealed record VerdictResult(VerdictVariable? Verdict);

internal sealed record VerdictVariable(string Pun, string Rhyme, int Score, string Reason);
