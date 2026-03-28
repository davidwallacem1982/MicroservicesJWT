using AuthService.Application.Interfaces;
using AuthService.Domain.Entities;
using AuthService.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;

namespace AuthService.Tests.Services;

public class JwtServiceTests
{
    private readonly JwtService _jwtService;

    public JwtServiceTests()
    {
        var config = new Mock<IConfiguration>();
        var inMemoryConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Jwt:SecretKey", "CHAVE_SECRETA_DE_TESTE_COM_32_CHARS_MINIMO!!" },
                { "Jwt:Issuer", "AuthService" },
                { "Jwt:Audience", "MicroservicesJWT" },
                { "Jwt:AccessTokenExpirationMinutes", "15" }
            })
            .Build();

        _jwtService = new JwtService(inMemoryConfig);
    }

    [Fact]
    public void GenerateAccessToken_DeveRetornarTokenValido()
    {
        // Arrange
        var user = User.Create("João Silva", "joao@teste.com", "hash_senha", "User");

        // Act
        var result = _jwtService.GenerateAccessToken(user);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.Jti.Should().NotBeNullOrEmpty();
        result.Expires.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public void GenerateRefreshToken_DeveRetornarStringBase64UnicoESeguro()
    {
        // Act
        var token1 = _jwtService.GenerateRefreshToken();
        var token2 = _jwtService.GenerateRefreshToken();

        // Assert
        token1.Should().NotBeNullOrEmpty();
        token2.Should().NotBeNullOrEmpty();
        token1.Should().NotBe(token2, "cada refresh token deve ser único");
    }

    [Fact]
    public void GetJtiFromToken_DeveExtrairJtiCorreto()
    {
        // Arrange
        var user = User.Create("Maria", "maria@teste.com", "hash", "Admin");
        var tokenResult = _jwtService.GenerateAccessToken(user);

        // Act
        var jti = _jwtService.GetJtiFromToken(tokenResult.Token);

        // Assert
        jti.Should().Be(tokenResult.Jti);
    }

    [Fact]
    public void ValidateTokenSignature_TokenValido_DeveRetornarTrue()
    {
        // Arrange
        var user = User.Create("Carlos", "carlos@teste.com", "hash", "User");
        var tokenResult = _jwtService.GenerateAccessToken(user);

        // Act
        var isValid = _jwtService.ValidateTokenSignature(tokenResult.Token);

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateTokenSignature_TokenTamperedDoInvalido_DeveRetornarFalse()
    {
        // Arrange — token adulterado
        var user = User.Create("Ana", "ana@teste.com", "hash", "User");
        var tokenResult = _jwtService.GenerateAccessToken(user);
        var tamperedToken = tokenResult.Token[..^5] + "XXXXX";

        // Act
        var isValid = _jwtService.ValidateTokenSignature(tamperedToken);

        // Assert
        isValid.Should().BeFalse();
    }
}
