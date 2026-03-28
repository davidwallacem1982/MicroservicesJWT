using AuthService.Application.DTOs;
using AuthService.Application.Interfaces;
using AuthService.Application.Services;
using AuthService.Domain.Entities;
using AuthService.Domain.Exceptions;
using AuthService.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace AuthService.Tests.Services;

public class AuthApplicationServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock = new();
    private readonly Mock<IRevokedTokenRepository> _revokedTokenRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IJwtService> _jwtServiceMock = new();
    private readonly Mock<IPasswordService> _passwordServiceMock = new();
    private readonly AuthApplicationService _sut;

    public AuthApplicationServiceTests()
    {
        _sut = new AuthApplicationService(
            _userRepoMock.Object,
            _refreshTokenRepoMock.Object,
            _revokedTokenRepoMock.Object,
            _uowMock.Object,
            _jwtServiceMock.Object,
            _passwordServiceMock.Object
        );
    }

    // ─── Register ────────────────────────────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_EmailJaExiste_DeveLancarUserAlreadyExistsException()
    {
        // Arrange
        var request = new RegisterRequest("João", "joao@teste.com", "Senha@123");
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("joao@teste.com", default))
            .ReturnsAsync(true);

        // Act
        var act = async () => await _sut.RegisterAsync(request);

        // Assert
        await act.Should().ThrowAsync<UserAlreadyExistsException>();
    }

    [Fact]
    public async Task RegisterAsync_EmailNovo_DeveSalvarUsuarioERetornarResponse()
    {
        // Arrange
        var request = new RegisterRequest("Maria", "maria@teste.com", "Senha@123");
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("maria@teste.com", default))
            .ReturnsAsync(false);
        _passwordServiceMock.Setup(p => p.Hash("Senha@123"))
            .Returns("hash_bcrypt_simulado");
        _uowMock.Setup(u => u.CommitAsync(default))
            .ReturnsAsync(1);

        // Act
        var result = await _sut.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be("maria@teste.com");
        result.Name.Should().Be("Maria");
        result.Role.Should().Be("User");
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), default), Times.Once);
        _uowMock.Verify(u => u.CommitAsync(default), Times.Once);
    }

    // ─── Login ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_UserNaoExiste_DeveLancarInvalidCredentialsException()
    {
        // Arrange
        _userRepoMock.Setup(r => r.GetByEmailAsync("fake@teste.com", default))
            .ReturnsAsync((User?)null);

        // Act
        var act = async () => await _sut.LoginAsync(
            new LoginRequest("fake@teste.com", "Senha@123"), "127.0.0.1");

        // Assert
        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }

    [Fact]
    public async Task LoginAsync_SenhaIncorreta_DeveLancarInvalidCredentialsException()
    {
        // Arrange
        var user = User.Create("Carlos", "carlos@teste.com", "hash_correto", "User");
        _userRepoMock.Setup(r => r.GetByEmailAsync("carlos@teste.com", default))
            .ReturnsAsync(user);
        _passwordServiceMock.Setup(p => p.Verify("senha_errada", "hash_correto"))
            .Returns(false);

        // Act
        var act = async () => await _sut.LoginAsync(
            new LoginRequest("carlos@teste.com", "senha_errada"), "127.0.0.1");

        // Assert
        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }

    [Fact]
    public async Task LoginAsync_CredenciaisCorretas_DeveRetornarTokens()
    {
        // Arrange
        var user = User.Create("Ana", "ana@teste.com", "hash_correto", "User");
        _userRepoMock.Setup(r => r.GetByEmailAsync("ana@teste.com", default))
            .ReturnsAsync(user);
        _passwordServiceMock.Setup(p => p.Verify("Senha@123", "hash_correto"))
            .Returns(true);
        _jwtServiceMock.Setup(j => j.GenerateAccessToken(user))
            .Returns(new JwtTokenResult("access_token_jwt", "jti_123", DateTime.UtcNow.AddMinutes(15)));
        _jwtServiceMock.Setup(j => j.GenerateRefreshToken())
            .Returns("refresh_token_base64");
        _uowMock.Setup(u => u.CommitAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.LoginAsync(
            new LoginRequest("ana@teste.com", "Senha@123"), "127.0.0.1");

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("access_token_jwt");
        result.RefreshToken.Should().Be("refresh_token_base64");
    }
}
