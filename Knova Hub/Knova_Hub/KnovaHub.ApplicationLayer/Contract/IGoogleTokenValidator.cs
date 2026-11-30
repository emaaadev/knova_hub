namespace KnovaHub.ApplicationLayer.Contract;

public interface IGoogleTokenValidator
{
    Task<string> ValidateAsync(string idToken);
}