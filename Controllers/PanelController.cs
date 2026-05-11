using ALOControlEstadistica.Services;
using Microsoft.AspNetCore.Mvc;

namespace ALOControlEstadistica.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class PanelController : ControllerBase {
        private readonly IPanelService _panelService;

        public PanelController(IPanelService panelService) {
            _panelService = panelService;
        }

        // Listado paginado: api/panel/empresas?pagina=1&size=10
        [HttpGet("empresas")]
        public async Task<IActionResult> GetEmpresas([FromQuery] int pagina = 1, [FromQuery] int size = 10) {
            var res = await _panelService.ObtenerListaEmpresasPaginadaAsync(pagina, size);
            return Ok(res);
        }

        // Gráfico circular: api/panel/stats-estados
        [HttpGet("stats-estados")]
        public async Task<IActionResult> GetStatsEstados() {
            var res = await _panelService.ObtenerDistribucionEstadosAsync();
            return Ok(res);
        }

        // KPIs temporales: api/panel/kpis-tiempo
        [HttpGet("kpis-tiempo")]
        public async Task<IActionResult> GetKpisTiempo() {
            var res = await _panelService.ObtenerKpisTemporalesAsync();
            return Ok(res);
        }
    }

}