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
        public async Task<IActionResult> GetHeatmap(int idEmpresa, [FromQuery] string vista = "semana") {
            var resultado = await _auditoriaService.ObtenerDatosHeatmapAsync(idEmpresa, vista);
            return Ok(resultado);
        }
    }
}