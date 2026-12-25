using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Rule 16: a wrong setting is found at the start and not at the first upload.</summary>
public sealed class SizeLimitSettingTests
{
    [Theory, Trait("Rule", "A4.16")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("500 MB")]
    [InlineData("99999999999999999999")]
    public async Task A4_16_Limit_that_is_no_positive_whole_number_stops_the_start_and_is_named(string value)
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?> { [LimitedServer.SettingName] = value });

        var error = await StartupProbe.ExpectStartupErrorAsync(app);

        StartupProbe.Chain(error).Select(e => e.Message).Should().Contain(m => m.Contains(LimitedServer.SettingName));
    }
}
