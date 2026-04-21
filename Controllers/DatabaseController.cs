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
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    await conn.ChangeDatabaseAsync(dbName);
                    var query = @"SELECT t.name, SUM(p.rows) FROM sys.tables t 
                                INNER JOIN sys.partitions p ON t.object_id = p.object_id 
                                WHERE p.index_id IN (0,1) GROUP BY t.name";
                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            stats.Add(new { tabla = reader.GetString(0), totalFilas = reader.GetInt64(1) });
                        }
                    }
                }
                return Ok(stats);
            } catch (Exception ex) { return BadRequest(ex.Message); }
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