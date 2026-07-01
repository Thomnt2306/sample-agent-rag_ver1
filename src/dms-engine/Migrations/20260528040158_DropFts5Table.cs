using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DmsEngine.Migrations
{
    /// <inheritdoc />
    public partial class DropFts5Table : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop FTS5 triggers first, then the virtual table
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS documents_fts_insert;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS documents_fts;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Recreate the FTS5 virtual table and triggers for rollback
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE IF NOT EXISTS documents_fts USING fts5(
                    subject,
                    issuing_org,
                    extracted_text,
                    summarized_text,
                    content='documents',
                    content_rowid='rowid',
                    tokenize='unicode61 remove_diacritics 0'
                );
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_insert AFTER INSERT ON documents BEGIN
                    INSERT INTO documents_fts(rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES (new.rowid, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_update AFTER UPDATE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES ('delete', old.rowid, old.subject, old.issuing_org, old.extracted_text, old.summarized_text);
                    INSERT INTO documents_fts(rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES (new.rowid, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS documents_fts_delete AFTER DELETE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES ('delete', old.rowid, old.subject, old.issuing_org, old.extracted_text, old.summarized_text);
                END;
                """);

            migrationBuilder.Sql("INSERT INTO documents_fts(documents_fts) VALUES('rebuild');");
        }
    }
}
