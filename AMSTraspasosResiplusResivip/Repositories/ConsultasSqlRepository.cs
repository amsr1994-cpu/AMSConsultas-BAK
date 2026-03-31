using AMSTraspasosResiplusResivip.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AMSTraspasosResiplusResivip.Repositories;

public class ConsultasSqlRepository : IConsultasSqlRepository {
    private readonly string _sqlFolderPath;
    private readonly ApplicationDbContext _context;

    public ConsultasSqlRepository(ApplicationDbContext context) {
        _context = context;
        // Definimos la ruta física donde se almacenan los archivos .sql
        _sqlFolderPath = Path.Combine(Directory.GetCurrentDirectory(), "SqlFiles");

        // Creamos la carpeta si no existe para evitar errores de IO
        if (!Directory.Exists(_sqlFolderPath)) {
            Directory.CreateDirectory(_sqlFolderPath);
        }
    }

    // --- GESTIÓN DE ARCHIVOS SQL EN DISCO ---

    public IEnumerable<string> GetSqlFileNames() {
        var files = Directory.GetFiles(_sqlFolderPath, "*.sql");
        return files.Select(Path.GetFileName)!;
    }

    public async Task<string?> GetSqlFileContentAsync(string fileName) {
        var filePath = Path.Combine(_sqlFolderPath, fileName);
        if (!File.Exists(filePath)) return null;
        return await File.ReadAllTextAsync(filePath);
    }

    public async Task GuardarArchivoAsync(string nombre, string contenido) {
        var path = Path.Combine(_sqlFolderPath, nombre);
        await File.WriteAllTextAsync(path, contenido);
    }

    public async Task EditarArchivoAsync(string nombreActual, string nuevoNombre, string contenido) {
        var pathActual = Path.Combine(_sqlFolderPath, nombreActual);
        var pathNuevo = Path.Combine(_sqlFolderPath, nuevoNombre);

        // Si el usuario renombró el archivo, movemos el original al nuevo nombre
        if (nombreActual != nuevoNombre && File.Exists(pathActual)) {
            File.Move(pathActual, pathNuevo);
        }

        // Actualizamos el contenido
        await File.WriteAllTextAsync(pathNuevo, contenido);
    }

    public bool EliminarArchivo(string nombre) {
        var path = Path.Combine(_sqlFolderPath, nombre);
        if (File.Exists(path)) {
            File.Delete(path);
            return true;
        }
        return false;
    }

    // --- EJECUCIÓN DE SQL DINÁMICO CON DAPPER ---

    /// <summary>
    /// Crea una conexión dinámica a SQL Server basada en los parámetros recibidos.
    /// </summary>
    public async Task<IEnumerable<dynamic>> ExecuteRawSqlAsync(string sql, string dbName, string ruta, int timeout) {

        // 1. Configuramos el constructor de la cadena de conexión
        var builder = new SqlConnectionStringBuilder {
            DataSource = ruta,             // El servidor IP o Nombre (ej: PROTOMK2)
            InitialCatalog = dbName,       // La base de datos de contexto
            UserID = "sa",                 // Credenciales fijas (puedes moverlas a appsettings si quieres)
            Password = "Amsystem_12345",
            ConnectTimeout = timeout,      // Tiempo de espera para establecer la conexión
            TrustServerCertificate = true  // Necesario para conexiones locales sin SSL configurado
        };

        // 2. Usamos Dapper sobre la conexión dinámica
        using (var connection = new SqlConnection(builder.ConnectionString)) {
            // Abrimos la conexión de forma asíncrona
            await connection.OpenAsync();

            // 3. Ejecutamos la consulta
            // IMPORTANTE: 'commandTimeout' le dice a SQL cuánto tiempo esperar la ejecución del script
            // antes de abortar. Esto es vital para traspasos pesados.
            return await connection.QueryAsync(sql, commandTimeout: timeout);
        }
    }
}