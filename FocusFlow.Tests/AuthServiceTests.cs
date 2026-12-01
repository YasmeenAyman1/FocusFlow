using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Exceptions;
using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;
using Microsoft.AspNetCore.Identity;

namespace FocusFlow.Tests;

public class AuthServiceTests
{
    private static readonly DateTime Start = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);

    private static AuthService CreateService(TestDatabase db)
        => new(
            db.CreateUnitOfWork(),
            new FixedClock(Start),
            new TokenService(),
            new JwtTokenService(TestOptions.Jwt()),
            new NoopEmailQueue(),
            TestOptions.App());

    private static User AddUser(TestDatabase db, string email, bool verified)
    {
        var user = new User
        {
            FullName = "Alice",
            Email = email,
            EmailVerified = verified,
            CreatedAt = Start
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "Password123");
        db.Context.Users.Add(user);
        db.Context.SaveChanges();
        return user;
    }

    [Fact]
    public async Task Signup_RejectsDuplicateEmail()
    {
        using var db = new TestDatabase();
        AddUser(db, "alice@example.com", verified: true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService(db).SignupAsync(new SignupRequest("Alice Again", "ALICE@example.com", "Password123")));

        Assert.Single(db.Context.Users.Where(u => u.Email == "alice@example.com"));
    }

    [Fact]
    public async Task Login_BlocksUnverifiedEmail()
    {
        using var db = new TestDatabase();
        AddUser(db, "alice@example.com", verified: false);

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService(db).LoginAsync(new LoginRequest("alice@example.com", "Password123")));

        Assert.Equal("email_not_verified", exception.Code);
    }

    [Fact]
    public async Task Login_RejectsWrongPassword()
    {
        using var db = new TestDatabase();
        AddUser(db, "alice@example.com", verified: true);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateService(db).LoginAsync(new LoginRequest("alice@example.com", "WrongPassword1")));
    }
}
