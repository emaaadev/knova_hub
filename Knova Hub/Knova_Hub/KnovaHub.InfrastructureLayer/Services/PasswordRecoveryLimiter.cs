using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using KnovaHub.ApplicationLayer.Contract;

namespace KnovaHub.InfrastructureLayer.Services;

/// <summary>
/// Limita las solicitudes de recuperación por correo electrónico.
/// </summary>
public sealed class PasswordRecoveryLimiter :
    IPasswordRecoveryLimiter, IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter =
        PartitionedRateLimiter.Create<string, string>(email =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: email,
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 3,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    public bool TryAcquire(string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var emailHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(normalizedEmail)));

        using var lease = _limiter.AttemptAcquire(emailHash);

        return lease.IsAcquired;
    }

    public void Dispose()
    {
        _limiter.Dispose();
    }
}