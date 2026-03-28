using FluentAssertions;
using Moq;
using UserService.Application.DTOs;
using UserService.Application.Services;
using UserService.Domain.Entities;
using UserService.Domain.Exceptions;
using UserService.Domain.Interfaces;

namespace UserService.Tests.Services;

public class UserApplicationServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly UserApplicationService _sut;

    public UserApplicationServiceTests()
    {
        _sut = new UserApplicationService(_userRepoMock.Object, _hasherMock.Object);
    }

    [Fact]
    public async Task CreateAsync_EmailJaExistente_DeveLancarException()
    {
        // Arrange
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("test@test.com", default))
            .ReturnsAsync(true);

        // Act
        var act = async () => await _sut.CreateAsync(
            new CreateUserRequest("Test", "test@test.com", "Senha@123"));

        // Assert
        await act.Should().ThrowAsync<UserAlreadyExistsException>();
    }

    [Fact]
    public async Task CreateAsync_DadosValidos_DeveCriarERetornarUsuario()
    {
        // Arrange
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("novo@test.com", default))
            .ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("Senha@123")).Returns("hash_bcrypt");
        _userRepoMock.Setup(r => r.CommitAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.CreateAsync(
            new CreateUserRequest("Novo User", "novo@test.com", "Senha@123"));

        // Assert
        result.Should().NotBeNull();
        result.Email.Should().Be("novo@test.com");
        result.Name.Should().Be("Novo User");
        result.IsActive.Should().BeTrue();
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), default), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_IdInexistente_DeveLancarUserNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();
        _userRepoMock.Setup(r => r.GetByIdAsync(id, default)).ReturnsAsync((User?)null);

        // Act
        var act = async () => await _sut.GetByIdAsync(id);

        // Assert
        await act.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_IdExistente_DeveRetornarUsuario()
    {
        // Arrange
        var user = User.Create("Pedro", "pedro@test.com", "hash", "User");
        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id, default)).ReturnsAsync(user);

        // Act
        var result = await _sut.GetByIdAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(user.Id);
        result.Name.Should().Be("Pedro");
    }

    [Fact]
    public async Task DeleteAsync_UsuarioExistente_DeveDesativar()
    {
        // Arrange
        var user = User.Create("Lucas", "lucas@test.com", "hash", "User");
        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id, default)).ReturnsAsync(user);
        _userRepoMock.Setup(r => r.CommitAsync(default)).ReturnsAsync(1);

        // Act
        await _sut.DeleteAsync(user.Id);

        // Assert
        user.IsActive.Should().BeFalse(); // Soft delete
        _userRepoMock.Verify(r => r.Update(user), Times.Once);
        _userRepoMock.Verify(r => r.CommitAsync(default), Times.Once);
    }
}
