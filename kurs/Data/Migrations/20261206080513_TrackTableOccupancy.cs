using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class TrackTableOccupancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [CafeTables] SET [Status] = N'Занят'
                WHERE [Status] = N'Доступен'
                  AND EXISTS (
                      SELECT 1 FROM [Orders]
                      WHERE [Orders].[CafeTableId] = [CafeTables].[Id]
                        AND [Orders].[Status] IN (N'New', N'Preparing', N'Served')
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [CafeTables] SET [Status] = N'Доступен' WHERE [Status] = N'Занят';
                """);
        }
    }
}
