using System.Diagnostics;

namespace AgentGit;

internal sealed class GitProcessRunner : IGitProcessRunner
{
    public string GetCurrentBranch(string repoPath)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = repoPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        psi.ArgumentList.Add("rev-parse");
        psi.ArgumentList.Add("--abbrev-ref");
        psi.ArgumentList.Add("HEAD");

        using Process? process = Process.Start(psi);
        if (process is null)
        {
            return "main";
        }

        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd().Trim();
        stderrTask.GetAwaiter().GetResult();
        process.WaitForExit();
        return output;
    }

    public string GetRemoteUrl(string repoPath)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = repoPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        psi.ArgumentList.Add("remote");
        psi.ArgumentList.Add("get-url");
        psi.ArgumentList.Add("origin");

        using Process? process = Process.Start(psi);
        if (process is null)
        {
            return "";
        }

        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd().Trim();
        stderrTask.GetAwaiter().GetResult();
        process.WaitForExit();
        return output;
    }

    public int Commit(string repoPath, string botName, string botEmail, string[] args)
    {
        using Process? process = Process.Start(CreateCommitStartInfo(repoPath, botName, botEmail, args));
        if (process is null)
        {
            return 1;
        }

        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>
    /// Builds the git commit process. Its output is not redirected, so git's
    /// messages and those of the hooks it runs (spec-guard warnings, ledger
    /// notes, refusals) reach the caller. The environment is inherited, so agent
    /// session ids such as CLAUDE_CODE_SESSION_ID reach the hooks too.
    /// </summary>
    internal static ProcessStartInfo CreateCommitStartInfo(string repoPath, string botName, string botEmail, string[] args)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = repoPath,
            UseShellExecute = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
        };

        psi.Environment["GIT_AUTHOR_NAME"] = botName;
        psi.Environment["GIT_AUTHOR_EMAIL"] = botEmail;
        psi.Environment["GIT_COMMITTER_NAME"] = botName;
        psi.Environment["GIT_COMMITTER_EMAIL"] = botEmail;
        psi.Environment["GIT_ASKPASS"] = "echo";

        psi.ArgumentList.Add("commit");
        psi.ArgumentList.Add("--no-gpg-sign");
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        return psi;
    }

    public int Push(string repoPath, string botName, string botEmail, string token, string owner, string repo, string branch)
    {
        string askPassScript = AskPassScriptManager.Create();

        try
        {
            using Process? process = Process.Start(
                CreatePushStartInfo(repoPath, botName, botEmail, token, askPassScript, owner, repo, branch));
            if (process is null)
            {
                return 1;
            }

            process.WaitForExit();
            return process.ExitCode;
        }
        finally
        {
            AskPassScriptManager.Cleanup(askPassScript);
        }
    }

    /// <summary>
    /// Builds the git push process. Its output is not redirected, so git's
    /// messages and the remote's (rejections, push-protection hits, ruleset
    /// violations, pre-push hook output) reach the caller. The token travels
    /// only in AGENTGIT_TOKEN for the askpass script, never in the arguments
    /// or the URL, so git cannot echo it.
    /// </summary>
    internal static ProcessStartInfo CreatePushStartInfo(
        string repoPath,
        string botName,
        string botEmail,
        string token,
        string askPassScript,
        string owner,
        string repo,
        string branch)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = repoPath,
            UseShellExecute = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
        };

        psi.Environment["GIT_AUTHOR_NAME"] = botName;
        psi.Environment["GIT_AUTHOR_EMAIL"] = botEmail;
        psi.Environment["GIT_COMMITTER_NAME"] = botName;
        psi.Environment["GIT_COMMITTER_EMAIL"] = botEmail;
        psi.Environment["AGENTGIT_TOKEN"] = token;
        psi.Environment["GIT_ASKPASS"] = askPassScript;
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";

        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("credential.helper=");
        psi.ArgumentList.Add("push");
        psi.ArgumentList.Add($"https://x-access-token@github.com/{owner}/{repo}.git");
        psi.ArgumentList.Add(branch);

        return psi;
    }
}
