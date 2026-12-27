using System.Reflection;
using Identity.API.Extensions;
using Identity.Domain.Constants;
using Identity.Domain.Extensions;
using Identity.Infrastructure.Extensions;
using Scalar.AspNetCore;
using Identity.Application.Settings;
using Identity.Application.Configuration;
using Identity.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

AppContext.SetSwitch("Switch.Microsoft.IdentityModel.UpdateConfigAsBlocking", true);

var builder = WebApplication.CreateBuilder(args);

var env = builder.Environment;

var configuration = builder.Configuration;
configuration
    .AddJsonFile("appsettings.json", false, true)
    .AddEnvironmentVariables();

if (env.IsDevelopment())
{
    configuration.AddJsonFile($"appsettings.{Environments.Development}.json", true, true);
    configuration.AddUserSecrets(Assembly.GetExecutingAssembly(), true);
}

builder.AddLogging();
builder.Services.AddObservability();

builder.Services.AddDomain();

builder.Services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
builder.Services.AddOptions<SignupChallengeSettings>()
    .Bind(configuration.GetSection("SignupChallenge"))
    .Validate(s => s.Difficulty is >= 0 and <= SignupChallengeConstants.MaxDifficulty,
        $"SignupChallenge:Difficulty must be between 0 and {SignupChallengeConstants.MaxDifficulty}")
    .ValidateOnStart();
builder.Services.AddApplication(Assembly.Load("Identity.Application"));

builder.Services.AddInfrastructure(configuration, Assembly.Load("Identity.Infrastructure"));

builder.Services.AddAuthentication(configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowElectron", policy =>
    {
        var allowedOrigins = configuration.GetSection("AllowedOrigins").Get<string[]>();
        policy.WithOrigins(allowedOrigins!)
            .AllowAnyMethod()
            .AllowCredentials()
            .AllowAnyHeader();
    });
});

builder.Services.AddEndpoints();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<IdentityDbContext>(tags: ["ready"]);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Identity.API V1")
            .WithTheme(ScalarTheme.Purple)
            .HideDarkModeToggle()
            .WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Axios);
    });
}

if (app.Environment.IsProduction())
{
    app.Services.ApplyPendingMigrations();
}

app.UseCors("AllowElectron");

app.UseAuthentication();

app.UseAuthorization();

app.RegisterMinimalEndpoints();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

public partial class Program { }
