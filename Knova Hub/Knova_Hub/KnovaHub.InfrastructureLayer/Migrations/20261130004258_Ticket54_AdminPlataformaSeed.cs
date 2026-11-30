using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnovaHub.InfrastructureLayer.Migrations
{
    public partial class Ticket54_AdminPlataformaSeed : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF NOT EXISTS (
                    SELECT 1
                    FROM [Users]
                    WHERE [Email] = 'knovahub2@gmail.com'
                )
                BEGIN
                    INSERT INTO [Users]
                    (
                        [FullName],
                        [Email],
                        [PasswordHash],
                        [MustChangePassword],
                        [IsActive],
                        [CreatedAt],
                        [CompanyId],
                        [RoleId],
                        [DepartmentId]
                    )
                    VALUES
                    (
                        'Administrador de Plataforma',
                        'knovahub2@gmail.com',
                        'GOOGLE_AUTH_ONLY',
                        0,
                        1,
                        GETUTCDATE(),
                        NULL,
                        4,
                        NULL
                    );
                END
                ELSE IF NOT EXISTS (
                    SELECT 1
                    FROM [Users]
                    WHERE [Email] = 'knovahub2@gmail.com'
                    AND [RoleId] = 4
                    AND [CompanyId] IS NULL
                    AND [DepartmentId] IS NULL
                )
                BEGIN
                    THROW 50001, 'El correo del Superadmin ya pertenece a otro usuario.', 1;
                END;
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No se elimina automáticamente la cuenta para evitar
            // borrar un usuario administrativo preexistente.
        }
    }
}