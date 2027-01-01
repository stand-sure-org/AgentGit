using Microsoft.Extensions.Logging;

namespace AgentGit;

internal static partial class LoggerMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Generating JWT for client {ClientId}")]
    public static partial void GeneratingJwt(this ILogger logger, string clientId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Resolved repository: {Owner}/{Repo}")]
    public static partial void ResolvedRepo(this ILogger logger, string owner, string repo);

    [LoggerMessage(Level = LogLevel.Information, Message = "Found installation {InstallationId} for {Owner}/{Repo}")]
    public static partial void FoundInstallation(this ILogger logger, long installationId, string owner, string repo);

    [LoggerMessage(Level = LogLevel.Information, Message = "Installation token acquired, expires at {ExpiresAt}")]
    public static partial void TokenAcquired(this ILogger logger, DateTimeOffset expiresAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Committing as {BotName} with args: {Args}")]
    public static partial void Committing(this ILogger logger, string botName, string args);

    [LoggerMessage(Level = LogLevel.Information, Message = "Pushing to {Owner}/{Repo} branch {Branch}")]
    public static partial void Pushing(this ILogger logger, string owner, string repo, string branch);

    [LoggerMessage(Level = LogLevel.Information, Message = "Commenting on {Owner}/{Repo}#{Number} as the bot")]
    public static partial void Commenting(this ILogger logger, string owner, string repo, int number);

    [LoggerMessage(Level = LogLevel.Information, Message = "Commented: {Url}")]
    public static partial void Commented(this ILogger logger, string url);

    [LoggerMessage(Level = LogLevel.Error, Message = "Usage: --comment NUMBER BODY_FILE, where the file exists and isn't empty")]
    public static partial void CommentArgumentsInvalid(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "GitHub refused (403). The App needs Issues and Pull requests: read and write, approved by the owner of the account it is installed on")]
    public static partial void CommentForbidden(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Not commented: {Reason}")]
    public static partial void CommentFailed(this ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "git commit failed with exit code {ExitCode}")]
    public static partial void CommitFailed(this ILogger logger, int exitCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "git push failed with exit code {ExitCode}")]
    public static partial void PushFailed(this ILogger logger, int exitCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to parse remote URL: {RemoteUrl}")]
    public static partial void RemoteParseFailed(this ILogger logger, string remoteUrl);

    [LoggerMessage(Level = LogLevel.Error, Message = "Private key file not found: {Path}")]
    public static partial void PrivateKeyNotFound(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Resolved bot user id {BotUserId} for {BotName}")]
    public static partial void ResolvedBotUserId(this ILogger logger, long botUserId, string botName);
}
