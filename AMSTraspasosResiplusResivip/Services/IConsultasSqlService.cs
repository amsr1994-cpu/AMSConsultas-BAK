using AMSTraspasosResiplusResivip.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AMSTraspasosResiplusResivip.Services;

public interface IConsultasSqlService {
    // Gestión de archivos
    IEnumerable<string> ObtenerNombresDeConsultas();
    Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo);
    Task GuardarArchivoAsync(string nombre, string contenido);
    void EliminarArchivo(string nombre);

    // Asociaciones
    Task<List<string>> LeerAsociacionesAsync();
    Task GuardarAsociacionesAsync(List<string> asociaciones);

    // --- MÉTODOS CRÍTICOS (Deben tener estos parámetros exactos) ---

    // 1. Ejecutar el traspaso (el que llama el controlador)
    Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino, string ruta, int timeout);

    // 2. Ejecutar consultas sueltas
    Task<List<Dictionary<string, object>>> EjecutarConsultaRawAsync(string sql, string dbName, string ruta, int timeout);

    // 3. Listar bases de datos de un servidor específico
    Task<List<string>> ObtenerTodasLasBasesDeDatosAsync(string ruta);

    // Método para obtener datos paginados de una tabla (usado por el controlador)
    Task<PagedResult> ObtenerDatosTablaPaginadosAsync(string dbName, string tableName, string ruta, int page, int pageSize, Dictionary<string, string> filters);

    // Métodos de compatibilidad (opcionales según tu código anterior)
    Task CrearArchivoAsync(string nombre, string contenido);
    bool BorrarArchivo(string nombreArchivo);
    Task ActualizarArchivoAsync(string actual, string nuevo, string contenido);
    Task<List<string>> ObtenerTablasAsync(string dbName, string ruta);
    Task<List<Dictionary<string, object>>> ObtenerDatosTablaAsync(string dbName, string tableName, string ruta);

    // Gestión de configuración para tablas con objetos serializados (Fotos/Docs)
    Task<List<string>> LeerConfigTablasBinariasAsync();
    Task GuardarConfigTablasBinariasAsync(List<string> lineas);
}