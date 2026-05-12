using ALOControlEstadistica.Interfaces;
using Dapper;
using System.Data;

namespace ALOControlEstadistica.Services {
    public class AuditoriaService : IAuditoriaService {
        private readonly IDbConnection _db;

        public AuditoriaService(IDbConnection db) {
            _db = db;
        }

        public async Task<IEnumerable<object>> ObtenerLoginsHistoricoAsync(int idEmpresa, int pagina, int registros) {
            int skip = (pagina - 1) * registros;

            // Consulta directa a la tabla AUDITORIA filtrando por LOGIN
            string sql = @"
                SELECT 
                    FechaOperacion AS fechaOperacion, 
                    IpUsuario AS ipUsuario, 
                    Id_Usuario AS idUsuario
                FROM dbo.AUDITORIA 
                WHERE Operacion = 'LOGIN' 
                  AND Id_Empresa = @idEmpresa
                ORDER BY FechaOperacion DESC
                OFFSET @skip ROWS FETCH NEXT @registros ROWS ONLY";

            return await _db.QueryAsync<object>(sql, new { idEmpresa, skip, registros }, commandTimeout: 60);
        }

        public async Task<IEnumerable<object>> ObtenerDatosHeatmapAsync(int idEmpresa) {
            // Agrupamos por Día de la Semana y Hora para el mapa de calor
            string sql = @"
                SELECT 
                    DATEPART(WEEKDAY, FechaOperacion) AS dia,
                    DATEPART(HOUR, FechaOperacion) AS hora,
                    COUNT(*) AS valor
                FROM dbo.AUDITORIA
                WHERE Operacion = 'LOGIN' 
                  AND Id_Empresa = @idEmpresa
                  AND FechaOperacion >= DATEADD(MONTH, -3, GETDATE()) -- Últimos 3 meses para no saturar
                GROUP BY DATEPART(WEEKDAY, FechaOperacion), DATEPART(HOUR, FechaOperacion)
                ORDER BY dia, hora";

            return await _db.QueryAsync<object>(sql, new { idEmpresa }, commandTimeout: 60);
        }
    }
}