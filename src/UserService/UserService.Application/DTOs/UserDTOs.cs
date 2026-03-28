namespace UserService.Application.DTOs;

public record CreateUserRequest(
    string Name,
    string Email,
    string Password,
    string? Role = null
);

public record UpdateUserRequest(
    string Name,
    string Email,
    string? Role = null
);

public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
