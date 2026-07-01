using System.Text;
using DmsEngine;
using DmsEngine.Data;
using DmsEngine.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Microsoft.OpenApi.Models;

// ── Serilog bootstrap ──────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog from config
    builder.Host.UseSerilog((ctx, lc) => lc
        .ReadFrom.Configuration(ctx.Configuration)
        .WriteTo.Console());

    // ── Config ──────────────────────────────────────────────────────────────────
    var appConfig = AppConfig.FromConfiguration(builder.Configuration);
    builder.Services.AddSingleton(appConfig);

    // ── EF Core (SQLite, code-first, factory for singleton-safe access) ─────────
    builder.Services.AddDbContextFactory<DmsDbContext>(options =>
        options.UseSqlite($"Data Source={appConfig.DbPath}"));

    // ── ASP.NET Core Identity (user/role management, password hashing) ──────────
    builder.Services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<DmsDbContext>()
        .AddDefaultTokenProviders();

    // ── JWT Bearer authentication ────────────────────────────────────────────────
    var jwtKey = Encoding.UTF8.GetBytes(appConfig.Jwt.Secret);

    // SmartScheme: route to JWT when an Authorization header is present (API clients / chatbot),
    // otherwise fall back to Cookie (browser Razor Pages AND in-page JavaScript fetch calls).
    builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = "SmartScheme";
            options.DefaultChallengeScheme = "SmartScheme";
        })
        .AddPolicyScheme("SmartScheme", "Smart auth", options =>
        {
            options.ForwardDefaultSelector = ctx =>
                ctx.Request.Headers.ContainsKey("Authorization")
                    ? JwtBearerDefaults.AuthenticationScheme
                    : CookieAuthenticationDefaults.AuthenticationScheme;
        })
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.Name = "dms_session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            // For /api paths accessed without a session cookie, return 401 instead of
            // redirecting to the login page (which breaks API/AJAX clients).
            options.Events.OnRedirectToLogin = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            };
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = appConfig.Jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = appConfig.Jwt.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
                ClockSkew = TimeSpan.Zero,
            };
        });

    builder.Services.AddAuthorization();
    builder.Services.AddHttpContextAccessor();

    // ── Services ────────────────────────────────────────────────────────────────
    builder.Services.AddSingleton<DocumentRepository>();
    builder.Services.AddSingleton<DocumentTypeRepository>();
    builder.Services.AddSingleton<StorageService>();
    builder.Services.AddScoped<OcrService>();
    builder.Services.AddScoped<JwtService>();

    // Named HttpClient for ocr-engine
    builder.Services.AddHttpClient("ocr-engine", client =>
    {
        client.BaseAddress = new Uri(appConfig.OcrEngineUrl);
        client.Timeout = TimeSpan.FromSeconds(120);
    });

    // Named HttpClient for self-calls (e.g., from Razor Pages to own REST API)
    builder.Services.AddHttpClient("internal", client =>
    {
        client.BaseAddress = new Uri($"http://localhost:{appConfig.Port}");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    // ── Razor Pages + Web API controllers ───────────────────────────────────────
    builder.Services.AddRazorPages(options =>
    {
        // Require auth for all Razor Pages, except the login page itself
        options.Conventions.AuthorizeFolder("/");
        options.Conventions.AllowAnonymousToPage("/Account/Login");
    });
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "DMS Engine API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            c.IncludeXmlComments(xmlPath);
        }

        c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
        c.CustomSchemaIds(x => x.FullName);
    });

    // ── Port ────────────────────────────────────────────────────────────────────
    builder.WebHost.UseUrls($"http://+:{appConfig.Port}");

    // ── Build ───────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Startup initialisation ──────────────────────────────────────────────────
    // Auto-migrate: creates/updates the database on startup
    using (var scope = app.Services.CreateScope())
    {
        var ctxFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<DmsDbContext>>();
        using var ctx = ctxFactory.CreateDbContext();
        // Ensure the DB directory exists before opening the connection
        var dbDir = Path.GetDirectoryName(appConfig.DbPath);
        if (!string.IsNullOrEmpty(dbDir)) Directory.CreateDirectory(dbDir);
        ctx.Database.Migrate();
        ctx.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");

        // Seed roles and default admin account
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        await SeedAsync(userManager, roleManager);
    }

    var storageService = app.Services.GetRequiredService<StorageService>();
    storageService.EnsureUploadDir();

    // ── Middleware ───────────────────────────────────────────────────────────────
    app.UseStaticFiles();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DMS Engine API v1");
    });
    app.UseSerilogRequestLogging();
    app.UseAuthentication();
    app.UseAuthorization();

    // ── Routes ───────────────────────────────────────────────────────────────────
    app.MapRazorPages();
    app.MapControllers();

    // 404 fallback only for unmatched non-API routes
    app.MapFallback(() => Results.NotFound(new { error = "not_found" }));

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "DMS Engine terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Seed default roles and admin account on first run.</summary>
static async Task SeedAsync(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
{
    string[] roles = ["SystemAdmin", "DocumentManager", "Viewer"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    if (!userManager.Users.Any())
    {
        var admin = new ApplicationUser
        {
            UserName = "admin",
            Email = "admin@dms.local",
            DisplayName = "System Administrator",
            EmailConfirmed = true,
            IsActive = true,
        };
        var result = await userManager.CreateAsync(admin, "Admin@123");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "SystemAdmin");
    }
}

