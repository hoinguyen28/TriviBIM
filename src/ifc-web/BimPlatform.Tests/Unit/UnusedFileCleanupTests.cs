using System.Diagnostics;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Unit;

public sealed class UnusedFileCleanupTests
{
    [Fact]
    public async Task Start_deletes_exactly_the_files_that_are_written_down()
    {
        await using var app = await TestApp.StartAsync();
        var (reserved, released, unknown) = (Store(app), Store(app), Store(app));
        await WriteDownAsync(app, new UnusedFile(reserved, isReserved: true), new UnusedFile(released, isReserved: false));

        await app.RestartAsync();

        await WaitUntilAsync(() => !Exists(app, reserved) && !Exists(app, released));
        Exists(app, unknown).Should().BeTrue("a file without an entry can belong to somebody else");
        await WaitUntilAsync(() => CountAsync(app).GetAwaiter().GetResult() == 0);
    }

    [Fact]
    public async Task Reserved_file_stays_while_the_server_runs()
    {
        await using var app = await TestApp.StartAsync();
        var (reserved, released) = (Store(app), Store(app));
        await WriteDownAsync(app, new UnusedFile(reserved, isReserved: true), new UnusedFile(released, isReserved: false));

        app.Services.GetRequiredService<IUnusedFileCleanup>().Request();

        await WaitUntilAsync(() => !Exists(app, released));
        Exists(app, reserved).Should().BeTrue("an upload may still write it");
    }

    [Fact]
    public async Task File_that_is_in_use_is_deleted_as_soon_as_it_is_free_and_does_not_hold_up_others()
    {
        await using var app = await TestApp.StartAsync();
        var (used, free) = (Store(app), Store(app));
        await using (new FileStream(Storage(app).GetAbsolutePath(used), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await WriteDownAsync(app, new UnusedFile(used, isReserved: false), new UnusedFile(free, isReserved: false));
            app.Services.GetRequiredService<IUnusedFileCleanup>().Request();
            await WaitUntilAsync(() => !Exists(app, free));
        }

        await WaitUntilAsync(() => !Exists(app, used));
    }

    [Fact]
    public async Task Given_up_file_is_deleted_but_not_one_that_a_version_took()
    {
        await using var app = await TestApp.StartAsync();
        var (givenUp, taken) = (Store(app), Store(app));
        await WriteDownAsync(app, new UnusedFile(givenUp, isReserved: true));
        var cleanup = app.Services.GetRequiredService<IUnusedFileCleanup>();

        cleanup.GiveUp(taken);
        cleanup.GiveUp(givenUp);

        await WaitUntilAsync(() => !Exists(app, givenUp));
        Exists(app, taken).Should().BeTrue("the entry goes when a version takes the file");
    }

    private static IFileStorageService Storage(TestApp app) => app.Services.GetRequiredService<IFileStorageService>();

    private static bool Exists(TestApp app, string path) => File.Exists(Storage(app).GetAbsolutePath(path));

    private static string Store(TestApp app)
    {
        var path = Storage(app).NewPath();
        using var file = Storage(app).Create(path);
        file.WriteByte(1);
        return path;
    }

    private static async Task WriteDownAsync(TestApp app, params UnusedFile[] files)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BimPlatformDbContext>();
        db.AddRange(files.AsEnumerable());
        await db.SaveChangesAsync();
    }

    private static async Task<int> CountAsync(TestApp app)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<BimPlatformDbContext>().UnusedFiles.CountAsync();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var time = Stopwatch.StartNew();
        while (!condition())
        {
            time.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
            await Task.Delay(50);
        }
    }
}
