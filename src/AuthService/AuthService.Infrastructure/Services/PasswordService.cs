using AuthService.Application.Interfaces;

namespace AuthService.Infrastructure.Services;

public class PasswordService : IPasswordService
{
    // Fator de custo BCrypt — valor 12 é o padrão recomendado para produção
    private const int WorkFactor = 12;

    public string Hash(string password)
        => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hashedPassword)
        => BCrypt.Net.BCrypt.Verify(password, hashedPassword);
}
