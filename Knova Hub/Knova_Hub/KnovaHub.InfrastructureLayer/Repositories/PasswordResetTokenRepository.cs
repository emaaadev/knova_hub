using System.Data;
using KnovaHub.DomainLayer.Entities;
using KnovaHub.DomainLayer.Repository;
using KnovaHub.InfrastructureLayer.Data;
using Microsoft.EntityFrameworkCore;
using KnovaHub.DomainLayer.Constants;

namespace KnovaHub.InfrastructureLayer.Repositories;

/// <summary>
/// Repositorio encargado de gestionar los tokens
/// de recuperación de contraseña.
/// </summary>
public class PasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly KnovaHubDbContext _context;

    public PasswordResetTokenRepository(KnovaHubDbContext context)
    {
        _context = context;
    }

    public async Task CreateAndRevokePreviousAsync(
        PasswordResetToken token,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // Invalidar los tokens anteriores del usuario.
        await RevokeActiveTokensAsync(
            token.UserId,
            token.CreatedAt,
            cancellationToken);

        // Guardar el nuevo token.
        await _context.PasswordResetTokens.AddAsync(
            token,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PasswordResetToken?> GetByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        return await _context.PasswordResetTokens
            .AsNoTracking()
            .Include(t => t.User)
            .ThenInclude(u => u.Company)
            .FirstOrDefaultAsync(
                t => t.TokenHash == tokenHash,
                cancellationToken);
    }

    public async Task RevokeActiveTokensAsync(
        int userId,
        DateTime revokedAt,
        CancellationToken cancellationToken = default)
    {
        await _context.PasswordResetTokens
            .Where(t =>
                t.UserId == userId &&
                t.UsedAt == null &&
                t.RevokedAt == null &&
                t.ExpiresAt > revokedAt)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.RevokedAt, revokedAt),
                cancellationToken);
    }

    public async Task<bool> ConsumeTokenAsync(
        int tokenId,
        string newPasswordHash,
        DateTime usedAt,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // Buscar un token válido y un usuario autorizado.
        var token = await _context.PasswordResetTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.Id == tokenId &&
                t.UsedAt == null &&
                t.RevokedAt == null &&
                t.ExpiresAt > usedAt &&
                t.User.IsActive &&
                t.User.RoleId == SystemRoles.AdminEmpresaRoleId &&
                t.User.Company != null &&
                t.User.Company.IsActive,
                cancellationToken);

        if (token is null)
            return false;

        // Consumir el token mediante una actualización condicional.
        var affectedTokens = await _context.PasswordResetTokens
            .Where(t =>
                t.Id == tokenId &&
                t.UsedAt == null &&
                t.RevokedAt == null &&
                t.ExpiresAt > usedAt)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.UsedAt, usedAt),
                cancellationToken);

        if (affectedTokens != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        // Actualizar la contraseña del usuario autorizado.
        var affectedUsers = await _context.Users
            .Where(u =>
                u.Id == token.UserId &&
                u.IsActive &&
                u.RoleId == SystemRoles.AdminEmpresaRoleId &&
                u.Company != null &&
                u.Company.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.PasswordHash, newPasswordHash)
                .SetProperty(u => u.MustChangePassword, false),
                cancellationToken);

        if (affectedUsers != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        // Invalidar otros tokens activos del usuario.
        await RevokeActiveTokensAsync(
            token.UserId,
            usedAt,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}