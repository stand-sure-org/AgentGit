namespace AgentGit;

public sealed class GitHubAppSettings
{
    public const string SectionName = "GitHubApp";

    public string ClientId { get; set; } = "";
    public int AppId { get; set; }
    public string PrivateKeyPath { get; set; } = "";
    public string AgentName { get; set; } = "";

    /// <summary>The bot account's user id (not the App id). 0 = look it up.</summary>
    public long BotUserId { get; set; }
}
