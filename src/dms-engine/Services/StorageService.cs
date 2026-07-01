namespace DmsEngine.Services;

public class StorageService
{
    private readonly string _uploadDir;
    private readonly ILogger<StorageService> _logger;

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png"
    };

    public StorageService(AppConfig config, ILogger<StorageService> logger)
    {
        _uploadDir = config.UploadDir;
        _logger = logger;
    }

    public void EnsureUploadDir()
    {
        Directory.CreateDirectory(_uploadDir);
        _logger.LogInformation("Upload directory ready: {Dir}", _uploadDir);
    }

    public bool IsMimeTypeAllowed(string mimeType) =>
        AllowedMimeTypes.Contains(mimeType.Split(';')[0].Trim());

    public async Task<(string FilePath, string StoredFilename)> SaveFileAsync(
        IFormFile file, string documentId)
    {
        // Path traversal prevention: use only the base filename
        var safeOriginalName = Path.GetFileName(file.FileName);
        var storedFilename = $"{documentId}-{safeOriginalName}";
        var filePath = Path.Combine(_uploadDir, storedFilename);

        await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await file.CopyToAsync(stream);

        _logger.LogInformation("Saved file {Filename} for document {Id}", storedFilename, documentId);
        return (filePath, storedFilename);
    }

    public void DeleteFile(string filePath)
    {
        // Only delete files that are inside the upload dir (path traversal guard)
        var fullPath = Path.GetFullPath(filePath);
        var uploadDirFull = Path.GetFullPath(_uploadDir);
        if (!fullPath.StartsWith(uploadDirFull, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Attempted to delete file outside upload dir: {Path}", filePath);
            return;
        }
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted file {Path}", fullPath);
        }
    }
}
