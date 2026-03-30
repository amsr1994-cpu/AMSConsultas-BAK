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

    // LISTAR SCRIPTS
    [HttpGet]
    public IActionResult Get() {
        var archivos = _service.ObtenerNombresDeConsultas();
        return Ok(archivos);
    }

    // LISTAR BBDD
    [HttpGet("databases")]
    public async Task<IActionResult> GetDatabases() {
        try {
            var dbs = await _service.ObtenerTodasLasBasesDeDatosAsync();
            return Ok(dbs);
        } catch (Exception ex) {
            return BadRequest($"Error al listar BBDD: {ex.Message}");
        }
    }

    // OBTENER CONTENIDO DE UN SCRIPT
    [HttpGet("contenido/{nombreArchivo}")]
    public async Task<IActionResult> GetContenido(string nombreArchivo) {
        var contenido = await _service.ObtenerContenidoConsultaAsync(nombreArchivo);
        if (contenido == null) return NotFound();

        return Ok(new { Contenido = contenido });
    }

    // GUARDAR O ACTUALIZAR (PUBLICA Y EDITA)
    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ScriptRequest request) {
        if (request == null || string.IsNullOrWhiteSpace(request.Nombre))
            return BadRequest("Datos no válidos.");

        await _service.GuardarArchivoAsync(request.Nombre, request.Contenido);
        return Ok();
    }

    // EJECUTAR SQL
    [HttpPost("ejecutar")]
    public async Task<IActionResult> Ejecutar([FromBody] EjecutarSqlRequest request) {
        try {
            if (request == null || string.IsNullOrWhiteSpace(request.Sql))
                return BadRequest("SQL vacío.");

            var resultados = await _service.EjecutarConsultaRawAsync(request.Sql, request.BaseDatos);
            return Ok(resultados);
        } catch (Exception ex) {
            return BadRequest(ex.Message);
        }
    }

    // ELIMINAR SCRIPT
    [HttpDelete("{nombre}")]
    public IActionResult Eliminar(string nombre) {
        try {
            _service.EliminarArchivo(nombre);
            return Ok();
        } catch (Exception ex) {
            return NotFound(ex.Message);
        }
    }

    // --- ENDPOINTS PARA ASOCIACIONES DE TRASPASO ---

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
    // --- NUEVO ENDPOINT PARA LANZAR TRASPASOS ---
    [HttpPost("ejecutar-traspaso")]
    public async Task<IActionResult> LanzarTraspaso([FromBody] TraspasoRequest req) {
        try {
            // Validamos que nos llegue información
            if (req == null || string.IsNullOrEmpty(req.Nombre))
                return BadRequest("Datos de traspaso incompletos.");

            // Llamamos al motor de ejecución del servicio que actualizamos antes
            var resultado = await _service.EjecutarTraspasoAsync(req.Nombre, req.Origen, req.Destino);

            // Si la ejecución fue bien (Exito = true), devolvemos un 200 OK
            if (resultado.Exito) {
                return Ok(resultado);
            } else {
                // Si el SQL falló por sintaxis o permisos, devolvemos el error específico
                return BadRequest(resultado.Mensaje);
            }
        } catch (Exception ex) {
            // Si algo explotó de forma inesperada (ej: servidor caído)
            return StatusCode(500, $"Error interno en el servidor: {ex.Message}");
        }
    }
}

// --- CLASES DE APOYO (DTOs) ---
public class ScriptRequest {
    public string Nombre { get; set; } = "";
    public string Contenido { get; set; } = "";
}

public class EjecutarSqlRequest {
    public string Sql { get; set; } = "";
    public string BaseDatos { get; set; } = "";
}