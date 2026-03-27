using ALOControlEstadistica.Models;
using Microsoft.EntityFrameworkCore;

namespace ALOControlEstadistica.Data {
    public class ApplicationDbContext : DbContext {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) {
        }

        // Esta propiedad representa la tabla en la BD
        public DbSet<LecturaKpi> LecturasKpi { get; set; }
    }
}