namespace KnovaHub.ApplicationLayer.DTOs;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    /// <summary>null solo para un AdminPlataforma sin empresa.</summary>
    public int? CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Rnc { get; set; } = string.Empty;
    public string CompanyEmail { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;

    /// <summary>Teléfono de la empresa (se muestra en "Tu empresa").</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Dirección física de la empresa (se muestra en "Tu empresa").</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary> Nombres de los departamentos del usuario: el suyo (rol Usuario) 
    /// o todos los que supervisa (rol Supervisor). Va vacía si no tiene ninguno.
    /// </summary>
    public List<string> Departments { get; set; } = new();
    /// <summary>True si el usuario debe cambiar su contraseña en su primer inicio de sesión.</summary>
    public bool MustChangePassword { get; set; }
}