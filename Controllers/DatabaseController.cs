using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DatabaseController : ControllerBase {
        private readonly string _connectionString = "Server=192.168.1.131,1433;Database=master;User Id=sa;Password=Amsystem_12345;TrustServerCertificate=True;";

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

                var tablas = new List<string>();
                using (var cmd = new SqlCommand("SELECT name FROM sys.tables", conn))
                using (var rdr = await cmd.ExecuteReaderAsync()) {
                    while (await rdr.ReadAsync()) tablas.Add(rdr["name"].ToString());
                }

                foreach (var tabla in tablas) {
                    try {
                        // Usamos COALESCE para que si el SUM es NULL, devuelva 0 directamente desde SQL
                        string sql = $@"
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('[{tabla}]') AND name = 'BorradoLogico')
            BEGIN
                SELECT 
                    COUNT(*) as Total,
                    COALESCE(SUM(CASE WHEN BorradoLogico = 1 THEN 1 ELSE 0 END), 0) as Elim,
                    COALESCE(SUM(CASE WHEN BorradoLogico = 0 OR BorradoLogico IS NULL THEN 1 ELSE 0 END), 0) as Act
                FROM [{tabla}]
            END
            ELSE
            BEGIN
                SELECT COUNT(*) as Total, 0 as Elim, COUNT(*) as Act FROM [{tabla}]
            END";

                        using (var cmd = new SqlCommand(sql, conn)) {
                            using (var rdr = await cmd.ExecuteReaderAsync()) {
                                if (await rdr.ReadAsync()) {
                                    // Usamos Convert.ToInt64 para ser compatibles con cualquier tamaño de tabla
                                    stats.Add(new {
                                        tabla = tabla,
                                        totalFilas = Convert.ToInt64(rdr["Total"]),
                                        activos = Convert.ToInt64(rdr["Act"]),
                                        eliminados = Convert.ToInt64(rdr["Elim"])
                                    });
                                }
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

        [HttpGet("size-stats")]
        public async Task<IActionResult> GetDatabaseSizeStats() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    // Esta consulta es un poco más avanzada. Crea una tabla temporal, 
                    // revisa el espacio libre de TODAS las BDs y luego cruza los datos con la tabla de Empresas.
                    string query = @"
    -- 1. Obligamos a la tabla temporal a usar la misma configuración de texto que el servidor
    CREATE TABLE #DbStats (DbName NVARCHAR(128) COLLATE DATABASE_DEFAULT, FreeSpaceMB FLOAT);
    
    EXEC sp_MSforeachdb 'USE [?]; 
    INSERT INTO #DbStats 
    SELECT ''?'', SUM(size/128.0) - SUM(FILEPROPERTY(name, ''SpaceUsed'')/128.0) 
    FROM sys.database_files;';

    SELECT  
        d.name AS BaseDeDatos, 
        SUM(CASE WHEN mf.type_desc = 'ROWS' THEN mf.size * 8 / 1024.0 ELSE 0 END) AS Datos_MB, 
        SUM(CASE WHEN mf.type_desc = 'LOG' THEN mf.size * 8 / 1024.0 ELSE 0 END) AS Log_MB, 
        SUM(mf.size * 8 / 1024.0) AS TamañoTotal_MB, 
        SUM(mf.size * 8 / 1024.0 / 1024.0) AS TamañoTotal_GB,
        MAX(ISNULL(ds.FreeSpaceMB, 0)) / 1024.0 AS EspacioLibre_GB,
        MAX(ISNULL(e.NumEmpresas, 0)) AS EmpresasPorBD
    FROM sys.master_files mf 
    INNER JOIN sys.databases d ON mf.database_id = d.database_id 
    -- 2. Forzamos la misma intercalación en los cruces (JOIN)
    LEFT JOIN #DbStats ds ON d.name COLLATE DATABASE_DEFAULT = ds.DbName COLLATE DATABASE_DEFAULT
    LEFT JOIN (
        SELECT BaseActiva COLLATE DATABASE_DEFAULT as BaseActiva, COUNT(*) as NumEmpresas 
        FROM AMSYSTEMRegistroCloud.dbo.Empresas 
        GROUP BY BaseActiva
    ) e ON d.name COLLATE DATABASE_DEFAULT = e.BaseActiva
    WHERE d.database_id > 4
    GROUP BY d.name 
    ORDER BY TamañoTotal_MB DESC;

    DROP TABLE #DbStats;
";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            int numEmpresas = Convert.ToInt32(reader["EmpresasPorBD"]);
                            double tamañoTotalGb = Convert.ToDouble(reader["TamañoTotal_GB"]);

                            // Calculamos el peso por empresa (evitando dividir por 0)
                            double pesoMedio = numEmpresas > 0 ? tamañoTotalGb / numEmpresas : 0;

                            resultados.Add(new {
                                baseDeDatos = reader["BaseDeDatos"].ToString(),
                                datos_MB = Convert.ToDouble(reader["Datos_MB"]),
                                log_MB = Convert.ToDouble(reader["Log_MB"]),
                                tamañoTotal_MB = Convert.ToDouble(reader["TamañoTotal_MB"]),
                                tamañoTotal_GB = tamañoTotalGb,
                                espacioLibre_GB = Convert.ToDouble(reader["EspacioLibre_GB"]),
                                empresasPorBD = numEmpresas,
                                pesoPorEmpresa_GB = pesoMedio
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }
    }
}