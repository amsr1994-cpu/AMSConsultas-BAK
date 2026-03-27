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