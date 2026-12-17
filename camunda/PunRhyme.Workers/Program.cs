using Camunda.Orchestration.Sdk;
using PunRhyme.Core;
using PunRhyme.Core.Checking;
using PunRhyme.Core.Llm;
using PunRhyme.Workers;
using PunRhyme.Workers.Handlers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddCamundaClient(builder.Configuration.GetSection("Camunda"));

// Gemini: the key comes from GOOGLE_API_KEY (same as the Next.js app) or Gemini:ApiKey.
var apiKey = builder.Configuration["GOOGLE_API_KEY"] ?? builder.Configuration["Gemini:ApiKey"]
    ?? throw new InvalidOperationException("Set GOOGLE_API_KEY (or Gemini:ApiKey) to call Gemini");
builder.Services.AddSingleton(new GeminiSettings(apiKey, GeminiClient.DefaultModels));
builder.Services.AddHttpClient<GeminiClient>();

builder.Services.AddSingleton<IPunGenerator, GeminiPunGenerator>();
builder.Services.AddSingleton<IRhymeWriter, GeminiRhymeWriter>();
builder.Services.AddSingleton<IRhymeChecker, RhymeChecker>();
builder.Services.AddSingleton<IJudge, GeminiJudge>();

builder.Services.AddSingleton<IJobHandler, GeneratePunsHandler>();
builder.Services.AddSingleton<IJobHandler, WriteRhymeHandler>();
builder.Services.AddSingleton<IJobHandler, CheckRhymeHandler>();
builder.Services.AddSingleton<IJobHandler, JudgeHandler>();

builder.Services.AddHostedService<CamundaWorkerHost>();

builder.Build().Run();
