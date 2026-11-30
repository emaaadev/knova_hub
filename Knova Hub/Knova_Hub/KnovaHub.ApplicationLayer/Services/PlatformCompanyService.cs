using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.DTOs;
using KnovaHub.DomainLayer.Repository;

namespace KnovaHub.ApplicationLayer.Services;

public class PlatformCompanyService : IPlatformCompanyService
{
    private readonly ICompanyRepository _companies;

    public PlatformCompanyService(ICompanyRepository companies)
    {
        _companies = companies;
    }

    public async Task<List<PlatformCompanyDto>> GetAllAsync()
    {
        var companies = await _companies.GetAllAsync();

        return companies.Select(c => new PlatformCompanyDto
        {
            Id = c.Id,
            Rnc = c.Rnc,
            Name = c.Name,
            Email = c.Email,
            Sector = c.Sector,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt
        }).ToList();
    }

    public async Task<PlatformCompanyDetailDto?> GetByIdAsync(
        int companyId)
    {
        var company = await _companies.GetByIdAsync(companyId);

        if (company is null)
            return null;

        var owner = await _companies.GetOwnerAsync(companyId);

        return new PlatformCompanyDetailDto
        {
            Id = company.Id,
            Rnc = company.Rnc,
            Name = company.Name,
            Email = company.Email,
            Phone = company.Phone,
            Address = company.Address,
            Sector = company.Sector,
            Activity = company.Activity,
            IsActive = company.IsActive,
            CreatedAt = company.CreatedAt,

            OwnerId = owner?.Id,
            OwnerName = owner?.FullName,
            OwnerEmail = owner?.Email
        };
    }

    public Task<bool> UpdateStatusAsync(
        int companyId,
        bool isActive)
    {
        return _companies.UpdateStatusAsync(
            companyId,
            isActive);
    }
}