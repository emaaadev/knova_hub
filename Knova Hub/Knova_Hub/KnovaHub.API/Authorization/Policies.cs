using KnovaHub.ApplicationLayer.Services;
using KnovaHub.DomainLayer.Entities;
using Microsoft.AspNetCore.Authorization;

namespace KnovaHub.API.Authorization;

/// <summary>
/// Políticas de autorización de la API. La matriz completa está en docs/matriz-de-permisos.md.
/// Si el usuario está autenticado pero no cumple la política, la API responde 403.
/// </summary>
public static class Policies
{
    /// <summary>Acceso exclusivo al Administrador de Plataforma.</summary>
    public const string AdminPlataforma = nameof(AdminPlataforma);

    /// <summary>Solo AdminEmpresa de una empresa.</summary>
    public const string AdminEmpresa = nameof(AdminEmpresa);

    /// <summary>AdminEmpresa o Supervisor de una empresa.</summary>
    public const string GestionDepartamentos = nameof(GestionDepartamentos);

    /// <summary>AdminEmpresa o Supervisor: gestión del módulo de usuarios (listar/ver).</summary>
    public const string GestionUsuarios = nameof(GestionUsuarios);

    /// <summary>Solo Supervisor de una empresa.</summary>
    public const string Supervisor = nameof(Supervisor);

    /// <summary>
    /// Por recurso (<see cref="DepartmentResource"/>): AdminEmpresa sobre cualquier departamento de su empresa,
    /// Supervisor solo sobre los departamentos que tiene asignados.
    /// </summary>
    public const string AccesoDepartamento = nameof(AccesoDepartamento);

    /// <summary>Acceso exclusivo a usuarios empresariales.</summary>
    public const string AccesoEmpresarial = nameof(AccesoEmpresarial);

    public static IServiceCollection AddKnovaAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, DepartmentAccessHandler>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AdminPlataforma, p => p
                .RequireAuthenticatedUser()
                .RequireRole(SystemRoles.AdminPlataformaRoleName));

            options.AddPolicy(AccesoEmpresarial, p => p
                .RequireAuthenticatedUser()
                .RequireRole(
                    SystemRoles.AdminEmpresaRoleName,
                    SystemRoles.SupervisorRoleName,
                    SystemRoles.UsuarioRoleName)
                .RequireClaim(KnovaClaims.CompanyId));

            options.AddPolicy(AdminEmpresa, p => p
                .RequireAuthenticatedUser()
                .RequireRole(SystemRoles.AdminEmpresaRoleName)
                .RequireClaim(KnovaClaims.CompanyId));

            options.AddPolicy(GestionDepartamentos, p => p
                .RequireAuthenticatedUser()
                .RequireRole(SystemRoles.AdminEmpresaRoleName, SystemRoles.SupervisorRoleName)
                .RequireClaim(KnovaClaims.CompanyId));

            options.AddPolicy(GestionUsuarios, p => p
                .RequireAuthenticatedUser()
                .RequireRole(SystemRoles.AdminEmpresaRoleName, SystemRoles.SupervisorRoleName)
                .RequireClaim(KnovaClaims.CompanyId));

            options.AddPolicy(Supervisor, p => p
                .RequireAuthenticatedUser()
                .RequireRole(SystemRoles.SupervisorRoleName)
                .RequireClaim(KnovaClaims.CompanyId));

            options.AddPolicy(AccesoDepartamento, p => p
                .RequireAuthenticatedUser()
                .AddRequirements(new DepartmentAccessRequirement()));
        });

        return services;
    }
}
