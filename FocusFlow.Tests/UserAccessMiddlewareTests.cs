using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FocusFlow.PL.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FocusFlow.Tests;

public class UserAccessMiddlewareTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private static DefaultHttpContext AuthenticatedContext(int userId, string role)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        }, "TestAuth");

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity),
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    [Fact]
    public async Task SuspendedUser_IsBlockedWith403AccountSuspended()
    {
        using var db = new TestDatabase();
        var user = new User
        {
            UserId = 5,
            FullName = "Suspended",
            Email = "suspended@example.com",
            PasswordHash = "x",
            IsActive = false,
            CreatedAt = Now
        };
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var called = false;
        var middleware = new UserAccessMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        }, NullLogger<UserAccessMiddleware>.Instance);

        var context = AuthenticatedContext(user.UserId, "Admin");
        await middleware.InvokeAsync(context, db.CreateUnitOfWork(), new FixedClock(Now));

        Assert.False(called);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        var json = await ReadBodyAsync(context);
        Assert.Contains("account_suspended", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DemotedAdmin_LosesAdminRoleOnNextRequest()
    {
        using var db = new TestDatabase();
        var user = new User
        {
            UserId = 6,
            FullName = "Demoted",
            Email = "demoted@example.com",
            PasswordHash = "x",
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = Now
        };
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var middleware = new UserAccessMiddleware(_ => Task.CompletedTask, NullLogger<UserAccessMiddleware>.Instance);
        var context = AuthenticatedContext(user.UserId, "Admin");

        Assert.True(context.User.IsInRole("Admin"));

        await middleware.InvokeAsync(context, db.CreateUnitOfWork(), new FixedClock(Now));

        Assert.False(context.User.IsInRole("Admin"));
        Assert.True(context.User.IsInRole("User"));
    }

    [Fact]
    public async Task PromotedUser_GainsAdminRoleOnNextRequest()
    {
        using var db = new TestDatabase();
        var user = new User
        {
            UserId = 7,
            FullName = "Promoted",
            Email = "promoted@example.com",
            PasswordHash = "x",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = Now
        };
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var middleware = new UserAccessMiddleware(_ => Task.CompletedTask, NullLogger<UserAccessMiddleware>.Instance);
        var context = AuthenticatedContext(user.UserId, "User");

        await middleware.InvokeAsync(context, db.CreateUnitOfWork(), new FixedClock(Now));

        Assert.True(context.User.IsInRole("Admin"));
        Assert.False(context.User.IsInRole("User"));
    }

    private static async Task<string> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }
}
