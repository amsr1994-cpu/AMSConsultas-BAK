namespace AMSTraspasosResiplusResivip.Repositories;

public interface IUnitOfWork : IDisposable {
    // Aquí puedes añadir repositorios específicos si los tienes
    // Por ejemplo, si tuvieras un IUsuarioRepository:
    // IUsuarioRepository Usuarios { get; }

    // Método para guardar todos los cambios en la base de datos
    Task<int> CompleteAsync();
}