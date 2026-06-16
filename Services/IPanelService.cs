using System.Collections.Generic;
using System.Threading.Tasks;

namespace ALOControlEstadistica.Services {
    public interface IPanelService {
        // El método que pide el tutor para la tabla paginada
        Task<IEnumerable<object>> ObtenerListaEmpresasPaginadaAsync(int pagina, int registrosPorPagina);

        // Para el gráfico circular
        Task<IEnumerable<object>> ObtenerDistribucionEstadosAsync();

        // Para los 6 KPIs de tiempo (Hoy, semana, mes...)
        Task<object> ObtenerKpisTemporalesAsync();

        // Mantenemos este por si acaso, o puedes borrarlo si no lo usas
        Task<object> ObtenerResumenEstadosAsync();

        Task<object> ObtenerListaUsuariosPaginadaAsync(int pagina, int size);
        Task<object> ObtenerDistribucionUsuariosEstadosAsync();
        Task<object> ObtenerKpisUsuariosTemporalesAsync();
        public Task<object> ObtenerSeguridadUsuarioAsync(string aliasUsuario);
        public Task<IEnumerable<object>> ObtenerTopUsuariosFallosAsync();
    }
}