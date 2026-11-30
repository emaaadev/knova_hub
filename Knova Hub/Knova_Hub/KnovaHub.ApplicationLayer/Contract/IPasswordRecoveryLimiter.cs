namespace KnovaHub.ApplicationLayer.Contract;

public interface IPasswordRecoveryLimiter
{
    bool TryAcquire(string email);
}