using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class KeepOrderItemName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DishName",
                table: "OrderItems",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
            migrationBuilder.Sql("""
                UPDATE item SET item.[DishName] = dish.[Name]
                FROM [OrderItems] item JOIN [Dishes] dish ON dish.[Id] = item.[DishId];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DishName",
                table: "OrderItems");
        }
    }
}
