using ALOControlEstadistica.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuración de la conexión a la Base de Datos
builder.Services.AddDbContext<ALOControlEstadistica.Data.ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ALOControlEstadistica.Repositories.ILecturaRepository, ALOControlEstadistica.Repositories.LecturaRepository>();
builder.Services.AddScoped<ALOControlEstadistica.UnitOfWork.IUnitOfWork, ALOControlEstadistica.UnitOfWork.UnitOfWork>();
builder.Services.AddScoped<ALOControlEstadistica.Services.ILecturaService, ALOControlEstadistica.Services.LecturaService>();
// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Registramos la interfaz vinculada a su implementación
builder.Services.AddScoped<IKpiService, LecturaService>();

builder.Services.AddCors(options => {
    options.AddPolicy("AllowVue", policy => {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}
if (!app.Environment.IsDevelopment()) 
{ 
    app.UseHttpsRedirection(); 
}


app.UseCors("AllowVue");

app.UseAuthorization();

app.MapControllers();

app.UseCors(options => {
    options.AllowAnyOrigin();
    options.AllowAnyMethod();
    options.AllowAnyHeader();
    app.UseCors(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
});

app.Run();
