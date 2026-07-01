using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DmsEngine.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentTypesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_types",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_types", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_document_types_code",
                table: "document_types",
                column: "code",
                unique: true);

            // Seed data: 10 popular document types per TT 02/2019/TT-BNV
            var now = "2026-01-01T00:00:00.0000000Z";
            var seedTypes = new[]
            {
                ("01", "nghi_quyet",   "Nghị quyết",                  "Văn bản do HĐND, Chính phủ, cơ quan ngang bộ ban hành để quyết định những vấn đề thuộc thẩm quyền."),
                ("02", "quyet_dinh",   "Quyết định",                  "Văn bản do cơ quan hành chính nhà nước ban hành để quyết định, phê duyệt, bổ nhiệm."),
                ("03", "chi_thi",      "Chỉ thị",                     "Văn bản do thủ trưởng cơ quan ban hành để triển khai thực hiện một vấn đề cụ thể."),
                ("04", "thong_tu",     "Thông tư",                    "Văn bản quy phạm pháp luật do Bộ trưởng, Thủ trưởng cơ quan ngang bộ ban hành."),
                ("05", "cong_van",     "Công văn",                    "Văn bản hành chính thông thường để trao đổi, thông báo giữa các cơ quan."),
                ("06", "bao_cao",      "Báo cáo",                     "Văn bản phản ánh tình hình, kết quả công tác hoặc đề xuất giải pháp."),
                ("07", "ke_hoach",     "Kế hoạch",                    "Văn bản xác định mục tiêu, nhiệm vụ, biện pháp, tiến độ thực hiện trong một giai đoạn."),
                ("08", "to_trinh",     "Tờ trình",                    "Văn bản đề xuất vấn đề gửi đến cơ quan, cá nhân có thẩm quyền phê duyệt."),
                ("09", "bien_ban",     "Biên bản",                    "Văn bản ghi lại diễn biến và kết quả của một sự kiện, cuộc họp."),
                ("10", "hop_dong",     "Hợp đồng",                    "Văn bản thỏa thuận giữa các bên về quyền và nghĩa vụ trong quan hệ pháp lý."),
            };

            foreach (var (id, code, name, description) in seedTypes)
            {
                migrationBuilder.InsertData(
                    table: "document_types",
                    columns: new[] { "id", "code", "name", "description", "is_active", "created_at", "updated_at" },
                    values: new object[] { id, code, name, description, true, now, now });
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_types");
        }
    }
}
