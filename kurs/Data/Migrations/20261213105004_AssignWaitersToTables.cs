using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class AssignWaitersToTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WaiterId",
                table: "CafeTables",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "CafeTables",
                keyColumn: "Id",
                keyValue: 1,
                column: "WaiterId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CafeTables",
                keyColumn: "Id",
                keyValue: 2,
                column: "WaiterId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CafeTables",
                keyColumn: "Id",
                keyValue: 3,
                column: "WaiterId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CafeTables",
                keyColumn: "Id",
                keyValue: 4,
                column: "WaiterId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_CafeTables_WaiterId",
                table: "CafeTables",
                column: "WaiterId");

            migrationBuilder.AddForeignKey(
                name: "FK_CafeTables_Employees_WaiterId",
                table: "CafeTables",
                column: "WaiterId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                DECLARE @roleId int = (SELECT [Id] FROM [Roles] WHERE [Name] = N'Официант');
                IF NOT EXISTS (SELECT 1 FROM [Employees] WHERE [Login] = N'off2')
                    INSERT INTO [Employees] ([FullName], [Login], [PasswordHash], [RoleId])
                    VALUES (N'Официант №2', N'off2', N'DEDEAA5F0D39C858D7F6E89D0F12EFAA:35D2FDFA28003E8F802623C61826BEB5CE1D2A4617C77BA13DB0CAA68E661DB3', @roleId);
                IF NOT EXISTS (SELECT 1 FROM [Employees] WHERE [Login] = N'off3')
                    INSERT INTO [Employees] ([FullName], [Login], [PasswordHash], [RoleId])
                    VALUES (N'Официант №3', N'off3', N'BC00ED0BD319EF37CFC0FC254B8C8A55:60E160FA0A34FC9F77D68A4A51FB405EB946BB569877B89A6C71BAFB8ACCDDE9', @roleId);
                DECLARE @first int = (SELECT [Id] FROM [Employees] WHERE [Login] = N'off' AND [RoleId] = @roleId);
                DECLARE @second int = (SELECT [Id] FROM [Employees] WHERE [Login] = N'off2' AND [RoleId] = @roleId);
                DECLARE @third int = (SELECT [Id] FROM [Employees] WHERE [Login] = N'off3' AND [RoleId] = @roleId);

                UPDATE t
                SET [WaiterId] = CASE
                    WHEN t.[Status] = N'Доступен'
                      AND NOT EXISTS (SELECT 1 FROM [Orders] o
                                      WHERE o.[CafeTableId] = t.[Id] AND o.[Status] IN ('New','Preparing','Served'))
                      AND t.[Number] = 3 THEN COALESCE(@second, @first)
                    WHEN t.[Status] = N'Доступен'
                      AND NOT EXISTS (SELECT 1 FROM [Orders] o
                                      WHERE o.[CafeTableId] = t.[Id] AND o.[Status] IN ('New','Preparing','Served'))
                      AND t.[Number] = 4 THEN COALESCE(@third, @first)
                    ELSE @first END
                FROM [CafeTables] t;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CafeTables_Employees_WaiterId",
                table: "CafeTables");

            migrationBuilder.DropIndex(
                name: "IX_CafeTables_WaiterId",
                table: "CafeTables");

            migrationBuilder.DropColumn(
                name: "WaiterId",
                table: "CafeTables");
        }
    }
}
