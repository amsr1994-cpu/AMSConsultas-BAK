using ALOControlEstadistica.Services;
using Microsoft.AspNetCore.Mvc;

namespace ALOControlEstadistica.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class KpiController : ControllerBase {
        private readonly IKpiService _kpiService;

        public KpiController(IKpiService kpiService) {
            _kpiService = kpiService;
        }

        // 1. Uso de Recursos
        [HttpGet("UsoDeRecursosDelServidor")]
        public async Task<IActionResult> GetRecursos()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("UsoRecursos"));

        // 2. Seguridad
        [HttpGet("Seguridad")]
        public async Task<IActionResult> GetSeguridad()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("Seguridad"));

        // 3. Mantenimiento y Salud
        [HttpGet("MantenimientoYSaludDeLaBaseDeDatos")]
        public async Task<IActionResult> GetMantenimiento()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("MantenimientoSalud"));

        // 4. Concurrencia y Bloqueos
        [HttpGet("ConcurrenciaYBloqueos")]
        public async Task<IActionResult> GetConcurrencia()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("ConcurrenciaBloqueos"));

        // 5. Disponibilidad
        [HttpGet("Disponibilidad")]
        public async Task<IActionResult> GetDisponibilidad()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("Disponibilidad"));

        // 6. Query Store
        [HttpGet("QueryStore")]
        public async Task<IActionResult> GetQueryStore()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("QueryStore"));

        // 7. Rendimiento de Consultas
        [HttpGet("RendimientoConsultas")]
        public async Task<IActionResult> GetRendimientoConsultas()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("RendimientoConsultas"));

        // 8. Rendimiento de Disco e IO
        [HttpGet("RendimientoDiscoIO")]
        public async Task<IActionResult> GetRendimientoDisco()
            => Ok(await _kpiService.ObtenerDatosKpiAsync("RendimientoDiscoIO"));
    }
}