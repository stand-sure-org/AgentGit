using System.Net;
using System.Text;
using AwesomeAssertions;
using Xunit;

namespace AgentGit.Tests;

public class CommentTests
{
    [Fact]
    public async Task CommentAsync_posts_the_text_to_the_issue_and_returns_its_address()
    {
        var handler = new RecordingHandler("""{"html_url":"https://github.com/o/r/pull/23#issuecomment-1"}""");
        var sut = new GitHubCommenter(new HttpClient(handler));

        string url = await sut.CommentAsync("tok", "o", "r", 23, "He said \"hi\"\n", TestContext.Current.CancellationToken);

        url.Should().Be("https://github.com/o/r/pull/23#issuecomment-1");
        handler.Requests.Should().Equal(
            """POST https://api.github.com/repos/o/r/issues/23/comments Bearer tok {"body":"He said \u0022hi\u0022\n"}""");
    }

    [Fact]
    public async Task CommentAsync_throws_when_GitHub_refuses()
    {
        var sut = new GitHubCommenter(new HttpClient(new RecordingHandler("{}", HttpStatusCode.Forbidden)));

        Func<Task> act = () => sut.CommentAsync("tok", "o", "r", 23, "hi", TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(true, """{"permissions":{"issues":"write"}}""")]
    [InlineData(false, "")]
    public async Task AuthenticateAsync_narrows_the_token_only_when_asked(bool narrowed, string expectedBody)
    {
        var handler = new RecordingHandler("""{"id":5,"token":"tok","expires_at":"2027-01-01T00:00:00Z"}""");
        var permissions = narrowed ? new Dictionary<string, string> { ["issues"] = "write" } : null;

        await new GitHubAppAuthenticator(new HttpClient(handler))
            .AuthenticateAsync("jwt", "o", "r", TestContext.Current.CancellationToken, permissions);

        handler.Requests[1].Should().Be(
            $"POST https://api.github.com/app/installations/5/access_tokens Bearer jwt {expectedBody}");
    }

    [Theory]
    [InlineData("--comment", "23", "/tmp/body.md", true)]
    [InlineData("--comment", "0", "/tmp/body.md", false)]
    [InlineData("--comment", "-3", "/tmp/body.md", false)]
    [InlineData("--comment", "23/../24", "/tmp/body.md", false)]
    [InlineData("--comment", "23", " ", false)]
    [InlineData("-m", "23", "/tmp/body.md", false)]
    public void Parse_accepts_only_a_number_and_a_file(string flag, string number, string file, bool isValid) =>
        (CommentArguments.Parse([flag, number, file]) is not null).Should().Be(isValid);

    [Fact]
    public void IsRequested_looks_only_at_the_first_argument()
    {
        CommentArguments.IsRequested(["--comment"]).Should().BeTrue();
        CommentArguments.IsRequested(["-m", "--comment"]).Should().BeFalse();
        CommentArguments.IsRequested([]).Should().BeFalse();
    }

    private sealed class RecordingHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            this.Requests.Add($"{request.Method} {request.RequestUri} {request.Headers.Authorization} {body}");

            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
