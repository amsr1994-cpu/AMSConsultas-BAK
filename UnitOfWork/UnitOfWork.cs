using ALOControlEstadistica.Data;
using ALOControlEstadistica.Repositories;

namespace ALOControlEstadistica.UnitOfWork {
    public class UnitOfWork : IUnitOfWork {
        private readonly ApplicationDbContext _context;

        // Aquí declaramos al mozo de lecturas
        public ILecturaRepository Lecturas { get; private set; }

        public UnitOfWork(ApplicationDbContext context) {
            _context = context;
            // Le asignamos el mozo real al administrador
            Lecturas = new LecturaRepository(_context);
        }

        public async Task<int> CompleteAsync() {
            // Este es el botón de "Guardar cambios"
            return await _context.SaveChangesAsync();
        }

        public void Dispose() {
            // Esto sirve para cerrar la conexión y limpiar la mesa cuando terminamos
            _context.Dispose();
        }
    }
}