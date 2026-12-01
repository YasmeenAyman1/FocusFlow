using System.Security.Cryptography;
using FocusFlow.BLL.BackgroundServices;
using FocusFlow.BLL.Interfaces;
using FocusFlow.BLL.Options;
using FocusFlow.BLL.Services;
using FocusFlow.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FocusFlow.BLL;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLayer(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        string contentRootPath)
    {
        services.AddDataAccess(configuration);

        var storageRoot = configuration["Uploads:Root"] ?? "uploads";
        var storagePath = Path.IsPathRooted(storageRoot)
            ? storageRoot
            : Path.Combine(contentRootPath, storageRoot);
        storagePath = Path.GetFullPath(storagePath);
        Directory.CreateDirectory(storagePath);

        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Jwt:Key must be configured with at least 32 characters.");
            }

            var keyFile = Path.Combine(storagePath, ".dev-jwt-key");
            jwtKey = File.Exists(keyFile)
                ? File.ReadAllText(keyFile).Trim()
                : Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            File.WriteAllText(keyFile, jwtKey);
            configuration["Jwt:Key"] = jwtKey;
        }

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
        services.Configure<AppOptions>(configuration.GetSection("App"));
        services.Configure<PomodoroOptions>(configuration.GetSection("App:DefaultPomodoro"));
        services.Configure<FileStorageOptions>(options => options.RootPath = storagePath);

        services.AddSingleton<IClock, Clock>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IEmailQueue, EmailQueue>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddSingleton<IFileStorage, FileStorage>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IGoalService, GoalService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<IProfileService, ProfileService>();

        services.AddHostedService<EmailBackgroundService>();
        services.AddHostedService<SessionTimerBackgroundService>();

        return services;
    }
}
