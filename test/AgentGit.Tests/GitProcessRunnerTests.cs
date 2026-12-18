using AwesomeAssertions;
using Xunit;

namespace AgentGit.Tests;

public class GitProcessRunnerTests
{
    private readonly GitProcessRunner sut = new();

    [Fact]
    public void GetCurrentBranch_returns_current_branch_name()
    {
        // Running in the AgentGit repo itself
        string branch = this.sut.GetCurrentBranch(Directory.GetCurrentDirectory());

        branch.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void GetRemoteUrl_returns_remote_origin_url()
    {
        string url = this.sut.GetRemoteUrl(Directory.GetCurrentDirectory());

        url.Should().Contain("github.com");
    }
    [Fact]
    public void Commit_start_info_lets_git_and_hook_output_reach_the_caller()
    {
        var psi = GitProcessRunner.CreateCommitStartInfo("/repo", "bot[bot]", "bot@example.com", ["-m", "msg"]);

        psi.RedirectStandardOutput.Should().BeFalse();
        psi.RedirectStandardError.Should().BeFalse();
        psi.ArgumentList.Should().Equal("commit", "--no-gpg-sign", "-m", "msg");
        psi.Environment["GIT_AUTHOR_NAME"].Should().Be("bot[bot]");
        psi.Environment["GIT_COMMITTER_EMAIL"].Should().Be("bot@example.com");
    }

    [Theory]
    [InlineData("CLAUDE_CODE_SESSION_ID")]
    [InlineData("CLAUDE_CONVERSATION_ID")]
    [InlineData("GEMINI_SESSION_ID")]
    public void Commit_start_info_passes_agent_session_ids_to_git(string name)
    {
        string? before = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, "session-under-test");
        try
        {
            var psi = GitProcessRunner.CreateCommitStartInfo("/repo", "bot[bot]", "bot@example.com", []);

            psi.Environment[name].Should().Be("session-under-test");
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, before);
        }
    }
}
