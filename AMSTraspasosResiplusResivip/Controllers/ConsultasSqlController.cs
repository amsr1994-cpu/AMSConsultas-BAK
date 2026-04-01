using AMSTraspasosResiplusResivip.Models;
using AMSTraspasosResiplusResivip.Services;
using Microsoft.AspNetCore.Mvc;

namespace AMSTraspasosResiplusResivip.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConsultasSqlController : ControllerBase {
    private readonly IConsultasSqlService _service;

    public ConsultasSqlController(IConsultasSqlService service) {
        _service = service;
    }

    // ==========================================
    // --- GESTIÓN DE ARCHIVOS SQL (SCRIPTS) ---
    // ==========================================

    [HttpGet]
    public IActionResult Get() {
        var archivos = _service.ObtenerNombresDeConsultas();
        return Ok(archivos);
    }

    [HttpGet("contenido/{nombreArchivo}")]
    public async Task<IActionResult> GetContenido(string nombreArchivo) {
        var contenido = await _service.ObtenerContenidoConsultaAsync(nombreArchivo);
        if (contenido == null) return NotFound();
        return Ok(new { Contenido = contenido });
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ScriptRequest request) {
        if (request == null || string.IsNullOrWhiteSpace(request.Nombre))
            return BadRequest("Datos no válidos.");

        await _service.GuardarArchivoAsync(request.Nombre, request.Contenido);
        return Ok();
    }

    [HttpDelete("{nombre}")]
    public IActionResult Eliminar(string nombre) {
        try {
            _service.EliminarArchivo(nombre);
            return Ok();
        } catch (Exception ex) {
            return NotFound(ex.Message);
        }
    }

    // ==========================================
    // --- EXPLORADOR DE DATOS (NUEVA TAREA) ---
    // ==========================================

    /// <summary>
    /// Lista las bases de datos disponibles en un servidor específico.
    /// </summary>
    [HttpGet("databases")]
    public async Task<IActionResult> GetDatabases([FromQuery] string ruta = "localhost") {
        try {
            var dbs = await _service.ObtenerTodasLasBasesDeDatosAsync(ruta);
            return Ok(dbs);
        } catch (Exception ex) {
            return BadRequest($"Error al listar BBDD en {ruta}: {ex.Message}");
        }
    }

    /// <summary>
    /// Lista las tablas de una base de datos seleccionada.
    /// </summary>
    [HttpGet("tables")]
    public async Task<IActionResult> GetTables([FromQuery] string dbName, [FromQuery] string ruta)
        => Ok(await _service.ObtenerTablasAsync(dbName, ruta));

    /// <summary>
    /// OBTIENE DATOS PAGINADOS Y FILTRADOS (MÁXIMA EFICIENCIA).
    /// Este es el endpoint que usa OFFSET/FETCH para no saturar la red ni la memoria.
    /// </summary>
    [HttpGet("table-data-paged")]
    public async Task<IActionResult> GetTableDataPaged(
    [FromQuery] string dbName,
    [FromQuery] string tableName,
    [FromQuery] string ruta,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 25,
    [FromQuery] string filtersJson = "{}")
{
        try {
            var safeJson = filtersJson ?? "{}";
            var filters = System.Text.Json.JsonSerializer
                .Deserialize<Dictionary<string, string>>(safeJson)
                ?? new Dictionary<string, string>();

            var result = await _service.ObtenerDatosTablaPaginadosAsync(dbName, tableName, ruta, page, pageSize, filters);
            return Ok(result);
        } catch (Exception ex) {
            return BadRequest(ex.Message);
        }
    }
    // ==========================================
    // --- EJECUCIÓN Y TRASPASOS ---
    // ==========================================

    [HttpPost("ejecutar")]
    public async Task<IActionResult> Ejecutar([FromBody] EjecutarSqlRequest request) {
        try {
            if (request == null || string.IsNullOrWhiteSpace(request.Sql))
                return BadRequest("SQL vacío.");

            var resultados = await _service.EjecutarConsultaRawAsync(
                request.Sql,
                request.BaseDatos,
                request.Ruta,
                request.Timeout
            );
            return Ok(resultados);
        } catch (Exception ex) {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("ejecutar-traspaso")]
    public async Task<IActionResult> LanzarTraspaso([FromBody] TraspasoRequest req) {
        try {
            if (req == null || string.IsNullOrEmpty(req.Nombre))
                return BadRequest("Datos de traspaso incompletos.");

            var resultado = await _service.EjecutarTraspasoAsync(
                req.Nombre,
                req.Origen,
                req.Destino,
                req.Ruta,
                req.Timeout
            );

            if (resultado.Exito) return Ok(resultado);
            return BadRequest(resultado.Mensaje);
        } catch (Exception ex) {
            return StatusCode(500, $"Error interno: {ex.Message}");
        }
    }

    // ==========================================
    // --- ASOCIACIONES (AUTOGUARDADO) ---
    // ==========================================

    [HttpGet("asociaciones")]
    public async Task<ActionResult<List<string>>> GetAsociaciones() {
        try {
            var asociaciones = await _service.LeerAsociacionesAsync();
            return Ok(asociaciones);
        } catch (Exception ex) {
            return StatusCode(500, $"Error al leer asociaciones: {ex.Message}");
        }
    }

    [HttpPost("asociaciones")]
    public async Task<IActionResult> SaveAsociaciones([FromBody] List<string> asociaciones) {
        try {
            if (asociaciones == null) return BadRequest("La lista no puede ser nula.");
            await _service.GuardarAsociacionesAsync(asociaciones);
            return Ok(new { mensaje = "Asociaciones guardadas correctamente." });
        } catch (Exception ex) {
            return StatusCode(500, $"Error al guardar asociaciones: {ex.Message}");
        }
    }

    [HttpGet("config-tablas-binarias")]
    public async Task<IActionResult> GetConfigBinarios() {
        try {
            var datos = await _service.LeerConfigTablasBinariasAsync();
            return Ok(datos);
        } catch (Exception ex) {
            return StatusCode(500, $"Error al leer config binaria: {ex.Message}");
        }
    }

    [HttpPost("config-tablas-binarias")]
    public async Task<IActionResult> SaveConfigBinarios([FromBody] List<string> datos) {
        try {
            if (datos == null) return BadRequest("Lista no válida.");
            await _service.GuardarConfigTablasBinariasAsync(datos);
            return Ok(new { mensaje = "Configuración binaria guardada." });
        } catch (Exception ex) {
            return StatusCode(500, $"Error al guardar config binaria: {ex.Message}");
        }
    }
}

// --- DTOs (Data Transfer Objects) ---

public class ScriptRequest {
    public string Nombre { get; set; } = "";
    public string Contenido { get; set; } = "";
}

public class EjecutarSqlRequest {
    public string Sql { get; set; } = "";
    public string BaseDatos { get; set; } = "";
    public string Ruta { get; set; } = "localhost";
    public int Timeout { get; set; } = 30;
}