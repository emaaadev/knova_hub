using System.ComponentModel.DataAnnotations;

namespace KnovaHub.ApplicationLayer.DTOs;

/// <summary>
/// Solicitud de restablecimiento de contraseña
/// (por recuperación con token o por AdminEmpresa).
/// </summary>
public class ResetPasswordDto
{
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string NewPassword { get; set; } = string.Empty;

    public string ConfirmPassword { get; set; } = string.Empty;
}