using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DmsEngine.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "documents",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    filename = table.Column<string>(type: "TEXT", nullable: false),
                    file_path = table.Column<string>(type: "TEXT", nullable: false),
                    mime_type = table.Column<string>(type: "TEXT", nullable: false),
                    doc_type = table.Column<string>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "pending"),
                    extracted_text = table.Column<string>(type: "TEXT", nullable: true),
                    confidence = table.Column<double>(type: "REAL", nullable: true),
                    entities = table.Column<string>(type: "TEXT", nullable: true),
                    metadata = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documents", x => x.id);
                });

            // FTS5 virtual table for full-text search
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE IF NOT EXISTS documents_fts USING fts5(
                    id UNINDEXED,
                    extracted_text,
                    content='documents',
                    content_rowid='rowid'
                );
                """);

            // FTS5 sync triggers
            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_insert
                AFTER INSERT ON documents BEGIN
                    INSERT INTO documents_fts(rowid, id, extracted_text)
                    VALUES (new.rowid, new.id, new.extracted_text);
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_update
                AFTER UPDATE OF extracted_text ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, id, extracted_text)
                    VALUES ('delete', old.rowid, old.id, old.extracted_text);
                    INSERT INTO documents_fts(rowid, id, extracted_text)
                    VALUES (new.rowid, new.id, new.extracted_text);
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_delete
                AFTER DELETE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, id, extracted_text)
                    VALUES ('delete', old.rowid, old.id, old.extracted_text);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_insert;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS documents_fts;");

            migrationBuilder.DropTable(
                name: "documents");
        }
    }
}
