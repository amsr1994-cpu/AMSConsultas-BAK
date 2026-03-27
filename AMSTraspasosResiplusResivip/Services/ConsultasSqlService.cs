using AMSTraspasosResiplusResivip.Repositories;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.IO;

namespace AMSTraspasosResiplusResivip.Services;

public class ConsultasSqlService : IConsultasSqlService {
    private readonly IConsultasSqlRepository _repository;
    private readonly string _rutaScripts;

    public ConsultasSqlService(IConsultasSqlRepository repository) {
        _repository = repository;
        // Definimos la ruta
        _rutaScripts = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "scripts");

        if (!Directory.Exists(_rutaScripts)) {
            Directory.CreateDirectory(_rutaScripts);
        }
    }

    // --- CAMBIO CLAVE: Leer directamente de la carpeta, no del repository ---
    public IEnumerable<string> ObtenerNombresDeConsultas() {
        if (!Directory.Exists(_rutaScripts)) return new List<string>();

        // Buscamos todos los archivos .sql en la carpeta scripts
        return Directory.GetFiles(_rutaScripts, "*.sql")
                        .Select(Path.GetFileName)
                        .ToList()!;
    }

    // --- CAMBIO CLAVE: Leer el contenido directamente del archivo ---
    public async Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo) {
        string rutaFull = Path.Combine(_rutaScripts, nombreArchivo);
        if (File.Exists(rutaFull)) {
            return await File.ReadAllTextAsync(rutaFull);
        }
        return null;
    }

    public async Task GuardarArchivoAsync(string nombre, string contenido) {
        if (!nombre.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            nombre += ".sql";

        string rutaFull = Path.Combine(_rutaScripts, nombre);
        await File.WriteAllTextAsync(rutaFull, contenido);
    }

    public void EliminarArchivo(string nombre) {
        if (string.IsNullOrEmpty(nombre)) return;
        string rutaFull = Path.Combine(_rutaScripts, nombre);
        if (File.Exists(rutaFull)) {
            File.Delete(rutaFull);
        }
    }

    // --- EL RESTO DEL CÓDIGO SE MANTIENE IGUAL ---

    public async Task<List<Dictionary<string, object>>> EjecutarConsultaRawAsync(string sql, string dbName) {
        var resultados = new List<Dictionary<string, object>>();
        string connectionString = $"Server=PROTOMK2;Database={dbName};User Id=sa;Password=Amsystem_12345;TrustServerCertificate=True;";

        using (var connection = new SqlConnection(connectionString)) {
            await connection.OpenAsync();
            using (var command = new SqlCommand(sql, connection)) {
                using (var reader = await command.ExecuteReaderAsync()) {
                    while (await reader.ReadAsync()) {
                        var fila = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++) {
                            fila.Add(reader.GetName(i), reader.GetValue(i));
                        }
                        resultados.Add(fila);
                    }
                }
            }
        }
        return resultados;
    }

    public async Task<List<string>> ObtenerTodasLasBasesDeDatosAsync() {
        var listaDbs = new List<string>();
        string connectionString = $"Server=PROTOMK2;Database=master;User Id=sa;Password=Amsystem_12345;TrustServerCertificate=True;";

        using (var connection = new SqlConnection(connectionString)) {
            await connection.OpenAsync();
            string sql = "SELECT name FROM sys.databases WHERE database_id > 4 AND state = 0 ORDER BY name";
            using (var command = new SqlCommand(sql, connection)) {
                using (var reader = await command.ExecuteReaderAsync()) {
                    while (await reader.ReadAsync()) {
                        listaDbs.Add(reader.GetString(0));
                    }
                }
            }
        }
        return listaDbs;
    }

    public async Task CrearArchivoAsync(string nombre, string contenido) => await GuardarArchivoAsync(nombre, contenido);
    public bool BorrarArchivo(string nombreArchivo) { EliminarArchivo(nombreArchivo); return true; }

    public async Task ActualizarArchivoAsync(string actual, string nuevo, string contenido) {
        if (actual != nuevo) {
            EliminarArchivo(actual);
        }
        await GuardarArchivoAsync(nuevo, contenido);
    }
}