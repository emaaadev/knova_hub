using KnovaHub.DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace KnovaHub.InfrastructureLayer.Data;

public class KnovaHubDbContext : DbContext
{
    public KnovaHubDbContext(DbContextOptions<KnovaHubDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<SupervisorDepartment> SupervisorDepartments => Set<SupervisorDepartment>();
    public DbSet<UserRegistrationRequest> UserRegistrationRequests => Set<UserRegistrationRequest>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<DocumentTag> DocumentTags => Set<DocumentTag>();
    public DbSet<DocumentText> DocumentTexts => Set<DocumentText>();
    public DbSet<DocumentRead> DocumentReads => Set<DocumentRead>();
    public DbSet<QueryLog> QueryLogs => Set<QueryLog>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.Name).IsRequired().HasMaxLength(30);
            e.HasIndex(r => r.Name).IsUnique().HasDatabaseName("IX_Roles_Name");

            // Los cuatro roles del sistema. Solo existen por seed.
            e.HasData(
                new Role { Id = SystemRoles.AdminEmpresaRoleId, Name = SystemRoles.AdminEmpresaRoleName },
                new Role { Id = SystemRoles.SupervisorRoleId, Name = SystemRoles.SupervisorRoleName },
                new Role { Id = SystemRoles.UsuarioRoleId, Name = SystemRoles.UsuarioRoleName },
                new Role { Id = SystemRoles.AdminPlataformaRoleId, Name = SystemRoles.AdminPlataformaRoleName });
        });

        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("Departments", t =>
                t.HasCheckConstraint("CK_Departments_Name", "LEN(LTRIM(RTRIM([Name]))) > 0"));

            e.HasKey(d => d.Id);
            e.HasAlternateKey(d => new { d.Id, d.CompanyId }).HasName("AK_Departments_Id_CompanyId");
            e.Property(d => d.Name).IsRequired().HasMaxLength(100);
            e.Property(d => d.IsActive).IsRequired();
            e.Property(d => d.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // El nombre no se repite dentro de la misma empresa.
            e.HasIndex(d => new { d.CompanyId, d.Name }).IsUnique().HasDatabaseName("IX_Departments_CompanyId_Name");

            e.HasOne(d => d.Company)
                .WithMany(c => c.Departments)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupervisorDepartment>(e =>
        {
            e.ToTable("SupervisorDepartments");
            e.HasKey(sd => new { sd.SupervisorId, sd.DepartmentId });

            e.HasOne(sd => sd.Supervisor)
                .WithMany(u => u.SupervisedDepartments)
                .HasForeignKey(sd => sd.SupervisorId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(sd => sd.Department)
                .WithMany(d => d.Supervisors)
                .HasForeignKey(sd => sd.DepartmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Company>(e =>
        {
            // Validaciones a nivel de base de datos.
            e.ToTable("Companies", t =>
            {
                t.HasCheckConstraint("CK_Companies_Rnc",
                    "LEN([Rnc]) IN (9, 11) AND [Rnc] NOT LIKE '%[^0-9]%'");
                t.HasCheckConstraint("CK_Companies_Name", "LEN(LTRIM(RTRIM([Name]))) > 0");
                t.HasCheckConstraint("CK_Companies_Email", "[Email] LIKE '%_@_%._%'");
                t.HasCheckConstraint("CK_Companies_Phone",
                    "LEN(LTRIM(RTRIM([Phone]))) >= 7 AND [Phone] NOT LIKE '%[^0-9+() -]%'");
                t.HasCheckConstraint("CK_Companies_Address", "LEN(LTRIM(RTRIM([Address]))) > 0");
                t.HasCheckConstraint(
                  "CK_Companies_Sector",
                  "[Sector] IN (N'Agricultura y ganadería', N'Comercio', N'Construcción e inmobiliaria', N'Educación', N'Energía y servicios públicos', N'Finanzas y seguros', N'Industria y manufactura', N'Salud', N'Tecnología y telecomunicaciones', N'Transporte y logística', N'Turismo, hotelería y gastronomía', N'Servicios profesionales', N'Medios y entretenimiento', N'Otros')");

                t.HasCheckConstraint(
                    "CK_Companies_Activity",
                    "LEN(LTRIM(RTRIM([Activity]))) > 0");
            });

            e.HasKey(c => c.Id);
            e.Property(c => c.Rnc).IsRequired().HasMaxLength(11);
            e.Property(c => c.Name).IsRequired().HasMaxLength(150);
            e.Property(c => c.Email).IsRequired().HasMaxLength(150);
            e.Property(c => c.Phone).IsRequired().HasMaxLength(20);
            e.Property(c => c.Address).IsRequired().HasMaxLength(250);
            e.Property(c => c.Sector).IsRequired().HasMaxLength(100);
            e.Property(c => c.Activity).IsRequired().HasMaxLength(250);
            e.Property(c => c.IsActive).IsRequired();
            e.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            e.HasIndex(c => c.Rnc).IsUnique().HasDatabaseName("IX_Companies_Rnc");
            e.HasIndex(c => c.Email).IsUnique().HasDatabaseName("IX_Companies_Email");
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users", t =>
            {
                t.HasCheckConstraint("CK_Users_FullName", "LEN(LTRIM(RTRIM([FullName]))) > 0");
                t.HasCheckConstraint("CK_Users_Email", "[Email] LIKE '%_@_%._%'");
                // Solo el AdminPlataforma puede existir sin empresa.
                t.HasCheckConstraint("CK_Users_CompanyId_Role",
                    $"[CompanyId] IS NOT NULL OR [RoleId] = {SystemRoles.AdminPlataformaRoleId}");
            });

            e.HasKey(u => u.Id);
            e.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            e.Property(u => u.Email).IsRequired().HasMaxLength(150);
            e.Property(u => u.PasswordHash).IsRequired().HasMaxLength(100);
            e.Property(u => u.MustChangePassword).IsRequired();
            e.Property(u => u.IsActive).IsRequired();
            e.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            e.HasIndex(u => u.Email).IsUnique().HasDatabaseName("IX_Users_Email");

            e.HasOne(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(u => u.Department)
                .WithMany(d => d.Members)
                .HasForeignKey(u => u.DepartmentId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PasswordResetToken>(e =>
        {
            e.ToTable("PasswordResetTokens", t =>
            {
                t.HasCheckConstraint(
                    "CK_PasswordResetTokens_Expiration",
                    "[ExpiresAt] > [CreatedAt]");
            });

            e.HasKey(t => t.Id);

            e.Property(t => t.TokenHash)
                .IsRequired()
                .HasMaxLength(64)
                .IsUnicode(false);

            e.Property(t => t.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            e.Property(t => t.ExpiresAt)
                .IsRequired();

            e.Property(t => t.UsedAt)
                .IsConcurrencyToken();

            e.Property(t => t.RevokedAt)
                .IsConcurrencyToken();

            // El hash de cada token debe ser único.
            e.HasIndex(t => t.TokenHash)
                .IsUnique()
                .HasDatabaseName("IX_PasswordResetTokens_TokenHash");

            // Facilita la búsqueda de tokens asociados a un usuario.
            e.HasIndex(t => new { t.UserId, t.ExpiresAt })
                .HasDatabaseName("IX_PasswordResetTokens_UserId_ExpiresAt");

            // Relación con el usuario propietario del token.
            e.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Categories", t =>
            {
                t.HasCheckConstraint("CK_Categories_Name", "LEN(LTRIM(RTRIM([Name]))) > 0");
            });

            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(100);
            e.Property(c => c.Description).HasMaxLength(500);
            e.Property(c => c.IsActive).IsRequired();
            e.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(c => new { c.CompanyId, c.Name }).IsUnique()
                .HasDatabaseName("IX_Categories_CompanyId_Name");

            e.HasOne(c => c.Company)
                .WithMany(c => c.Categories)
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.ToTable("Tags", t =>
            {
                t.HasCheckConstraint("CK_Tags_Name", "LEN(LTRIM(RTRIM([Name]))) > 0");
            });

            e.HasKey(t => t.Id);
            e.HasAlternateKey(t => new { t.Id, t.CompanyId }).HasName("AK_Tags_Id_CompanyId");
            e.Property(t => t.Name).IsRequired().HasMaxLength(50);
            e.Property(t => t.IsActive).IsRequired();
            e.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(t => new { t.CompanyId, t.Name }).IsUnique()
                .HasDatabaseName("IX_Tags_CompanyId_Name");

            e.HasOne(t => t.Company)
                .WithMany(c => c.Tags)
                .HasForeignKey(t => t.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Document>(e =>
        {
            e.ToTable("Documents", t =>
            {
                t.HasCheckConstraint("CK_Documents_Title", "LEN(LTRIM(RTRIM([Title]))) > 0");
                t.HasCheckConstraint("CK_Documents_Type", "[Type] IN (1, 2, 3)");
                t.HasCheckConstraint("CK_Documents_Visibility", "[Visibility] IN (1, 2)");
                t.HasCheckConstraint("CK_Documents_VisibilityDepartment",
                    "([Visibility] = 1 AND [DepartmentId] IS NULL) OR ([Visibility] = 2 AND [DepartmentId] IS NOT NULL)");
                t.HasCheckConstraint("CK_Documents_FileMetadata",
                    "(([StorageKey] IS NULL AND [OriginalFileName] IS NULL AND [ContentType] IS NULL AND [FileExtension] IS NULL AND [FileSizeBytes] IS NULL) OR ([StorageKey] IS NOT NULL AND [OriginalFileName] IS NOT NULL AND [ContentType] IS NOT NULL AND [FileExtension] IS NOT NULL AND [FileSizeBytes] > 0))");
                // Todo archivo tiene un estado de texto; sin archivo no hay estado.
                // El IS NOT NULL es necesario: con NULL, "IN (1, 2, 3)" da UNKNOWN y SQL Server aceptaría la fila.
                t.HasCheckConstraint("CK_Documents_TextStatus",
                    "([StorageKey] IS NULL AND [TextStatus] IS NULL) OR ([StorageKey] IS NOT NULL AND [TextStatus] IS NOT NULL AND [TextStatus] IN (1, 2, 3))");
            });

            e.HasKey(d => d.Id);
            e.HasAlternateKey(d => new { d.Id, d.CompanyId }).HasName("AK_Documents_Id_CompanyId");
            e.Property(d => d.Title).IsRequired().HasMaxLength(200);
            e.Property(d => d.Description).HasMaxLength(1000);
            e.Property(d => d.Type).HasConversion<int>().IsRequired();
            e.Property(d => d.Visibility).HasConversion<int>().IsRequired();
            e.Property(d => d.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.Property(d => d.OriginalFileName).HasMaxLength(255);
            // Detecta reemplazos simultáneos de adjuntos sin agregar una columna.
            e.Property(d => d.StorageKey).HasMaxLength(100).IsConcurrencyToken();
            e.Property(d => d.ContentType).HasMaxLength(150);
            e.Property(d => d.FileExtension).HasMaxLength(10);
            e.Property(d => d.TextStatus).HasConversion<int?>();
            e.Property(d => d.TextStatusReason).HasMaxLength(300);

            e.HasIndex(d => new { d.CompanyId, d.CreatedAt })
                .HasDatabaseName("IX_Documents_CompanyId_CreatedAt");
            e.HasIndex(d => new { d.CompanyId, d.Type })
                .HasDatabaseName("IX_Documents_CompanyId_Type");
            e.HasIndex(d => new { d.CompanyId, d.CategoryId })
                .HasDatabaseName("IX_Documents_CompanyId_CategoryId");
            e.HasIndex(d => new { d.CompanyId, d.DepartmentId, d.Visibility })
                .HasDatabaseName("IX_Documents_CompanyId_DepartmentId_Visibility");

            // Empresa propietaria del documento.
            e.HasOne(d => d.Company)
                .WithMany(c => c.Documents)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // El autor debe pertenecer a la misma empresa.
            e.HasOne(d => d.Author)
                .WithMany(u => u.AuthoredDocuments)
                .HasForeignKey(d => d.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            // La categoría debe pertenecer a la misma empresa.
            e.HasOne(d => d.Category)
                .WithMany(c => c.Documents)
                .HasForeignKey(d => new { d.CategoryId, d.CompanyId })
                .HasPrincipalKey(c => new { c.Id, c.CompanyId })
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // El departamento debe pertenecer a la misma empresa.
            e.HasOne(d => d.Department)
                .WithMany(dep => dep.Documents)
                .HasForeignKey(d => new { d.DepartmentId, d.CompanyId })
                .HasPrincipalKey(dep => new { dep.Id, dep.CompanyId })
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DocumentTag>(e =>
        {
            e.ToTable("DocumentTags");

            e.HasKey(dt => new { dt.DocumentId, dt.TagId });

            e.HasIndex(dt => dt.TagId)
                .HasDatabaseName("IX_DocumentTags_TagId");

            // El documento asociado debe pertenecer a la empresa indicada.
            e.HasOne(dt => dt.Document)
                .WithMany(d => d.DocumentTags)
                .HasForeignKey(dt => new { dt.DocumentId, dt.CompanyId })
                .HasPrincipalKey(d => new { d.Id, d.CompanyId })
                .OnDelete(DeleteBehavior.Cascade);

            // La etiqueta asociada debe pertenecer a esa misma empresa.
            e.HasOne(dt => dt.Tag)
                .WithMany(t => t.DocumentTags)
                .HasForeignKey(dt => new { dt.TagId, dt.CompanyId })
                .HasPrincipalKey(t => new { t.Id, t.CompanyId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QueryLog>()
            .HasIndex(log => new { log.CompanyId, log.UserId, log.AskedAt });

        modelBuilder.Entity<DocumentRead>(e =>
        {
            e.ToTable("DocumentReads");
            e.HasKey(read => read.Id);
            e.HasIndex(read => new { read.CompanyId, read.UserId, read.ReadAt });
            e.HasOne<Document>().WithMany()
                .HasForeignKey(read => new { read.DocumentId, read.CompanyId })
                .HasPrincipalKey(document => new { document.Id, document.CompanyId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentText>(e =>
        {
            e.ToTable("DocumentTexts", t =>
            {
                t.HasCheckConstraint("CK_DocumentTexts_Markdown", "LEN([Markdown]) > 0");
                t.HasCheckConstraint("CK_DocumentTexts_CharacterCount", "[CharacterCount] > 0");
            });

            e.HasKey(dt => dt.DocumentId);
            e.Property(dt => dt.DocumentId).ValueGeneratedNever();
            e.Property(dt => dt.Markdown).IsRequired();
            e.Property(dt => dt.ProcessedAt).HasDefaultValueSql("GETUTCDATE()");

            // El texto pertenece a un documento de la misma empresa y se borra con él.
            e.HasOne(dt => dt.Document)
                .WithOne(d => d.Text)
                .HasForeignKey<DocumentText>(dt => new { dt.DocumentId, dt.CompanyId })
                .HasPrincipalKey<Document>(d => new { d.Id, d.CompanyId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserRegistrationRequest>(e =>
        {
            e.ToTable("UserRegistrationRequests");
            e.HasKey(r => r.Id);
            e.Property(r => r.FullName).IsRequired().HasMaxLength(100);
            e.Property(r => r.Email).IsRequired().HasMaxLength(150);
            e.Property(r => r.Status).HasConversion<int>().IsRequired();
            e.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            e.HasIndex(r => r.Email).HasDatabaseName("IX_UserRegistrationRequests_Email");
            e.HasIndex(r => new { r.CompanyId, r.Status }).HasDatabaseName("IX_UserRegistrationRequests_CompanyId_Status");
                
            e.HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Department)
                .WithMany()
                .HasForeignKey(r => r.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.RequestedBy)
                .WithMany()
                .HasForeignKey(r => r.RequestedById)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.ReviewedBy)
                .WithMany()
                .HasForeignKey(r => r.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}