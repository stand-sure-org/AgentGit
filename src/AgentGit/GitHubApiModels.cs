using System.Text.Json.Serialization;

namespace AgentGit;

internal sealed class InstallationResponse
{
    [JsonPropertyName("id")]
    public long Id { get; set; }
}

internal sealed class AccessTokenResponse
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

    [JsonPropertyName("expires_at")]
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>Narrows a token to fewer permissions than the App has.</summary>
internal sealed class AccessTokenRequest
{
    [JsonPropertyName("permissions")]
    public Dictionary<string, string> Permissions { get; set; } = [];
}

internal sealed class CommentRequest
{
    [JsonPropertyName("body")]
    public string Body { get; set; } = "";
}

internal sealed class CommentResponse
{
    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = "";
}

[JsonSerializable(typeof(InstallationResponse))]
[JsonSerializable(typeof(AccessTokenRequest))]
[JsonSerializable(typeof(CommentRequest))]
[JsonSerializable(typeof(CommentResponse))]
[JsonSerializable(typeof(AccessTokenResponse))]
[JsonSerializable(typeof(UserResponse))]
internal partial class GitHubApiJsonContext : JsonSerializerContext;
