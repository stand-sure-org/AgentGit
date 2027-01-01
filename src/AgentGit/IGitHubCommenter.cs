namespace AgentGit;

internal interface IGitHubCommenter
{
    /// <summary>Comments on an issue or PR as the bot, and returns the comment's web address.</summary>
    Task<string> CommentAsync(
        string token, string owner, string repo, int number, string body, CancellationToken cancellationToken = default);
}
