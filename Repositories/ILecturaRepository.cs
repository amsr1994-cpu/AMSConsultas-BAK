namespace ALOControlEstadistica.Repositories {
    public interface ILecturaRepository {
        // El contrato dice que este repositorio debe saber devolver un número entero (el total)
        Task<int> GetTotalLecturasAsync();
    }
}