using System.Security.Claims;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.DTOs;
using KnovaHub.DomainLayer.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KnovaHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IPasswordRecoveryService _passwordRecovery;

    public AuthController(
        IAuthService auth,
        IPasswordRecoveryService passwordRecovery)
    {
        _auth = auth;
        _passwordRecovery = passwordRecovery;
    }

    [HttpPost("register")]  
    public async Task<IActionResult> Register(RegisterRequestDto dto)
    {
        try
        {
            var response = await _auth.RegisterAsync(dto);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (DuplicateEntityException ex)
        {
            return Conflict(new { field = ex.Field, message = ex.Message });
        }
        catch (DataValidationException ex)
        {
            if (ex.Field is null)
                return BadRequest(new { message = ex.Message });

            return BadRequest(new
            {
                field = ex.Field,
                message = ex.Message
            });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto dto)
    {
        try
        {
            var response = await _auth.LoginAsync(dto);
            return Ok(response);
        }
        catch (CompanyInactiveException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                code = "COMPANY_INACTIVE",
                message = ex.Message
            });
        }
        catch (InvalidCredentialsException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("GoogleLogin")]
    [HttpPost("google")]
    public async Task<IActionResult> LoginWithGoogle(
    GoogleLoginRequestDto dto)
    {
        try
        {
            var response = await _auth.LoginWithGoogleAsync(dto);

            return Ok(response);
        }
        catch (InvalidCredentialsException)
        {
            return Unauthorized(new
            {
                message = "La cuenta de Google no es válida " +
                          "o no está autorizada para acceder " +
                          "como Administrador de Plataforma."
            });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("ForgotPassword")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
    ForgotPasswordDto dto,
    CancellationToken cancellationToken)
    {
        await _passwordRecovery.ForgotPasswordAsync(
            dto,
            cancellationToken);

        return Ok(new
        {
            message = "Si el correo pertenece a un administrador de empresa, " +
                      "recibirás un enlace para restablecer tu contraseña. " +
                      "Si eres Supervisor o Usuario, solicita el restablecimiento " +
                      "al administrador de tu empresa."
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("ResetPassword")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
    ResetPasswordDto dto,
    CancellationToken cancellationToken)
    {
        try
        {
            var success = await _passwordRecovery.ResetPasswordAsync(
                dto,
                cancellationToken);

            if (!success)
            {
                return BadRequest(new
                {
                    code = "INVALID_TOKEN",
                    message = "El enlace de recuperación no es válido o ha expirado."
                });
            }

            return Ok(new
            {
                message = "La contraseña se ha restablecido correctamente."
            });
        }
        catch (DataValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }   

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            fullName = User.FindFirstValue(ClaimTypes.Name),
            email = User.FindFirstValue(ClaimTypes.Email),
            role = User.FindFirstValue(ClaimTypes.Role),
            companyId = User.FindFirstValue("companyId")
        });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _auth.ChangePasswordAsync(userId, dto);
            return NoContent();
        }
        catch (InvalidCredentialsException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }
}