using System.Diagnostics;
using System.Globalization;

// lesson save [note]   keep a copy of your work so far
// lesson restart       keep your work, then start a fresh attempt from the starting point
// lesson attempts      list your attempts

const string StartTag = "lesson-start";
const string AttemptPrefix = "attempt-";

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    Console.WriteLine("""
        Usage: dotnet tools/lesson.dll <command>

          save [note]   Keep a copy of your work so far. Your files are not changed.
          restart       Keep your work, then give you a fresh copy of the starting point.
                        Nothing is deleted: your earlier attempt stays saved.
          attempts      List your attempts. Switch back to one with: git switch attempt-1
        """);
    return 0;
}

if (Git("rev-parse", "--is-inside-work-tree").Code != 0 || Git("rev-parse", "--verify", "--quiet", StartTag).Code != 0)
{
    Console.Error.WriteLine("This folder is not a lesson workspace (no starting point was found). Run the command from the folder you unzipped.");
    return 2;
}

switch (args[0])
{
    case "save":
        var note = args.Length > 1 ? string.Join(' ', args.Skip(1)) : "My work so far";
        Console.WriteLine(Commit($"Save: {note}")
            ? $"Saved on {Branch()}. Keep going."
            : $"Nothing has changed since your last save on {Branch()}.");
        return 0;

    case "restart":
        var from = Branch();
        var kept = Commit("Saved before restarting");
        var next = Attempts().Select(a => int.Parse(a[AttemptPrefix.Length..], CultureInfo.InvariantCulture)).DefaultIfEmpty(0).Max() + 1;
        var name = $"{AttemptPrefix}{next}";
        var switched = Git("switch", "-c", name, StartTag);
        if (switched.Code != 0)
        {
            Console.Error.WriteLine(switched.Output);
            return 1;
        }

        Console.WriteLine(kept ? $"Your work was saved on {from}." : $"{from} had no new changes, so it is as you left it.");
        Console.WriteLine($"You are now on {name}, a fresh copy of the starting point.");
        Console.WriteLine($"To go back to your earlier work: git switch {from}");
        Console.WriteLine("Stop and start your app again so it runs the new files.");
        Console.WriteLine("Your database is not part of your code. It still has any changes your earlier attempt made (a new rule or index, for example).");
        Console.WriteLine("Start again in the simulator clears the rows only. For a database that matches the starting code, run:");
        Console.WriteLine("    docker compose down -v");
        Console.WriteLine("    docker compose up -d --wait");
        return 0;

    case "attempts":
        var current = Branch();
        foreach (var a in Attempts())
        {
            Console.WriteLine($"{(a == current ? "*" : " ")} {a}");
        }

        return 0;

    default:
        Console.Error.WriteLine($"I do not know '{args[0]}'. Try: save, restart, attempts.");
        return 2;
}

static (int Code, string Output) Git(params string[] arguments)
{
    var info = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var a in arguments)
    {
        info.ArgumentList.Add(a);
    }

    try
    {
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output.Trim());
    }
    catch (System.ComponentModel.Win32Exception)
    {
        Console.Error.WriteLine("Git is not installed, or is not on your path. This command needs it.");
        Environment.Exit(2);
        return (2, "");
    }
}

static string Branch() => Git("rev-parse", "--abbrev-ref", "HEAD").Output;

static List<string> Attempts() =>
    [.. Git("for-each-ref", "--format=%(refname:short)", $"refs/heads/{AttemptPrefix}*").Output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Where(b => int.TryParse(b[AttemptPrefix.Length..], CultureInfo.InvariantCulture, out _))
        .OrderBy(b => int.Parse(b[AttemptPrefix.Length..], CultureInfo.InvariantCulture))];

// Commits every change. Returns false if there was nothing to commit.
static bool Commit(string message)
{
    Git("add", "-A");
    if (Git("diff", "--cached", "--quiet").Code == 0)
    {
        return false;
    }

    var identity = Git("config", "user.name").Output.Length > 0
        ? Array.Empty<string>()
        : ["-c", "user.name=Lesson learner", "-c", "user.email=learner@example.invalid"];
    var result = Git([.. identity, "commit", "-q", "-m", message]);
    if (result.Code != 0)
    {
        Console.Error.WriteLine(result.Output);
        Environment.Exit(1);
    }

    return true;
}
