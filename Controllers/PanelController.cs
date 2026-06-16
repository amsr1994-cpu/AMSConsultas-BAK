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

        // ==========================================
        // 🏢 SECCIÓN DE EMPRESAS
        // ==========================================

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

        // ==========================================
        // 👤 SECCIÓN DE USUARIOS (NUEVA TAREA unificada)
        // ==========================================

        // Listado de usuarios: api/panel/usuarios?pagina=1&size=10000
        [HttpGet("usuarios")]
        public async Task<IActionResult> GetUsuarios([FromQuery] int pagina = 1, [FromQuery] int size = 8) {
            // Delegamos la lógica al servicio de forma limpia
            var res = await _panelService.ObtenerListaUsuariosPaginadaAsync(pagina, size);
            return Ok(res);
        }

        // Estadísticas de usuarios para el Donut: api/panel/stats-usuarios-estados
        [HttpGet("stats-usuarios-estados")]
        public async Task<IActionResult> GetStatsUsuariosEstados() {
            var res = await _panelService.ObtenerDistribucionUsuariosEstadosAsync();
            return Ok(res);
        }

        // 💡 URL de acceso: api/panel/kpis-usuarios-tiempo
        [HttpGet("kpis-usuarios-tiempo")]
        public async Task<IActionResult> GetKpisUsuariosTiempo() {
            // Delegamos de forma limpia en el servicio usando Dapper
            var res = await _panelService.ObtenerKpisUsuariosTemporalesAsync();
            return Ok(res);
        }

        [HttpGet("usuario/seguridad/{aliasUsuario}")]
        public async Task<IActionResult> GetSeguridadUsuario(string aliasUsuario) {
            var resultado = await _panelService.ObtenerSeguridadUsuarioAsync(aliasUsuario);
            if (resultado == null) return NotFound();
            return Ok(resultado);
        }

        [HttpGet("usuarios/top-fallos")]
        public async Task<IActionResult> GetTopUsuariosFallos() {
            var resultado = await _panelService.ObtenerTopUsuariosFallosAsync();
            return Ok(resultado);
        }
    }
}