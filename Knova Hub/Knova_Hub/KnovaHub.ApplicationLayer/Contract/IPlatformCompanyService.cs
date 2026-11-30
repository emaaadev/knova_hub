using KnovaHub.ApplicationLayer.DTOs;

namespace KnovaHub.ApplicationLayer.Contract;

public interface IPlatformCompanyService
{
    Task<List<PlatformCompanyDto>> GetAllAsync();

    Task<PlatformCompanyDetailDto?> GetByIdAsync(
        int companyId);

    Task<bool> UpdateStatusAsync(
        int companyId,
        bool isActive);
}