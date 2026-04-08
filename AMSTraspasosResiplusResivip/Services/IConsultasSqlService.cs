using AMSTraspasosResiplusResivip.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AMSTraspasosResiplusResivip.Services;

public interface IConsultasSqlService {
    // --- GESTIÓN DE ARCHIVOS SQL ---
    IEnumerable<string> ObtenerNombresDeConsultas();
    Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo);
    Task GuardarArchivoAsync(string nombre, string contenido);
    void EliminarArchivo(string nombre);
    Task<List<string>> LeerAsociacionesAsync();
    Task GuardarAsociacionesAsync(List<string> asociaciones);

    // --- CONFIGURACIÓN DE BINARIOS ---
    Task<List<string>> LeerConfigTablasBinariasAsync();
    Task GuardarConfigTablasBinariasAsync(List<string> lineas);

    // --- MOTORES DE TRASPASO ---
    Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino, string ruta, int timeout);

    // NUEVO: Firma para el traspaso de Fotos y Documentos
    Task<ResultadoTraspaso> EjecutarTraspasoBinarioAsync(string servidor, string dbVipPrincipal, string dbVipDocumentos);

    // --- CONSULTAS Y EXPLORACIÓN DE DATOS ---
    Task<List<Dictionary<string, object>>> EjecutarConsultaRawAsync(string sql, string dbName, string ruta, int timeout);
    Task<List<string>> ObtenerTodasLasBasesDeDatosAsync(string ruta);
    Task<List<string>> ObtenerTablasAsync(string dbName, string ruta);
    Task<PagedResult> ObtenerDatosTablaPaginadosAsync(string dbName, string tableName, string ruta, int page, int pageSize, Dictionary<string, string> filters);

    // --- COMPATIBILIDAD ---
    Task CrearArchivoAsync(string nombre, string contenido);
    bool BorrarArchivo(string nombreArchivo);
    Task ActualizarArchivoAsync(string actual, string nuevo, string contenido);
    Task<List<Dictionary<string, object>>> ObtenerDatosTablaAsync(string dbName, string tableName, string ruta);
}