using Microsoft.EntityFrameworkCore;

namespace DmsEngine.Data;

/// <summary>DTO for DocumentType returned by the repository.</summary>
public record DocumentTypeRecord(
    string Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    string CreatedAt,
    string UpdatedAt
);

/// <summary>Repository for DocumentType CRUD operations.</summary>
public class DocumentTypeRepository
{
    private readonly IDbContextFactory<DmsDbContext> _ctxFactory;

    public DocumentTypeRepository(IDbContextFactory<DmsDbContext> ctxFactory)
    {
        _ctxFactory = ctxFactory;
    }

    public List<DocumentTypeRecord> GetAll()
    {
        using var ctx = _ctxFactory.CreateDbContext();
        return ctx.DocumentTypes
            .AsNoTracking()
            .OrderBy(dt => dt.Code)
            .Select(dt => ToRecord(dt))
            .ToList();
    }

    public List<DocumentTypeRecord> GetActive()
    {
        using var ctx = _ctxFactory.CreateDbContext();
        return ctx.DocumentTypes
            .AsNoTracking()
            .Where(dt => dt.IsActive)
            .OrderBy(dt => dt.Code)
            .Select(dt => ToRecord(dt))
            .ToList();
    }

    public DocumentTypeRecord? GetById(string id)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.DocumentTypes.AsNoTracking().FirstOrDefault(dt => dt.Id == id);
        return entity is null ? null : ToRecord(entity);
    }

    public DocumentTypeRecord? GetByCode(string code)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.DocumentTypes.AsNoTracking()
            .FirstOrDefault(dt => dt.Code == code);
        return entity is null ? null : ToRecord(entity);
    }

    public DocumentTypeRecord Insert(DocumentTypeRecord record)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ToEntity(record);
        ctx.DocumentTypes.Add(entity);
        ctx.SaveChanges();
        return ToRecord(entity);
    }

    public DocumentTypeRecord? Update(string id, string name, string? description, bool isActive)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.DocumentTypes.FirstOrDefault(dt => dt.Id == id);
        if (entity is null) return null;

        entity.Name = name;
        entity.Description = description;
        entity.IsActive = isActive;
        entity.UpdatedAt = DateTime.UtcNow.ToString("o");
        ctx.SaveChanges();
        return ToRecord(entity);
    }

    public bool SoftDelete(string id)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.DocumentTypes.FirstOrDefault(dt => dt.Id == id);
        if (entity is null) return false;

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow.ToString("o");
        ctx.SaveChanges();
        return true;
    }

    public bool IsInUse(string code)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        return ctx.Documents.Any(d => d.DocType == code);
    }

    private static DocumentType ToEntity(DocumentTypeRecord r) => new()
    {
        Id = r.Id,
        Code = r.Code,
        Name = r.Name,
        Description = r.Description,
        IsActive = r.IsActive,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
    };

    private static DocumentTypeRecord ToRecord(DocumentType e) => new(
        e.Id, e.Code, e.Name, e.Description, e.IsActive, e.CreatedAt, e.UpdatedAt);
}
