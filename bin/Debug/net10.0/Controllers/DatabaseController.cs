using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

[ApiController]
[Route("api/[controller]")]
public class DatabaseController : ControllerBase {
    private readonly string _connectionString;

    public DatabaseController(IConfiguration configuration) {
        // Ponemos PROTOMK3 directamente para que no falle al leer el JSON
        _connectionString = "Server=PROTOMK3;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    // PARTE A: El desplegable de bases de datos
    [HttpGet("list")]
    public async Task<IActionResult> GetDatabases() {
        var dbs = new List<string>();
        using (var conn = new SqlConnection(_connectionString)) {
            await conn.OpenAsync();
            var query = "SELECT name FROM sys.databases WHERE database_id > 4";
            using (var cmd = new SqlCommand(query, conn))
            using (var reader = await cmd.ExecuteReaderAsync()) {
                while (await reader.ReadAsync()) dbs.Add(reader.GetString(0));
            }
        }
        return Ok(dbs);
    }

    // PARTE B: El listado de tablas y filas al seleccionar una BD
    [HttpGet("stats/{dbName}")]
    public async Task<IActionResult> GetTableStats(string dbName) {
        var stats = new List<object>();
        using (var conn = new SqlConnection(_connectionString)) {
            await conn.OpenAsync();
            await conn.ChangeDatabaseAsync(dbName); // Cambiamos a la seleccionada

            var query = @"
                SELECT t.name, SUM(p.rows) 
                FROM sys.tables t 
                INNER JOIN sys.partitions p ON t.object_id = p.object_id 
                WHERE p.index_id IN (0,1) 
                GROUP BY t.name";

            using (var cmd = new SqlCommand(query, conn))
            using (var reader = await cmd.ExecuteReaderAsync()) {
                while (await reader.ReadAsync()) {
                    stats.Add(new { tabla = reader.GetString(0), totalFilas = reader.GetInt64(1) });
                }
            }
        }
        return Ok(stats);
    }
}