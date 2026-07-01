using System.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DmsEngine.Data;

/// <summary>Immutable DTO returned by the repository and serialized by the API.</summary>
public record DocumentRecord(
    string Id,
    string Filename,
    string? FilePath,
    string MimeType,
    string? DocType,
    string Status,
    string? ExtractedText,
    double? Confidence,
    string? Entities,
    string? Metadata,
    string? SummarizedText,
    string CreatedAt,
    string UpdatedAt,
    // TT 02/2019/TT-BNV fields
    string? DossierCode = null,
    string? DocumentCode = null,
    string? DocNumber = null,
    string? IssuedDate = null,
    string? IssuingOrg = null,
    string? Subject = null,
    string? RetentionPeriod = null,
    string? Signer = null,
    string? DocTypeName = null,
    string? ViewUrl = null
);

public record SearchResult(DocumentRecord Doc);

public sealed class InvalidSearchQueryException : Exception
{
    public InvalidSearchQueryException()
    {
    }

    public InvalidSearchQueryException(string message)
        : base(message)
    {
    }

    public InvalidSearchQueryException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Repository for document CRUD and FTS search.
/// Uses <see cref="IDbContextFactory{DmsDbContext}"/> so it is safe as a singleton.
/// </summary>
public class DocumentRepository
{
    public static readonly string[] ValidRetentionPeriods = ["10y", "20y", "50y", "permanent"];

    private readonly IDbContextFactory<DmsDbContext> _ctxFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public DocumentRepository(IDbContextFactory<DmsDbContext> ctxFactory, IHttpContextAccessor httpContextAccessor)
    {
        _ctxFactory = ctxFactory;
        _httpContextAccessor = httpContextAccessor;
    }

    public DocumentRecord InsertDocument(DocumentRecord doc)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ToEntity(doc);
        ctx.Documents.Add(entity);
        ctx.SaveChanges();
        return GetById(entity.Id) ?? ToRecord(entity);
    }

