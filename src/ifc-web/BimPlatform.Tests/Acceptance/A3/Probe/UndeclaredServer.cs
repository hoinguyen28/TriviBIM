using BimPlatform.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Acceptance.A3.Probe;

/// <summary>A second server on the data of a running one, with <see cref="UndeclaredController"/> added.</summary>
internal sealed class UndeclaredServer(TestApp data) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        foreach (var (key, value) in data.Settings)
            builder.UseSetting(key, value);
        builder.ConfigureTestServices(services =>
            services.AddMvcCore().ConfigureApplicationPartManager(parts => parts.ApplicationParts.Add(new UndeclaredPart())));
    }

    /// <summary>The same sign-in as <paramref name="caller"/> has on the first server.</summary>
    public ApiCaller Copy(ApiCaller caller)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        foreach (var header in caller.Client.DefaultRequestHeaders)
            client.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        if (caller.Cookie.Length > 0)
            client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", caller.Cookie);
        return new ApiCaller(client) { Csrf = caller.Csrf };
    }
}
