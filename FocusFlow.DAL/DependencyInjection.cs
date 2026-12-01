using FocusFlow.DAL.Data;
using FocusFlow.DAL.Repositories;
using FocusFlow.DAL.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UnitOfWorkImpl = FocusFlow.DAL.UnitOfWork.UnitOfWork;

namespace FocusFlow.DAL;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserTokenRepository, UserTokenRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<ILibraryRepository, LibraryRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.SessionParticipant>, GenericRepository<FocusFlow.DAL.Entities.SessionParticipant>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.SessionTask>, GenericRepository<FocusFlow.DAL.Entities.SessionTask>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamMember>, GenericRepository<FocusFlow.DAL.Entities.TeamMember>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamInvitation>, GenericRepository<FocusFlow.DAL.Entities.TeamInvitation>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamMessage>, GenericRepository<FocusFlow.DAL.Entities.TeamMessage>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamTask>, GenericRepository<FocusFlow.DAL.Entities.TeamTask>>();
        services.AddScoped<IUnitOfWork, UnitOfWorkImpl>();

        return services;
    }
}
