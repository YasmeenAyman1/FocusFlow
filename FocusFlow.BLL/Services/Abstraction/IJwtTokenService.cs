namespace FocusFlow.BLL.Services.Abstraction;

public interface IJwtTokenService
{
    string CreateAccessToken(int userId, string email, string fullName, string role);
}
