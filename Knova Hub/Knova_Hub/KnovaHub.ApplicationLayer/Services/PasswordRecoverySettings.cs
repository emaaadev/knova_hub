namespace KnovaHub.ApplicationLayer.Services;

/// <summary>
/// Configuración de la recuperación de contraseña.
/// </summary>
public class PasswordRecoverySettings
{
    public const string SectionName = "PasswordRecovery";

    public string ResetPasswordUrl { get; set; } = string.Empty;

    public int TokenExpirationMinutes { get; set; } = 30;
}