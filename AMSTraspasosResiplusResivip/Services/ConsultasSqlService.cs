using AMSTraspasosResiplusResivip.Models;
using AMSTraspasosResiplusResivip.Repositories;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data;

namespace AMSTraspasosResiplusResivip.Services;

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

    // ============================================================
    // --- MÉTODOS DE COMPATIBILIDAD (Solución errores CS0535) ---
    // ============================================================

    public async Task CrearArchivoAsync(string nombre, string contenido)
        => await GuardarArchivoAsync(nombre, contenido);

    public bool BorrarArchivo(string nombreArchivo) {
        EliminarArchivo(nombreArchivo);
        return true;
    }

    public async Task ActualizarArchivoAsync(string actual, string nuevo, string contenido)
        => await _repository.EditarArchivoAsync(actual, nuevo, contenido);

    /// <summary>
    /// Recupera los primeros 100 registros de una tabla (usado por el explorador).
    /// </summary>
    public async Task<List<Dictionary<string, object?>>> ObtenerDatosTablaAsync(string dbName, string tableName, string ruta) {
        string sql = $"SELECT TOP 100 * FROM [{tableName}]";
        return await EjecutarConsultaRawAsync(sql, dbName, ruta, 30);
    }

    public async Task<List<string>> ObtenerTablasAsync(string dbName, string ruta) {
        string sql = "SELECT name FROM sys.tables ORDER BY name";
        var res = await EjecutarConsultaRawAsync(sql, dbName, ruta, 30);
        return res.Select(r => r.Values.First()?.ToString() ?? "").ToList();
    }

    // ============================================================
    // --- GESTIÓN DE CONFIGURACIÓN (ARCHIVOS TXT) ---
    // ============================================================

    public async Task<List<string>> LeerAsociacionesAsync() {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        if (!File.Exists(rutaAsoc)) return new List<string>();
        return (await File.ReadAllLinesAsync(rutaAsoc)).ToList();
    }

    public async Task GuardarAsociacionesAsync(List<string> asociaciones) {
        string rutaAsoc = Path.Combine(_rutaScripts, "AsociacionConsultas.txt");
        await File.WriteAllLinesAsync(rutaAsoc, asociaciones);
    }

    public async Task<List<string>> LeerConfigTablasBinariasAsync() {
        string rutaConfig = Path.Combine(_rutaScripts, "ConfigTablasBinarias.txt");
        if (!File.Exists(rutaConfig)) return new List<string>();
        return (await File.ReadAllLinesAsync(rutaConfig)).ToList();
    }

    public async Task GuardarConfigTablasBinariasAsync(List<string> lineas) {
        string rutaConfig = Path.Combine(_rutaScripts, "ConfigTablasBinarias.txt");
        await File.WriteAllLinesAsync(rutaConfig, lineas);
    }

    // ============================================================
    // --- MOTOR DE TRASPASO BINARIO Y SCRIPTS ---
    // ============================================================

    public async Task<ResultadoTraspaso> EjecutarTraspasoBinarioAsync(string servidor, string dbVipPrincipal, string dbVipDocumentos) {
        try {
            var configs = await LeerConfigTablasBinariasAsync();
            // Lógica pendiente de integración con las tablas finales de Resitevip
            return new ResultadoTraspaso { Exito = true, Mensaje = "Motor preparado.", Fecha = DateTime.Now.ToString("HH:mm:ss") };
        } catch (Exception ex) {
            return new ResultadoTraspaso { Exito = false, Mensaje = "Error: " + ex.Message };
        }
    }

    public async Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino, string ruta, int timeout) {
        try {
            string? sql = await ObtenerContenidoConsultaAsync(nombreScript);
            if (string.IsNullOrEmpty(sql)) throw new Exception("Script vacío o no encontrado.");
            sql = sql.Replace("{Origen}", dbOrigen).Replace("{Destino}", dbDestino);
            var datos = await _repository.ExecuteRawSqlAsync(sql, dbDestino, ruta, timeout);
            return new ResultadoTraspaso { Exito = true, Mensaje = "OK", FilasAfectadas = datos.Count(), Fecha = DateTime.Now.ToString("HH:mm:ss") };
        } catch (Exception ex) {
            return new ResultadoTraspaso { Exito = false, Mensaje = ex.Message };
        }
    }

    // ============================================================
    // --- MOTOR SQL RAW (Solución advertencia CS8604) ---
    // ============================================================

    /// <summary>
    /// Ejecuta SQL y maneja nulos de base de datos de forma segura.
    /// </summary>
    public async Task<List<Dictionary<string, object?>>> EjecutarConsultaRawAsync(string sql, string dbName, string ruta, int timeout) {
        var resultados = new List<Dictionary<string, object?>>();
        var builder = new SqlConnectionStringBuilder {
            DataSource = ruta,
            InitialCatalog = dbName,
            UserID = "sa",
            Password = "Amsystem_12345",
            ConnectTimeout = timeout,
            TrustServerCertificate = true
        };

        using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        using var command = new SqlCommand(sql, connection) { CommandTimeout = timeout };
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync()) {
            var fila = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++) {
                var valor = reader.GetValue(i);
                // IMPORTANTE: Manejamos DBNull para evitar la advertencia CS8604
                fila.Add(reader.GetName(i), valor == DBNull.Value ? null : valor);
            }
            resultados.Add(fila);
        }
        return resultados;
    }

    // ============================================================
    // --- EXPLORADOR DE DATOS Y REPOSITORIO ---
    // ============================================================

    public async Task<List<string>> ObtenerTodasLasBasesDeDatosAsync(string ruta) {
        var lista = new List<string>();
        string sql = "SELECT name FROM sys.databases WHERE database_id > 4 AND state = 0 ORDER BY name";
        var res = await EjecutarConsultaRawAsync(sql, "master", ruta, 10);
        foreach (var r in res) {
            var nombre = r.Values.First()?.ToString();
            if (nombre != null) lista.Add(nombre);
        }
        return lista;
    }

    public async Task<PagedResult> ObtenerDatosTablaPaginadosAsync(string dbName, string tableName, string ruta, int page, int pageSize, Dictionary<string, string> columnFilters) {
        var result = new PagedResult();
        int skip = (page - 1) * pageSize;
        string where = (columnFilters != null && columnFilters.Any())
            ? " WHERE " + string.Join(" AND ", columnFilters.Select(f => $"[{f.Key}] LIKE '%{f.Value}%'"))
            : "";

        var total = await EjecutarConsultaRawAsync($"SELECT COUNT(*) FROM [{tableName}] {where}", dbName, ruta, 30);
        result.TotalItems = Convert.ToInt32(total[0].Values.First());

        string sql = $"SELECT * FROM [{tableName}] {where} ORDER BY (SELECT NULL) OFFSET {skip} ROWS FETCH NEXT {pageSize} ROWS ONLY";
        result.Items = await EjecutarConsultaRawAsync(sql, dbName, ruta, 30);
        return result;
    }

    public IEnumerable<string> ObtenerNombresDeConsultas() => _repository.GetSqlFileNames();
    public async Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo) => await _repository.GetSqlFileContentAsync(nombreArchivo);
    public async Task GuardarArchivoAsync(string nombre, string contenido) => await _repository.GuardarArchivoAsync(nombre, contenido);
    public void EliminarArchivo(string nombre) => _repository.EliminarArchivo(nombre);
}