using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMenuAdministrator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [Name] = N'Администратор')
                    INSERT INTO [Roles] ([Name]) VALUES (N'Администратор');

                DECLARE @roleId int = (SELECT [Id] FROM [Roles] WHERE [Name] = N'Администратор');
                IF NOT EXISTS (SELECT 1 FROM [Employees] WHERE [Login] = N'menu-admin')
                    INSERT INTO [Employees] ([FullName], [Login], [PasswordHash], [RoleId])
                    VALUES (N'Демо-администратор', N'menu-admin',
                        N'6C45B0B37F1ED446AAB56133F96F00CE:75BB236218D7CB8216F509D8BDC2F5E837A06B445894EB24191FF6B6070A3C5E',
                        @roleId);
                ELSE
                    UPDATE [Employees]
                    SET [PasswordHash] =
                        N'6C45B0B37F1ED446AAB56133F96F00CE:75BB236218D7CB8216F509D8BDC2F5E837A06B445894EB24191FF6B6070A3C5E'
                    WHERE [Login] = N'menu-admin' AND [FullName] = N'Демо-администратор'
                      AND [RoleId] = @roleId AND [PasswordHash] = N'!';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [Employees] SET [PasswordHash] = N'!'
                WHERE [Login] = N'menu-admin' AND [FullName] = N'Демо-администратор'
                  AND [PasswordHash] =
                    N'6C45B0B37F1ED446AAB56133F96F00CE:75BB236218D7CB8216F509D8BDC2F5E837A06B445894EB24191FF6B6070A3C5E';
                """);
        }
    }
}
