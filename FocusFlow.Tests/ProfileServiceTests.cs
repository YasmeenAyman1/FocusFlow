using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Exceptions;
using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;

namespace FocusFlow.Tests;

public class ProfileServiceTests
{
    private static readonly DateTime Start = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);

    private static User AddUser(TestDatabase db, string name, string email)
    {
        var user = new User
        {
            FullName = name,
            Email = email,
            EmailVerified = true,
            CreatedAt = Start
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "Password123");
        db.Context.Users.Add(user);
        db.Context.SaveChanges();
        return user;
    }

    private static Team AddTeam(TestDatabase db, User owner, params User[] members)
    {
        var team = new Team
        {
            TeamName = $"{owner.FullName}'s team",
            OwnerId = owner.UserId,
            Owner = owner,
            StudyMode = StudyMode.Pomodoro,
            JoinToken = Guid.NewGuid().ToString("N"),
            AccessMode = AccessMode.Closed,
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

    private static ProfileService CreateService(TestDatabase db)
        => new(db.CreateUnitOfWork(), new NoopFileStorage(), NullLogger<ProfileService>.Instance);

    [Fact]
    public async Task DeleteAccount_TransfersTeamOwnershipToEarliestMember()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var bob = AddUser(db, "Bob", "bob@example.com");
        var carol = AddUser(db, "Carol", "carol@example.com");
        var team = AddTeam(db, alice, alice, carol, bob);

        await CreateService(db).DeleteAccountAsync(alice.UserId, new DeleteAccountRequest("Password123"));

        var savedTeam = db.Context.Teams.Single(t => t.TeamId == team.TeamId);
        Assert.Equal(carol.UserId, savedTeam.OwnerId);

        var members = db.Context.TeamMembers.Where(m => m.TeamId == team.TeamId).ToList();
        Assert.DoesNotContain(members, m => m.UserId == alice.UserId);
        Assert.Equal(TeamRole.Owner, members.Single(m => m.UserId == carol.UserId).Role);
        Assert.Null(db.Context.Users.SingleOrDefault(u => u.UserId == alice.UserId));
    }

    [Fact]
    public async Task DeleteAccount_DeletesTeamWhenOwnerIsLastMember()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");
        var team = AddTeam(db, alice, alice);

        await CreateService(db).DeleteAccountAsync(alice.UserId, new DeleteAccountRequest("Password123"));

        Assert.Null(db.Context.Teams.SingleOrDefault(t => t.TeamId == team.TeamId));
        Assert.Empty(db.Context.TeamMembers.Where(m => m.TeamId == team.TeamId));
    }

    [Fact]
    public async Task DeleteAccount_RejectsIncorrectPassword()
    {
        using var db = new TestDatabase();
        var alice = AddUser(db, "Alice", "alice@example.com");

        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService(db).DeleteAccountAsync(alice.UserId, new DeleteAccountRequest("WrongPassword1")));

        Assert.NotNull(db.Context.Users.SingleOrDefault(u => u.UserId == alice.UserId));
    }
}
