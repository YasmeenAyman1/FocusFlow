using FocusFlow.BLL.Exceptions;
using FocusFlow.BLL.Interfaces;
using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;

namespace FocusFlow.Tests;

public class TeamServiceTests
{
    private static readonly DateTime Start = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);

    private static TeamService CreateService(TestDatabase db, IClock clock)
        => new(
            db.CreateUnitOfWork(),
            clock,
            new TokenService(),
            new NoopNotificationService(),
            new NoopRealtimeNotifier(),
            TestOptions.App());

    private static User AddUser(TestDatabase db, string name, string email)
    {
        var user = new User { FullName = name, Email = email, PasswordHash = "x", EmailVerified = true, CreatedAt = Start };
        db.Context.Users.Add(user);
        db.Context.SaveChanges();
        return user;
    }

    private static Team AddTeam(TestDatabase db, User owner, AccessMode accessMode, params User[] members)
    {
        var team = new Team
        {
            TeamName = $"{owner.FullName}'s team {accessMode} {Guid.NewGuid():N}",
            OwnerId = owner.UserId,
            Owner = owner,
            StudyMode = StudyMode.Pomodoro,
            JoinToken = Guid.NewGuid().ToString("N"),
            AccessMode = accessMode,
            CreatedAt = Start
        };
        db.Context.Teams.Add(team);
        db.Context.SaveChanges();

        var joined = Start;
        foreach (var member in members)
        {
            db.Context.TeamMembers.Add(new TeamMember
            {
                TeamId = team.TeamId,
                UserId = member.UserId,
                Role = member.UserId == owner.UserId ? TeamRole.Owner : TeamRole.Member,
                JoinedAt = joined
            });
            joined = joined.AddMinutes(1);
        }

        db.Context.SaveChanges();
        return team;
    }

    [Fact]
    public async Task LeaveTeam_TransfersOwnershipToEarliestMember()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var bob = AddUser(db, "Bob", "bob@example.com");
        var carol = AddUser(db, "Carol", "carol@example.com");
        var team = AddTeam(db, alice, AccessMode.Closed, alice, bob, carol);

        await CreateService(db, new FixedClock(Start.AddHours(1)))
            .LeaveTeamAsync(alice.UserId, team.TeamId);

        var saved = db.Context.Teams.Single(t => t.TeamId == team.TeamId);
        Assert.Equal(bob.UserId, saved.OwnerId);
        var members = db.Context.TeamMembers.Where(m => m.TeamId == team.TeamId).ToList();
        Assert.DoesNotContain(members, m => m.UserId == alice.UserId);
        Assert.Equal(TeamRole.Owner, members.Single(m => m.UserId == bob.UserId).Role);
    }

    [Fact]
    public async Task LeaveTeam_DeletesTeamWhenOwnerIsLastMember()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var team = AddTeam(db, alice, AccessMode.Closed, alice);

        await CreateService(db, new FixedClock(Start.AddHours(1)))
            .LeaveTeamAsync(alice.UserId, team.TeamId);

        Assert.Null(db.Context.Teams.SingleOrDefault(t => t.TeamId == team.TeamId));
    }

    [Fact]
    public async Task RequestJoin_DuplicatePendingRequestIsRejected()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var bob = AddUser(db, "Bob", "bob@example.com");
        var team = AddTeam(db, alice, AccessMode.Closed, alice);
        var service = CreateService(db, new FixedClock(Start.AddHours(1)));

        await service.RequestJoinAsync(bob.UserId, team.TeamId);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RequestJoinAsync(bob.UserId, team.TeamId));

        Assert.Single(db.Context.TeamInvitations.Where(i =>
            i.TeamId == team.TeamId && i.UserId == bob.UserId && i.Status == InvitationStatus.Pending));
    }

    [Fact]
    public async Task JoinByInvite_ClosedTeamCreatesPendingRequest_OpenTeamJoinsImmediately()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var bob = AddUser(db, "Bob", "bob@example.com");
        var closed = AddTeam(db, alice, AccessMode.Closed, alice);
        var open = AddTeam(db, alice, AccessMode.Open, alice);
        var service = CreateService(db, new FixedClock(Start.AddHours(1)));

        var pending = await service.JoinByInviteAsync(bob.UserId, closed.JoinToken);
        Assert.Equal("pending", pending.Status);
        Assert.Null(db.Context.TeamMembers.SingleOrDefault(m => m.TeamId == closed.TeamId && m.UserId == bob.UserId));

        var joined = await service.JoinByInviteAsync(bob.UserId, open.JoinToken);
        Assert.Equal("joined", joined.Status);
        Assert.NotNull(db.Context.TeamMembers.SingleOrDefault(m => m.TeamId == open.TeamId && m.UserId == bob.UserId));
    }
}
