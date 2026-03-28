using UserService.Application.DTOs;
using UserService.Domain.Entities;
using UserService.Domain.Exceptions;
using UserService.Domain.Interfaces;

namespace UserService.Application.Services;

public class UserApplicationService
{
    private readonly IUserRepository _userRepository;

    // Injetamos a interface de hash de senha diretamente aqui,
    // pois o UserService gerencia sua própria cópia para operações admin
    private readonly IPasswordHasher _passwordHasher;

    public UserApplicationService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    // ─── CREATE ────────────────────────────────────────────────────────────────

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        if (await _userRepository.ExistsByEmailAsync(request.Email, ct))
            throw new UserAlreadyExistsException(request.Email);

        var role = request.Role is "Admin" ? "Admin" : "User";
        var hash = _passwordHasher.Hash(request.Password);
        var user = User.Create(request.Name, request.Email, hash, role);

        await _userRepository.AddAsync(user, ct);
        await _userRepository.CommitAsync(ct);

        return MapToResponse(user);
    }

    // ─── READ ──────────────────────────────────────────────────────────────────

    public async Task<IEnumerable<UserResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var users = await _userRepository.GetAllAsync(ct);
        return users.Select(MapToResponse);
    }

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(id, ct)
            ?? throw new UserNotFoundException(id);
        return MapToResponse(user);
    }

    // ─── UPDATE ────────────────────────────────────────────────────────────────

    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(id, ct)
            ?? throw new UserNotFoundException(id);

        // Verificar conflito de email
        if (!user.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase)
            && await _userRepository.ExistsByEmailAsync(request.Email, ct))
            throw new UserAlreadyExistsException(request.Email);

        user.Update(request.Name, request.Email, request.Role);
        _userRepository.Update(user);
        await _userRepository.CommitAsync(ct);

        return MapToResponse(user);
    }

    // ─── DELETE (Soft Delete) ──────────────────────────────────────────────────

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(id, ct)
            ?? throw new UserNotFoundException(id);

        user.Deactivate();
        _userRepository.Update(user);
        await _userRepository.CommitAsync(ct);
    }

    // ─── HELPER ───────────────────────────────────────────────────────────────

    private static UserResponse MapToResponse(User user) => new(
        user.Id,
        user.Name,
        user.Email,
        user.Role,
        user.IsActive,
        user.CreatedAt,
        user.UpdatedAt
    );
}
