using ALOControlEstadistica.Services;
using Microsoft.AspNetCore.Mvc;

namespace ALOControlEstadistica.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class KpiController : ControllerBase {
        // 1. Ya no necesitamos _configuration ni _queriesPath aquí, 
        //    eso ya lo hace el Servicio. Solo necesitamos la Interfaz.
        private readonly IKpiService _kpiService;

        public KpiController(IKpiService kpiService) {
            _kpiService = kpiService;
        }

        // Nueva ruta que acepta Carpeta y, opcionalmente, Archivo
        [HttpGet("{nombreKpi}/{archivoKpi?}")]
        public async Task<IActionResult> GetDynamicKpi(string nombreKpi, string? archivoKpi = null) {
            try {
                // Pasamos ambos parámetros al servicio
                var datos = await _kpiService.ObtenerDatosKpiAsync(nombreKpi, archivoKpi);

                return Ok(new {
                    Categoria = nombreKpi,
                    KpiEspecifico = archivoKpi ?? "Todos",
                    Datos = datos
                });
            } catch (Exception ex) {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}