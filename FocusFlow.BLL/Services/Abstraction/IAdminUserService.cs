namespace FocusFlow.BLL.Services.Abstraction;

public interface IAdminUserService
{
    Task<AdminUserDto> PromoteAsync(int adminUserId, int targetUserId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> DemoteAsync(int adminUserId, int targetUserId, CancellationToken cancellationToken = default);
}
