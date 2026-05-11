using ALOControlEstadistica.Models; // Asegúrate de tener aquí tus DTOs o Modelos
using System.Data;
using Dapper;

namespace ALOControlEstadistica.Services {
    public class PanelService : IPanelService {
        private readonly IDbConnection _db; // O tu DbContext si usas Entity Framework

        public PanelService(IDbConnection db) {
            _db = db;
        }

        public async Task<IEnumerable<object>> ObtenerListaEmpresasPaginadaAsync(int pagina, int registrosPorPagina) {
            int skip = (pagina - 1) * registrosPorPagina;

            string sql = @"
        SELECT 
            Nombre AS NombreEmpresa, 
            RazonSocial, 
            NifCif AS Nif, 
            FechaCreacion AS FCreacion, 
            IdEstado AS Estado, -- Enviamos el ID para que el front use el Enum
            FechaEstado AS FEstado, 
            FechaInicio AS Inicio, 
            FechaCaducidad AS Caducidad,
            IdEmpresa
        FROM EstadosEmpresa
        ORDER BY FechaCreacion DESC
        OFFSET @skip ROWS FETCH NEXT @registros ROWS ONLY";

            return await _db.QueryAsync<object>(sql, new { skip, registros = registrosPorPagina });
        }
        public async Task<IEnumerable<object>> ObtenerDistribucionEstadosAsync() {
            string sql = @"
        SELECT 
            s.Descripcion AS EstadoNombre, 
            COUNT(e.IdEmpresa) AS Cantidad
        FROM EstadosEmpresa e
        INNER JOIN Empresas_Estados s ON e.IdEstado = s.IdEstado
        GROUP BY s.Descripcion";

            return await _db.QueryAsync<object>(sql);
        }
        public async Task<object> ObtenerKpisTemporalesAsync() {
            string sql = @"
        SELECT 
            SUM(CASE WHEN YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS CreadasEsteAno,
            SUM(CASE WHEN MONTH(FechaCreacion) = MONTH(GETDATE()) AND YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS CreadasEsteMes,
            SUM(CASE WHEN MONTH(FechaCreacion) = MONTH(DATEADD(MONTH, -1, GETDATE())) AND YEAR(FechaCreacion) = YEAR(DATEADD(MONTH, -1, GETDATE())) THEN 1 ELSE 0 END) AS CreadasMesAnterior,
            SUM(CASE WHEN DATEPART(WEEK, FechaCreacion) = DATEPART(WEEK, GETDATE()) AND YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS CreadasEstaSemana,
            SUM(CASE WHEN CAST(FechaCreacion AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS CreadasHoy";

            return await _db.QueryFirstOrDefaultAsync<object>(sql);
        }

        public async Task<object> ObtenerResumenEstadosAsync() {
            // Por ejemplo, para sacar totales de cuántas están activas/caducadas
            string sql = "SELECT Estado, COUNT(*) as Total FROM EstadosEmpresa GROUP BY Estado";
            return await _db.QueryAsync<object>(sql);
        }
    }
}