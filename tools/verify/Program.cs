using System.Text.RegularExpressions;
using Xunit;
using Xunit.Runners;

// verify [app address] [--checks <file name>]
// Runs the compiled checks next to this program against the learner's running app.

const string DefaultAddress = "http://localhost:5254";
var address = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? DefaultAddress;

var checksFile = Directory.GetFiles(AppContext.BaseDirectory, "*Checks.dll").SingleOrDefault();
if (checksFile is null)
{
    Console.Error.WriteLine("No checks were found next to this program.");
    return 2;
}

using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) })
{
    try
    {
        using var health = await http.GetAsync(new Uri(new Uri(address), "/health"));
        health.EnsureSuccessStatusCode();
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
    {
        Console.Error.WriteLine($"I could not reach your app at {address}.");
        Console.Error.WriteLine("Start it first, in another terminal:");
        Console.Error.WriteLine("    docker compose up -d --wait");
        Console.Error.WriteLine("    dotnet run --project src/EngineeringLab.Api");
        Console.Error.WriteLine("If it listens on a different address, pass it: verify http://localhost:5000");
        return 2;
    }
}

Environment.SetEnvironmentVariable("LAB_API_URL", address);

var results = new List<(int Number, string Sentence, string? Failure)>();
var gate = new object();
using var finished = new ManualResetEventSlim();

static int NumberOf(IDictionary<string, List<string>> traits) =>
    traits.TryGetValue("Check", out var v) && int.TryParse(v.FirstOrDefault(), out var n) ? n : 0;

static string Sentence(string displayName) =>
    Regex.Replace(displayName[(displayName.LastIndexOf('.') + 1)..].Replace('_', ' '), "^(.)", m => m.Value.ToUpperInvariant()) + ".";

using var runner = AssemblyRunner.WithoutAppDomain(checksFile);
runner.OnTestPassed = info => { lock (gate) { results.Add((NumberOf(info.Traits), Sentence(info.TestDisplayName), null)); } };
runner.OnTestFailed = info => { lock (gate) { results.Add((NumberOf(info.Traits), Sentence(info.TestDisplayName), info.ExceptionMessage ?? "failed")); } };
runner.OnExecutionComplete = _ => finished.Set();

Console.WriteLine($"Checking the app at {address} ...");
Console.WriteLine();
runner.Start();
finished.Wait();

foreach (var (number, sentence, failure) in results.OrderBy(r => r.Number))
{
    Console.WriteLine($"{(failure is null ? "PASS" : "FAIL")}  Check {number}: {sentence}");
    if (failure is not null)
    {
        foreach (var line in failure.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(4))
        {
            Console.WriteLine($"        {line}");
        }
    }
}

var failed = results.Count(r => r.Failure is not null);
Console.WriteLine();
if (failed == 0)
{
    Console.WriteLine($"All {results.Count} checks pass.");
    using var ending = System.Reflection.Assembly.LoadFrom(checksFile).GetManifestResourceStream("ending.txt");
    if (ending is not null)
    {
        Console.WriteLine();
        Console.WriteLine(new StreamReader(ending).ReadToEnd().TrimEnd());
    }
}
else
{
    Console.WriteLine($"{results.Count - failed} of {results.Count} checks pass. {failed} still to fix.");
    Console.WriteLine("These checks add a few test accounts to your practice data. Click Start again in the simulator to clear them,");
    Console.WriteLine("and do that before you add a unique index, or the database will refuse it.");
}

return failed == 0 ? 0 : 1;
