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
        services.AddScoped<IIfcFileRepository, IfcFileRepository>();
        services.AddScoped<IIfcModelRepository, IfcModelRepository>();
        services.AddScoped<IIfcElementRepository, IfcElementRepository>();

        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<ISignInRepository, SignInRepository>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IIfcParserService, XbimIfcParserService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddSingleton<IIfcParsingQueue, ChannelIfcParsingQueue>();
        services.AddHostedService<IfcParsingBackgroundService>();

        return services;
    }
}
