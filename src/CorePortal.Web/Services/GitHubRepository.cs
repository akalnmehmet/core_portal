using System.Text.Json.Serialization;

namespace CorePortal.Web.Services;

// GitHub REST API yanıtından okunan herkese açık depo özeti.
public sealed class GitHubRepository
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = "";
}
