using ALOControlEstadistica.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class AuditoriaController : ControllerBase {
        private readonly IAuditoriaService _auditoriaService;

        public AuditoriaController(IAuditoriaService auditoriaService) {
            _auditoriaService = auditoriaService;
        }

        [HttpGet("logins/{idEmpresa}")]
        public async Task<IActionResult> GetLogins(int idEmpresa, [FromQuery] int pagina = 1, [FromQuery] int registros = 10) {
            var resultado = await _auditoriaService.ObtenerLoginsHistoricoAsync(idEmpresa, pagina, registros);
            return Ok(resultado);
        }

        [HttpGet("heatmap/{idEmpresa}")]
        public async Task<IActionResult> GetHeatmap(
    int idEmpresa,
    [FromQuery] string vista = "semana",
    [FromQuery] int? mes = null,  // <--- AÑADIR ESTO
    [FromQuery] int? anio = null  // <--- AÑADIR ESTO
) {
            // Ahora pasamos mes y anio al servicio para que el SQL pueda filtrar
            var resultado = await _auditoriaService.ObtenerDatosHeatmapAsync(idEmpresa, vista, mes, anio);
            return Ok(resultado);
        }
    }
}