namespace UserService.Application.Services;

/// <summary>Abstração local de hash de senha para o UserService (desacopla de BCrypt direto).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
