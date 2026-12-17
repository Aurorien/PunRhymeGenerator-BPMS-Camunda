using Camunda.Orchestration.Sdk;
using PunRhyme.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCamundaClient(builder.Configuration.GetSection("Camunda"));

var app = builder.Build();

app.MapPost("/rhymes", async (RhymeRequest request, CamundaClient camunda, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Item))
    {
        return Results.BadRequest(new { error = "item is required" });
    }

    var instance = await camunda.CreateProcessInstanceAsync(
        new ProcessInstanceCreationInstructionById
        {
            ProcessDefinitionId = ProcessDefinitionId.AssumeExists("generate-rhyme"),
            Variables = new { item = request.Item, language = request.Language ?? "en" },
        },
        ct);

    return Results.Accepted(value: new { processInstanceKey = instance.ProcessInstanceKey.ToString() });
});

app.Run();
