using AwesomeAssertions;
using Xunit;

namespace AgentGit.Tests;

public class AskPassScriptManagerTests : IDisposable
{
    private string? scriptPath;

    [Fact]
    public void Create_returns_path_to_existing_file()
    {
        this.scriptPath = AskPassScriptManager.Create();

        File.Exists(this.scriptPath).Should().BeTrue();
    }

    [Fact]
    public void Create_produces_sh_script_on_unix()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix-only test");

        this.scriptPath = AskPassScriptManager.Create();

        this.scriptPath.Should().EndWith(".sh");
        string content = File.ReadAllText(this.scriptPath);
        content.Should().Contain("AGENTGIT_TOKEN");
        content.Should().StartWith("#!/bin/sh");
    }

    [Fact]
    public void Create_produces_cmd_script_on_windows()
    {
        Assert.SkipWhen(!OperatingSystem.IsWindows(), "Windows-only test");

        this.scriptPath = AskPassScriptManager.Create();

        this.scriptPath.Should().EndWith(".cmd");
        string content = File.ReadAllText(this.scriptPath);
        content.Should().Contain("AGENTGIT_TOKEN");
    }

    [Fact]
    public void Cleanup_deletes_the_script()
    {
        this.scriptPath = AskPassScriptManager.Create();
        File.Exists(this.scriptPath).Should().BeTrue();

        AskPassScriptManager.Cleanup(this.scriptPath);

        File.Exists(this.scriptPath).Should().BeFalse();
        this.scriptPath = null; // Already cleaned
    }

    [Fact]
    public void Cleanup_does_not_throw_when_file_missing()
    {
        Action act = () => AskPassScriptManager.Cleanup("/nonexistent/path/script.sh");

        act.Should().NotThrow();
    }

    [Fact]
    public void Create_overwrites_stale_file_from_pid_reuse()
    {
        // Simulate a stale file from a prior crashed run
        this.scriptPath = AskPassScriptManager.Create();
        string firstPath = this.scriptPath;
        File.Exists(firstPath).Should().BeTrue();

        // Second call with same PID should succeed, not throw IOException
        string secondPath = AskPassScriptManager.Create();
        secondPath.Should().Be(firstPath);
        File.Exists(secondPath).Should().BeTrue();
        this.scriptPath = secondPath;
    }

    public void Dispose()
    {
        if (this.scriptPath is not null && File.Exists(this.scriptPath))
        {
            File.Delete(this.scriptPath);
        }
    }
}
