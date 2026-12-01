using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;

namespace FocusFlow.Tests;

public class DashboardServiceTests
{
    [Fact]
    public async Task Dashboard_CountsGoalProgressWithinSaturdayBasedWeek()
    {
        using var db = new TestDatabase();
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc); // Monday
        var alice = new User { FullName = "Alice", Email = "alice@example.com", PasswordHash = "x", EmailVerified = true, CreatedAt = now };
        db.Context.Users.Add(alice);
        db.Context.SaveChanges();

        AddTask(db, alice, "Today A", new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), true);
        AddTask(db, alice, "Today B", new DateTime(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc), true);
        AddTask(db, alice, "Sunday", new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc), true);
        AddTask(db, alice, "Last week", new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc), true);
        AddTask(db, alice, "Open", null, false);

        db.Context.Goals.AddRange(
            new Goal { UserId = alice.UserId, GoalType = GoalType.Daily, TargetTasks = 3, StartDate = new DateOnly(2026, 11, 30) },
            new Goal { UserId = alice.UserId, GoalType = GoalType.Weekly, TargetTasks = 5, StartDate = new DateOnly(2026, 11, 28) });
        db.Context.SaveChanges();

        var service = new DashboardService(db.CreateUnitOfWork(), new FixedClock(now), TestOptions.App());
        var dashboard = await service.GetDashboardAsync(alice.UserId);

        Assert.Equal(3, dashboard.Goals.Daily.Target);
        Assert.Equal(2, dashboard.Goals.Daily.Done);
        Assert.Equal(5, dashboard.Goals.Weekly.Target);
        Assert.Equal(3, dashboard.Goals.Weekly.Done);
        Assert.Equal(1, dashboard.OpenTasksCount);
        Assert.Equal(7, dashboard.WeekChart.Count);
        Assert.Equal(new DateOnly(2026, 11, 28), dashboard.WeekChart[0].Date);
        Assert.Equal(1, dashboard.WeekChart.Single(p => p.Date == new DateOnly(2026, 11, 29)).Count);
        Assert.Equal(2, dashboard.WeekChart.Single(p => p.Date == new DateOnly(2026, 11, 30)).Count);
    }

    private static void AddTask(TestDatabase db, User user, string title, DateTime? completedAt, bool isDone)
    {
        db.Context.Tasks.Add(new TaskItem
        {
            UserId = user.UserId,
            User = user,
            Title = title,
            Priority = TaskPriority.Medium,
            DueDate = new DateOnly(2026, 11, 30),
            IsDone = isDone,
            CompletedAt = completedAt,
            CreatedAt = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc)
        });
    }
}
