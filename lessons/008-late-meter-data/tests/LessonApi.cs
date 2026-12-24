namespace EngineeringLab.Lesson08.Tests;

/// <summary>
/// The app the checks talk to. If LAB_API_URL is set, that is the learner's running app. Otherwise (development and CI only)
/// the real app is started in memory against a throwaway PostgreSQL.
/// </summary>
public sealed class LessonApi : IAsyncLifetime
{
    public const string UrlVariable = "LAB_API_URL";

#if INPROCESS
    private TestSupport.ApiFixture? _inProcess;
#endif

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var url = Environment.GetEnvironmentVariable(UrlVariable);
        if (!string.IsNullOrWhiteSpace(url))
        {
            Client = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(30) };
            return;
        }

#if INPROCESS
        _inProcess = new TestSupport.ApiFixture();
        await _inProcess.InitializeAsync();
        Client = _inProcess.Client;
#else
        await Task.CompletedTask;
        throw new InvalidOperationException($"Set {UrlVariable} to the address of the running app.");
#endif
    }

    public async Task DisposeAsync()
    {
#if INPROCESS
        if (_inProcess is not null)
        {
            await _inProcess.DisposeAsync();
            return;
        }
#endif
        Client?.Dispose();
        await Task.CompletedTask;
    }
}
