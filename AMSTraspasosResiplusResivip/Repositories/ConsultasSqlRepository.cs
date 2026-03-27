using AMSTraspasosResiplusResivip.Data; // Ajusta esto al nombre de tu carpeta Data
using Dapper;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AMSTraspasosResiplusResivip.Repositories;

public class ConsultasSqlRepository : IConsultasSqlRepository {
    private readonly string _sqlFolderPath;
    private readonly ApplicationDbContext _context;

    public ConsultasSqlRepository(ApplicationDbContext context) {
        _context = context;
        _sqlFolderPath = Path.Combine(Directory.GetCurrentDirectory(), "SqlFiles");

        if (!Directory.Exists(_sqlFolderPath)) Directory.CreateDirectory(_sqlFolderPath);
    }

    public IEnumerable<string> GetSqlFileNames() {
        var files = Directory.GetFiles(_sqlFolderPath, "*.sql");
        return files.Select(Path.GetFileName)!;
    }

    public async Task<string?> GetSqlFileContentAsync(string fileName) {
        var filePath = Path.Combine(_sqlFolderPath, fileName);
        if (!File.Exists(filePath)) return null;
        return await File.ReadAllTextAsync(filePath);
    }

    public async Task<IEnumerable<dynamic>> ExecuteRawSqlAsync(string sql) {
        // Obtenemos la conexión que configuramos en el web.config a través del DbContext
        var connection = _context.Database.GetDbConnection();

        // Si la conexión está cerrada, Dapper la abre por nosotros
        return await connection.QueryAsync(sql);
    }
    // 1. POST: Guardar un nuevo archivo en el disco
    public async Task GuardarArchivoAsync(string nombre, string contenido) {
        var path = Path.Combine(_sqlFolderPath, nombre);
        await File.WriteAllTextAsync(path, contenido);
    }

    // 2. PUT: Editar nombre y contenido
    public async Task EditarArchivoAsync(string nombreActual, string nuevoNombre, string contenido) {
        var pathActual = Path.Combine(_sqlFolderPath, nombreActual);
        var pathNuevo = Path.Combine(_sqlFolderPath, nuevoNombre);

        // Si el usuario cambió el nombre, renombramos el archivo físicamente
        if (nombreActual != nuevoNombre && File.Exists(pathActual)) {
            File.Move(pathActual, pathNuevo);
        }

        // Sobrescribimos el contenido con la nueva versión
        await File.WriteAllTextAsync(pathNuevo, contenido);
    }

    // 3. DELETE: Eliminar el archivo
    public bool EliminarArchivo(string nombre) {
        var path = Path.Combine(_sqlFolderPath, nombre);
        if (File.Exists(path)) {
            File.Delete(path);
            return true; // Borrado con éxito
        }
        return false; // El archivo no existía
    }
}