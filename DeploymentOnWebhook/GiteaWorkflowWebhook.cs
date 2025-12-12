using System.Text.Json.Serialization;

namespace DeploymentOnWebhook;

public class GiteaWorkflowWebhook
{
    public string? Action { get; set; }
    public required GiteaWorkflow Workflow { get; set; }
    
    [JsonPropertyName("workflow_run")]
    public required GiteaWorkflowRun WorkflowRun { get; set; }
}

public class GiteaWorkflow
{
    public required string Id { get; set; }
}

public class GiteaWorkflowRun
{
    public int Id { get; set; }
    
    [JsonPropertyName("display_title")]
    public string? DisplayTitle { get; set; }
    public required string Path { get; set; }

    public string? Conclusion { get; set; }
    
    public string? GetVersion()
    {
        var idx = Path.IndexOf('@');

        if (idx < 0)
        {
            return null;
        }
        
        return Path.Substring(idx + 1).Replace("refs/tags/", "");
    }

    public override string ToString()
    {
        return $"- Id: {Id}\n- Display title: {DisplayTitle}\n- Path: {Path}";
    }
}
