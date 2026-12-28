using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoApi.Data.Migrations;

/// <inheritdoc />
public partial class _20261223120856_AddPriorityAndDueDate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "DueDate",
            table: "Items",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Priority",
            table: "Items",
            type: "integer",
            nullable: false,
            defaultValue: 1);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DueDate",
            table: "Items");

        migrationBuilder.DropColumn(
            name: "Priority",
            table: "Items");
    }
}
