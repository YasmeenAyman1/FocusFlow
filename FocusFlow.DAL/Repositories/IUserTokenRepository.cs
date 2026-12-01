using FocusFlow.DAL.Entities;

namespace FocusFlow.DAL.Repositories;

public interface IUserTokenRepository : IGenericRepository<UserToken>
{
    Task<UserToken?> GetByHashAsync(string tokenHash, TokenType tokenType, CancellationToken cancellationToken = default);
}
