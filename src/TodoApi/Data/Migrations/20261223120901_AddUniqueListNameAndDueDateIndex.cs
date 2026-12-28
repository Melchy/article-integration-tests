using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoApi.Data.Migrations;

/// <inheritdoc />
public partial class _20261223120901_AddUniqueListNameAndDueDateIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Lists_Name",
            table: "Lists",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Items_DueDate",
            table: "Items",
            column: "DueDate");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Lists_Name",
            table: "Lists");

        migrationBuilder.DropIndex(
            name: "IX_Items_DueDate",
            table: "Items");
    }
}
