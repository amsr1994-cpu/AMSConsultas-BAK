using ALOControlEstadistica.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Una sola política de CORS clara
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

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// 2. Usar la política justo aquí, antes de las rutas
app.UseCors("Open");

if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

// Eliminamos los UseCors repetidos del final
app.UseAuthorization();
app.MapControllers();

app.Run();
