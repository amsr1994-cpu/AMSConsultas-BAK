using System.Collections.Generic;
using System.Threading.Tasks;

namespace ALOControlEstadistica.Interfaces {
    public interface IAuditoriaService {
        // Trae los logs de login para la tabla
        Task<IEnumerable<object>> ObtenerLoginsHistoricoAsync(int idEmpresa, int pagina, int registros);

        // Trae los datos agrupados para el mapa de calor (Heatmap)
        Task<IEnumerable<object>> ObtenerDatosHeatmapAsync(int idEmpresa, string vista, int? mes = null, int? anio = null);
    }
}