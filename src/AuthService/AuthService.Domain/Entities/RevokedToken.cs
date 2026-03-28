namespace AuthService.Domain.Entities;

/// <summary>
/// Armazena JTIs (JWT ID) de Access Tokens revogados (blacklist).
/// Protege contra replay attacks após logout.
/// </summary>
public class RevokedToken
{
    public Guid Id { get; private set; }

    /// <summary>JWT ID (JTI claim) do Access Token.</summary>
    public string Jti { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public DateTime RevokedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private RevokedToken() { }

    public static RevokedToken Create(string jti, Guid userId, DateTime expiresAt)
    {
        return new RevokedToken
        {
            Id = Guid.NewGuid(),
            Jti = jti,
            UserId = userId,
            RevokedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        };
    }

    // Tokens expirados não precisam estar na blacklist
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
}
