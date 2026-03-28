using AuthService.Domain.Entities;

namespace AuthService.Application.Interfaces;

public record JwtTokenResult(
    string Token,
    string Jti,
    DateTime Expires
);

public interface IJwtService
{
    /// <summary>Gera um Access Token JWT assinado.</summary>
    JwtTokenResult GenerateAccessToken(User user);

    /// <summary>Gera um Refresh Token opaco criptograficamente seguro.</summary>
    string GenerateRefreshToken();

    /// <summary>Extrai o JTI de um Access Token (mesmo expirado).</summary>
    string? GetJtiFromToken(string token);

    /// <summary>Valida a assinatura de um Access Token sem checar expiração.</summary>
    bool ValidateTokenSignature(string token);
}
