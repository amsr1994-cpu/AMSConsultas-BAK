using AMSTraspasosResiplusResivip.Data;

namespace AMSTraspasosResiplusResivip.Repositories;

public class UnitOfWork : IUnitOfWork {
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context) {
        _context = context;
        // Aquí inicializarías tus repositorios específicos
        // Usuarios = new UsuarioRepository(_context);
    }

    public async Task<int> CompleteAsync() {
        return await _context.SaveChangesAsync();
    }

    public void Dispose() {
        _context.Dispose();
    }
}