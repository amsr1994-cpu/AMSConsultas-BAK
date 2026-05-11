using ALOControlEstadistica.Services;
using Microsoft.AspNetCore.Mvc;

namespace ALOControlEstadistica.Controllers {
    [Route("api/panel-bbdd")]
    [ApiController]
    public class PanelBBDDController : ControllerBase {
        private readonly IKpiService _kpiService;

        public PanelBBDDController(IKpiService kpiService) {
            _kpiService = kpiService;
        }

        // EL MÁS IMPORTANTE: El que lee el configuracionKpis.json
        [HttpGet("todo-configurado")]
        public async Task<IActionResult> GetTodoConfigurado() {
            var resultado = await _kpiService.ObtenerTodoConfiguradoAsync();
            return Ok(resultado);
        }

        // Endpoints individuales (por si se necesitan llamadas específicas)
        [HttpGet("UsoDeRecursosDelServidor")]
        public async Task<IActionResult> GetRecursos() => Ok(await _kpiService.ObtenerDatosKpiAsync("UsoRecursos"));

        [HttpGet("Seguridad")]
        public async Task<IActionResult> GetSeguridad() => Ok(await _kpiService.ObtenerDatosKpiAsync("Seguridad"));

        [HttpGet("MantenimientoYSaludDeLaBaseDeDatos")]
        public async Task<IActionResult> GetMantenimiento() => Ok(await _kpiService.ObtenerDatosKpiAsync("MantenimientoSalud"));

        [HttpGet("ConcurrenciaYBloqueos")]
        public async Task<IActionResult> GetConcurrencia() => Ok(await _kpiService.ObtenerDatosKpiAsync("ConcurrenciaBloqueos"));

        [HttpGet("Disponibilidad")]
        public async Task<IActionResult> GetDisponibilidad() => Ok(await _kpiService.ObtenerDatosKpiAsync("Disponibilidad"));

        [HttpGet("QueryStore")]
        public async Task<IActionResult> GetQueryStore() => Ok(await _kpiService.ObtenerDatosKpiAsync("QueryStore"));

        [HttpGet("RendimientoConsultas")]
        public async Task<IActionResult> GetRendimientoConsultas() => Ok(await _kpiService.ObtenerDatosKpiAsync("RendimientoConsultas"));

        [HttpGet("RendimientoDiscoIO")]
        public async Task<IActionResult> GetRendimientoDisco() => Ok(await _kpiService.ObtenerDatosKpiAsync("RendimientoDiscoIO"));
    }
}