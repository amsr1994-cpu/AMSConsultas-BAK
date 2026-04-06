using ALOControlEstadistica.DTOs;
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
        [HttpGet("seguridad")]
        public async Task<ActionResult<SeguridadDto>> GetSeguridad() {
            // Mañana conectaremos esto al Repositorio real
            return Ok(new SeguridadDto {
                IntentosLoginFallidos = 5,
                UsuariosBloqueados = 1,
                AccesosSospechosos = 0
            });
        }

        [HttpGet("mantenimiento")]
        public async Task<ActionResult<MantenimientoDto>> GetMantenimiento() {
            return Ok(new MantenimientoDto {
                FragmentacionIndicesPorcentaje = 12.5,
                UltimaCopiaSeguridad = DateTime.Now.AddHours(-2),
                EspacioLibreBaseDatosMB = 1024
            });
        }
    }
}