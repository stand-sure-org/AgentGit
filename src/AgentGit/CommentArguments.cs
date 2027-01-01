using System.Globalization;

namespace AgentGit;

/// <summary>What to comment on and which file holds the text: <c>--comment NUMBER BODY_FILE</c>.</summary>
internal sealed record CommentArguments(int Number, string BodyFile)
{
    public const string Flag = "--comment";

    public static bool IsRequested(string[] args) => args.Length > 0 && args[0] == Flag;

    /// <summary>Null when the arguments aren't exactly a positive number and a file.</summary>
    public static CommentArguments? Parse(string[] args)
    {
        if (args.Length != 3 || !IsRequested(args) || string.IsNullOrWhiteSpace(args[2]))
        {
            return null;
        }

        return int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0
            ? new CommentArguments(number, args[2])
            : null;
    }
}
