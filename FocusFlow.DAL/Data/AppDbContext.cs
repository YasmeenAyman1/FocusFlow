using FocusFlow.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FocusFlow.DAL.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<LibraryItem> LibraryItems => Set<LibraryItem>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamInvitation> TeamInvitations => Set<TeamInvitation>();
    public DbSet<TeamTask> TeamTasks => Set<TeamTask>();
    public DbSet<TeamMessage> TeamMessages => Set<TeamMessage>();
    public DbSet<FocusSession> FocusSessions => Set<FocusSession>();
    public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();
    public DbSet<SessionTask> SessionTasks => Set<SessionTask>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUsers(modelBuilder);
        ConfigureUserTokens(modelBuilder);
        ConfigureTasks(modelBuilder);
        ConfigureGoals(modelBuilder);
        ConfigureLibrary(modelBuilder);
        ConfigureTeams(modelBuilder);
        ConfigureTeamMembers(modelBuilder);
        ConfigureTeamInvitations(modelBuilder);
        ConfigureTeamTasks(modelBuilder);
        ConfigureTeamMessages(modelBuilder);
        ConfigureFocusSessions(modelBuilder);
        ConfigureSessionParticipants(modelBuilder);
        ConfigureSessionTasks(modelBuilder);
        ConfigureNotifications(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();
        entity.ToTable("Users");
        entity.HasKey(u => u.UserId);
        entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
        entity.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        entity.Property(u => u.EmailVerified).HasDefaultValue(false);
        entity.Property(u => u.ProfileImage).HasMaxLength(500);
        entity.Property(u => u.EmailNotificationsEnabled).HasDefaultValue(true);
        entity.Property(u => u.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasAlternateKey(u => u.Email).HasName("UQ_Users_Email");
    }

    private static void ConfigureUserTokens(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserToken>();
        entity.ToTable("UserTokens", table => table.HasCheckConstraint("CK_UserTokens_TokenType", "[TokenType] IN ('Verify','Reset')"));
        entity.HasKey(t => t.TokenId);
        entity.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        entity.Property(t => t.TokenType).HasConversion<string>().HasMaxLength(10).IsRequired();
        entity.Property(t => t.ExpiresAt).HasColumnType("datetime2");
        entity.Property(t => t.IsUsed).HasDefaultValue(false);
        entity.HasOne(t => t.User).WithMany(u => u.Tokens).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(t => t.TokenHash).HasDatabaseName("IX_UserTokens_Hash");
    }

    private static void ConfigureTasks(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TaskItem>();
        entity.ToTable("Tasks", table => table.HasCheckConstraint("CK_Tasks_Priority", "[Priority] IN ('High','Medium','Low')"));
        entity.HasKey(t => t.TaskId);
        entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
        entity.Property(t => t.Priority).HasConversion<string>().HasMaxLength(6).IsRequired();
        entity.Property(t => t.DueDate).HasColumnType("date");
        entity.Property(t => t.IsDone).HasDefaultValue(false);
        entity.Property(t => t.CompletedAt).HasColumnType("datetime2");
        entity.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne(t => t.User).WithMany(u => u.Tasks).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(t => new { t.UserId, t.DueDate }).HasDatabaseName("IX_Tasks_User_Due");
        entity.HasIndex(t => new { t.UserId, t.CompletedAt }).HasDatabaseName("IX_Tasks_User_Completed");
    }

    private static void ConfigureGoals(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Goal>();
        entity.ToTable("Goals", table =>
        {
            table.HasCheckConstraint("CK_Goals_GoalType", "[GoalType] IN ('Daily','Weekly')");
            table.HasCheckConstraint("CK_Goals_TargetTasks", "[TargetTasks] > 0");
        });
        entity.HasKey(g => g.GoalId);
        entity.Property(g => g.GoalType).HasConversion<string>().HasMaxLength(6).IsRequired();
        entity.Property(g => g.StartDate).HasColumnType("date").HasDefaultValueSql("CAST(SYSUTCDATETIME() AS DATE)");
        entity.HasOne(g => g.User).WithMany(u => u.Goals).HasForeignKey(g => g.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasAlternateKey(g => new { g.UserId, g.GoalType }).HasName("UQ_Goals_User_Type");
    }

    private static void ConfigureLibrary(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<LibraryItem>();
        entity.ToTable("LibraryItems");
        entity.HasKey(l => l.ItemId);
        entity.Property(l => l.ItemName).HasMaxLength(150).IsRequired();
        entity.Property(l => l.FilePath).HasMaxLength(500).IsRequired();
        entity.Property(l => l.FileType).HasMaxLength(20).IsRequired();
        entity.Property(l => l.FileSize).HasColumnType("bigint");
        entity.Property(l => l.UploadedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne(l => l.User).WithMany(u => u.LibraryItems).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(l => l.UserId).HasDatabaseName("IX_Library_User");
    }

    private static void ConfigureTeams(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Team>();
        entity.ToTable("Teams", table =>
        {
            table.HasCheckConstraint("CK_Teams_StudyMode", "[StudyMode] IN ('Pomodoro','Normal')");
            table.HasCheckConstraint("CK_Teams_AccessMode", "[AccessMode] IN ('Open','Closed')");
        });
        entity.HasKey(t => t.TeamId);
        entity.Property(t => t.TeamName).HasMaxLength(80).IsRequired();
        entity.Property(t => t.StudyMode).HasConversion<string>().HasMaxLength(10).IsRequired();
        entity.Property(t => t.JoinToken).HasMaxLength(64).IsRequired();
        entity.Property(t => t.AccessMode).HasConversion<string>().HasMaxLength(6).HasDefaultValueSql("'Closed'").IsRequired();
        entity.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne(t => t.Owner).WithMany(u => u.OwnedTeams).HasForeignKey(t => t.OwnerId).OnDelete(DeleteBehavior.NoAction);
        entity.HasAlternateKey(t => t.TeamName).HasName("UQ_Teams_Name");
        entity.HasAlternateKey(t => t.JoinToken).HasName("UQ_Teams_Token");
    }

    private static void ConfigureTeamMembers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TeamMember>();
        entity.ToTable("TeamMembers", table => table.HasCheckConstraint("CK_TeamMembers_Role", "[Role] IN ('Owner','Member')"));
        entity.HasKey(m => m.TeamMemberId);
        entity.Property(m => m.Role).HasConversion<string>().HasMaxLength(6).IsRequired();
        entity.Property(m => m.JoinedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(m => m.TotalCompleted).HasDefaultValue(0);
        entity.HasOne(m => m.Team).WithMany(t => t.Members).HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(m => m.User).WithMany(u => u.TeamMemberships).HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.NoAction);
        entity.HasAlternateKey(m => new { m.TeamId, m.UserId }).HasName("UQ_TeamMembers");
        entity.HasIndex(m => m.UserId).HasDatabaseName("IX_TeamMembers_User");
    }

    private static void ConfigureTeamInvitations(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TeamInvitation>();
        entity.ToTable("TeamInvitations", table =>
        {
            table.HasCheckConstraint("CK_TeamInvitations_Source", "[Source] IN ('Search','Link')");
            table.HasCheckConstraint("CK_TeamInvitations_Status", "[Status] IN ('Pending','Accepted','Rejected')");
        });
        entity.HasKey(i => i.InvitationId);
        entity.Property(i => i.Source).HasConversion<string>().HasMaxLength(6).IsRequired();
        entity.Property(i => i.Status).HasConversion<string>().HasMaxLength(8).HasDefaultValueSql("'Pending'").IsRequired();
        entity.Property(i => i.RequestedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(i => i.RespondedAt).HasColumnType("datetime2");
        entity.HasOne(i => i.Team).WithMany(t => t.Invitations).HasForeignKey(i => i.TeamId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(i => new { i.TeamId, i.UserId }).HasDatabaseName("UX_TeamInvitations_Pending").IsUnique().HasFilter("[Status] = 'Pending'");
    }

    private static void ConfigureTeamTasks(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TeamTask>();
        entity.ToTable("TeamTasks", table => table.HasCheckConstraint("CK_TeamTasks_Priority", "[Priority] IN ('High','Medium','Low')"));
        entity.HasKey(t => t.TeamTaskId);
        entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
        entity.Property(t => t.Priority).HasConversion<string>().HasMaxLength(6).IsRequired();
        entity.Property(t => t.IsDone).HasDefaultValue(false);
        entity.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(t => t.CompletedAt).HasColumnType("datetime2");
        entity.HasOne(t => t.Team).WithMany(t => t.Tasks).HasForeignKey(t => t.TeamId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTeamMessages(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TeamMessage>();
        entity.ToTable("TeamMessages");
        entity.HasKey(m => m.MessageId);
        entity.Property(m => m.Content).HasMaxLength(1000).IsRequired();
        entity.Property(m => m.SentAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne(m => m.Team).WithMany(t => t.Messages).HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(m => m.Sender).WithMany(u => u.TeamMessages).HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(m => new { m.TeamId, m.SentAt }).HasDatabaseName("IX_TeamMessages_Team_Sent");
    }

    private static void ConfigureFocusSessions(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<FocusSession>();
        entity.ToTable("FocusSessions", table =>
        {
            table.HasCheckConstraint("CK_FocusSessions_TimerMode", "[TimerMode] IN ('Pomodoro','Normal')");
            table.HasCheckConstraint("CK_FocusSessions_Status", "[Status] IN ('Active','Closed')");
            table.HasCheckConstraint("CK_FocusSessions_CurrentPhase", "[CurrentPhase] IN ('Focus','Break','LongBreak')");
        });
        entity.HasKey(s => s.SessionId);
        entity.Property(s => s.TimerMode).HasConversion<string>().HasMaxLength(10).IsRequired();
        entity.Property(s => s.FocusMinutes).HasDefaultValue(25);
        entity.Property(s => s.BreakMinutes).HasDefaultValue(5);
        entity.Property(s => s.LongBreakMinutes).HasDefaultValue(15);
        entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'Active'").IsRequired();
        entity.Property(s => s.CurrentPhase).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'Focus'").IsRequired();
        entity.Property(s => s.PhaseStartedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(s => s.CompletedFocusCycles).HasDefaultValue(0);
        entity.Property(s => s.IsPaused).HasDefaultValue(false);
        entity.Property(s => s.PausedElapsedSeconds).HasDefaultValue(0);
        entity.Property(s => s.StartedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(s => s.EndedAt).HasColumnType("datetime2");
        entity.HasOne(s => s.StartedByUser).WithMany(u => u.StartedSessions).HasForeignKey(s => s.StartedBy).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(s => s.HostUser).WithMany().HasForeignKey(s => s.HostUserId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(s => s.Team).WithMany(t => t.Sessions).HasForeignKey(s => s.TeamId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(s => s.TeamId).HasDatabaseName("UX_FocusSessions_OneActivePerTeam").IsUnique().HasFilter("[Status] = 'Active' AND [TeamId] IS NOT NULL");
    }

    private static void ConfigureSessionParticipants(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SessionParticipant>();
        entity.ToTable("SessionParticipants");
        entity.HasKey(p => p.ParticipantId);
        entity.Property(p => p.JoinedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(p => p.LeftAt).HasColumnType("datetime2");
        entity.Property(p => p.TasksCompleted).HasDefaultValue(0);
        entity.HasOne(p => p.Session).WithMany(s => s.Participants).HasForeignKey(p => p.SessionId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(p => p.User).WithMany(u => u.SessionParticipations).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.NoAction);
        entity.HasAlternateKey(p => new { p.SessionId, p.UserId }).HasName("UQ_SessionParticipants");
    }

    private static void ConfigureSessionTasks(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SessionTask>();
        entity.ToTable("SessionTasks");
        entity.HasKey(st => new { st.ParticipantId, st.TaskId });
        entity.Property(st => st.IsChecked).HasDefaultValue(false);
        entity.Property(st => st.CheckedAt).HasColumnType("datetime2");
        entity.HasOne(st => st.Participant).WithMany(p => p.SessionTasks).HasForeignKey(st => st.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(st => st.Task).WithMany().HasForeignKey(st => st.TaskId).OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureNotifications(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Notification>();
        entity.ToTable("Notifications", table => table.HasCheckConstraint("CK_Notifications_NotifType",
            "[NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected')"));
        entity.HasKey(n => n.NotificationId);
        entity.Property(n => n.NotifType).HasConversion<string>().HasMaxLength(20).IsRequired();
        entity.Property(n => n.Message).HasMaxLength(300).IsRequired();
        entity.Property(n => n.IsRead).HasDefaultValue(false);
        entity.Property(n => n.IsEmailed).HasDefaultValue(false);
        entity.Property(n => n.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne(n => n.User).WithMany(u => u.Notifications).HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(n => new { n.UserId, n.IsRead }).HasDatabaseName("IX_Notifications_User");
    }
}
