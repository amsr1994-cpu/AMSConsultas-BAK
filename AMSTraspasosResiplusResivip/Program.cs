using AMSTraspasosResiplusResivip.Data;
using AMSTraspasosResiplusResivip.Repositories;
using AMSTraspasosResiplusResivip.Services;     
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. LEER LA CADENA DEL WEB.CONFIG
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// 2. CONFIGURAR ENTITY FRAMEWORK
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 3. REGISTRO DE TUS CAPAS (Inyección de Dependencias)
// Esto es vital para que el Controlador pueda usar el Servicio y el Repositorio
builder.Services.AddScoped<IConsultasSqlRepository, ConsultasSqlRepository>();
builder.Services.AddScoped<IConsultasSqlService, ConsultasSqlService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddCors(options => {
    options.AddPolicy("PermitirTodo", policy => {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// Configurar el pipeline de HTTP
if (app.Environment.IsDevelopment()) {
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("PermitirTodo");
app.UseAuthorization();
app.MapControllers();

app.Run();