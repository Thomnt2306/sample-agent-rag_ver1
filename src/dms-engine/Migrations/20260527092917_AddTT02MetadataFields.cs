using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DmsEngine.Migrations
{
    /// <inheritdoc />
    public partial class AddTT02MetadataFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "file_path",
                table: "documents",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT");

            migrationBuilder.AddColumn<string>(
                name: "doc_number",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "document_code",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dossier_code",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "issued_date",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "issuing_org",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "retention_period",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subject",
                table: "documents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_documents_doc_type",
                table: "documents",
                column: "doc_type");

            migrationBuilder.CreateIndex(
                name: "IX_documents_document_code",
                table: "documents",
                column: "document_code",
                unique: true,
                filter: "document_code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_documents_issued_date",
                table: "documents",
                column: "issued_date");

            migrationBuilder.CreateIndex(
                name: "IX_documents_issuing_org",
                table: "documents",
                column: "issuing_org");

            migrationBuilder.CreateIndex(
                name: "IX_documents_retention_period",
                table: "documents",
                column: "retention_period");

            // Rebuild FTS5 virtual table to include subject, issuing_org, summarized_text
            // Drop old FTS5 table and triggers, then recreate with expanded columns
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS documents_fts;
                """);

            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE documents_fts USING fts5(
                    subject,
                    issuing_org,
                    extracted_text,
                    summarized_text,
                    content='documents',
                    content_rowid='rowid',
                    tokenize='unicode61 remove_diacritics 0'
                );
                """);

            // Triggers to keep FTS index in sync
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_insert;
                CREATE TRIGGER documents_fts_insert AFTER INSERT ON documents BEGIN
                    INSERT INTO documents_fts(rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES (new.rowid, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
                END;
                """);

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_update;
                CREATE TRIGGER documents_fts_update AFTER UPDATE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES ('delete', old.rowid, old.subject, old.issuing_org, old.extracted_text, old.summarized_text);
                    INSERT INTO documents_fts(rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES (new.rowid, new.subject, new.issuing_org, new.extracted_text, new.summarized_text);
                END;
                """);

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_delete;
                CREATE TRIGGER documents_fts_delete AFTER DELETE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, subject, issuing_org, extracted_text, summarized_text)
                    VALUES ('delete', old.rowid, old.subject, old.issuing_org, old.extracted_text, old.summarized_text);
                END;
                """);

            // Rebuild the FTS index from existing data
            migrationBuilder.Sql("""
                INSERT INTO documents_fts(documents_fts) VALUES('rebuild');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_documents_doc_type",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_document_code",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_issued_date",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_issuing_org",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_retention_period",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "doc_number",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "document_code",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "dossier_code",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "issued_date",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "issuing_org",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "retention_period",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "subject",
                table: "documents");

            migrationBuilder.AlterColumn<string>(
                name: "file_path",
                table: "documents",
                type: "TEXT",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            // Restore original FTS5 virtual table (extracted_text only)
            migrationBuilder.Sql("DROP TABLE IF EXISTS documents_fts;");
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE documents_fts USING fts5(
                    extracted_text,
                    content='documents',
                    content_rowid='rowid'
                );
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_insert;
                CREATE TRIGGER documents_fts_insert AFTER INSERT ON documents BEGIN
                    INSERT INTO documents_fts(rowid, extracted_text) VALUES (new.rowid, new.extracted_text);
                END;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_update;
                CREATE TRIGGER documents_fts_update AFTER UPDATE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, extracted_text) VALUES ('delete', old.rowid, old.extracted_text);
                    INSERT INTO documents_fts(rowid, extracted_text) VALUES (new.rowid, new.extracted_text);
                END;
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS documents_fts_delete;
                CREATE TRIGGER documents_fts_delete AFTER DELETE ON documents BEGIN
                    INSERT INTO documents_fts(documents_fts, rowid, extracted_text) VALUES ('delete', old.rowid, old.extracted_text);
                END;
                """);
            migrationBuilder.Sql("INSERT INTO documents_fts(documents_fts) VALUES('rebuild');");
        }
    }
}
