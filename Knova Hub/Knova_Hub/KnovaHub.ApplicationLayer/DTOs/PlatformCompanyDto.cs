namespace KnovaHub.ApplicationLayer.DTOs;

public class PlatformCompanyDto
{
    public int Id { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}