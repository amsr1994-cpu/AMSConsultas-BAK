namespace ALOControlEstadistica.UnitOfWork {
    public interface IUnitOfWork : IDisposable {
        // Aquí listamos todos los mozos (repositorios) que el administrador tiene a su cargo
        Repositories.ILecturaRepository Lecturas { get; }

        // El botón de "Guardar todo" en la base de datos
        Task<int> CompleteAsync();
    }
}