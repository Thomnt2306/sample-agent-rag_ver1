using System.Text;
using AXChatbot.Application.Services;
using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Enums;
using AXChatbot.Domain.Interfaces;
using AXChatbot.Infrastructure.ExternalServices;
using AXChatbot.Infrastructure.Persistence;
using AXChatbot.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ── Serilog ──────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();
builder.Host.UseSerilog();

Log.Information("Starting AXChatbot.Web");
// ── EF Core (PostgreSQL) ─────────────────────────────────────────────────────
builder.Services.AddDbContext<ChatbotDbContext>(opts =>
    opts.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Repositories ─────────────────────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<ILLMConfigRepository, LLMConfigRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// ── Application Services ──────────────────────────────────────────────────────
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<LLMConfigService>();
builder.Services.AddScoped<UserAdminService>();

// ── Agent HTTP Client ─────────────────────────────────────────────────────────
var agentUrl = builder.Configuration["AgentUrl"] ?? throw new InvalidOperationException("AgentUrl is required in configuration");
 Log.Information("Configuring AgentHttpClient with base URL: {AgentUrl}", agentUrl);
builder.Services.AddHttpClient<IAgentClient, AgentHttpClient>(c =>
{
    c.BaseAddress = new Uri(agentUrl);
    c.Timeout = TimeSpan.FromMinutes(10);
});

// ── DMS Engine HTTP Client (for remote/SSO auth) ─────────────────────────────
var authMode = builder.Configuration["Auth:Mode"] ?? "local";
Log.Information("Configuring Authentication mode set to: {AuthMode}", authMode);

var dmsUrl = builder.Configuration["Auth:DmsEngineUrl"] ?? throw new InvalidOperationException("Auth:DmsEngineUrl is required in configuration");
Log.Information("Configuring DmsAuthHttpClient with base URL: {DmsUrl}", dmsUrl);
var loginEndpoint = builder.Configuration["Auth:LoginEndPoint"] ?? "/api/auth/login";
Log.Information("Configuring DmsAuthHttpClient with login endpoint: {LoginEndpoint}", loginEndpoint);

builder.Services.AddHttpClient<IDmsAuthClient, DmsAuthHttpClient>(c =>
{
    c.BaseAddress = new Uri(dmsUrl);
    c.Timeout = TimeSpan.FromSeconds(15);
});

// ── JWT Authentication ────────────────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is required in configuration");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        opts.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (string.IsNullOrEmpty(ctx.Token))
                    ctx.Token = ctx.Request.Cookies[AXChatbot.Web.Extensions.HttpContextExtensions.InternalChatBotToken];
                return Task.CompletedTask;
            },
            // Redirect browser (non-API) requests to login; for 403 → access-denied
            OnChallenge = ctx =>
            {
                if (!ctx.Request.Path.StartsWithSegments("/api") &&
                    !ctx.Request.Path.StartsWithSegments("/health"))
                {
                    ctx.HandleResponse();
                    var returnUrl = Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString);
                    ctx.Response.Redirect($"/auth/login?returnUrl={returnUrl}");
                }
                return Task.CompletedTask;
            },
            OnForbidden = ctx =>
            {
                if (!ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.Redirect("/auth/access-denied");
                }
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

// ── MVC ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

// ── Health Checks ─────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

var app = builder.Build();

// ── Migrate & Seed ────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ChatbotDbContext>();
    await db.Database.MigrateAsync();
    await SeedAdminUserAsync(scope.ServiceProvider, app.Configuration);
}

// ── Middleware ────────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Chat}/{action=Index}/{id?}");
app.MapHealthChecks("/health");

await app.RunAsync();

// ── Admin seeding ─────────────────────────────────────────────────────────────
static async Task SeedAdminUserAsync(IServiceProvider services, IConfiguration config)
{
    var userRepo = services.GetRequiredService<IUserRepository>();
    var existing = await userRepo.GetByUsernameAsync("admin");
    if (existing is not null) return;

    var admin = new AppUser
    {
        Username = "admin",
        Email = "admin@ax.local",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
        Role = UserRole.Admin,
    };
    await userRepo.CreateAsync(admin);
    Log.Information("Seeded default admin user: username=admin");
}
