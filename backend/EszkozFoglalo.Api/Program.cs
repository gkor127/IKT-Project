using System.Text;
using System.Text.Json.Serialization;
using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// --- Konfiguráció környezeti változókból (soha ne legyen jelszó a kódban!) ---
var connectionString = config["DB_CONNECTION"]
    ?? throw new InvalidOperationException("Hiányzik a DB_CONNECTION környezeti változó.");
var jwtSecret = config["JWT_SECRET"];
if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
    throw new InvalidOperationException("A JWT_SECRET legalább 32 karakter hosszú legyen.");

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddScoped<BookingService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<PhotoStorage>();

// E-mail: ha van SMTP_HOST, valódi küldés, különben csak naplózás
var smtp = SmtpOptions.FromConfig(config);
builder.Services.AddSingleton(smtp);
builder.Services.AddSingleton<EmailQueue>();
if (smtp.Enabled) builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
else builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
builder.Services.AddHostedService<EmailBackgroundService>();
builder.Services.AddScoped<NotificationService>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "eszkozfoglalo",
            ValidateAudience = true,
            ValidAudience = "eszkozfoglalo",
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });
builder.Services.AddAuthorization();

// Swagger, JWT-gombbal a teszteléshez
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Eszközfoglaló API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();

// Adatbázis-séma frissítése (EF migrációk) és kezdő adatok
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.GetMigrations().Any())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();
    SeedData.Run(db, config);
}

app.UseSwagger(c => c.RouteTemplate = "api/swagger/{documentName}/swagger.json");
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "api/swagger";
    c.SwaggerEndpoint("/api/swagger/v1/swagger.json", "Eszközfoglaló API v1");
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// A tesztprojekt miatt kell
public partial class Program { }
