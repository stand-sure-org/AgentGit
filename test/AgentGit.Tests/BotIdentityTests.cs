using System.Net;
using AwesomeAssertions;
using Xunit;

namespace AgentGit.Tests;

public class BotIdentityTests
{
    [Fact]
    public void Email_uses_bot_user_id_so_github_links_the_commit()
    {
        string email = BotIdentity.Email(270459318, "stand-sure-ai");

        email.Should().Be("270459318+stand-sure-ai[bot]@users.noreply.github.com");
    }

    [Fact]
    public void Name_appends_bot_suffix()
    {
        BotIdentity.Name("stand-sure-ai").Should().Be("stand-sure-ai[bot]");
    }

    [Fact]
    public async Task GetUserIdAsync_reads_id_from_users_endpoint()
    {
        var handler = new RecordingHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"login":"stand-sure-ai[bot]","id":270459318}""", System.Text.Encoding.UTF8, "application/json"),
        });
        var sut = new GitHubUserResolver(new HttpClient(handler));

        long id = await sut.GetUserIdAsync("stand-sure-ai[bot]", "ghs_token", TestContext.Current.CancellationToken);

        id.Should().Be(270459318);
        handler.LastRequest!.RequestUri!.AbsoluteUri.Should().Be("https://api.github.com/users/stand-sure-ai%5Bbot%5D");
        handler.LastRequest.Headers.Authorization!.Parameter.Should().Be("ghs_token");
    }

    [Fact]
    public async Task GetUserIdAsync_throws_when_user_missing()
    {
        var handler = new RecordingHandler(new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") });
        var sut = new GitHubUserResolver(new HttpClient(handler));

        Func<Task> act = () => sut.GetUserIdAsync("nope[bot]", "t", TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    private sealed class RecordingHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.LastRequest = request;
            return Task.FromResult(response);
        }
    }
}
