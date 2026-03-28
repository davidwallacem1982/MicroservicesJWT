using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthService.Application.DTOs;
using AuthService.Application.Services;
using AuthService.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuthService.API.Controllers;

[ApiController]
[Route("auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly AuthApplicationService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthApplicationService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>Registra um novo usuário.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        [FromServices] IValidator<RegisterRequest> validator,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var user = await _authService.RegisterAsync(request, ct);
        _logger.LogInformation("Usuário registrado: {Email}", request.Email);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>Autentica um usuário e retorna Access Token + Refresh Token.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var ipAddress = GetIpAddress();
        var response = await _authService.LoginAsync(request, ipAddress, ct);

        _logger.LogInformation("Login bem-sucedido: {Email}", request.Email);
        return Ok(response);
    }

    /// <summary>Renova o Access Token usando um Refresh Token válido.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        [FromServices] IValidator<RefreshTokenRequest> validator,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var ipAddress = GetIpAddress();
        var response = await _authService.RefreshTokenAsync(request, ipAddress, ct);
        return Ok(response);
    }

    /// <summary>Revoga o Refresh Token e invalida o Access Token atual (logout).</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] RevokeTokenRequest request,
        CancellationToken ct)
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti)
            ?? throw new InvalidTokenException("JTI não encontrado no token.");

        var userId = Guid.Parse(User.FindFirstValue("uid")
            ?? throw new InvalidTokenException("UID não encontrado no token."));

        var ipAddress = GetIpAddress();
        await _authService.RevokeTokenAsync(jti, request, ipAddress, userId, ct);

        _logger.LogInformation("Logout realizado para userId: {UserId}", userId);
        return NoContent();
    }

    /// <summary>Retorna informações do usuário autenticado.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        return Ok(new
        {
            Id = User.FindFirstValue("uid"),
            Name = User.FindFirstValue(JwtRegisteredClaimNames.Name),
            Email = User.FindFirstValue(JwtRegisteredClaimNames.Email),
            Role = User.FindFirstValue(ClaimTypes.Role)
        });
    }

    private string GetIpAddress()
    {
        if (Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
            return forwardedFor.ToString().Split(',')[0].Trim();

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
