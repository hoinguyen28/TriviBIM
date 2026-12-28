using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Infrastructure.BackgroundJobs;
using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Infrastructure.Persistence.Repositories;
using BimPlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<BimPlatformDbContext>(opts =>
            opts.UseNpgsql(config.GetConnectionString("DefaultConnection")));

        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();
        services.AddScoped<IModelRepository, ModelRepository>();
        services.AddScoped<IModelVersionRepository, ModelVersionRepository>();
        services.AddScoped<IUnusedFileRepository, UnusedFileRepository>();
        services.AddScoped<IIfcModelRepository, IfcModelRepository>();
        services.AddScoped<IIfcElementRepository, IfcElementRepository>();

        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<ISignInRepository, SignInRepository>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IIfcParserService, XbimIfcParserService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<OldFileCompletion>();
        services.AddSingleton<UnusedFileCleanupService>();
        services.AddSingleton<IUnusedFileCleanup>(provider => provider.GetRequiredService<UnusedFileCleanupService>());
        services.AddHostedService(provider => provider.GetRequiredService<UnusedFileCleanupService>());
        services.AddSingleton<IIfcParsingQueue, ChannelIfcParsingQueue>();
        services.AddHostedService<IfcParsingBackgroundService>();

        return services;
    }
}
