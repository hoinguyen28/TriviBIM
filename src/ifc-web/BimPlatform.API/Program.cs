using BimPlatform.API.Authentication;
using BimPlatform.API.Middleware;
using BimPlatform.API.Requests;
using BimPlatform.API.Responses;
using BimPlatform.API.Services;
using BimPlatform.API.Startup;
using BimPlatform.Application;
using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Infrastructure;
using Microsoft.OpenApi.Models;

var createsAdmin = CreateAdminCommand.IsRequested(args);
var builder = WebApplication.CreateBuilder(createsAdmin ? [] : args);
RequiredSettings.Validate(builder.Configuration);

// Application + Infrastructure layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// API services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();
builder.Services.AddControllers(JsonInput.AcceptUtf8Only)
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = InvalidRequest.Response;
        // Otherwise an upload that is no form matches no endpoint and gets 404 instead of the real reason.
        options.SuppressConsumesConstraintForFormFileParameters = true;
    });
builder.Services.AddSignIn();

builder.Services.AddSingleton<DatabaseHealthCheck>();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

// CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(opts => opts.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins)
          .AllowAnyHeader()
          .AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "BimPlatform API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Token from POST /api/v1/auth/token",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();
if (createsAdmin)
    return await CreateAdminCommand.RunAsync(args, app.Services);

app.Services.GetRequiredService<IFileStorageService>();
await DatabaseStartup.MigrateAsync(app.Services);

// Middleware pipeline
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api => api.UseStatusCodePages(Problems.WriteAsync));
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "BimPlatform API v1"));
}

if (!app.Environment.IsDevelopment())
    app.UseWhen(context => context.Request.Path != "/health", branch => branch.UseHttpsRedirection());
app.UseCors();
app.UseStaticFiles();
app.MapFallbackToFile("viewer/{**path:nonfile}", "viewer/index.html");
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CsrfMiddleware>();
app.UseMiddleware<ProjectAccessMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health", new()
{
    ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() })
});
app.Map("/api/{**path}", () => Results.NotFound()).WithMetadata(new UnknownAddressAttribute());

await app.RunAsync();
return 0;

public partial class Program { }
