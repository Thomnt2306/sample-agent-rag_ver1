using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DmsEngine.Data;

/// <summary>EF Core entity mapped to the document_types table.</summary>
[Table("document_types")]
public class DocumentType
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = "";

    [Column("code")]
    [Required]
    public string Code { get; set; } = "";

    [Column("name")]
    [Required]
    public string Name { get; set; } = "";

    [Column("description")]
    public string? Description { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [Required]
    public string CreatedAt { get; set; } = "";

    [Column("updated_at")]
    [Required]
    public string UpdatedAt { get; set; } = "";
}
