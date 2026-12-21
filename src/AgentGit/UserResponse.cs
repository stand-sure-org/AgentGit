using System.Text.Json.Serialization;

namespace AgentGit;

internal sealed class UserResponse
{
    [JsonPropertyName("id")]
    public long Id { get; set; }
}
