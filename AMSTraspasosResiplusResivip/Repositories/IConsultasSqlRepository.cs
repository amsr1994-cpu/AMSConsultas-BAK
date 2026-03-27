public interface IConsultasSqlRepository {
    IEnumerable<string> GetSqlFileNames();
    Task<string?> GetSqlFileContentAsync(string fileName);
    // Nuevo: Ejecutar el SQL y devolver una lista de objetos
    Task<IEnumerable<dynamic>> ExecuteRawSqlAsync(string sql);
    Task GuardarArchivoAsync(string nombre, string contenido);
    Task EditarArchivoAsync(string nombreActual, string nuevoNombre, string contenido);
    bool EliminarArchivo(string nombre);
}