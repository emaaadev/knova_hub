using KnovaHub.DomainLayer.Entities;

namespace KnovaHub.DomainLayer.Repository;

public interface ICompanyRepository
{
    /// <summary>Busca una empresa por Id.</summary>
    Task<Company?> GetByIdAsync(int companyId);

    /// <summary>Guarda los cambios de la empresa.</summary>
    Task UpdateAsync(Company company);

    // Administración de plataforma.

    /// <summary>Lista todas las empresas.</summary>
    Task<List<Company>> GetAllAsync();

    /// <summary>Obtiene el contacto fundador de una empresa.</summary>
    Task<User?> GetOwnerAsync(int companyId);

    /// <summary>Actualiza exclusivamente el estado de una empresa.</summary>
    Task<bool> UpdateStatusAsync(int companyId, bool isActive);
}