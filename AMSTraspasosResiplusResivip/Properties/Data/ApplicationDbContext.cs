using AMSTraspasosResiplusResivip.Models; // Asegúrate de que este sea tu namespace
using Microsoft.EntityFrameworkCore;

namespace AMSTraspasosResiplusResivip.Data;

public class ApplicationDbContext : DbContext {
    // Este constructor permite que la configuración de 'Program.cs' 
    // pase la cadena de conexión del web.config a Entity Framework
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) {
    }

    // Aquí registras tus modelos como tablas de la BD
    public DbSet<Usuario> Usuarios { get; set; }
}