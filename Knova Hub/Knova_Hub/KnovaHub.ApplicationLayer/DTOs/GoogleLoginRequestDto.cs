using System.ComponentModel.DataAnnotations;

namespace KnovaHub.ApplicationLayer.DTOs;

public class GoogleLoginRequestDto
{
    [Required]
    public string IdToken { get; set; } = string.Empty;
}