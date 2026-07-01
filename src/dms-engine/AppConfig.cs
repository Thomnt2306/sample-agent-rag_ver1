namespace DmsEngine;

public class JwtConfig
{
    public string Secret { get; init; } = "change-this-in-production-at-least-32chars!";
    public string Issuer { get; init; } = "dms-engine";
    public string Audience { get; init; } = "dms-clients";
    public int AccessTokenExpiryMinutes { get; init; } = 60;
    public int RefreshTokenExpiryDays { get; init; } = 7;
}

public class AppConfig
{
    public int Port { get; init; } = 8080;
    public string OcrEngineUrl { get; init; } = "http://ocr-engine:8000";
    public string DataDir { get; init; } = "/app/data/dms";
    public string DbPath { get; init; } = "";
    public string UploadDir { get; init; } = "";
    public JwtConfig Jwt { get; init; } = new();
    public string[] AllowedRedirectOrigins { get; init; } = [];
    /// <summary>Browser-accessible URL of the chatbot (used for "Trợ lý AI" sidebar link).</summary>
    public string ChatbotUrl { get; init; } = "";

    public static AppConfig FromConfiguration(IConfiguration config)
    {
        var dataDir = config["DATA_DIR"] is { Length: > 0 } d ? d : "/app/data/dms";
        var jwt = config.GetSection("Jwt");
        return new AppConfig
        {
            Port = int.TryParse(config["PORT"], out var port) ? port : 8080,
            OcrEngineUrl = config["OCR_ENGINE_URL"] is { Length: > 0 } u ? u : "http://ocr-engine:8000",
            DataDir = dataDir,
            DbPath = config["DB_PATH"] is { Length: > 0 } db ? db : Path.Combine(dataDir, "dms.sqlite"),
            UploadDir = config["UPLOAD_DIR"] is { Length: > 0 } up ? up : Path.Combine(dataDir, "uploads"),
            Jwt = new JwtConfig
            {
                Secret = jwt["Secret"] is { Length: > 0 } s ? s : "change-this-in-production-at-least-32chars!",
                Issuer = jwt["Issuer"] is { Length: > 0 } i ? i : "dms-engine",
                Audience = jwt["Audience"] is { Length: > 0 } a ? a : "dms-clients",
                AccessTokenExpiryMinutes = int.TryParse(jwt["AccessTokenExpiryMinutes"], out var expMin) ? expMin : 60,
                RefreshTokenExpiryDays = int.TryParse(jwt["RefreshTokenExpiryDays"], out var expDays) ? expDays : 7,
            },
            AllowedRedirectOrigins = config.GetSection("AllowedRedirectOrigins").Get<string[]>() ?? [],
            ChatbotUrl = config["CHATBOT_URL"] is { Length: > 0 } cu ? cu : "",
        };
    }
}

