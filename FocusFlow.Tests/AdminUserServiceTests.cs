namespace FocusFlow.Tests;

public class AdminUserServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private static User MakeUser(
        int id,
        string email,
        UserRole role = UserRole.User,
        bool isActive = true,
        bool verified = true)
        => new()
        {
            UserId = id,
            FullName = email.Split('@')[0],
            Email = email,
            PasswordHash = "not-a-real-hash",
            Role = role,
            IsActive = isActive,
            EmailVerified = verified,
            CreatedAt = Now
        };

    private static (AdminUserService Service, TestDatabase Db, TestUnitOfWork Uow) CreateService()
    {
        var db = new TestDatabase();
        var uow = db.CreateUnitOfWork();
        var service = new AdminUserService(uow, new AuditLogWriter(uow, new FixedClock(Now)));
        return (service, db, uow);
    }

    [Fact]
    public async Task Promote_ActiveVerifiedUser_BecomesAdminAndIsAudited()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "user@example.com");
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var result = await service.PromoteAsync(actor.UserId, target.UserId);

        Assert.Equal("Admin", result.Role);
        Assert.Equal(UserRole.Admin, db.Context.Users.Single(u => u.UserId == target.UserId).Role);
        var audit = Assert.Single(db.Context.AuditLogs);
        Assert.Equal("user.promote", audit.Action);
        Assert.Equal(actor.UserId, audit.AdminUserId);
        Assert.Equal(target.UserId.ToString(), audit.TargetId);
    }

    [Fact]
    public async Task Promote_AlreadyAdmin_ReturnsAlreadyAdmin()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "other@example.com", UserRole.Admin);
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.PromoteAsync(actor.UserId, target.UserId));

        Assert.Equal("already_admin", exception.Code);
    }

    [Fact]
    public async Task Promote_SuspendedTarget_ReturnsAccountSuspended()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "user@example.com", isActive: false);
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.PromoteAsync(actor.UserId, target.UserId));

        Assert.Equal("account_suspended", exception.Code);
    }

    [Fact]
    public async Task Promote_UnverifiedTarget_ReturnsEmailNotVerified()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "user@example.com", verified: false);
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.PromoteAsync(actor.UserId, target.UserId));

        Assert.Equal("email_not_verified", exception.Code);
    }

    [Fact]
    public async Task Demote_WhenAnotherActiveAdminRemains_SucceedsAndIsAudited()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "other@example.com", UserRole.Admin);
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var result = await service.DemoteAsync(actor.UserId, target.UserId);

        Assert.Equal("User", result.Role);
        Assert.Equal(UserRole.User, db.Context.Users.Single(u => u.UserId == target.UserId).Role);
        var audit = Assert.Single(db.Context.AuditLogs);
        Assert.Equal("user.demote", audit.Action);
    }

    [Fact]
    public async Task Demote_LastActiveAdmin_ReturnsLastAdmin()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var admin = MakeUser(1, "admin@example.com", UserRole.Admin);
        var member = MakeUser(2, "member@example.com");
        db.Context.Users.AddRange(admin, member);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.DemoteAsync(admin.UserId, admin.UserId));

        Assert.Equal("last_admin", exception.Code);
        Assert.Equal(UserRole.Admin, db.Context.Users.Single(u => u.UserId == admin.UserId).Role);
        Assert.Empty(db.Context.AuditLogs);
    }

    [Fact]
    public async Task Demote_SuspendedAdminDoesNotCountAsRemainingAdmin()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var admin = MakeUser(1, "admin@example.com", UserRole.Admin);
        var suspended = MakeUser(3, "suspended@example.com", UserRole.Admin, isActive: false);
        db.Context.Users.AddRange(admin, suspended);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.DemoteAsync(admin.UserId, admin.UserId));

        Assert.Equal("last_admin", exception.Code);
        Assert.Equal(UserRole.Admin, db.Context.Users.Single(u => u.UserId == admin.UserId).Role);
    }

    [Fact]
    public async Task Demote_NonAdmin_ReturnsNotAdmin()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin);
        var target = MakeUser(2, "user@example.com");
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.DemoteAsync(actor.UserId, target.UserId));

        Assert.Equal("not_admin", exception.Code);
    }

    [Fact]
    public async Task Promote_ByNonAdmin_IsForbidden()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "user@example.com");
        var target = MakeUser(2, "other@example.com");
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.PromoteAsync(actor.UserId, target.UserId));

        Assert.Equal("forbidden", exception.Code);
        Assert.Empty(db.Context.AuditLogs);
    }

    [Fact]
    public async Task Promote_BySuspendedAdmin_IsRejected()
    {
        var (service, db, _) = CreateService();
        using var _db = db;
        var actor = MakeUser(1, "admin@example.com", UserRole.Admin, isActive: false);
        var target = MakeUser(2, "user@example.com");
        db.Context.Users.AddRange(actor, target);
        await db.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.PromoteAsync(actor.UserId, target.UserId));

        Assert.Equal("account_suspended", exception.Code);
    }
}
