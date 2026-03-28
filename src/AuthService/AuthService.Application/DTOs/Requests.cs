namespace AuthService.Application.DTOs;

public record RegisterRequest(
    string Name,
    string Email,
    string Password,
    string? Role = null
);

public record LoginRequest(
    string Email,
    string Password
);

public record RefreshTokenRequest(
    string RefreshToken
);

public record RevokeTokenRequest(
    string RefreshToken
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);
