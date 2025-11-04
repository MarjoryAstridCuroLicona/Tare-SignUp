using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using UESAN.Ecommerce.CORE.Core.Interfaces;
using UESAN.Ecommerce.CORE.Core.Services;
using UESAN.Ecommerce.CORE.Infrastructure.Data;
using UESAN.Ecommerce.CORE.Infrastructure.Repositories;
using UESAN.Ecommerce.CORE.Infrastructure.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// ?? Configuración de la cadena de conexión
var _configuration = builder.Configuration;
var rawConnectionString = _configuration.GetConnectionString("DevConnection") ?? throw new InvalidOperationException("Connection string 'DevConnection' not found.");

// Asegurar Connect Timeout y otras opciones mediante SqlConnectionStringBuilder
var sqlBuilder = new SqlConnectionStringBuilder(rawConnectionString)
{
    ConnectTimeout = 60 // segundos para abrir la conexión
};
var finalConnectionString = sqlBuilder.ConnectionString;

// ?? Registro de servicios y repositorios
builder.Services.AddTransient<ICategoryRepository, CategoryRepository>();
builder.Services.AddTransient<ICategoryService, CategoryService>();
builder.Services.AddTransient<IFavoriteRepository, FavoriteRepository>();
builder.Services.AddTransient<IFavoriteService, FavoriteService>();
builder.Services.AddTransient<IProductRepository, ProductRepository>();
builder.Services.AddTransient<IProductService, ProductService>();
builder.Services.AddTransient<IUserRepository, UserRepository>();
builder.Services.AddTransient<IUserService, UserService>();

// ?? Infraestructura compartida
builder.Services.AddSharedInfrastructure(_configuration);

// EF Core DbContext con tiempo de comando y reintentos
builder.Services.AddDbContext<StoreDbContext>(
    options => options.UseSqlServer(finalConnectionString, sqlOptions =>
    {
        sqlOptions.CommandTimeout(180); // segundos para comandos
        sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(30), errorNumbersToAdd: null);
    }));

// ?? Controladores y Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UESAN Ecommerce API",
        Version = "v1",
        Description = "Documentación de la API para el proyecto de ecommerce"
    });
});

// ?? CORS para permitir peticiones externas
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Obtener logger para registrar mensajes de inicio
var logger = app.Services.GetRequiredService<ILogger<Program>>();

// Test DB connection on startup to surface immediate connection issues
try
{
    using var testConn = new SqlConnection(finalConnectionString);
    // OpenAsync respetará el ConnectTimeout configurado
    await testConn.OpenAsync();
    await testConn.CloseAsync();
    logger.LogInformation("Database connection test succeeded.");
}
catch (Exception ex)
{
    // Log completo para diagnóstico (incluye InnerException)
    logger.LogError(ex, "Database connection test failed.\nConnectionString: {ConnectionString}", finalConnectionString);

    // También escribir en consola para visibilidad inmediata
    Console.WriteLine($"Database connection test failed: {ex}");
    // Si prefieres detener la aplicación cuando falle la conexión, descomenta la siguiente línea
    // throw;
}

// ?? Middleware de desarrollo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "UESAN Ecommerce API v1");
        c.RoutePrefix = string.Empty; // Esto hace que Swagger se abra en la raíz: http://localhost:5231/
    });
}

// ?? Seguridad y control de acceso
app.UseCors("AllowAll");
app.UseAuthorization();

// ?? Mapeo de controladores
app.MapControllers();

// ?? Ejecutar la aplicación
app.Run();