    public DocumentRecord? GetById(string id)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var conn = (SqliteConnection)ctx.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) conn.Open();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT d.id, d.filename, d.file_path, d.mime_type, d.doc_type, d.status,
                       d.extracted_text, d.confidence, d.entities, d.metadata, d.summarized_text,
                       d.created_at, d.updated_at,
                       d.dossier_code, d.document_code, d.doc_number,
                       d.issued_date, d.issuing_org, d.subject, d.retention_period,
                       d.signer,
                       dt.name AS doc_type_name
                FROM documents d
                LEFT JOIN document_types dt ON d.doc_type = dt.code AND dt.is_active = 1
                WHERE d.id = @id
                """;
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return ReadDocumentRecord(reader);
        }
        finally
        {
            if (shouldClose) conn.Close();
        }
    }

    public (List<DocumentRecord> Items, int Total) ListDocuments(
        string? status, string? docType, int limit, int offset)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var conn = (SqliteConnection)ctx.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) conn.Open();
        try
        {
            var whereClauses = new List<string>();
            if (!string.IsNullOrWhiteSpace(status)) whereClauses.Add("d.status = @status");
            if (!string.IsNullOrWhiteSpace(docType)) whereClauses.Add("d.doc_type = @docType");
            var where = whereClauses.Count > 0 ? "WHERE " + string.Join(" AND ", whereClauses) : "";

            using var countCmd = conn.CreateCommand();
            countCmd.CommandText = $"SELECT COUNT(*) FROM documents d {where}";
            if (!string.IsNullOrWhiteSpace(status)) countCmd.Parameters.AddWithValue("@status", status);
            if (!string.IsNullOrWhiteSpace(docType)) countCmd.Parameters.AddWithValue("@docType", docType);
            var total = Convert.ToInt32(countCmd.ExecuteScalar());

            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                SELECT d.id, d.filename, d.file_path, d.mime_type, d.doc_type, d.status,
                       d.extracted_text, d.confidence, d.entities, d.metadata, d.summarized_text,
                       d.created_at, d.updated_at,
                       d.dossier_code, d.document_code, d.doc_number,
                       d.issued_date, d.issuing_org, d.subject, d.retention_period,
                       d.signer,
                       dt.name AS doc_type_name
                FROM documents d
                LEFT JOIN document_types dt ON d.doc_type = dt.code AND dt.is_active = 1
                {where}
                ORDER BY d.created_at DESC
                LIMIT @limit OFFSET @offset
                """;
            if (!string.IsNullOrWhiteSpace(status)) cmd.Parameters.AddWithValue("@status", status);
            if (!string.IsNullOrWhiteSpace(docType)) cmd.Parameters.AddWithValue("@docType", docType);
            cmd.Parameters.AddWithValue("@limit", limit);
            cmd.Parameters.AddWithValue("@offset", offset);

            using var reader = cmd.ExecuteReader();
            var items = new List<DocumentRecord>();
            while (reader.Read()) items.Add(ReadDocumentRecord(reader));
            return (items, total);
        }
        finally
        {
            if (shouldClose) conn.Close();
        }
    }

    public DocumentRecord? UpdateDocument(string id, Dictionary<string, object?> fields)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.Documents.FirstOrDefault(d => d.Id == id);
        if (entity is null) return null;

        foreach (var (key, value) in fields)
        {
            switch (key)
            {
                case "status": entity.Status = value as string ?? entity.Status; break;
                case "doc_type": entity.DocType = value as string; break;
                case "extracted_text": entity.ExtractedText = value as string; break;
                case "confidence": entity.Confidence = value is double d ? d : null; break;
                case "entities": entity.Entities = value as string; break;
                case "metadata": entity.Metadata = value as string; break;
                case "summarized_text": entity.SummarizedText = value as string; break;
                case "file_path": entity.FilePath = value as string; break;
                // TT 02/2019 fields
                case "dossier_code": entity.DossierCode = value as string; break;
                case "document_code": entity.DocumentCode = value as string; break;
                case "doc_number": entity.DocNumber = value as string; break;
                case "issued_date": entity.IssuedDate = value as string; break;
                case "issuing_org": entity.IssuingOrg = value as string; break;
                case "subject": entity.Subject = value as string; break;
                case "retention_period": entity.RetentionPeriod = value as string; break;
                case "signer": entity.Signer = value as string; break;
            }
        }

        entity.UpdatedAt = DateTime.UtcNow.ToString("o");
        ctx.SaveChanges();
        return GetById(entity.Id);
    }

    public bool DeleteDocument(string id)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var entity = ctx.Documents.FirstOrDefault(d => d.Id == id);
        if (entity is null) return false;
        ctx.Documents.Remove(entity);
        ctx.SaveChanges();
        return true;
    }

    /// <summary>
    /// Keyword (LIKE) search across text fields plus optional filter parameters.
    /// </summary>
    public (List<SearchResult> Items, int Total) SearchDocuments(
        string? query,
        int limit = 20,
        int offset = 0,
        string? docType = null,
        string? issuingOrg = null,
        string? retentionPeriod = null,
        string? issuedFrom = null,
        string? issuedTo = null,
        string? status = null,
        string? signer = null)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        limit = Math.Clamp(limit, 0, 100);
        offset = Math.Max(offset, 0);

        try
        {
            var connection = (SqliteConnection)ctx.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose) connection.Open();

            try
            {
                var (total, items) = ExecuteAdvancedSearchQuery(
                    connection, query, limit, offset, docType, issuingOrg,
                    retentionPeriod, issuedFrom, issuedTo, status, signer);
                return (items, total);
            }
            finally
            {
                if (shouldClose) connection.Close();
            }
        }
        catch (SqliteException ex)
        {
            throw new InvalidSearchQueryException("The search query is not valid for FTS.", ex);
        }
    }

    public bool IsDocumentCodeExists(string documentCode, string? excludeId = null)
    {
        using var ctx = _ctxFactory.CreateDbContext();
        var query = ctx.Documents.AsNoTracking().Where(d => d.DocumentCode == documentCode);
        if (excludeId is not null) query = query.Where(d => d.Id != excludeId);
        return query.Any();
    }

    // ── Advanced search ──────────────────────────────────────────────────────

    private (int Total, List<SearchResult> Items) ExecuteAdvancedSearchQuery(
        SqliteConnection connection,
        string? query,
        int limit,
        int offset,
        string? docType,
        string? issuingOrg,
        string? retentionPeriod,
        string? issuedFrom,
        string? issuedTo,
        string? status,
        string? signer)
    {
        var whereParts = new List<string>();

        // Keyword: LIKE across six fields
        if (!string.IsNullOrWhiteSpace(query))
            whereParts.Add(
                "(d.subject LIKE @likeQuery OR d.doc_number LIKE @likeQuery" +
                " OR d.extracted_text LIKE @likeQuery OR d.summarized_text LIKE @likeQuery" +
                " OR d.document_code LIKE @likeQuery OR d.dossier_code LIKE @likeQuery)");

        if (!string.IsNullOrWhiteSpace(docType)) whereParts.Add("d.doc_type = @docType");
        if (!string.IsNullOrWhiteSpace(issuingOrg)) whereParts.Add("d.issuing_org LIKE @issuingOrg");
        if (!string.IsNullOrWhiteSpace(signer)) whereParts.Add("d.signer LIKE @signer");
        if (!string.IsNullOrWhiteSpace(retentionPeriod)) whereParts.Add("d.retention_period = @retentionPeriod");
        if (!string.IsNullOrWhiteSpace(issuedFrom)) whereParts.Add("d.issued_date >= @issuedFrom");
        if (!string.IsNullOrWhiteSpace(issuedTo)) whereParts.Add("d.issued_date <= @issuedTo");
        if (!string.IsNullOrWhiteSpace(status)) whereParts.Add("d.status = @status");

        var whereClause = whereParts.Count > 0 ? "WHERE " + string.Join(" AND ", whereParts) : "";

        var baseQuery = $"""
            SELECT d.id, d.filename, d.file_path, d.mime_type, d.doc_type, d.status,
                   d.extracted_text, d.confidence, d.entities, d.metadata, d.summarized_text,
                   d.created_at, d.updated_at,
                   d.dossier_code, d.document_code, d.doc_number,
                   d.issued_date, d.issuing_org, d.subject, d.retention_period,
                   d.signer,
                   dt.name AS doc_type_name,
                   NULL AS snippet
            FROM documents d
            LEFT JOIN document_types dt ON d.doc_type = dt.code AND dt.is_active = 1
            {whereClause}
            """;

        using var countCmd = connection.CreateCommand();
        countCmd.CommandText = $"SELECT COUNT(*) FROM ({baseQuery}) AS results";
        AddSearchParams(countCmd, query, docType, issuingOrg, retentionPeriod, issuedFrom, issuedTo, status, signer);
        var total = Convert.ToInt32(countCmd.ExecuteScalar());

        using var dataCmd = connection.CreateCommand();
        dataCmd.CommandText = $"""
            SELECT * FROM ({baseQuery}) AS results
            ORDER BY created_at DESC
            LIMIT @limit OFFSET @offset
            """;
        AddSearchParams(dataCmd, query, docType, issuingOrg, retentionPeriod, issuedFrom, issuedTo, status, signer);
        dataCmd.Parameters.AddWithValue("@limit", limit);
        dataCmd.Parameters.AddWithValue("@offset", offset);

        using var reader = dataCmd.ExecuteReader();
        var items = new List<SearchResult>();
        while (reader.Read())
        {
            var record = ReadDocumentRecord(reader);
            var snippet = reader.IsDBNull(22) ? null : reader.GetString(22);
            items.Add(new SearchResult(record));
        }

        return (total, items);
    }

    private static void AddSearchParams(
        SqliteCommand cmd,
        string? query,
        string? docType,
        string? issuingOrg,
        string? retentionPeriod,
        string? issuedFrom,
        string? issuedTo,
        string? status,
        string? signer)
    {
        if (!string.IsNullOrWhiteSpace(query))
            cmd.Parameters.AddWithValue("@likeQuery", $"%{query}%");
        if (!string.IsNullOrWhiteSpace(docType)) cmd.Parameters.AddWithValue("@docType", docType);
        if (!string.IsNullOrWhiteSpace(issuingOrg)) cmd.Parameters.AddWithValue("@issuingOrg", $"%{issuingOrg}%");
        if (!string.IsNullOrWhiteSpace(signer)) cmd.Parameters.AddWithValue("@signer", $"%{signer}%");
        if (!string.IsNullOrWhiteSpace(retentionPeriod)) cmd.Parameters.AddWithValue("@retentionPeriod", retentionPeriod);
        if (!string.IsNullOrWhiteSpace(issuedFrom)) cmd.Parameters.AddWithValue("@issuedFrom", issuedFrom);
        if (!string.IsNullOrWhiteSpace(issuedTo)) cmd.Parameters.AddWithValue("@issuedTo", issuedTo);
        if (!string.IsNullOrWhiteSpace(status)) cmd.Parameters.AddWithValue("@status", status);
    }

    // ── Mapping helpers ──────────────────────────────────────────────────────

    private DocumentRecord ReadDocumentRecord(IDataReader reader)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        string viewUrl;
        if (httpContext != null)
        {
            var request = httpContext.Request;
            var baseUrl = $"{request.Scheme}://{request.Host}";
            viewUrl = $"{baseUrl}/view/{reader.GetString(0)}";
        }
        else
        {
            viewUrl = $"/view/{reader.GetString(0)}";
        }

        return new DocumentRecord(
            Id: reader.GetString(0),
            Filename: reader.GetString(1),
            FilePath: reader.IsDBNull(2) ? null : reader.GetString(2),
            MimeType: reader.GetString(3),
            DocType: reader.IsDBNull(4) ? null : reader.GetString(4),
            Status: reader.GetString(5),
            ExtractedText: reader.IsDBNull(6) ? null : reader.GetString(6),
            Confidence: reader.IsDBNull(7) ? null : reader.GetDouble(7),
            Entities: reader.IsDBNull(8) ? null : reader.GetString(8),
            Metadata: reader.IsDBNull(9) ? null : reader.GetString(9),
            SummarizedText: reader.IsDBNull(10) ? null : reader.GetString(10),
            CreatedAt: reader.GetString(11),
            UpdatedAt: reader.GetString(12),
            DossierCode: reader.IsDBNull(13) ? null : reader.GetString(13),
            DocumentCode: reader.IsDBNull(14) ? null : reader.GetString(14),
            DocNumber: reader.IsDBNull(15) ? null : reader.GetString(15),
            IssuedDate: reader.IsDBNull(16) ? null : reader.GetString(16),
            IssuingOrg: reader.IsDBNull(17) ? null : reader.GetString(17),
            Subject: reader.IsDBNull(18) ? null : reader.GetString(18),
            RetentionPeriod: reader.IsDBNull(19) ? null : reader.GetString(19),
            Signer: reader.IsDBNull(20) ? null : reader.GetString(20),
            DocTypeName: reader.IsDBNull(21) ? null : reader.GetString(21),
            ViewUrl: viewUrl
        );
    }

    private static Document ToEntity(DocumentRecord r) => new()
    {
        Id = r.Id,
        Filename = r.Filename,
        FilePath = r.FilePath,
        MimeType = r.MimeType,
        DocType = r.DocType,
        Status = r.Status,
        ExtractedText = r.ExtractedText,
        Confidence = r.Confidence,
        Entities = r.Entities,
        Metadata = r.Metadata,
        SummarizedText = r.SummarizedText,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
        DossierCode = r.DossierCode,
        DocumentCode = r.DocumentCode,
        DocNumber = r.DocNumber,
        IssuedDate = r.IssuedDate,
        IssuingOrg = r.IssuingOrg,
        Subject = r.Subject,
        RetentionPeriod = r.RetentionPeriod,
        Signer = r.Signer,
    };

    private static DocumentRecord ToRecord(Document e) => new(
        e.Id, e.Filename, e.FilePath, e.MimeType, e.DocType, e.Status,
        e.ExtractedText, e.Confidence, e.Entities, e.Metadata, e.SummarizedText,
        e.CreatedAt, e.UpdatedAt,
        e.DossierCode, e.DocumentCode, e.DocNumber, e.IssuedDate, e.IssuingOrg, e.Subject, e.RetentionPeriod,
        e.Signer);
}
