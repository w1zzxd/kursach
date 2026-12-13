using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDemoCredentials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [Employees]
                SET [Login] = N'off',
                    [PasswordHash] = N'0A0D2E6BA2F2BBBC93AEB84AF229CF17:F1057B629FE5356EBB22DE7590CE66CD58FE07A321AAD7C2CAD40BE216E58920'
                WHERE [Id] = 1 AND [Login] = N'demo' AND [FullName] = N'Демо-сотрудник';

                UPDATE [Employees]
                SET [Login] = N'Admin',
                    [PasswordHash] = N'87CE5C42AB8CF726E9DC01E05DBF87AE:2384599201A16478D880579848786CE4178D56F6A8F4D2006BB467E62F19CDE9'
                WHERE [Login] = N'menu-admin' AND [FullName] = N'Демо-администратор';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [Employees]
                SET [Login] = N'demo',
                    [PasswordHash] = N'06FE10B3FBB3A3207767AC86C723E304:AE6D327E5D69D999A2BAAC2AC382CC626DD8FECDDE2DC236EA17E6BF055ABBF9'
                WHERE [Id] = 1 AND [Login] = N'off' AND [FullName] = N'Демо-сотрудник'
                  AND [PasswordHash] = N'0A0D2E6BA2F2BBBC93AEB84AF229CF17:F1057B629FE5356EBB22DE7590CE66CD58FE07A321AAD7C2CAD40BE216E58920';

                UPDATE [Employees]
                SET [Login] = N'menu-admin',
                    [PasswordHash] = N'6C45B0B37F1ED446AAB56133F96F00CE:75BB236218D7CB8216F509D8BDC2F5E837A06B445894EB24191FF6B6070A3C5E'
                WHERE [Login] = N'Admin' AND [FullName] = N'Демо-администратор'
                  AND [PasswordHash] = N'87CE5C42AB8CF726E9DC01E05DBF87AE:2384599201A16478D880579848786CE4178D56F6A8F4D2006BB467E62F19CDE9';
                """);
        }
    }
}
