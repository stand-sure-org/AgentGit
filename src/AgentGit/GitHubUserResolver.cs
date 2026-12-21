using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace AgentGit;

internal sealed class GitHubUserResolver(HttpClient httpClient) : IGitHubUserResolver
{
    public async Task<long> GetUserIdAsync(string login, string token, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.github.com/users/{Uri.EscapeDataString(login)}");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("AgentGit", "1.0"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync(GitHubApiJsonContext.Default.UserResponse, cancellationToken)
                   ?? throw new InvalidOperationException($"No user found for {login}");

        return user.Id;
    }
}
