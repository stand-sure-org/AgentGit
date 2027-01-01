namespace AgentGit;

internal interface IGitHubAppAuthenticator
{
    /// <param name="permissions">What the token may do. Null gives everything the App may do.</param>
    Task<(long InstallationId, string Token, DateTimeOffset ExpiresAt)> AuthenticateAsync(
        string jwt, string owner, string repo, CancellationToken cancellationToken = default,
        Dictionary<string, string>? permissions = null);
}
