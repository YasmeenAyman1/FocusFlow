namespace FocusFlow.BLL.ViewModels;

public record AdminUserDto(
    int UserId,
    string FullName,
    string Email,
    string? ProfileImageUrl,
    string Role,
    bool IsActive,
    bool EmailVerified,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    DateTime? LastActiveAt);
