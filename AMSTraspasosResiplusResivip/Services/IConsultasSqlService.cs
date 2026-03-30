using System.Collections.Generic;
using System.Threading.Tasks;

namespace AMSTraspasosResiplusResivip.Services;

public interface IConsultasSqlService {
    // Métodos de lectura de archivos
    IEnumerable<string> ObtenerNombresDeConsultas();
    Task<string?> ObtenerContenidoConsultaAsync(string nombreArchivo);

    // Métodos de gestión (Los que daban error)
    Task GuardarArchivoAsync(string nombre, string contenido);
    void EliminarArchivo(string nombre);

    // Métodos de compatibilidad (los que pide el controlador antiguo)
    Task CrearArchivoAsync(string nombre, string contenido);
    Task ActualizarArchivoAsync(string actual, string nuevo, string contenido);
    bool BorrarArchivo(string nombreArchivo);

    // Métodos de SQL
    Task<List<Dictionary<string, object>>> EjecutarConsultaRawAsync(string sql, string dbName);
    Task<List<string>> ObtenerTodasLasBasesDeDatosAsync();
    Task<List<string>> LeerAsociacionesAsync();
    Task GuardarAsociacionesAsync(List<string> asociaciones);

    // Este método es el que usaremos para lanzar el SQL con origen y destino
    Task<ResultadoTraspaso> EjecutarTraspasoAsync(string nombreScript, string dbOrigen, string dbDestino);
}