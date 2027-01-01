using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace AgentGit;

internal sealed class GitHubCommenter(HttpClient httpClient) : IGitHubCommenter
{
    public async Task<string> CommentAsync(
        string token, string owner, string repo, int number, string body, CancellationToken cancellationToken = default)
    {
        // GitHub treats a PR's conversation as an issue, so this covers both
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.github.com/repos/{owner}/{repo}/issues/{number}/comments");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("AgentGit", "1.0"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Content = JsonContent.Create(
            new CommentRequest { Body = body }, GitHubApiJsonContext.Default.CommentRequest);

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        CommentResponse comment = await response.Content.ReadFromJsonAsync(
                                      GitHubApiJsonContext.Default.CommentResponse, cancellationToken)
                                  ?? throw new InvalidOperationException("Failed to parse comment response");

        return comment.HtmlUrl;
    }
}
