using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeMentorAI.Migrations
{
    /// <inheritdoc />
    public partial class AddSubmissionExecutionResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompilationOutput",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Error",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "ExecutionTime",
                table: "Submissions",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Input",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "MemoryUsed",
                table: "Submissions",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Output",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompilationOutput",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Error",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "ExecutionTime",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Input",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "MemoryUsed",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Output",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Submissions");
        }
    }
}
