using System.Net;
using System.Security.Cryptography;
using System.Text;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.DTOs;
using KnovaHub.DomainLayer.Constants;
using KnovaHub.DomainLayer.Entities;
using KnovaHub.DomainLayer.Exceptions;
using KnovaHub.DomainLayer.Repository;
using Microsoft.Extensions.Logging;

namespace KnovaHub.ApplicationLayer.Services;

/// <summary>
/// Gestiona las solicitudes de recuperación y
/// restablecimiento de contraseña.
/// </summary>
public class PasswordRecoveryService : IPasswordRecoveryService
{
    private readonly IUserRepository _users;
    private readonly IPasswordResetTokenRepository _tokens;
    private readonly IEmailService _emailService;
    private readonly PasswordRecoverySettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PasswordRecoveryService> _logger;
    private readonly IPasswordRecoveryLimiter _recoveryLimiter;

    public PasswordRecoveryService(
        IUserRepository users,
        IPasswordResetTokenRepository tokens,
        IEmailService emailService,
        PasswordRecoverySettings settings,
        TimeProvider timeProvider,
        ILogger<PasswordRecoveryService> logger,
        IPasswordRecoveryLimiter recoveryLimiter)
    {
        _users = users;
        _tokens = tokens;
        _emailService = emailService;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
        _recoveryLimiter = recoveryLimiter;
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        // Limitar las solicitudes por correo electrónico.
        // Mantener la respuesta general al alcanzar el límite.
        if (!_recoveryLimiter.TryAcquire(email))
        {
            return;
        }

        var user = await _users.GetByEmailOrRncAsync(email);

        // Solo los administradores de empresas activas
        // pueden solicitar la recuperación.
        if (user is null ||
            !string.Equals(user.Email, email,
                StringComparison.OrdinalIgnoreCase) ||
            !user.IsActive ||
            user.RoleId != SystemRoles.AdminEmpresaRoleId ||
            user.Company?.IsActive != true)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Generar un token criptográficamente seguro.
        var rawToken = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var token = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                _settings.TokenExpirationMinutes)
        };

        await _tokens.CreateAndRevokePreviousAsync(
            token,
            cancellationToken);

        // Construir el enlace de recuperación.
        var resetUrl =
            $"{_settings.ResetPasswordUrl}?token={rawToken}";

        var subject = "Recuperación de contraseña - Knova Hub";

        var body = BuildEmailBody(
            user.FullName,
            resetUrl,
            _settings.TokenExpirationMinutes);

        try
        {
            await _emailService.SendEmailAsync(
                user.Email,
                subject,
                body,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error al enviar el correo de recuperación. Tipo: {ErrorType}",
                ex.GetType().Name);
        }
    }

    public async Task<bool> ResetPasswordAsync(
        ResetPasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!PasswordPolicy.IsStrong(dto.NewPassword))
        {
            throw new DataValidationException(
                "La contraseña debe tener mínimo 8 caracteres, " +
                "al menos un número y un carácter especial.");
        }

        if (string.IsNullOrWhiteSpace(dto.Token))
            return false;

        var tokenHash = HashToken(dto.Token.Trim());

        var token = await _tokens.GetByHashAsync(
            tokenHash,
            cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Comprobar que el token siga siendo válido.
        if (token is null ||
            token.UsedAt.HasValue ||
            token.RevokedAt.HasValue ||
            token.ExpiresAt <= now ||
            !token.User.IsActive ||
            token.User.RoleId != SystemRoles.AdminEmpresaRoleId ||
            token.User.Company?.IsActive != true)
        {
            return false;
        }

        // Utilizar BCrypt, igual que el servicio de autenticación.
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(
            dto.NewPassword);

        return await _tokens.ConsumeTokenAsync(
            token.Id,
            passwordHash,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    /// <summary>
    /// Genera el hash SHA-256 del token.
    /// </summary>
    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Construye el contenido del correo de recuperación.
    /// </summary>
    private static string BuildEmailBody(
        string fullName,
        string resetUrl,
        int expirationMinutes)
    {
        return $"""
        <!DOCTYPE html>
        <html lang="es">
        <body style="margin:0; padding:24px;
                     background-color:#f4f6f9;
                     font-family:Arial,sans-serif;">

            <div style="max-width:560px; margin:0 auto;
                        background-color:#ffffff;
                        border-radius:12px; overflow:hidden;
                        border:1px solid #e5e7eb;">

                <div style="background-color:#172554;
                            padding:24px; text-align:center;">
                    <h1 style="color:#ffffff; margin:0;
                               font-size:26px;">
                        Knova Hub
                    </h1>
                </div>

                <div style="padding:32px; color:#374151;
                            font-size:15px; line-height:1.6;">

                    <h2 style="color:#111827; margin-top:0;">
                        Recuperación de contraseña
                    </h2>

                    <p>Hola, {WebUtility.HtmlEncode(fullName)}.</p>

                    <p>
                        Hemos recibido una solicitud para restablecer
                        la contraseña de tu cuenta en Knova Hub.
                    </p>

                    <p>
                        Para establecer una nueva contraseña,
                        haz clic en el siguiente botón:
                    </p>

                    <div style="text-align:center; margin:32px 0;">
                        <a href="{WebUtility.HtmlEncode(resetUrl)}"
                           style="display:inline-block;
                                  background-color:#2563eb;
                                  color:#ffffff;
                                  padding:14px 24px;
                                  border-radius:8px;
                                  text-decoration:none;
                                  font-weight:bold;">
                            Restablecer contraseña
                        </a>
                    </div>

                    <div style="background-color:#f3f4f6;
                                padding:16px; border-radius:8px;">
                        Este enlace expirará en
                        <strong>{expirationMinutes} minutos</strong>
                        y solo podrá utilizarse una vez.
                    </div>

                    <p>
                        Si no solicitaste este cambio, puedes
                        ignorar este correo. Tu contraseña
                        permanecerá sin cambios.
                    </p>

                    <p>
                        Saludos,<br>
                        <strong>Equipo de Knova Hub</strong>
                    </p>
                </div>

                <div style="background-color:#f9fafb;
                            padding:20px; text-align:center;
                            color:#6b7280; font-size:12px;">
                    Este correo fue generado automáticamente.
                    Por favor, no respondas a este mensaje.
                    <br><br>
                    Knova Hub &copy; {DateTime.UtcNow.Year}
                </div>
            </div>
        </body>
        </html>
        """;
    }
}