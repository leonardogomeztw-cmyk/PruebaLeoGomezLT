using Microsoft.EntityFrameworkCore;
using ProviderOptimizer.Application;
using ProviderOptimizer.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

//Base de datos
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'. " +
        "Defínela en appsettings.json, en User Secrets o en la variable " +
        "de entorno ConnectionStrings__DefaultConnection.");
}

builder.Services.AddDbContext<ProviderDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

// dependencias (Application <-> Infrastructure)
builder.Services.AddScoped<IProviderRepository, ProviderRepository>();
builder.Services.AddScoped<IOptimizationService, OptimizationService>();

// controladores, ProblemDetails y Swagger
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// orígenes permitidos http://localhost:5173 REACT
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
    options.AddPolicy("frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors("frontend");

// Swagger
    app.UseSwagger();
    app.UseSwaggerUI();

// Endpoints
app.MapGet("/health", () => Results.Ok(new { status = "UP" }));

//verifica la BD
app.MapGet("/health/db", async (ProviderDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct)
        ? Results.Ok(new { status = "UP", database = "UP" })
        : Results.Json(new { status = "DOWN", database = "DOWN" }, statusCode: StatusCodes.Status503ServiceUnavailable));

app.MapControllers();
app.Run();
public partial class Program { }
