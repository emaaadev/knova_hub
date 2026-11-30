namespace KnovaHub.ApplicationLayer.DTOs;

public class PlatformCompanyDetailDto : PlatformCompanyDto
{
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;

    public int? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
}