// ============================================================
// Thêm đoạn này vào Program.cs của dms-engine
// (sau phần builder.Services.AddDbContext...)
// ============================================================

// --- RAG Service integration ---
builder.Services.Configure<RagServiceOptions>(
    builder.Configuration.GetSection(RagServiceOptions.SectionName));

builder.Services.AddHttpClient<IRagIndexingService, RagIndexingService>(client =>
{
    var ragBaseUrl = builder.Configuration["RagService:BaseUrl"] ?? "";
    if (!string.IsNullOrEmpty(ragBaseUrl))
        client.BaseAddress = new Uri(ragBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// ============================================================
// Thêm đoạn này vào OcrService.cs (hoặc DocumentsController.cs)
// tại điểm SAU KHI cập nhật extracted_text và status = "completed"
// ============================================================

// Ví dụ trong OcrService.cs, phương thức ProcessOcrResultAsync:
//
//   document.ExtractedText = ocrResult.Text;
//   document.Status = "completed";
//   await _db.SaveChangesAsync(ct);
//
//   // [THÊM] Gửi sang rag-service để index
//   await _ragIndexing.IndexAsync(
//       docId:         document.Id.ToString(),
//       extractedText: document.ExtractedText,
//       docType:       document.DocType,
//       fileName:      document.FileName,
//       entities:      document.Entities is not null
//                          ? JsonSerializer.Deserialize<Dictionary<string,object>>(document.Entities)
//                          : null,
//       ct: ct);
//
// Ví dụ trong DocumentsController.cs, phương thức Delete:
//
//   _db.Documents.Remove(doc);
//   await _db.SaveChangesAsync(ct);
//
//   // [THÊM] Xoá khỏi vector DB
//   await _ragIndexing.DeleteAsync(id.ToString(), ct);

// ============================================================
// appsettings.json — thêm section RagService
// ============================================================
/*
{
  "RagService": {
    "BaseUrl": "http://rag-service:8000",
    "WebhookSecret": "",
    "Enabled": true
  }
}
*/
