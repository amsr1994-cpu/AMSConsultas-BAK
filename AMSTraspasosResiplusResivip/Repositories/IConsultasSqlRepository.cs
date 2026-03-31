using System.Collections.Generic;
using System.Threading.Tasks;

namespace AMSTraspasosResiplusResivip.Repositories;

public interface IConsultasSqlRepository {

    // --- GESTIÓN DE ARCHIVOS FÍSICOS (.sql) ---

    /// <summary>
    /// Obtiene la lista de nombres de archivos .sql disponibles en la carpeta del servidor.
    /// </summary>
    IEnumerable<string> GetSqlFileNames();

    /// <summary>
    /// Lee el contenido de texto de un archivo SQL específico.
    /// </summary>
    Task<string?> GetSqlFileContentAsync(string fileName);

    /// <summary>
    /// Guarda un nuevo archivo .sql en el disco del servidor.
    /// </summary>
    Task GuardarArchivoAsync(string nombre, string contenido);

    /// <summary>
    /// Permite renombrar un archivo y actualizar su contenido de forma simultánea.
    /// </summary>
    Task EditarArchivoAsync(string nombreActual, string nuevoNombre, string contenido);

    /// <summary>
    /// Elimina un archivo .sql físicamente. Devuelve true si la operación fue exitosa.
    /// </summary>
    bool EliminarArchivo(string nombre);


    // --- EJECUCIÓN DE SQL DINÁMICO (DAPPER) ---

    /// <summary>
    /// EJECUCIÓN CRÍTICA: Ejecuta una sentencia SQL usando una conexión dinámica.
    /// </summary>
    /// <param name="sql">El script SQL a ejecutar.</param>
    /// <param name="dbName">Nombre de la base de datos de destino (Initial Catalog).</param>
    /// <param name="ruta">IP o Nombre del servidor SQL (Data Source).</param>
    /// <param name="timeout">Tiempo de espera para la conexión y ejecución en segundos.</param>
    /// <returns>Una lista de objetos dinámicos con los resultados.</returns>
    Task<IEnumerable<dynamic>> ExecuteRawSqlAsync(string sql, string dbName, string ruta, int timeout);
}