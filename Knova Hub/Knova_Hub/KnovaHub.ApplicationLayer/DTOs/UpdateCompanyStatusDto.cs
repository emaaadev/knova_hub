using System.ComponentModel.DataAnnotations;

namespace KnovaHub.ApplicationLayer.DTOs;

public class UpdateCompanyStatusDto
{
    [Required]
    public bool? IsActive { get; set; }
}