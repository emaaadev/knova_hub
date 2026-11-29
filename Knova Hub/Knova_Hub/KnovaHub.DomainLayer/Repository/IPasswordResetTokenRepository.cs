using KnovaHub.DomainLayer.Entities;

namespace KnovaHub.DomainLayer.Repository;

/// <summary>
/// Contrato para la gestión de tokens de recuperación
/// de contraseña.
/// </summary>
public interface IPasswordResetTokenRepository
{
    Task CreateAndRevokePreviousAsync(
        PasswordResetToken token,
        CancellationToken cancellationToken = default);

    Task<PasswordResetToken?> GetByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    Task RevokeActiveTokensAsync(
        int userId,
        DateTime revokedAt,
        CancellationToken cancellationToken = default);

    Task<bool> ConsumeTokenAsync(
        int tokenId,
        string newPasswordHash,
        DateTime usedAt,
        CancellationToken cancellationToken = default);
}