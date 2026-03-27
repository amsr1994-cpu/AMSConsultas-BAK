using ALOControlEstadistica.Data;
using Microsoft.EntityFrameworkCore;

namespace ALOControlEstadistica.Repositories {
    public class LecturaRepository : ILecturaRepository {
        private readonly ApplicationDbContext _context;

        // Le damos al mozo la llave del almacén (el Context)
        public LecturaRepository(ApplicationDbContext context) {
            _context = context;
        }

        public async Task<int> GetTotalLecturasAsync() {
            // El mozo va a la tabla y cuenta cuántas filas hay
            return await _context.LecturasKpi.CountAsync();
        }
    }
}