using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DatabaseController : ControllerBase {
        private readonly string _connectionString = "Server=PROTOMK3;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

        // PANEL Y ESTADÍSTICAS (Base de datos Master)
        [HttpGet("list")]
        public async Task<IActionResult> GetDatabases() {
            var dbs = new List<string>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    // La tabla correcta para listar bases de datos en SQL Server es sys.databases
                    var query = "SELECT name FROM sys.databases WHERE database_id > 4";
                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) dbs.Add(reader.GetString(0));
                    }
                }
                return Ok(dbs);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        [HttpGet("stats/{dbName}")]
        public async Task<IActionResult> GetTableStats(string dbName) {
            var stats = new List<object>();
            using (var conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();
                await conn.ChangeDatabaseAsync(dbName);

                // 1. Obtenemos todas las tablas de la BD seleccionada
                var tablas = new List<string>();
                using (var cmd = new SqlCommand("SELECT name FROM sys.tables", conn))
                using (var rdr = await cmd.ExecuteReaderAsync()) {
                    while (await rdr.ReadAsync()) tablas.Add(rdr["name"].ToString());
                }

                // 2. Analizamos cada tabla
                foreach (var tabla in tablas) {
                    try {
                        // Consultamos totales, activos y eliminados globales de la tabla
                        string sql = $@"
                    SELECT 
                        COUNT(*) as Total,
                        SUM(CASE WHEN c.name IS NOT NULL AND BorradoLogico = 0 THEN 1 ELSE 0 END) as Activos,
                        SUM(CASE WHEN c.name IS NOT NULL AND BorradoLogico = 1 THEN 1 ELSE 0 END) as Eliminados
                    FROM [{tabla}] t
                    LEFT JOIN sys.columns c ON c.object_id = OBJECT_ID('{tabla}') AND c.name = 'BorradoLogico'";

                        using (var cmd = new SqlCommand(sql, conn))
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            if (await rdr.ReadAsync()) {
                                stats.Add(new {
                                    tabla = tabla,
                                    totalFilas = Convert.ToInt64(rdr["Total"]),
                                    activos = rdr["Activos"] != DBNull.Value ? Convert.ToInt32(rdr["Activos"]) : 0,
                                    eliminados = rdr["Eliminados"] != DBNull.Value ? Convert.ToInt32(rdr["Eliminados"]) : 0
                                });
                            }
                        }
                    } catch { continue; }
                }
            }
            return Ok(stats);
        }
        [HttpGet("empresas")]
        public async Task<IActionResult> GetEmpresas() {
            var lista = new List<object>();
            try {
                using (var connection = new SqlConnection(_connectionString)) {
                    await connection.OpenAsync();

                    // Usamos USE para forzar el contexto y luego la query
                    var query = "USE AMSYSTEMRegistroCloud; SELECT cd_empresa, nombre_empresa FROM dbo.Empresas ORDER BY nombre_empresa";

                    using (var command = new SqlCommand(query, connection))
                    using (var reader = await command.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            lista.Add(new {
                                cd_empresa = reader["cd_empresa"]?.ToString(),
                                nombre_empresa = reader["nombre_empresa"]?.ToString()
                            });
                        }
                    }
                }
                return Ok(lista);
            } catch (Exception ex) {
                return BadRequest($"Error: {ex.Message}");
            }
        }
    }
}