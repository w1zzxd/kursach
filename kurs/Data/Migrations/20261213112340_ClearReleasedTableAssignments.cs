using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class ClearReleasedTableAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE t SET [WaiterId] = NULL
                FROM [CafeTables] t
                WHERE t.[Status] = N'Доступен' AND t.[WaiterId] IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM [Orders] o WHERE o.[CafeTableId] = t.[Id]
                                  AND o.[Status] IN ('New', 'Preparing', 'Served'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Assignments cleared from free tables cannot be reconstructed.
        }
    }
}
