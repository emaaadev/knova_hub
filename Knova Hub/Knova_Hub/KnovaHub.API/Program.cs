using KnovaHub.API.Authorization;
using KnovaHub.API.Filters;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.ApplicationLayer.Services;
using KnovaHub.DomainLayer.Repository;
using KnovaHub.InfrastructureLayer.Data;
using KnovaHub.InfrastructureLayer.Repositories;
using KnovaHub.InfrastructureLayer.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Text;
using KnovaHub.API.Services;
using System.Security.Claims;
using KnovaHub.DomainLayer.Entities;

var builder = WebApplication.CreateBuilder(args);

// Base de datos (SQL Server + Entity Framework)
builder.Services.AddDbContext<KnovaHubDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' en appsettings.json");
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException(
        "Falta la clave JWT (Jwt:Key) o es muy corta (mínimo 32 caracteres). Configúrala con User Secrets, ver README.");
builder.Services.AddSingleton(jwt);

// Inyección de dependencias

// Servicio de correo electrónico (Gmail SMTP).
// Las credenciales se configuran mediante User Secrets
// o variables de entorno.
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection(EmailSettings.SectionName));

builder.Services.AddScoped<IEmailService, EmailService>();

// Repositorios existentes
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IRegistrationRequestRepository, RegistrationRequestRepository>();

// Repositorio de recuperación de contraseña.
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

// Configuración de recuperación de contraseña.
var passwordRecoverySettings = builder.Configuration
    .GetSection(PasswordRecoverySettings.SectionName)
    .Get<PasswordRecoverySettings>()
    ?? throw new InvalidOperationException(
        "Falta la configuración de recuperación de contraseña.");

builder.Services.AddSingleton(passwordRecoverySettings);

builder.Services.AddSingleton<
    IPasswordRecoveryLimiter,
    PasswordRecoveryLimiter>();

builder.Services.AddScoped<
    IPasswordRecoveryService,
    PasswordRecoveryService>();

// Servicios existentes
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRegistrationRequestService, RegistrationRequestService>();
// Validación de tokens de Google.
builder.Services.AddScoped<
    IGoogleTokenValidator,
    GoogleTokenValidator>();


// Repositorios de documentos, categorías y etiquetas
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<IQueryLogRepository, QueryLogRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
// Servicio de administración de plataforma.
builder.Services.AddScoped<
    IPlatformCompanyService,
    PlatformCompanyService>();

// Servicios de documentos, categorías y etiquetas
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IQueryService, QueryService>();

// Almacenamiento privado de archivos del módulo de conocimiento.
// Se utiliza una carpeta fuera de wwwroot para impedir el acceso público.
builder.Services.AddSingleton<IFileStorage>(_ =>
{
    var storagePath = builder.Configuration["FileStorage:Path"];

    if (string.IsNullOrWhiteSpace(storagePath))
    {
        storagePath = Path.Combine(
            builder.Environment.ContentRootPath,
            "PrivateStorage",
            "Documents");
    }

    return new LocalFileStorage(storagePath);
});

// Conversión de los adjuntos (PDF, DOCX, TXT, MD) a Markdown para la IA.
builder.Services.AddSingleton<IDocumentTextExtractor, DocumentTextExtractor>();

// IA (Claude). La clave va en User Secrets o en la variable de entorno Anthropic__ApiKey.
var aiSettings = builder.Configuration.GetSection("Anthropic").Get<AiSettings>() ?? new AiSettings();
builder.Services.AddSingleton(aiSettings);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IAiUsageLimiter, InMemoryAiUsageLimiter>();
builder.Services.AddHttpClient<IAiService, ClaudeAiService>(client =>
{
    client.BaseAddress = new Uri(aiSettings.BaseUrl);
    client.Timeout = Timeout.InfiniteTimeSpan; // el tiempo máximo lo controla ClaudeAiService
});
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };

        // Validar el estado actual del usuario y su empresa.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                var userIdClaim = principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(userIdClaim, out var userId))
                {
                    context.Fail("Usuario no válido.");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<KnovaHubDbContext>();

                var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new
                    {
                        u.IsActive,
                        u.RoleId,
                        u.CompanyId,
                        u.DepartmentId,
                        RoleName = u.Role!.Name,
                        CompanyIsActive = u.Company != null
                            && u.Company.IsActive
                    })
                    .FirstOrDefaultAsync(
                        context.HttpContext.RequestAborted);

                // El usuario debe existir y estar activo.
                if (user is null || !user.IsActive)
                {
                    context.Fail("El usuario no está activo.");
                    return;
                }

                // Verificar que el rol del token siga vigente.
                var tokenRole = principal?
                    .FindFirst(ClaimTypes.Role)?.Value;

                if (tokenRole != user.RoleName)
                {
                    context.Fail("Los permisos del usuario han cambiado.");
                    return;
                }

                var tokenCompanyId = principal?
                    .FindFirst("companyId")?.Value;

                // El Administrador de Plataforma no pertenece
                // a ninguna empresa ni departamento.
                if (user.RoleId == SystemRoles.AdminPlataformaRoleId)
                {
                    if (user.CompanyId is not null ||
                        user.DepartmentId is not null ||
                        tokenCompanyId is not null)
                    {
                        context.Fail("Administrador de Plataforma no válido.");
                    }

                    return;
                }

                // Verificar que la empresa del token siga siendo
                // la misma que tiene asignada el usuario.
                if (!int.TryParse(tokenCompanyId, out var companyId) ||
                    user.CompanyId != companyId)
                {
                    context.Fail("La empresa del usuario no es válida.");
                    return;
                }

                // Bloquear el acceso si la empresa está desactivada.
                if (!user.CompanyIsActive)
                {
                    context.Fail("La empresa está desactivada.");
                    return;
                }
            }
        };
    });
// Políticas por rol y por departamento (ver docs/matriz-de-permisos.md)
builder.Services.AddKnovaAuthorization();

// CORS para el frontend (Live Server)
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins("http://127.0.0.1:5500", "http://localhost:5500")
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddControllers(options => options.Filters.Add<KnovaExceptionFilter>());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega aquí el token que devuelve /api/auth/login"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// Limitación de solicitudes de recuperación de contraseña.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // Solicitudes de recuperación por dirección IP.
    options.AddPolicy("ForgotPassword", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Intentos de restablecimiento por dirección IP.
    options.AddPolicy("ResetPassword", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Intentos de autenticación con Google por dirección IP.
    options.AddPolicy("GoogleLogin", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                message = "Demasiadas solicitudes. Inténtalo más tarde."
            },
            cancellationToken);
    };
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Crea/actualiza la base de datos automáticamente en desarrollo.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<KnovaHubDbContext>().Database.Migrate();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();

// Expone Program para que las pruebas de integración (WebApplicationFactory) puedan levantar la API.
public partial class Program { }
