using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeMentorAI.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EmailChangeTokenExpiresAt",
                table: "Students",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailChangeTokenHash",
                table: "Students",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PendingEmail",
                table: "Students",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailChangeTokenExpiresAt",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "EmailChangeTokenHash",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "PendingEmail",
                table: "Students");
        }
    }
}
