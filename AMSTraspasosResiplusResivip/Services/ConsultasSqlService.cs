using AMSTraspasosResiplusResivip.Models;
using AMSTraspasosResiplusResivip.Repositories;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace AMSTraspasosResiplusResivip.Services;

public class ConsultasSqlService : IConsultasSqlService {
    private readonly IConsultasSqlRepository _repository;
    private readonly string _rutaScripts;

    public ConsultasSqlService(IConsultasSqlRepository repository) {
        _repository = repository;
        // Definimos la carpeta local donde se guardan los archivos .sql y de configuración
        _rutaScripts = Path.Combine(Directory.GetCurrentDirectory(), "SqlFiles");

        if (!Directory.Exists(_rutaScripts)) {
            Directory.CreateDirectory(_rutaScripts);
        }
    }

    // ==========================================
    // --- GESTIÓN DE ARCHIVOS SQL (SCRIPTS) ---
    // ==========================================

    public IEnumerable<string> ObtenerNombresDeConsultas() => _repository.GetSqlFileNames();

    public async Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo)
      => await _repository.GetSqlFileContentAsync(nombreArchivo);

    public async Task GuardarArchivoAsync(string nombre, string contenido)
      => await _repository.GuardarArchivoAsync(nombre, contenido);

    public void EliminarArchivo(string nombre) => _repository.EliminarArchivo(nombre);

    // ==========================================
    // --- ASOCIACIONES (CONFIGURACIÓN) ---
    // ==========================================

    /// <summary>
    /// Lee el archivo de texto donde se guardan las relaciones Script|Origen|Destino para traspasos.
    /// </summary>
    public async Task<List<string>> LeerAsociacionesAsync() {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        if (!File.Exists(rutaAsoc)) return new List<string>();
        var lineas = await File.ReadAllLinesAsync(rutaAsoc);
        return lineas.ToList();
    }

    /// <summary>
    /// Guarda la lista de asociaciones enviada desde la vista de traspasos.
    /// </summary>
    public async Task GuardarAsociacionesAsync(List<string> asociaciones) {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        await File.WriteAllLinesAsync(rutaAsoc, asociaciones);
    }

    // ==========================================
    // --- CONFIGURACIÓN TABLAS BINARIAS ---
    // ==========================================

    /// <summary>
    /// Lee la configuración de tablas que contienen objetos serializados (Fotos/Docs).
    /// </summary>
    public async Task<List<string>> LeerConfigTablasBinariasAsync() {
        string rutaConfig = Path.Combine(_rutaScripts, "ConfigTablasBinarias.txt");
        if (!File.Exists(rutaConfig)) return new List<string>();

        var lineas = await File.ReadAllLinesAsync(rutaConfig);
        return lineas.ToList();
    }

    /// <summary>
    /// Guarda la lista de tablas binarias configurada en la vista de parámetros.
    /// </summary>
    public async Task GuardarConfigTablasBinariasAsync(List<string> lineas) {
        string rutaConfig = Path.Combine(_rutaScripts, "ConfigTablasBinarias.txt");
        await File.WriteAllLinesAsync(rutaConfig, lineas);
    }

    // ==========================================
    // --- MOTOR DE EJECUCIÓN DINÁMICA ---
    // ==========================================

    /// <summary>
    /// Proceso de traspaso: Reemplaza tags dinámicos y ejecuta el script en el servidor destino.
    /// </summary>
    public async Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino, string ruta, int timeout) {
        try {
            string? sql = await ObtenerContenidoConsultaAsync(nombreScript);
            if (string.IsNullOrEmpty(sql)) throw new Exception("Script no encontrado.");

            sql = sql.Replace("{Origen}", dbOrigen).Replace("{Destino}", dbDestino);

            var datos = await _repository.ExecuteRawSqlAsync(sql, dbDestino, ruta, timeout);

            return new ResultadoTraspaso {
                Exito = true,
                Mensaje = $"Ejecutado con éxito en {ruta}",
                FilasAfectadas = datos.Count(),
                Fecha = DateTime.Now.ToString("HH:mm:ss")
            };
        } catch (Exception ex) {
            return new ResultadoTraspaso {
                Exito = false,
                Mensaje = "Error: " + ex.Message,
                Fecha = DateTime.Now.ToString("HH:mm:ss")
            };
        }
    }

    /// <summary>
    /// Ejecutor genérico de SQL: Abre una conexión limpia y devuelve una lista de diccionarios.
    /// </summary>
    public async Task<List<Dictionary<string, object>>> EjecutarConsultaRawAsync(string sql, string dbName, string ruta, int timeout) {
        var resultados = new List<Dictionary<string, object>>();

        var builder = new SqlConnectionStringBuilder {
            DataSource = ruta,
            InitialCatalog = dbName,
            UserID = "sa",
            Password = "Amsystem_12345",
            ConnectTimeout = timeout,
            TrustServerCertificate = true
        };

        using (var connection = new SqlConnection(builder.ConnectionString)) {
            await connection.OpenAsync();
            using (var command = new SqlCommand(sql, connection)) {
                command.CommandTimeout = timeout;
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

    // ==========================================
    // --- VISTA DATOS (EXPLORADOR) ---
    // ==========================================

    public async Task<List<string>> ObtenerTodasLasBasesDeDatosAsync(string ruta) {
        var listaDbs = new List<string>();
        var builder = new SqlConnectionStringBuilder {
            DataSource = ruta,
            InitialCatalog = "master",
            UserID = "sa",
            Password = "Amsystem_12345",
            TrustServerCertificate = true,
            ConnectTimeout = 10
        };

        using (var connection = new SqlConnection(builder.ConnectionString)) {
            await connection.OpenAsync();
            string sql = "SELECT name FROM sys.databases WHERE database_id > 4 AND state = 0 ORDER BY name";
            using (var command = new SqlCommand(sql, connection)) {
                using (var reader = await command.ExecuteReaderAsync()) {
                    while (await reader.ReadAsync()) listaDbs.Add(reader.GetString(0));
                }
            }
        }
        return listaDbs;
    }

    public async Task<List<string>> ObtenerTablasAsync(string dbName, string ruta) {
        string sql = "SELECT name FROM sys.tables ORDER BY name";
        var tablasRaw = await EjecutarConsultaRawAsync(sql, dbName, ruta, 30);
        return tablasRaw.Select(t => t.Values.First().ToString()).ToList()!;
    }

    public async Task<List<Dictionary<string, object>>> ObtenerDatosTablaAsync(string dbName, string tableName, string ruta) {
        string sql = $"SELECT TOP 100 * FROM [{tableName}]";
        return await EjecutarConsultaRawAsync(sql, dbName, ruta, 30);
    }

    /// <summary>
    /// Obtiene datos de forma paginada y con filtros múltiples por columna.
    /// </summary>
    public async Task<PagedResult> ObtenerDatosTablaPaginadosAsync(string dbName, string tableName, string ruta, int page, int pageSize, Dictionary<string, string> columnFilters) {
        var result = new PagedResult();
        int skip = (page - 1) * pageSize;

        // 1. CONSTRUIR CLÁUSULA WHERE DINÁMICA SEGÚN LOS FILTROS DE COLUMNA
        List<string> condiciones = new List<string>();
        if (columnFilters != null && columnFilters.Any()) {
            foreach (var filter in columnFilters) {
                if (!string.IsNullOrEmpty(filter.Value)) {
                    condiciones.Add($"[{filter.Key}] LIKE '%{filter.Value}%'");
                }
            }
        }

        string whereClause = condiciones.Any() ? " WHERE " + string.Join(" AND ", condiciones) : "";

        // 2. TOTAL REGISTROS (con filtros aplicados)
        string countSql = $"SELECT COUNT(*) FROM [{tableName}] {whereClause}";
        var totalRes = await EjecutarConsultaRawAsync(countSql, dbName, ruta, 30);
        result.TotalItems = Convert.ToInt32(totalRes[0].Values.First());

        // 3. OBTENER SEGMENTO DE DATOS (Paginación nativa SQL Server)
        string dataSql = $@"
        SELECT * FROM [{tableName}] {whereClause}
        ORDER BY (SELECT NULL) 
        OFFSET {skip} ROWS FETCH NEXT {pageSize} ROWS ONLY";

        result.Items = await EjecutarConsultaRawAsync(dataSql, dbName, ruta, 30);

        return result;
    }

    // ==========================================
    // --- COMPATIBILIDAD E INTERFAZ ---
    // ==========================================

    public async Task CrearArchivoAsync(string nombre, string contenido)
        => await GuardarArchivoAsync(nombre, contenido);

    public bool BorrarArchivo(string nombreArchivo) { EliminarArchivo(nombreArchivo); return true; }

    public async Task ActualizarArchivoAsync(string actual, string nuevo, string contenido)
        => await _repository.EditarArchivoAsync(actual, nuevo, contenido);
}