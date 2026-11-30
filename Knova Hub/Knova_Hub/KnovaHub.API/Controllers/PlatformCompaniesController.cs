using KnovaHub.API.Authorization;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnovaHub.API.Controllers;

[ApiController]
[Route("api/platform/companies")]
[Authorize(Policy = Policies.AdminPlataforma)]
public class PlatformCompaniesController : ControllerBase
{
    private readonly IPlatformCompanyService _companies;

    public PlatformCompaniesController(
        IPlatformCompanyService companies)
    {
        _companies = companies;
    }

    // Listado general de empresas.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var companies = await _companies.GetAllAsync();

        return Ok(companies);
    }

    // Detalles de una empresa.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var company = await _companies.GetByIdAsync(id);

        if (company is null)
        {
            return NotFound(new
            {
                message = "No se encontró la empresa."
            });
        }

        return Ok(company);
    }

    // Activar o desactivar una empresa.
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        UpdateCompanyStatusDto dto)
    {
        if (!dto.IsActive.HasValue)
        {
            return BadRequest(new
            {
                message = "Debe indicar el estado de la empresa."
            });
        }

        var success = await _companies.UpdateStatusAsync(
            id,
            dto.IsActive.Value);

        if (!success)
        {
            return NotFound(new
            {
                message = "No se encontró la empresa."
            });
        }

        return Ok(new
        {
            id,
            isActive = dto.IsActive.Value,
            message = dto.IsActive.Value
                ? "Empresa activada correctamente."
                : "Empresa desactivada correctamente."
        });
    }
}