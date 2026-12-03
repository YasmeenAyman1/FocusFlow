using FocusFlow.BLL.Models;
using FocusFlow.DAL.Data;
using FocusFlow.DAL.Repositories;
using Microsoft.EntityFrameworkCore;
using UnitOfWorkImpl = FocusFlow.DAL.UnitOfWork.Implementation.UnitOfWork;

namespace FocusFlow.Tests;

internal sealed class FixedClock : IClock
{
    public FixedClock(DateTime utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTime UtcNow { get; set; }
}

internal sealed class TestDatabase : IDisposable
{
    private readonly string _name = Guid.NewGuid().ToString("N");

    public TestDatabase()
    {
        var options = new DbContextOptionsBuilder<FocusFlowDbContext>()
            .UseInMemoryDatabase(_name)
            .Options;
        Context = new FocusFlowDbContext(options);
    }

    public FocusFlowDbContext Context { get; }

    public TestUnitOfWork CreateUnitOfWork() => new(new UnitOfWorkImpl(
        Context,
        new UserRepository(Context),
        new UserTokenRepository(Context),
        new GenericRepository<ExternalLogin>(Context),
        new TaskRepository(Context),
        new GoalRepository(Context),
        new LibraryRepository(Context),
        new TeamRepository(Context),
        new SessionRepository(Context),
        new NotificationRepository(Context),
        new GenericRepository<SessionParticipant>(Context),
        new GenericRepository<SessionTask>(Context),
        new GenericRepository<TeamMember>(Context),
        new GenericRepository<TeamInvitation>(Context),
        new GenericRepository<TeamMessage>(Context),
        new GenericRepository<TeamTask>(Context),
        new GenericRepository<AuditLog>(Context),
        new GenericRepository<EmailLog>(Context),
        new GenericRepository<AuthEvent>(Context),
        new GenericRepository<Report>(Context)));

    public void Dispose() => Context.Dispose();
}

/// <summary>
/// Wraps the real unit of work so service transactions can be exercised on the
/// in-memory provider, which does not support relational transactions.
/// </summary>
internal sealed class TestUnitOfWork : IUnitOfWork
{
    private readonly IUnitOfWork _inner;

    public TestUnitOfWork(IUnitOfWork inner)
    {
        _inner = inner;
    }

    public IUserRepository Users => _inner.Users;
    public IUserTokenRepository UserTokens => _inner.UserTokens;
    public IGenericRepository<ExternalLogin> ExternalLogins => _inner.ExternalLogins;
    public ITaskRepository Tasks => _inner.Tasks;
    public IGoalRepository Goals => _inner.Goals;
    public ILibraryRepository Library => _inner.Library;
    public ITeamRepository Teams => _inner.Teams;
    public ISessionRepository Sessions => _inner.Sessions;
    public INotificationRepository Notifications => _inner.Notifications;
    public IGenericRepository<SessionParticipant> Participants => _inner.Participants;
    public IGenericRepository<SessionTask> SessionTasks => _inner.SessionTasks;
    public IGenericRepository<TeamMember> TeamMembers => _inner.TeamMembers;
    public IGenericRepository<TeamInvitation> TeamInvitations => _inner.TeamInvitations;
    public IGenericRepository<TeamMessage> TeamMessages => _inner.TeamMessages;
    public IGenericRepository<TeamTask> TeamTasks => _inner.TeamTasks;
    public IGenericRepository<AuditLog> AuditLogs => _inner.AuditLogs;
    public IGenericRepository<EmailLog> EmailLogs => _inner.EmailLogs;
    public IGenericRepository<AuthEvent> AuthEvents => _inner.AuthEvents;
    public IGenericRepository<Report> Reports => _inner.Reports;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _inner.SaveChangesAsync(cancellationToken);

    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IUnitOfWorkTransaction>(new NoopTransaction());

    private sealed class NoopTransaction : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

internal sealed class NoopRealtimeNotifier : IRealtimeNotifier
{
    public Task NotifySessionStartedAsync(int teamId, SessionStartedEventDto payload, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifySessionClosedAsync(int teamId, int sessionId, IReadOnlyList<SessionResultDto> results, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyNotificationAsync(int userId, NotificationDto notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyMemberJoinedAsync(int teamId, TeamMemberDto member, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyMemberLeftAsync(int teamId, int userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyJoinRequestAsync(int ownerId, TeamInvitationDto request, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyLeaderboardAsync(int teamId, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyTeamMessageAsync(int teamId, int? sessionId, MessageDto message, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyParticipantJoinedAsync(int sessionId, SessionParticipantDto participant, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyParticipantLeftAsync(int sessionId, int userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyBoxChangedAsync(int sessionId, int userId, IReadOnlyList<SessionTaskDto> box, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifySharedBoxChangedAsync(int sessionId, IReadOnlyList<TeamTaskDto> tasks, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyTimerStateAsync(int sessionId, TimerStateDto state, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyPhaseChangedAsync(int sessionId, PhaseChangedDto payload, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyHostChangedAsync(int sessionId, int userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class NoopNotificationService : INotificationService
{
    public Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<NotificationDto>>(Array.Empty<NotificationDto>());

    public Task MarkReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task MarkAllReadAsync(int userId, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<NotificationDto> CreateAsync(int userId, string notifType, string message, int? referenceId, CancellationToken cancellationToken = default)
        => Task.FromResult(new NotificationDto(0, notifType, message, referenceId, false, DateTime.UtcNow));

    public Task NotifySessionStartedAsync(int teamId, string teamName, int sessionId, int starterId, string starterName, IReadOnlyList<int> memberIds, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyJoinRequestAsync(int ownerId, int teamId, string teamName, string requesterName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task NotifyRequestDecisionAsync(int userId, int teamId, string teamName, bool accepted, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class NoopEmailQueue : IEmailQueue
{
    public bool Enqueue(EmailJob job) => true;

    public async IAsyncEnumerable<EmailJob> ReadAllAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield break;
    }
}

internal sealed class NoopFileStorage : IFileStorage
{
    public Task<string> SaveLibraryFileAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default)
        => Task.FromResult("library/noop");

    public Task<string> SaveAvatarAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default)
        => Task.FromResult("avatars/noop.png");

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<FileDownloadResult?> OpenReadAsync(string relativePath, string contentType, string fileName, CancellationToken cancellationToken = default)
        => Task.FromResult<FileDownloadResult?>(null);

    public string GetContentType(string fileName) => "application/octet-stream";
    public string GetAbsolutePath(string relativePath) => relativePath;
}

internal static class TestOptions
{
    public static IOptions<AppOptions> App() => Options.Create(new AppOptions
    {
        BaseUrl = "http://localhost:5080",
        WeekStartsOn = "Saturday",
        DefaultPomodoro = new PomodoroOptions
        {
            FocusMinutes = 25,
            BreakMinutes = 5,
            LongBreakMinutes = 15
        }
    });

    public static IOptions<JwtOptions> Jwt(int expiryDays = 7) => Options.Create(new JwtOptions
    {
        Key = "test-only-signing-key-that-is-long-enough-for-hmac-sha256",
        Issuer = "FocusFlow.Tests",
        Audience = "FocusFlow.Tests",
        ExpiryDays = expiryDays
    });
}
