using AMSTraspasosResiplusResivip.Repositories;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.IO;

namespace AMSTraspasosResiplusResivip.Services;

// Clase auxiliar para devolver los resultados del traspaso a Vue
public class ResultadoTraspaso {
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int FilasAfectadas { get; set; }
    public string Fecha { get; set; } = string.Empty;
}

public class ConsultasSqlService : IConsultasSqlService {
    private readonly IConsultasSqlRepository _repository;
    private readonly string _rutaScripts;

    public ConsultasSqlService(IConsultasSqlRepository repository) {
        _repository = repository;
        _rutaScripts = Path.Combine(Directory.GetCurrentDirectory(), "SqlFiles");

        if (!Directory.Exists(_rutaScripts)) {
            Directory.CreateDirectory(_rutaScripts);
        }
    }

    // --- GESTIÓN DE SCRIPTS SQL ---

    public IEnumerable<string> ObtenerNombresDeConsultas() {
        if (!Directory.Exists(_rutaScripts)) return new List<string>();
        return Directory.GetFiles(_rutaScripts, "*.sql")
                        .Select(Path.GetFileName)
                        .ToList()!;
    }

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

    // --- ASOCIACIONES (TRASPASOS) ---

    public async Task<List<string>> LeerAsociacionesAsync() {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        if (!File.Exists(rutaAsoc)) return new List<string>();
        var lineas = await File.ReadAllLinesAsync(rutaAsoc);
        return lineas.ToList();
    }

    public async Task GuardarAsociacionesAsync(List<string> asociaciones) {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        await File.WriteAllLinesAsync(rutaAsoc, asociaciones);
    }

    // --- MOTOR DE EJECUCIÓN DE TRASPASOS ---

    /// <summary>
    /// Ejecuta un script SQL reemplazando dinámicamente las bases de datos de origen y destino.
    /// </summary>
    public async Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino) {
        try {
            // 1. Obtener el contenido del script
            string? sql = await ObtenerContenidoConsultaAsync(nombreScript);
            if (string.IsNullOrEmpty(sql))
                throw new Exception("El script está vacío o no existe.");

            // 2. Reemplazo dinámico de variables en el SQL
            // Esto permite usar SELECT * FROM {Origen}.dbo.Tabla en el script .sql
            sql = sql.Replace("{Origen}", dbOrigen)
                     .Replace("{Destino}", dbDestino);

            // 3. Ejecutar contra la base de datos de Destino (o la que prefieras como contexto principal)
            var datos = await EjecutarConsultaRawAsync(sql, dbDestino);

            return new ResultadoTraspaso {
                Exito = true,
                Mensaje = "Ejecutado correctamente",
                FilasAfectadas = datos.Count,
                Fecha = DateTime.Now.ToString("HH:mm:ss")
            };
        } catch (Exception ex) {
            return new ResultadoTraspaso {
                Exito = false,
                Mensaje = "Error: " + ex.Message,
                FilasAfectadas = 0,
                Fecha = DateTime.Now.ToString("HH:mm:ss")
            };
        }
    }

    // --- EJECUCIÓN DE CONSULTAS RAW ---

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

    // --- MÉTODOS DE INTERFAZ ---
    public async Task CrearArchivoAsync(string nombre, string contenido) => await GuardarArchivoAsync(nombre, contenido);
    public bool BorrarArchivo(string nombreArchivo) { EliminarArchivo(nombreArchivo); return true; }
    public async Task ActualizarArchivoAsync(string actual, string nuevo, string contenido) {
        if (actual != nuevo) EliminarArchivo(actual);
        await GuardarArchivoAsync(nuevo, contenido);
    }
}