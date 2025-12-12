using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace DeploymentOnWebhook;

public class DeploymentServiceOptions
{
    public required string DeploymentProgramPath { get; set; }
}

public class DeploymentService
{
    public DeploymentService(IOptions<DeploymentServiceOptions> options, DiscordWebhooker? discordWebhooker, ILogger<DeploymentService> logger)
    {
        _discordWebhooker = discordWebhooker;
        _logger = logger;
        _options = options.Value;
    }

    private readonly DeploymentServiceOptions _options;
    private readonly DiscordWebhooker? _discordWebhooker;
    private readonly ILogger<DeploymentService> _logger;
    
    private static readonly Regex AppNameRegex = new Regex(
        @"^[a-zA-Z0-9_-]{1,64}$",
        RegexOptions.Compiled
    );
    
    public async Task Deploy(string appName, GiteaWorkflowWebhook giteaWebhook)
    {
        if (!AppNameRegex.IsMatch(appName))
        {
            throw new InvalidOperationException($"Niewłaściwa nazwa aplikacji: {appName}, nazwa może się składać tylko z a-zA-Z0-9_- i być nie dłuższa niż 64 znaki");
        }
        
        ProcessStartInfo startInfo = new ProcessStartInfo(
            "/usr/bin/bash", $"-c \"{_options.DeploymentProgramPath} {appName}\""
        )
        {
            RedirectStandardError =  true,
            RedirectStandardOutput = true
        };
        
        
        _logger.LogInformation("Executing process: {ProcessName} {Arguments}", startInfo.FileName, startInfo.Arguments);
        Process? process = Process.Start(startInfo);

        if (process is null)
        {
            // Nie wiem co w tej sytuacji zrobić XD No nie ma procesu i chuj XD
            throw new InvalidOperationException($"Nie udało się wystartować programu: {appName}");
        }
        
        await (_discordWebhooker?.SendDeploymentStarted(
            appName,
            giteaWebhook.WorkflowRun.GetVersion() ?? "???",
            giteaWebhook.WorkflowRun.ToString()
        ) ?? Task.CompletedTask);
        
        await process.WaitForExitAsync(TimeSpan.FromMinutes(5));
        
        if (process.ExitCode == 0)
        {
            await (_discordWebhooker?.SendSuccessNotification(
                appName,
                giteaWebhook.WorkflowRun.GetVersion() ?? "???",
                giteaWebhook.WorkflowRun.ToString()
            ) ?? Task.CompletedTask);
            
            _logger.LogInformation("Deployment appki {AppName}@{GetVersion} zakończony pomyślnie!", appName, giteaWebhook.WorkflowRun.GetVersion());
        }
        else
        {
            var stdout = await process.StandardOutput.ReadToEndAsync();
            
            await (_discordWebhooker?.SendErrorNotification(
                appName,
                giteaWebhook.WorkflowRun.GetVersion() ?? "???",
                process.ExitCode,
                stdout
            ) ?? Task.CompletedTask);
            
            _logger.LogError("Deployment appki {AppName}@{GetVersion} się wywalił. Kod błędu: {ErrorCode}, wiadomość: {ErrorMessage}",
                appName,
                giteaWebhook.WorkflowRun.GetVersion(),
                process.ExitCode,
                stdout
            );
        }
    }
}
