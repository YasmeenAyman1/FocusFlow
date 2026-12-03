using System.Text.Json;

namespace FocusFlow.Tests;

public class AdminPrivacyTests
{
    [Fact]
    public void AdminUserDto_Serialization_ExposesNoSecretsOrPrivateContent()
    {
        var user = new User
        {
            UserId = 42,
            FullName = "Alice Admin",
            Email = "alice@example.com",
            PasswordHash = "super-secret-password-hash",
            Role = UserRole.Admin,
            IsActive = true,
            EmailVerified = true,
            ProfileImage = "/uploads/avatars/42.png",
            CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc)
        };

        var dto = FocusFlow.BLL.Mapper.ProfileMapper.ToAdminUserDto(user);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("passwordhash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("super-secret-password-hash", json, StringComparison.Ordinal);
        Assert.DoesNotContain("token", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("task", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("filepath", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("uploads/", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"role\":\"Admin\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void UserDto_Serialization_IncludesRoleButNoSecret()
    {
        var user = new User
        {
            UserId = 7,
            FullName = "Bob",
            Email = "bob@example.com",
            PasswordHash = "another-secret-hash",
            Role = UserRole.User,
            EmailVerified = true,
            CreatedAt = DateTime.UtcNow
        };

        var dto = FocusFlow.BLL.Mapper.ProfileMapper.ToUserDto(user);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"role\":\"User\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("another-secret-hash", json, StringComparison.Ordinal);
        Assert.DoesNotContain("passwordhash", json, StringComparison.OrdinalIgnoreCase);
    }
}
