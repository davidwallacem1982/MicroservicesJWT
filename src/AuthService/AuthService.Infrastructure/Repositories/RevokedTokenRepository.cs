using AuthService.Domain.Entities;
using AuthService.Domain.Interfaces;
using AuthService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Infrastructure.Repositories;

public class RevokedTokenRepository : IRevokedTokenRepository
{
    private readonly AuthDbContext _context;

    public RevokedTokenRepository(AuthDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default)
        => await _context.RevokedTokens.AnyAsync(r => r.Jti == jti, ct);

    public async Task AddAsync(RevokedToken revokedToken, CancellationToken ct = default)
        => await _context.RevokedTokens.AddAsync(revokedToken, ct);

    /// <summary>Remove tokens já expirados para manter a tabela limpa.</summary>
    public async Task CleanupExpiredAsync(CancellationToken ct = default)
    {
        var expired = await _context.RevokedTokens
            .Where(r => r.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync(ct);

        _context.RevokedTokens.RemoveRange(expired);
    }
}
