using System.Security.Claims;
using System.Text;
using System.Text.Json;
using API.Filters;
using API.Middleware;
using API.Services;
using Business.DTOs;
using Business.Interfaces;
using Business.Services;
using Business.Validators;
using DataAccess.Context;
using DataAccess.Extensions;
using DataAccess.Seed;
using Entity.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Başlangıçta gizli anahtar ve yapılandırma doğrulaması (hardcoded fallback yok)
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) ||
    jwtKey.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key yapılandırması eksik, geçici değer ('CHANGE_ME*') içeriyor veya 32 bayttan kısa. Lütfen API/appsettings.example.json şablonuna uygun olarak API/appsettings.Development.json veya ortam değişkenlerini yapılandırın.");
}

var adminSeedPassword = builder.Configuration["SeedData:AdminPassword"];
var userSeedPassword = builder.Configuration["SeedData:UserPassword"];
if ((!string.IsNullOrWhiteSpace(adminSeedPassword) && adminSeedPassword.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase)) ||
    (!string.IsNullOrWhiteSpace(userSeedPassword) && userSeedPassword.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase)))
{
    throw new InvalidOperationException(
        "SeedData şifreleri geçici değer ('CHANGE_ME*') içeriyor. Lütfen API/appsettings.Development.json veya ortam değişkenlerinde gerçek geliştirme şifreleri tanımlayın.");
}

// Veri erişim katmanı (Generic Repository & EF Core DbContext)
builder.Services.AddDataAccess(builder.Configuration);

// ASP.NET Core Identity yapılandırması
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// JWT Bearer kimlik doğrulama ve sunucu taraflı security_stamp doğrulaması
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "YemekSitesiAPI";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "YemekSitesiFrontend";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
var errorJsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var tokenStamp = context.Principal?.FindFirstValue("security_stamp");

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(tokenStamp))
            {
                context.Fail("Geçersiz oturum belirteci.");
                return;
            }

            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
            var user = await userManager.FindByIdAsync(userId);
            if (user is null || !string.Equals(user.SecurityStamp, tokenStamp, StringComparison.Ordinal))
            {
                context.Fail("Oturum sonlandırılmış veya geçersiz.");
            }
        },
        OnChallenge = async context =>
        {
            context.HandleResponse();
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                var error = new ApiErrorDto
                {
                    StatusCode = StatusCodes.Status401Unauthorized,
                    Message = "Bu işlem için kimlik doğrulaması gereklidir."
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(error, errorJsonOptions));
            }
        },
        OnForbidden = async context =>
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                var error = new ApiErrorDto
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                    Message = "Bu işlem için yetkiniz bulunmamaktadır."
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(error, errorJsonOptions));
            }
        }
    };
});

builder.Services.AddAuthorization();

// İş mantığı servisleri (Scoped DI)
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IIngredientService, IngredientService>();
builder.Services.AddScoped<IRecipeService, RecipeService>();
builder.Services.AddScoped<IRecipeModerationService, RecipeModerationService>();
builder.Services.AddHostedService<RecipeAutoReviewBackgroundService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<INotebookService, NotebookService>();
builder.Services.AddScoped<ICalorieService, CalorieService>();
builder.Services.AddScoped<IKitchenConverterService, KitchenConverterService>();

// FluentValidation doğrulayıcıları (Scoped DI)
builder.Services.AddScoped<IValidator<RegisterDto>, RegisterDtoValidator>();
builder.Services.AddScoped<IValidator<LoginDto>, LoginDtoValidator>();
builder.Services.AddScoped<IValidator<CreateOrUpdateCategoryDto>, CreateOrUpdateCategoryDtoValidator>();
builder.Services.AddScoped<IValidator<CreateOrUpdateIngredientDto>, CreateOrUpdateIngredientDtoValidator>();
builder.Services.AddScoped<IValidator<RecipeMatchRequestDto>, RecipeMatchRequestDtoValidator>();
builder.Services.AddScoped<IValidator<CreateOrUpdateRecipeDto>, CreateOrUpdateRecipeDtoValidator>();
builder.Services.AddScoped<IValidator<CreateReviewDto>, CreateReviewDtoValidator>();
builder.Services.AddScoped<IValidator<CreateNotebookItemDto>, CreateNotebookItemDtoValidator>();
builder.Services.AddScoped<IValidator<AddMissingFromRecipeDto>, AddMissingFromRecipeDtoValidator>();
builder.Services.AddScoped<IValidator<CreateCalorieLogDto>, CreateCalorieLogDtoValidator>();

builder.Services.AddScoped<ValidationFilter>();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
});

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(kvp => kvp.Value is { Errors.Count: > 0 })
            .ToDictionary(
                kvp => string.IsNullOrWhiteSpace(kvp.Key) ? "istek" : kvp.Key,
                kvp => kvp.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Geçersiz değer." : e.ErrorMessage)
                    .ToArray());

        var errorDto = new ApiErrorDto
        {
            StatusCode = StatusCodes.Status400BadRequest,
            Message = "İstek verisi doğrulanamadı.",
            Errors = errors
        };

        return new BadRequestObjectResult(errorDto);
    };
});

// CORS yapılandırması (JWT Bearer kullanıldığı için çerez tabanlı AllowCredentials gerektirmez)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCors", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(origin =>
                {
                    if (allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    return Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                           (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                            uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase));
                })
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else if (allowedOrigins.Length > 0 && !allowedOrigins.Contains("*", StringComparer.Ordinal))
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

// Swagger / OpenAPI yapılandırması (JWT Bearer destekli)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Altın Kaşık — Türk Mutfağı Tarif, Kalori Takip ve Akıllı Mutfak Asistanı API",
        Version = "v1",
        Description = "Altın Kaşık: katmanlı mimariye sahip RESTful mutfak asistanı servisi"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT erişim anahtarını giriniz (Bearer ön eki olmadan)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Başlangıçta EF Core migration ve idempotent Seed Data çalıştırma
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}
await DbSeeder.SeedAsync(app.Services, app.Configuration);

// Ara yazılım sırası: Hata -> Swagger -> CORS -> Statik Dosyalar -> Auth -> Authorization -> Controllers
app.UseMiddleware<GlobalExceptionMiddleware>();

// Swagger / OpenAPI canlı ortam (Production) dahil tüm ortamlarda açık tutulur
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Altın Kaşık API v1");
});

app.UseCors("DefaultCors");

var frontendPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "Frontend"));
if (Directory.Exists(frontendPath))
{
    var fileProvider = new PhysicalFileProvider(frontendPath);
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = fileProvider
    });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = fileProvider
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
