using BimPlatform.API.Authentication;
using BimPlatform.Application.Accounts.Services;
using BimPlatform.Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace BimPlatform.Tests.Unit;

public sealed class SignInTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public void Web_session_is_written_back_at_most_once_a_minute()
    {
        var signIn = SignIn.ForWeb(Guid.NewGuid(), [1], Now);

        signIn.ExtendedUntil(Now.AddSeconds(59)).Should().BeNull();
        signIn.ExtendedUntil(Now.AddMinutes(1)).Should().Be(Now.UtcDateTime.AddMinutes(1).AddHours(12));
    }

    [Fact]
    public void Add_in_token_is_never_extended()
        => SignIn.ForAddIn(Guid.NewGuid(), [1], "PC", Now).ExtendedUntil(Now.AddDays(80)).Should().BeNull();

    [Fact]
    public void Secrets_are_long_random_and_safe_in_a_cookie()
    {
        var secrets = Enumerable.Range(0, 50).Select(_ => SignInSecret.Create()).ToList();

        secrets.Should().OnlyHaveUniqueItems().And.OnlyContain(s => s.Length == 43 && s.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Basic abc", null)]
    [InlineData("BearerX abc", null)]
    [InlineData("Bearer", "")]
    [InlineData("bearer  abc ", "abc")]
    public void Bearer_header_is_recognised_even_when_it_is_empty(string? header, string? expected)
    {
        var request = new DefaultHttpContext().Request;
        request.Headers.Authorization = header;

        BearerHeader.Read(request).Should().Be(expected);
    }
}
