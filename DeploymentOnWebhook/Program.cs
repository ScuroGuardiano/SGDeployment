using System.Text.Json.Serialization;
using DeploymentOnWebhook;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

var token = Environment.GetEnvironmentVariable("API_TOKEN");
var discordWebhookUrl = Environment.GetEnvironmentVariable("DISCORD_WEBHOOK_URL");
var deploymentProgramPath = Environment.GetEnvironmentVariable("DEPLOYMENT_PROGRAM_PATH") ?? "/opt/docker/docker-kompot";

if (token is null)
{
    throw new InvalidOperationException("Missing environment variable API_TOKEN");
}

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.Configure<DeploymentServiceOptions>(options => options.DeploymentProgramPath = deploymentProgramPath);
builder.Services.AddScoped<DeploymentService>();

if (discordWebhookUrl is not null)
{
    builder.Services.Configure<DiscordWebhookerOptions>(c => c.WebhookUrl = discordWebhookUrl);
    builder.Services.AddHttpClient<DiscordWebhooker>();
}

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("webhook/{workflowId}/{appName}", async (HttpContext ctx, 
    DiscordWebhooker? discordWebhooker,
    DeploymentService deploymentService,
    string workflowId,
    string appName,
    [FromBody] GiteaWorkflowWebhook workflowWebhook) =>
{
    if (ctx.Request.Headers.TryGetValue("Authorization", out var authHeader) && authHeader == token)
    {
        ctx.Response.ContentType = "application/json";

        if (workflowWebhook.Workflow.Id != workflowId)
        {
            return;
        }
        
        ctx.Response.StatusCode = StatusCodes.Status204NoContent;

        if (discordWebhooker is not null)
        {
            if (workflowWebhook.Action == "requested")
            {
                await discordWebhooker.SendBuildStarted(
                    "uwu",
                    workflowWebhook.WorkflowRun.GetVersion() ?? "???",
                    $"Workflow run:\n{workflowWebhook.WorkflowRun}");
            }

            if (workflowWebhook.Action == "completed")
            {
                if (workflowWebhook.WorkflowRun.Conclusion == "success")
                {
                    await deploymentService.Deploy(appName, workflowWebhook);
                }

                if (workflowWebhook.WorkflowRun.Conclusion == "failure")
                {
                    await discordWebhooker.SendBuildError("uwu",
                        workflowWebhook.WorkflowRun.GetVersion() ?? "???",
                        $"Workflow run: {workflowWebhook.WorkflowRun}");
                }
            }
        }
    }
    else
    {
        // Nie masz tokena, nie ma endpointa i chuj
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
    }
});
    
app.Run();

[JsonSerializable(typeof(GiteaWorkflowWebhook))] 
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}
