using System.ComponentModel.DataAnnotations;

namespace KnovaHub.ApplicationLayer.DTOs;

/// <summary>
/// Solicitud de recuperación de contraseña.
/// </summary>
public class ForgotPasswordDto
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
    public string Email { get; set; } = string.Empty;
}