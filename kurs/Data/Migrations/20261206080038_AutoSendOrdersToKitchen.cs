using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class AutoSendOrdersToKitchen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAtUtc",
                table: "Orders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [Employees] SET [FullName] = N'Официант'
                WHERE [Id] = 1 AND [Login] = N'off' AND [FullName] = N'Демо-сотрудник';

                UPDATE [Employees] SET [FullName] = N'Администратор'
                WHERE [Login] = N'Admin' AND [FullName] = N'Демо-администратор';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AcceptedAtUtc",
                table: "Orders");

            migrationBuilder.Sql("""
                UPDATE [Employees] SET [FullName] = N'Демо-сотрудник'
                WHERE [Id] = 1 AND [Login] = N'off' AND [FullName] = N'Официант';

                UPDATE [Employees] SET [FullName] = N'Демо-администратор'
                WHERE [Login] = N'Admin' AND [FullName] = N'Администратор';
                """);
        }
    }
}
