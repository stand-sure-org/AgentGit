namespace AgentGit;

internal interface IGitHubUserResolver
{
    Task<long> GetUserIdAsync(string login, string token, CancellationToken cancellationToken = default);
}
