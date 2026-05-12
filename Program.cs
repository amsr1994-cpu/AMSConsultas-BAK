using ALOControlEstadistica.Interfaces;
using ALOControlEstadistica.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

var builder = WebApplication.CreateBuilder(args);

// --- 1. CONFIGURACIÓN DE SERVICIOS (El "Builder") ---

builder.Services.AddCors(options => {
    options.AddPolicy("Open", policy => {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddDbContext<ALOControlEstadistica.Data.ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ALOControlEstadistica.Repositories.ILecturaRepository, ALOControlEstadistica.Repositories.LecturaRepository>();
builder.Services.AddScoped<ALOControlEstadistica.UnitOfWork.IUnitOfWork, ALOControlEstadistica.UnitOfWork.UnitOfWork>();
builder.Services.AddScoped<ALOControlEstadistica.Services.ILecturaService, ALOControlEstadistica.Services.LecturaService>();
builder.Services.AddScoped<IKpiService, LecturaService>();
builder.Services.AddScoped<IPanelService, PanelService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<IDbConnection>(sp =>
    new SqlConnection(builder.Configuration.GetConnectionString("CloudConnection")));
// Configuración de JSON para evitar referencias cíclicas (el arreglo de los $id)
builder.Services.AddControllers()
    .AddJsonOptions(options => {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// ESTA LÍNEA ES CLAVE: Crea la aplicación
var app = builder.Build();

// --- 2. CONFIGURACIÓN DEL PIPELINE (El "App") ---

// Usar la política CORS justo aquí
app.UseCors("Open");

if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

app.Run();