using BimPlatform.Application.Accounts.Services;
using BimPlatform.Application.Common.Behaviors;
using BimPlatform.Application.ModelVersions.Services;
using BimPlatform.Application.Projects.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BimPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<CredentialVerifier>();
        services.AddScoped<SignInIssuer>();
        services.AddScoped<SignInAuthenticator>();
        services.AddScoped<ProjectAccess>();
        services.AddScoped<ProjectDtoFactory>();
        services.AddScoped<FileReceiver>();
        services.AddScoped<VersionFileParser>();

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
