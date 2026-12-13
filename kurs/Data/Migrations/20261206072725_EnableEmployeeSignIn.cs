using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnableEmployeeSignIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [Employees]
                SET [PasswordHash] = N'06FE10B3FBB3A3207767AC86C723E304:AE6D327E5D69D999A2BAAC2AC382CC626DD8FECDDE2DC236EA17E6BF055ABBF9'
                WHERE [Id] = 1 AND [Login] = N'demo' AND [PasswordHash] = N'!';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [Employees]
                SET [PasswordHash] = N'!'
                WHERE [Id] = 1 AND [Login] = N'demo'
                  AND [PasswordHash] = N'06FE10B3FBB3A3207767AC86C723E304:AE6D327E5D69D999A2BAAC2AC382CC626DD8FECDDE2DC236EA17E6BF055ABBF9';
                """);
        }
    }
}
