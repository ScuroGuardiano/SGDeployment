using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;

namespace DeploymentOnWebhook;

public sealed class DiscordWebhookerOptions
{
    public required string WebhookUrl { get; set; }
}

public sealed class DiscordWebhooker
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DiscordWebhooker> _logger;
    
    public DiscordWebhooker(IOptions<DiscordWebhookerOptions> options, HttpClient httpClient, ILogger<DiscordWebhooker> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.BaseAddress = new Uri(options.Value.WebhookUrl);
    }

    public async Task SendBuildStarted(string appName, string version, string? message = null)
    {
        var embed = new Embed()
        {
            Title = "Build rozpoczety!",
            Color = 0xC670FF,
            Description = $"Build aplikacji {appName} został rozpoczęty!",
            Fields =
            [
                new EmbedField
                {
                    Name = "Nazwa aplikacji",
                    Value = appName
                },
                new EmbedField
                {
                    Name = "Wersja",
                    Value = version
                },
            ]
        };

        if (message is not null)
        {
            embed.Fields.Add(
                new EmbedField
                {
                    Name = "Dodatkowe informacje",
                    Value = message
                }
            );
        }

        var webhook = new WebhookExec()
        {
            Username = appName,
            Embeds = [embed]
        };
        
        await SendWebhook(webhook);
    }
    
    public async Task SendBuildError(string appName, string version, string message)
    {
        var embed = new Embed()
        {
            Title = "Build zakończony niepowodzeniem!",
            Color = 0xB22222,
            Description = $"Build aplikacji {appName} został zakończony niepowodzeniem!",
            Fields =
            [
                new EmbedField
                {
                    Name = "Nazwa aplikacji",
                    Value = appName
                },
                new EmbedField
                {
                    Name = "Wersja",
                    Value = version
                },
                new EmbedField
                {
                    Name = "Informacje o błędzie",
                    Value = message
                }
            ]
        };

        var webhook = new WebhookExec()
        {
            Username = appName,
            Embeds = [embed]
        };
        
        await SendWebhook(webhook);
    }
    
    public async Task SendDeploymentStarted(string appName, string version, string? message = null)
    {
        var embed = new Embed()
        {
            Title = "Deployment rozpoczety!",
            Color = 0x008080,
            Description = $"Deployment aplikacji {appName} został rozpoczęty!",
            Fields =
            [
                new EmbedField
                {
                    Name = "Nazwa aplikacji",
                    Value = appName
                },
                new EmbedField
                {
                    Name = "Wersja",
                    Value = version
                },
            ]
        };

        if (message is not null)
        {
            embed.Fields.Add(
                new EmbedField
                {
                    Name = "Dodatkowe informacje",
                    Value = message
                }
            );
        }

        var webhook = new WebhookExec()
        {
            Username = appName,
            Embeds = [embed]
        };
        
        await SendWebhook(webhook);
    }
    
    public async Task SendSuccessNotification(string appName, string version, string? message = null)
    {
        var embed = new Embed()
        {
            Title = "Deployment udany!",
            Color = 0x21FF21,
            Description = $"Deployment aplikacji {appName} zakończony pomyślnie!",
            Fields =
            [
                new EmbedField
                {
                    Name = "Nazwa aplikacji",
                    Value = appName
                },
                new EmbedField
                {
                    Name = "Wersja",
                    Value = version
                }
            ]
        };

        if (message is not null)
        {
            embed.Fields.Add(
                new EmbedField
                {
                    Name = "Dodatkowe informacje",
                    Value = message
                }
            );
        }
        
        var webhook = new WebhookExec()
        {
            Username = appName,
            Embeds = [embed]
        };

        await SendWebhook(webhook);
    }
    
    public async Task SendErrorNotification(string appName, string version, int errorCode, string message)
    {
        var embed = new Embed()
        {
            Title = "Deployment zakończony błędem!",
            Color = 0xB22222,
            Description = $"Deployment aplikacji {appName} zakończony błędem!",
            Fields =
            [
                new EmbedField
                {
                    Name = "Nazwa aplikacji",
                    Value = appName
                },
                new EmbedField()
                {
                    Name = "Wersja",
                    Value = version
                },
                new EmbedField()
                {
                    Name = "Kod błędu",
                    Value = errorCode.ToString()
                },
                new EmbedField
                {
                    Name = "Informacje o błędzie",
                    Value = message
                }
            ]
        };

        var webhook = new WebhookExec()
        {
            Username = appName,
            Embeds = [embed]
        };
        
        await SendWebhook(webhook);
    }

    private async Task SendWebhook(WebhookExec webhook)
    {
        var ret = await _httpClient.PostAsJsonAsync("", webhook, new JsonSerializerOptions()
        {
            TypeInfoResolver = DiscordSerializerContext.Default,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });
        
        var content = await ret.Content.ReadAsStringAsync();
        _logger.LogInformation("Odpowiedź z Discorda: {Content}", content);
    }
}

[JsonSerializable(typeof(WebhookExec))]
internal partial class DiscordSerializerContext : JsonSerializerContext
{
}

internal sealed class WebhookExec
{
    public string? Content { get; set; }
    public string? Username { get; set; }
    public List<Embed>? Embeds { get; set; }
}

internal sealed class Embed
{
    public string? Title { get; set; }
    public string Type { get; } = "rich";
    public string? Description { get; set; }
    public string? Url { get; set; }
    
    public int? Color { get; set; }
    
    public List<EmbedField>? Fields { get; set; }
}

internal sealed class EmbedField
{
    public string? Name { get; set; }
    public string? Value { get; set; }
}