    using KnovaHub.ApplicationLayer.DTOs;

namespace KnovaHub.ApplicationLayer.Contract;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto);

    /// <summary> Autentica exclusivamente al Administrador de Plataforma mediante Google. </summary>
    Task<AuthResponseDto> LoginWithGoogleAsync(
        GoogleLoginRequestDto dto);

    /// <summary>Cambia la propia contraseña y limpia la marca de contraseña temporal.</summary>
    Task ChangePasswordAsync(int userId, ChangePasswordDto dto);
}