using KnovaHub.ApplicationLayer.DTOs;

namespace KnovaHub.ApplicationLayer.Contract;

/// <summary>
/// Contrato del servicio de recuperación de contraseña.
/// </summary>
public interface IPasswordRecoveryService
{
    Task ForgotPasswordAsync(
        ForgotPasswordDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> ResetPasswordAsync(
        ResetPasswordDto dto,
        CancellationToken cancellationToken = default);
}