using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Intercon.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class HardenResetCodes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Codes are now stored hashed, so any plaintext code still in the table can never match.
        migrationBuilder.Sql("DELETE FROM \"ResetPasswordCodes\";");

        migrationBuilder.AddColumn<int>(
            name: "FailedAttempts",
            table: "ResetPasswordCodes",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FailedAttempts",
            table: "ResetPasswordCodes");
    }
}
