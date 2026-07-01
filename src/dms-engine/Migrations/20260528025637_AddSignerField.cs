using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DmsEngine.Migrations
{
    /// <inheritdoc />
    public partial class AddSignerField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "signer",
                table: "documents",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "signer",
                table: "documents");
        }
    }
}
