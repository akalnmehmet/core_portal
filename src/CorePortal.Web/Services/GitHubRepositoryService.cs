using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace CorePortal.Web.Services;

// Yapılandırılan GitHub kullanıcı veya organizasyon hesabının açık depolarını okur.
public sealed class GitHubRepositoryService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GitHubRepositoryService> _logger;

    public GitHubRepositoryService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GitHubRepositoryService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IReadOnlyList<GitHubRepository>> GetRepositoriesAsync(CancellationToken cancellationToken)
    {
        var owner = _configuration["GitHub:Owner"];
        if (string.IsNullOrWhiteSpace(owner) || !Regex.IsMatch(owner, "^[A-Za-z0-9-]{1,39}$"))
        {
            return [];
        }

        var ownerType = string.Equals(_configuration["GitHub:OwnerType"], "organization", StringComparison.OrdinalIgnoreCase)
            ? "orgs"
            : "users";

        try
        {
            var repos = await _httpClient.GetFromJsonAsync<List<GitHubRepository>>(
                $"{ownerType}/{Uri.EscapeDataString(owner)}/repos?per_page=30&sort=updated",
                cancellationToken);
            return repos ?? [];
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "GitHub depoları alınamadı");
            return [];
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "GitHub isteği zaman aşımına uğradı");
            return [];
        }
    }
}
