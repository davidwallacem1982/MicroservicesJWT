using AuthService.Domain.Entities;

namespace AuthService.Domain.Interfaces;

public interface IRevokedTokenRepository
{
    Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default);
    Task AddAsync(RevokedToken revokedToken, CancellationToken ct = default);
    Task CleanupExpiredAsync(CancellationToken ct = default);
}
