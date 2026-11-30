using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.DTOs;
using KnovaHub.DomainLayer.Entities;
using KnovaHub.DomainLayer.Repository;
using KnovaHub.DomainLayer.Exceptions;
using Microsoft.IdentityModel.Tokens;
using KnovaHub.DomainLayer.Constants;

namespace KnovaHub.ApplicationLayer.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly JwtSettings _jwt;
    private readonly IGoogleTokenValidator _googleTokenValidator;

    public AuthService(
        IUserRepository users,
        JwtSettings jwt,
        IGoogleTokenValidator googleTokenValidator)
    {
        _users = users;
        _jwt = jwt;
        _googleTokenValidator = googleTokenValidator;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto)
    {
        // La contraseña no se puede validar en la BD (solo se guarda el hash), por eso se valida aquí.
        if (dto.Password != dto.ConfirmPassword)
            throw new DataValidationException("Las contraseñas no coinciden.");

        if (!IsStrongPassword(dto.Password))
            throw new DataValidationException(
                "La contraseña debe tener mínimo 8 caracteres, al menos un número y un carácter especial.");

        var rnc = dto.Rnc.Trim();
        var email = dto.Email.Trim().ToLowerInvariant();

        if (!IsValidRnc(rnc))
            throw new DataValidationException(
                "rnc",
                "El RNC debe contener 9 u 11 dígitos.");

        if (!IsValidEmail(email))
            throw new DataValidationException(
                "email",
                "El correo electrónico debe tener un formato válido.");

        var sector = CompanySectors.All.FirstOrDefault(s =>
            string.Equals(s, dto.Sector?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (sector is null)
        {
            throw new DataValidationException(
                "sector",
                "Debe seleccionar un sector válido."
            );
        }

        var activity = dto.Activity?.Trim();

        if (string.IsNullOrWhiteSpace(activity))
        {
            throw new DataValidationException(
                "activity",
                "La actividad de la empresa es obligatoria."
            );
        }

        if (activity.Length > 250)
        {
            throw new DataValidationException(
                "activity",
                "La actividad no puede superar los 250 caracteres."
            );
        }

        var company = new Company
        {
            Rnc = rnc,
            Name = dto.CompanyName.Trim(),
            Email = email,
            Phone = dto.Phone.Trim(),
            Address = dto.Address.Trim(),
            Sector = sector,
            Activity = activity
        };

        // El contacto principal queda como AdminEmpresa de la empresa.
        var admin = new User
        {
            FullName = dto.ContactName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            RoleId = SystemRoles.AdminEmpresaRoleId
        };

        var created = await _users.RegisterCompanyAsync(company, admin);
        return BuildResponse(created);
    }

    private static bool IsValidRnc(string rnc)
    {
        return Regex.IsMatch(rnc, @"^(\d{9}|\d{11})$");

    }

    private static bool IsValidEmail(string email)
    {
        return new EmailAddressAttribute().IsValid(email);
    }


    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var user = await _users.GetByEmailOrRncAsync(dto.Identifier);

        if (user is null || !user.IsActive)
            throw new InvalidCredentialsException();

        // El Administrador de Plataforma solo puede ingresar con Google.
        if (user.RoleId == SystemRoles.AdminPlataformaRoleId)
            throw new InvalidCredentialsException();

        // Primero se verifica la contraseña.
        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new InvalidCredentialsException();

        // Verificar que el usuario pertenece a una empresa válida.
        if (user.CompanyId is null || user.Company is null)
            throw new InvalidCredentialsException();

        // Impedir el acceso a empresas desactivadas.
        if (!user.Company.IsActive)
            throw new CompanyInactiveException();

        return BuildResponse(user);
    }

    public async Task<AuthResponseDto> LoginWithGoogleAsync(
    GoogleLoginRequestDto dto)
    {
        // Validar el token y obtener el correo verificado por Google.
        var email = await _googleTokenValidator
            .ValidateAsync(dto.IdToken);

        // Buscar una cuenta previamente registrada.
        var user = await _users.GetByEmailOrRncAsync(email);

        // Solo se permite el acceso al Administrador de Plataforma.
        if (user is null
            || !user.IsActive
            || user.RoleId != SystemRoles.AdminPlataformaRoleId
            || user.CompanyId is not null
            || user.DepartmentId is not null
            || !string.Equals(
                user.Email,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidCredentialsException();
        }

        // Generar el JWT propio de Knova Hub.
        return BuildResponse(user);
    }

    private static bool IsStrongPassword(string password)
    {
        return password.Length >= 8
            && password.Any(char.IsDigit)
            && password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _users.GetByIdAsync(userId)
            ?? throw new InvalidCredentialsException();

        // El Administrador de Plataforma se autentica mediante Google.
        if (user.RoleId == SystemRoles.AdminPlataformaRoleId)
            throw new InvalidCredentialsException();

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new InvalidCredentialsException();

        if (dto.NewPassword != dto.ConfirmPassword)
            throw new DataValidationException("Las contraseñas no coinciden.");

        if (!PasswordPolicy.IsStrong(dto.NewPassword))
            throw new DataValidationException(
                "La contraseña debe tener mínimo 8 caracteres, al menos un número y un carácter especial.");

        await _users.UpdatePasswordAsync(userId, BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
    }

    private AuthResponseDto BuildResponse(User user)
    {        var expiresAt = DateTime.UtcNow.AddMinutes(_jwt.ExpiresMinutes);
        var role = user.Role?.Name ?? SystemRoles.UsuarioRoleName;
        var companyName = user.Company?.Name ?? string.Empty;
        var rnc = user.Company?.Rnc ?? string.Empty;
        var companyEmail = user.Company?.Email ?? string.Empty;
        var sector = user.Company?.Sector ?? string.Empty;
        var activity = user.Company?.Activity ?? string.Empty;
        var phone = user.Company?.Phone ?? string.Empty;
        var address = user.Company?.Address ?? string.Empty;
        var departments = GetDepartmentNames(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, role)
        };

        // El AdminPlataforma sin empresa no lleva el claim companyId.
        if (user.CompanyId is int companyId)
            claims.Add(new Claim(KnovaClaims.CompanyId, companyId.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = role,
            CompanyId = user.CompanyId,
            CompanyName = companyName,
            Rnc = rnc,
            CompanyEmail = companyEmail,
            Sector = sector,
            Activity = activity,
            Phone = phone,
            Address = address,
            Departments = departments,
            MustChangePassword = user.MustChangePassword
        };
    }

    /// <summary>
    /// Nombres de los departamentos del usuario: el suyo (rol Usuario) y los que supervisa (rol Supervisor).
    /// Se devuelven todos los asignados, también los desactivados, sin repetir y en orden alfabético.
    /// Un usuario sin departamento recibe una lista vacía.
    /// </summary>
    private static List<string> GetDepartmentNames(User user)
    {
        return user.SupervisedDepartments
            .Select(sd => sd.Department)
            .Append(user.Department)
            .Where(d => d is not null && !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => d!.Name.Trim())
            .Distinct(StringComparer.InvariantCultureIgnoreCase)
            .OrderBy(name => name, StringComparer.InvariantCultureIgnoreCase)
            .ToList();
    }
}