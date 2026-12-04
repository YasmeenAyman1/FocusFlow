using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Exceptions;
using FocusFlow.BLL.Interfaces;
using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;
using FocusFlow.DAL.UnitOfWork;
using Microsoft.Extensions.Logging.Abstractions;

namespace FocusFlow.Tests;

public class SessionServiceTests
{
    private static readonly DateTime Start = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);

    private static SessionService CreateService(IUnitOfWork uow, IClock clock)
        => new(
            uow,
            clock,
            new NoopNotificationService(),
            null!,
            new NoopRealtimeNotifier(),
            TestOptions.App(),
            NullLogger<SessionService>.Instance);

    private static (User Alice, User Bob, User Carol) AddUsers(TestDatabase db)
    {
        var alice = new User { FullName = "Alice", Email = "alice@example.com", PasswordHash = "x", EmailVerified = true, CreatedAt = Start };
        var bob = new User { FullName = "Bob", Email = "bob@example.com", PasswordHash = "x", EmailVerified = true, CreatedAt = Start };
        var carol = new User { FullName = "Carol", Email = "carol@example.com", PasswordHash = "x", EmailVerified = true, CreatedAt = Start };
        db.Context.Users.AddRange(alice, bob, carol);
        db.Context.SaveChanges();
        return (alice, bob, carol);
    }

    private static Team AddTeam(TestDatabase db, User owner, params (User User, DateTime JoinedAt)[] members)
    {
        var team = new Team
        {
            TeamName = "Study Squad",
            OwnerId = owner.UserId,
            Owner = owner,
            StudyMode = StudyMode.Pomodoro,
            JoinToken = Guid.NewGuid().ToString("N"),
            AccessMode = AccessMode.Closed,
            CreatedAt = Start
        };
        db.Context.Teams.Add(team);
        db.Context.SaveChanges();

        foreach (var (user, joinedAt) in members)
        {
            db.Context.TeamMembers.Add(new TeamMember
            {
                TeamId = team.TeamId,
                UserId = user.UserId,
                Role = user.UserId == owner.UserId ? TeamRole.Owner : TeamRole.Member,
                JoinedAt = joinedAt
            });
        }

        db.Context.SaveChanges();
        return team;
    }

    private static FocusSession AddTeamSession(
        TestDatabase db,
        Team team,
        User? host,
        params (User User, int CheckedTasks)[] participants)
    {
        var startedBy = host ?? team.Owner;
        var session = new FocusSession
        {
            StartedBy = startedBy.UserId,
            StartedByUser = startedBy,
            TeamId = team.TeamId,
            Team = team,
            TimerMode = TimerMode.Pomodoro,
            FocusMinutes = 25,
            BreakMinutes = 5,
            LongBreakMinutes = 15,
            Status = SessionStatus.Active,
            CurrentPhase = SessionPhase.Focus,
            PhaseStartedAt = Start,
            HostUserId = host?.UserId,
            HostUser = host,
            StartedAt = Start
        };
        db.Context.FocusSessions.Add(session);
        db.Context.SaveChanges();

        var joined = Start;
        foreach (var (user, checkedTasks) in participants)
        {
            var participant = new SessionParticipant
            {
                SessionId = session.SessionId,
                Session = session,
                UserId = user.UserId,
                User = user,
                JoinedAt = joined
            };
            joined = joined.AddMinutes(1);

            for (var i = 0; i < checkedTasks; i++)
            {
                var task = new TaskItem
                {
                    UserId = user.UserId,
                    User = user,
                    Title = $"{user.FullName} task {i}",
                    Priority = TaskPriority.High,
                    DueDate = DateOnly.FromDateTime(Start),
                    IsDone = true,
                    CompletedAt = Start,
                    CreatedAt = Start
                };
                db.Context.Tasks.Add(task);
                participant.SessionTasks.Add(new SessionTask
                {
                    Task = task,
                    IsChecked = true,
                    CheckedAt = Start
                });
            }

            db.Context.SessionParticipants.Add(participant);
        }

        db.Context.SaveChanges();
        return session;
    }

    [Fact]
    public async Task CloseSession_AddsResultsToCumulativeTeamTotals()
    {
        using var db = new TestDatabase();
        var (alice, bob, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(30)));

        var first = AddTeamSession(db, team, alice, (alice, 2), (bob, 1));
        var firstResult = await service.CloseSessionAsync(alice.UserId, first.SessionId);

        Assert.Equal(2, firstResult.Results.Single(r => r.UserId == alice.UserId).TasksCompleted);
        Assert.Equal(1, firstResult.Results.Single(r => r.UserId == bob.UserId).TasksCompleted);
        Assert.Equal(1, firstResult.Results.Single(r => r.UserId == alice.UserId).Rank);

        var second = AddTeamSession(db, team, bob, (alice, 0), (bob, 3));
        await service.CloseSessionAsync(bob.UserId, second.SessionId);

        var members = db.Context.TeamMembers.Where(m => m.TeamId == team.TeamId).ToList();
        Assert.Equal(2, members.Single(m => m.UserId == alice.UserId).TotalCompleted);
        Assert.Equal(4, members.Single(m => m.UserId == bob.UserId).TotalCompleted);
    }

    [Fact]
    public async Task CloseSession_RanksTiesWithSharedRankAndGap()
    {
        using var db = new TestDatabase();
        var (alice, bob, carol) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)), (carol, Start.AddMinutes(2)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(30)));

        var session = AddTeamSession(db, team, alice, (alice, 2), (bob, 2), (carol, 1));
        var result = await service.CloseSessionAsync(alice.UserId, session.SessionId);

        Assert.Equal(1, result.Results.Single(r => r.UserId == alice.UserId).Rank);
        Assert.Equal(1, result.Results.Single(r => r.UserId == bob.UserId).Rank);
        Assert.Equal(3, result.Results.Single(r => r.UserId == carol.UserId).Rank);
    }

    [Fact]
    public async Task LeaveSession_TransfersHostToNextActiveParticipant()
    {
        using var db = new TestDatabase();
        var (alice, bob, carol) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)), (carol, Start.AddMinutes(2)));
        var uow = db.CreateUnitOfWork();
        var clock = new FixedClock(Start.AddMinutes(10));
        var service = CreateService(uow, clock);

        var session = AddTeamSession(db, team, alice, (alice, 0), (bob, 0), (carol, 0));

        await service.LeaveSessionAsync(alice.UserId, session.SessionId);
        Assert.Equal(bob.UserId, db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).HostUserId);

        await service.LeaveSessionAsync(bob.UserId, session.SessionId);
        Assert.Equal(carol.UserId, db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).HostUserId);

        await service.LeaveSessionAsync(carol.UserId, session.SessionId);
        Assert.Null(db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).HostUserId);
    }

    [Fact]
    public async Task LeaveSession_LastParticipantAutoClosesAndTeamCanStartAnother()
    {
        using var db = new TestDatabase();
        var (alice, _, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start));
        var uow = db.CreateUnitOfWork();
        var clock = new FixedClock(Start);
        var service = CreateService(uow, clock);

        var first = await service.CreateSessionAsync(
            alice.UserId,
            new CreateSessionRequest("Pomodoro", null, null, null, team.TeamId, null));
        var task = await service.AddTaskAsync(
            alice.UserId,
            first.SessionId,
            new AddSessionTaskRequest("Owner task", "High", null, null));
        await service.CheckTaskAsync(alice.UserId, first.SessionId, task.TaskId, new CheckSessionTaskRequest(true));

        clock.UtcNow = Start.AddMinutes(10);
        await service.LeaveSessionAsync(alice.UserId, first.SessionId);

        var closed = db.Context.FocusSessions.Single(s => s.SessionId == first.SessionId);
        Assert.Equal(SessionStatus.Closed, closed.Status);
        Assert.NotNull(closed.EndedAt);
        var participant = db.Context.SessionParticipants.Single(p => p.SessionId == first.SessionId);
        Assert.Equal(1, participant.TasksCompleted);
        Assert.Equal(1, participant.SessionRank);
        Assert.Equal(1, db.Context.TeamMembers.Single(m => m.TeamId == team.TeamId && m.UserId == alice.UserId).TotalCompleted);

        var second = await service.CreateSessionAsync(
            alice.UserId,
            new CreateSessionRequest("Pomodoro", null, null, null, team.TeamId, null));

        Assert.NotEqual(first.SessionId, second.SessionId);
        Assert.Equal("Active", second.Status);
    }

    [Fact]
    public async Task JoinSession_OwnerBecomesHostWhenHostIsNull()
    {
        using var db = new TestDatabase();
        var (alice, bob, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(10)));

        var session = AddTeamSession(db, team, null, (bob, 0));
        Assert.Null(db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).HostUserId);

        var state = await service.JoinSessionAsync(alice.UserId, session.SessionId);

        Assert.Equal(alice.UserId, db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).HostUserId);
        Assert.Equal(alice.UserId, state.HostUserId);
        Assert.True(state.IsHost);
    }

    [Fact]
    public async Task CloseSession_TeamOwnerCanCloseWhenActingHostExists()
    {
        using var db = new TestDatabase();
        var (alice, bob, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(10)));

        var session = AddTeamSession(db, team, bob, (alice, 2), (bob, 1));

        var ownerView = await service.GetSessionAsync(alice.UserId, session.SessionId);
        Assert.True(ownerView.CanClose);
        Assert.False(ownerView.IsHost);

        var result = await service.CloseSessionAsync(alice.UserId, session.SessionId);

        Assert.Equal(2, result.Results.Single(r => r.UserId == alice.UserId).TasksCompleted);
        Assert.Equal(1, result.Results.Single(r => r.UserId == bob.UserId).TasksCompleted);
        Assert.Equal(SessionStatus.Closed, db.Context.FocusSessions.Single(s => s.SessionId == session.SessionId).Status);
    }

    [Fact]
    public async Task CheckTask_RejectsEditingAnotherParticipantsBox()
    {
        using var db = new TestDatabase();
        var (alice, bob, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(10)));

        var session = AddTeamSession(db, team, alice, (alice, 0), (bob, 1));
        var bobTask = db.Context.SessionTasks.Single(st =>
            st.Participant!.UserId == bob.UserId && st.Participant.SessionId == session.SessionId);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CheckTaskAsync(alice.UserId, session.SessionId, bobTask.TaskId, new CheckSessionTaskRequest(false)));

        var unchanged = db.Context.SessionTasks.Single(st => st.TaskId == bobTask.TaskId && st.ParticipantId == bobTask.ParticipantId);
        Assert.True(unchanged.IsChecked);
        Assert.True(db.Context.Tasks.Single(t => t.TaskId == bobTask.TaskId).IsDone);
    }

    [Fact]
    public async Task CheckTask_AllowsOwnerToEditOwnBox()
    {
        using var db = new TestDatabase();
        var (alice, bob, _) = AddUsers(db);
        var team = AddTeam(db, alice, (alice, Start), (bob, Start.AddMinutes(1)));
        var uow = db.CreateUnitOfWork();
        var service = CreateService(uow, new FixedClock(Start.AddMinutes(10)));

        var session = AddTeamSession(db, team, alice, (alice, 0), (bob, 1));
        var bobTask = db.Context.SessionTasks.Single(st =>
            st.Participant!.UserId == bob.UserId && st.Participant.SessionId == session.SessionId);

        var dto = await service.CheckTaskAsync(bob.UserId, session.SessionId, bobTask.TaskId, new CheckSessionTaskRequest(false));

        Assert.False(dto.IsChecked);
        Assert.False(db.Context.SessionTasks.Single(st => st.TaskId == bobTask.TaskId && st.ParticipantId == bobTask.ParticipantId).IsChecked);
    }
}
