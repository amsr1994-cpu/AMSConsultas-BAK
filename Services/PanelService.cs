using ALOControlEstadistica.Models;
using System.Data;
using Dapper;

namespace ALOControlEstadistica.Services {
    public class PanelService : IPanelService {
        private readonly IDbConnection _db;

        public PanelService(IDbConnection db) {
            _db = db;
        }

        // 1. Listado de empresas con paginación
        public async Task<IEnumerable<object>> ObtenerListaEmpresasPaginadaAsync(int pagina, int registrosPorPagina) {
            int skip = (pagina - 1) * registrosPorPagina;

            // Usamos OUTER APPLY, que es muchísimo más rápido que ROW_NUMBER para este caso.
            // Es el equivalente al "SELECT TOP 1" que usó el tutor, pero permitiendo sacar varias columnas.
            string sql = @"
        SELECT 
            emp.Id AS id, 
            emp.Nombre AS nombre, 
            emp.NIF AS nif, 
            emp.RazonSocial AS razonSocial,
            ee.Estado AS estado, 
            ee.FechaInicio AS inicio, 
            ee.FechaCaducidad AS caducidad,
            ee.FechaCreacion AS fechaCreacion
        FROM dbo.Empresas emp
        OUTER APPLY (
            SELECT TOP 1 
                Estado, 
                FechaInicio, 
                FechaCaducidad, 
                FechaCreacion
            FROM dbo.EstadosEmpresa
            WHERE Id_Empresa = emp.Id
            ORDER BY FechaCreacion DESC
        ) ee
        ORDER BY emp.Nombre ASC
        OFFSET @skip ROWS FETCH NEXT @registros ROWS ONLY";

            // Le añadimos commandTimeout: 60 (le damos 60 segundos de margen al servidor en lugar de 30)
            return await _db.QueryAsync<object>(sql, new { skip, registros = registrosPorPagina }, commandTimeout: 60);
        }

        // 2. Gráfico circular de estados
public async Task<IEnumerable<object>> ObtenerDistribucionEstadosAsync() {
            string sql = @"
        SELECT 
            Estado AS EstadoNombre, 
            COUNT(*) AS Cantidad
        FROM (
            SELECT Estado, 
                   ROW_NUMBER() OVER (PARTITION BY Id_Empresa ORDER BY FechaCreacion DESC) as rn
            FROM dbo.EstadosEmpresa
        ) t
        WHERE rn = 1
        GROUP BY Estado";

            return await _db.QueryAsync<object>(sql);
        }

        // 3. Los 6 KPIs de tiempo
        public async Task<object> ObtenerKpisTemporalesAsync() {
            string sql = @"
                SELECT 
                    SUM(CASE WHEN CAST(FechaCreacion AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS hoy,
                    SUM(CASE WHEN DATEPART(WEEK, FechaCreacion) = DATEPART(WEEK, GETDATE()) AND YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS estaSemana,
                    SUM(CASE WHEN DATEPART(WEEK, FechaCreacion) = DATEPART(WEEK, GETDATE()) - 1 AND YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS semanaPasada,
                    SUM(CASE WHEN MONTH(FechaCreacion) = MONTH(GETDATE()) AND YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteMes,
                    SUM(CASE WHEN MONTH(FechaCreacion) = MONTH(DATEADD(MONTH, -1, GETDATE())) AND YEAR(FechaCreacion) = YEAR(DATEADD(MONTH, -1, GETDATE())) THEN 1 ELSE 0 END) AS mesAnterior,
                    SUM(CASE WHEN YEAR(FechaCreacion) = YEAR(GETDATE()) THEN 1 ELSE 0 END) AS esteAno
                FROM dbo.EstadosEmpresa";

            return await _db.QueryFirstOrDefaultAsync<object>(sql);
        }

        // 4. Resumen extra
        public async Task<object> ObtenerResumenEstadosAsync() {
            string sql = "SELECT Estado, COUNT(*) as Total FROM dbo.EstadosEmpresa GROUP BY Estado";
            return await _db.QueryAsync<object>(sql);
        }
    }
}