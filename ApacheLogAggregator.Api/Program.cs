using ApacheLogAggregator.Api.Data;
using ApacheLogAggregator.Api.Hubs;
using ApacheLogAggregator.Api.Middleware;
using ApacheLogAggregator.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql;
using Microsoft.IdentityModel.Tokens;

using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ==================== БАЗА ДАННЫХ ====================
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0))
    )
);

// ==================== JWT ====================
var jwt = builder.Configuration.GetSection("Jwt");
var secret = jwt["Secret"];
if (string.IsNullOrEmpty(secret))
    throw new InvalidOperationException("JWT Secret не задан в appsettings.json!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ==================== СЕРВИСЫ ====================
builder.Services.AddHttpClient();
builder.Services.AddScoped<ApacheLogParser>();
builder.Services.AddScoped<LogParserService>();
builder.Services.AddScoped<DownloadService>();

// ==================== КОНТРОЛЛЕРЫ ====================
builder.Services.AddControllers();

// ==================== SIGNALR ====================
builder.Services.AddSignalR();

// ==================== CORS ====================
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader()
));

// ==================== СОЗДАНИЕ ПРИЛОЖЕНИЯ ====================
var app = builder.Build();

// ==================== СОЗДАНИЕ БД ====================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// ==================== MIDDLEWARE ====================
app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// ==================== ENDPOINTS ====================
app.MapControllers();
app.MapHub<ProgressHub>("/hubs/progress");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();