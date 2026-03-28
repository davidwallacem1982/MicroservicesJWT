using AuthService.Application.DTOs;
using AuthService.Application.Interfaces;
using AuthService.Domain.Entities;
using AuthService.Domain.Exceptions;
using AuthService.Domain.Interfaces;

namespace AuthService.Application.Services;

public class AuthApplicationService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IRevokedTokenRepository _revokedTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtService _jwtService;
    private readonly IPasswordService _passwordService;

    // Tempo de vida do Refresh Token
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    public AuthApplicationService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IRevokedTokenRepository revokedTokenRepository,
        IUnitOfWork unitOfWork,
        IJwtService jwtService,
        IPasswordService passwordService)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _revokedTokenRepository = revokedTokenRepository;
        _unitOfWork = unitOfWork;
        _jwtService = jwtService;
        _passwordService = passwordService;
    }

    // ─── REGISTRO ────────────────────────────────────────────────────────────

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await _userRepository.ExistsByEmailAsync(request.Email, ct))
            throw new UserAlreadyExistsException(request.Email);

        var role = request.Role is "Admin" ? "Admin" : "User";
        var passwordHash = _passwordService.Hash(request.Password);
        var user = User.Create(request.Name, request.Email, passwordHash, role);

        await _userRepository.AddAsync(user, ct);
        await _unitOfWork.CommitAsync(ct);

        return MapToUserResponse(user);
    }

    // ─── LOGIN ────────────────────────────────────────────────────────────────

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, ct)
            ?? throw new InvalidCredentialsException();

        if (!user.IsActive)
            throw new UserInactiveException();

        if (!_passwordService.Verify(request.Password, user.PasswordHash))
            throw new InvalidCredentialsException();

        return await GenerateAuthResponseAsync(user, ipAddress, ct);
    }

    // ─── REFRESH TOKEN ────────────────────────────────────────────────────────

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, string ipAddress, CancellationToken ct = default)
    {
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, ct)
            ?? throw new InvalidTokenException("Refresh token não encontrado.");

        if (refreshToken.IsRevoked)
        {
            // Detecção de reuso: se o token foi revogado, revogar toda a família
            await _refreshTokenRepository.RevokeAllUserTokensAsync(refreshToken.UserId, ipAddress, ct);
            await _unitOfWork.CommitAsync(ct);
            throw new TokenRevokedException();
        }

        if (refreshToken.IsExpired)
            throw new InvalidTokenException("Refresh token expirado.");

        var user = await _userRepository.GetByIdAsync(refreshToken.UserId, ct)
            ?? throw new UserNotFoundException(refreshToken.UserId);

        if (!user.IsActive)
            throw new UserInactiveException();

        // Rotação: revogar token antigo
        var newAccessToken = _jwtService.GenerateAccessToken(user);
        var newRefreshTokenValue = _jwtService.GenerateRefreshToken();
        refreshToken.Revoke(ipAddress, replacedByToken: newRefreshTokenValue);
        _refreshTokenRepository.Update(refreshToken);

        // Criar novo refresh token
        var newRefreshToken = RefreshToken.Create(
            user.Id,
            newRefreshTokenValue,
            DateTime.UtcNow.Add(RefreshTokenLifetime),
            ipAddress);
        await _refreshTokenRepository.AddAsync(newRefreshToken, ct);

        await _unitOfWork.CommitAsync(ct);

        return new AuthResponse(
            newAccessToken.Token,
            newRefreshToken.Token,
            newAccessToken.Expires,
            newRefreshToken.ExpiresAt,
            new UserInfo(user.Id, user.Name, user.Email, user.Role)
        );
    }

    // ─── LOGOUT / REVOGAÇÃO ───────────────────────────────────────────────────

    public async Task RevokeTokenAsync(string accessTokenJti, RevokeTokenRequest request, string ipAddress, Guid userId, CancellationToken ct = default)
    {
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, ct)
            ?? throw new InvalidTokenException("Refresh token não encontrado.");

        if (refreshToken.UserId != userId)
            throw new InvalidTokenException("Token não pertence ao usuário atual.");

        if (!refreshToken.IsActive)
            throw new InvalidTokenException("Refresh token já inativo.");

        // Revogar o refresh token
        refreshToken.Revoke(ipAddress);
        _refreshTokenRepository.Update(refreshToken);

        // Adicionar o JTI do access token à blacklist
        var accessTokenResult = _jwtService.GenerateAccessToken(
            await _userRepository.GetByIdAsync(userId, ct) ?? throw new UserNotFoundException(userId));

        // Revogar o JTI informado (vindas do claim do token atual)
        var revokedToken = RevokedToken.Create(
            accessTokenJti,
            userId,
            DateTime.UtcNow.AddMinutes(20) // Expiração >= vida máxima do access token
        );
        await _revokedTokenRepository.AddAsync(revokedToken, ct);

        await _unitOfWork.CommitAsync(ct);
    }

    // ─── HELPERS ──────────────────────────────────────────────────────────────

    private async Task<AuthResponse> GenerateAuthResponseAsync(User user, string ipAddress, CancellationToken ct)
    {
        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();

        var refreshToken = RefreshToken.Create(
            user.Id,
            refreshTokenValue,
            DateTime.UtcNow.Add(RefreshTokenLifetime),
            ipAddress);

        await _refreshTokenRepository.AddAsync(refreshToken, ct);
        await _unitOfWork.CommitAsync(ct);

        return new AuthResponse(
            accessToken.Token,
            refreshToken.Token,
            accessToken.Expires,
            refreshToken.ExpiresAt,
            new UserInfo(user.Id, user.Name, user.Email, user.Role)
        );
    }

    private static UserResponse MapToUserResponse(User user) => new(
        user.Id,
        user.Name,
        user.Email,
        user.Role,
        user.IsActive,
        user.CreatedAt,
        user.UpdatedAt
    );
}
