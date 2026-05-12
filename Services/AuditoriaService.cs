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

            string sql = @"
        SELECT 
            a.FechaOperacion AS fechaOperacion, 
            a.IpUsuario AS ipUsuario, 
            a.Id_Usuario AS idUsuario,
            e.Nombre AS nombreEmpresa,  -- Traemos el nombre
            e.Email AS emailEmpresa      -- Traemos el correo
        FROM dbo.AUDITORIA a
        INNER JOIN dbo.Empresas e ON a.Id_Empresa = e.Id
        WHERE a.Operacion = 'LOGIN' 
          AND a.Id_Empresa = @idEmpresa
        ORDER BY a.FechaOperacion DESC
        OFFSET @skip ROWS FETCH NEXT @registros ROWS ONLY";

            return await _db.QueryAsync<object>(sql, new { idEmpresa, skip, registros }, commandTimeout: 60);
        }

        public async Task<IEnumerable<object>> ObtenerDatosHeatmapAsync(int idEmpresa, string vista) {
            string agrupacionY = "";
            string agrupacionX = "";

            // Lógica para cumplir con lo que pide el profe
            switch (vista.ToLower()) {
                case "año":
                    agrupacionY = "MONTH(FechaOperacion)"; // Eje Y: Meses (1-12)
                    agrupacionX = "DAY(FechaOperacion)";   // Eje X: Días (1-31)
                    break;
                case "mes":
                    agrupacionY = "DAY(FechaOperacion)";   // Eje Y: Días del mes (1-31)
                    agrupacionX = "DATEPART(HOUR, FechaOperacion)"; // Eje X: Horas
                    break;
                case "dia":
                    agrupacionY = "DATEPART(HOUR, FechaOperacion)"; // Eje Y: Horas
                    agrupacionX = "(DATEPART(MINUTE, FechaOperacion) / 10)"; // Eje X: Bloques de 10 min
                    break;
                case "semana":
                default:
                    agrupacionY = "DATEPART(WEEKDAY, FechaOperacion)"; // Eje Y: Lunes-Domingo
                    agrupacionX = "DATEPART(HOUR, FechaOperacion)";    // Eje X: Horas
                    break;
            }

            string sql = $@"
SELECT 
    {agrupacionY} AS ejeY, 
    {agrupacionX} AS ejeX, 
    COUNT(*) AS valor
FROM dbo.AUDITORIA
WHERE Operacion = 'LOGIN' AND Id_Empresa = @idEmpresa
GROUP BY {agrupacionY}, {agrupacionX}";

            return await _db.QueryAsync<object>(sql, new { idEmpresa });
        }

    }
}