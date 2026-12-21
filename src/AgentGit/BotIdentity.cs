namespace AgentGit;

/// <summary>Builds the git identity GitHub links to the App's bot account.</summary>
internal static class BotIdentity
{
    public static string Name(string agentName) => $"{agentName}[bot]";

    /// <summary>
    /// GitHub links a noreply address to an account by its user id, which for a bot is
    /// not the App id. Using the App id leaves commits unattributed.
    /// </summary>
    public static string Email(long botUserId, string agentName) =>
        $"{botUserId}+{Name(agentName)}@users.noreply.github.com";
}
