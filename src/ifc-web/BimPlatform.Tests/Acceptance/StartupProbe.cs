using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance;

internal static class StartupProbe
{
    private static readonly TimeSpan HangLimit = TimeSpan.FromSeconds(50);

    /// <summary>Starts the server and returns the error that stopped it. Fails when it starts or hangs.</summary>
    public static async Task<Exception> ExpectStartupErrorAsync(TestApp app)
    {
        var start = Task.Run(app.Start);
        if (await Task.WhenAny(start, Task.Delay(HangLimit)) != start)
            throw new Xunit.Sdk.XunitException($"The server neither started nor failed within {HangLimit.TotalSeconds} seconds.");

        var error = await Record.ExceptionAsync(() => start);
        await app.StopAsync();
        return error ?? throw new Xunit.Sdk.XunitException("The server started, but it had to refuse to start.");
    }

    public static IEnumerable<Exception> Chain(Exception error)
    {
        yield return error;
        var inner = error is AggregateException aggregate
            ? aggregate.InnerExceptions
            : error.InnerException is { } single ? [single] : Enumerable.Empty<Exception>();
        foreach (var nested in inner.SelectMany(Chain))
            yield return nested;
    }
}
