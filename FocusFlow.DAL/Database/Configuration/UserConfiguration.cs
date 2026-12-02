namespace FocusFlow.DAL.Data.Configuration;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.UserId);
        builder.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.EmailVerified).HasDefaultValue(false);
        builder.Property(u => u.ProfileImage).HasMaxLength(500);
        builder.Property(u => u.EmailNotificationsEnabled).HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasAlternateKey(u => u.Email).HasName("UQ_Users_Email");
    }
}
