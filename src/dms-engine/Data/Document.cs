using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DmsEngine.Data;

/// <summary>EF Core entity mapped to the documents table.</summary>
[Table("documents")]
public class Document
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = "";

    [Column("filename")]
    [Required]
    public string Filename { get; set; } = "";

    [Column("file_path")]
    public string? FilePath { get; set; }

    [Column("mime_type")]
    [Required]
    public string MimeType { get; set; } = "";

    [Column("doc_type")]
    public string? DocType { get; set; }

    [Column("status")]
    [Required]
    public string Status { get; set; } = "pending";

    [Column("extracted_text")]
    public string? ExtractedText { get; set; }

    [Column("confidence")]
    public double? Confidence { get; set; }

    [Column("entities")]
    public string? Entities { get; set; }

    [Column("metadata")]
    public string? Metadata { get; set; }

    [Column("summarized_text")]
    public string? SummarizedText { get; set; }

    [Column("created_at")]
    [Required]
    public string CreatedAt { get; set; } = "";

    [Column("updated_at")]
    [Required]
    public string UpdatedAt { get; set; } = "";

    // ── TT 02/2019/TT-BNV metadata fields ─────────────────────────────────────

    /// <summary>Mã hồ sơ (dossier code), e.g. H41.05.0001.HS.0000001</summary>
    [Column("dossier_code")]
    public string? DossierCode { get; set; }

    /// <summary>Mã tài liệu duy nhất trong hồ sơ.</summary>
    [Column("document_code")]
    public string? DocumentCode { get; set; }

    /// <summary>Số ký hiệu văn bản, e.g. 12/2024/QĐ-UBND</summary>
    [Column("doc_number")]
    public string? DocNumber { get; set; }

    /// <summary>Ngày ban hành (YYYY-MM-DD).</summary>
    [Column("issued_date")]
    public string? IssuedDate { get; set; }

    /// <summary>Cơ quan ban hành.</summary>
    [Column("issuing_org")]
    public string? IssuingOrg { get; set; }

    /// <summary>Trích yếu nội dung.</summary>
    [Column("subject")]
    public string? Subject { get; set; }

    /// <summary>Thời hạn lưu trữ: 10y, 20y, 50y, permanent.</summary>
    [Column("retention_period")]
    public string? RetentionPeriod { get; set; }

    /// <summary>Người ký văn bản.</summary>
    [Column("signer")]
    public string? Signer { get; set; }

    /// <summary>Navigation: resolved DocumentType name (not mapped to DB column).</summary>
    [NotMapped]
    public string? DocTypeName { get; set; }
}
