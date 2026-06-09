using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DatabaseController : ControllerBase {
        private readonly string _connectionString = "Server=beta.amsystem.es;Database=AMSYSTEMRegistroCloud;User Id=sa;Password=Mk810osd12345;TrustServerCertificate=True;";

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

                    // 🟢 LEEMOS LA FOTO GLOBAL DE FILAS POR ÍNDICES (TIEMPO DE RESPUESTA: 1ms)
                    string sqlMetadatos = @"
                SELECT 
                    t.name AS [Tabla],
                    SUM(p.[rows]) AS [TotalFilas],
                    MAX(CASE WHEN c.name IS NOT NULL THEN 1 ELSE 0 END) AS [TieneBorradoLogico]
                FROM sys.tables t
                INNER JOIN sys.indexes i ON t.object_id = i.object_id
                INNER JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
                LEFT JOIN sys.columns c ON t.object_id = c.object_id AND c.name = 'BorradoLogico'
                WHERE t.is_ms_shipped = 0 AND i.index_id IN (0,1)
                GROUP BY t.name;";

                    var mapeoFilas = new List<dynamic>();
                    using (var cmd = new SqlCommand(sqlMetadatos, conn))
                    using (var rdr = await cmd.ExecuteReaderAsync()) {
                        while (await rdr.ReadAsync()) {
                            mapeoFilas.Add(new {
                                Tabla = rdr["Tabla"].ToString(),
                                TotalFilas = Convert.ToInt64(rdr["TotalFilas"]),
                                TieneBorrado = Convert.ToInt32(rdr["TieneBorradoLogico"])
                            });
                        }
                    }

                    // 🟢 AUDITORÍA EN SEGUNDO PLANO SÓLO PARA LAS TABLAS QUE DE VERDAD TIENEN BORRADOS
                    foreach (var item in mapeoFilas) {
                        long total = item.TotalFilas;
                        long eliminados = 0;
                        long activos = total;

                        // Si la tabla tiene la columna de borrado y tiene filas, hacemos un escaneo por el índice indexado de borrado
                        if (item.TieneBorrado == 1 && total > 0) {
                            try {
                                // Al buscar solo por la columna indexada COUNT(1), SQL Server usa un Index Scan súper rápido
                                string sqlEliminados = $"SELECT COUNT(1) FROM [{item.Tabla}] WHERE BorradoLogico = 1";
                                using (var cmdElim = new SqlCommand(sqlEliminados, conn)) {
                                    eliminados = Convert.ToInt64(await cmdElim.ExecuteScalarAsync());
                                    activos = total - eliminados;
                                }
                            } catch { /* Salvaguarda por si la tabla está bloqueada */ }
                        }

                        stats.Add(new {
                            tabla = item.Tabla,
                            totalFilas = total,
                            activos = activos,
                            eliminados = eliminados
                        });
                    }
                }
                return Ok(stats);
            } catch (Exception ex) {
                return BadRequest($"Error: {ex.Message}");
            }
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



        // --------------------------------------------------------
        // QUERIES DEL JEFE: ESTADO DE DISCOS Y VOLÚMENES
        // --------------------------------------------------------

        // QUERY 1: Resumen general de los discos
        [HttpGet("disk-summary")]
        public async Task<IActionResult> GetDiskSummary() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    string query = @"
                        SELECT
                            UPPER(LEFT(v.volume_mount_point,1)) AS drive_letter,
                            MAX(v.total_bytes) AS total_bytes,
                            MAX(v.available_bytes) AS free_bytes,
                            CAST(MAX(v.total_bytes) / 1073741824.0 AS DECIMAL(18,2)) AS total_gb,
                            CAST(MAX(v.available_bytes) / 1073741824.0 AS DECIMAL(18,2)) AS free_gb,
                            CASE WHEN MAX(v.total_bytes) = 0 THEN NULL
                                 ELSE ROUND(100.0 * CAST(MAX(v.available_bytes) AS DECIMAL(20,4)) / CAST(MAX(v.total_bytes) AS DECIMAL(20,4)), 2)
                            END AS pct_free
                        FROM sys.master_files mf
                        CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) v
                        GROUP BY v.volume_mount_point;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            resultados.Add(new {
                                driveLetter = reader["drive_letter"].ToString(),
                                totalBytes = Convert.ToInt64(reader["total_bytes"]),
                                freeBytes = Convert.ToInt64(reader["free_bytes"]),
                                totalGb = Convert.ToDouble(reader["total_gb"]),
                                freeGb = Convert.ToDouble(reader["free_gb"]),
                                pctFree = reader["pct_free"] != DBNull.Value ? Convert.ToDouble(reader["pct_free"]) : 0
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // QUERY 2: Tamaño de las Bases de Datos por Disco
        [HttpGet("db-drive-sizes")]
        public async Task<IActionResult> GetDbDriveSizes() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    string query = @"
                        WITH drive_sizes AS (
                            SELECT mf.database_id, DB_NAME(mf.database_id) AS database_name,
                                UPPER(LEFT(mf.physical_name,1)) AS drive_letter, SUM(mf.size)/128.0 AS size_mb
                            FROM sys.master_files mf
                            GROUP BY mf.database_id, DB_NAME(mf.database_id), UPPER(LEFT(mf.physical_name,1))
                        )
                        SELECT database_name, 
                            STRING_AGG(drive_letter, ',') WITHIN GROUP (ORDER BY drive_letter) AS drives,
                            STRING_AGG(drive_letter + ': ' + CAST(ROUND(size_mb,2) AS VARCHAR(20)) + ' MB', '; ') WITHIN GROUP (ORDER BY drive_letter) AS drive_sizes,
                            CAST(ROUND(SUM(size_mb),2) AS DECIMAL(18,2)) AS total_size_mb
                        FROM drive_sizes GROUP BY database_name ORDER BY database_name;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            resultados.Add(new {
                                databaseName = reader["database_name"].ToString(),
                                drives = reader["drives"].ToString(),
                                driveSizes = reader["drive_sizes"].ToString(),
                                totalSizeMb = Convert.ToDouble(reader["total_size_mb"])
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // QUERY 3: Vista combinada detallada (Tamaño BD + Espacio Libre)
        [HttpGet("db-drive-details")]
        public async Task<IActionResult> GetDbDriveDetails() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    string query = @"
                        WITH drive_sizes AS (
                            SELECT mf.database_id, DB_NAME(mf.database_id) AS database_name, UPPER(LEFT(mf.physical_name,1)) AS drive_letter, SUM(mf.size)/128.0 AS size_mb
                            FROM sys.master_files mf GROUP BY mf.database_id, DB_NAME(mf.database_id), UPPER(LEFT(mf.physical_name,1))
                        ), drive_free AS (
                            SELECT DISTINCT UPPER(LEFT(vs.volume_mount_point,1)) AS drive_letter,
                                vs.total_bytes / 1024.0 / 1024.0 AS total_mb, vs.available_bytes / 1024.0 / 1024.0 AS free_mb,
                                (vs.available_bytes * 100.0 / vs.total_bytes) AS pct_free, (100.0 - (vs.available_bytes * 100.0 / vs.total_bytes)) AS pct_used
                            FROM sys.master_files mf CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) vs
                        ), merged AS (
                            SELECT ds.database_name, ds.drive_letter, ds.size_mb, df.total_mb, df.free_mb, df.pct_free, df.pct_used
                            FROM drive_sizes ds LEFT JOIN drive_free df ON ds.drive_letter = df.drive_letter
                        )
                        SELECT database_name, STRING_AGG(drive_letter, ',') AS drives,
                            STRING_AGG(drive_letter + ': ' + FORMAT(size_mb, 'N2') + ' MB', '; ') AS drive_sizes,
                            CAST(ROUND(SUM(size_mb),2) AS DECIMAL(18,2)) AS total_size_mb,
                            STRING_AGG(drive_letter + ': ' + FORMAT(free_mb, 'N2') + ' MB libres (' + FORMAT(pct_free, 'N2') + '% libre, ' + FORMAT(pct_used, 'N2') + '% usado)', '; ') AS free_space_by_drive
                        FROM merged GROUP BY database_name ORDER BY database_name;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            resultados.Add(new {
                                databaseName = reader["database_name"].ToString(),
                                drives = reader["drives"].ToString(),
                                driveSizes = reader["drive_sizes"].ToString(),
                                totalSizeMb = Convert.ToDouble(reader["total_size_mb"]),
                                freeSpaceByDrive = reader["free_space_by_drive"].ToString()
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // QUERY 4: Estado de Salud (Ideal para tarjetas con colores: OK/ADVERTENCIA/CRÍTICO)
        [HttpGet("disk-health")]
        public async Task<IActionResult> GetDiskHealth() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    string query = @"
                        WITH drive_free AS (
                            SELECT DISTINCT UPPER(LEFT(vs.volume_mount_point,1)) AS drive_letter,
                                vs.total_bytes / 1024.0 / 1024.0 AS total_mb, vs.available_bytes / 1024.0 / 1024.0 AS free_mb,
                                (vs.available_bytes * 100.0 / vs.total_bytes) AS pct_free, (100.0 - (vs.available_bytes * 100.0 / vs.total_bytes)) AS pct_used
                            FROM sys.master_files mf CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) vs
                        ), color_status AS (
                            SELECT drive_letter, total_mb, free_mb, pct_free, pct_used,
                                CASE WHEN pct_free >= 30 THEN 'OK' WHEN pct_free >= 10 THEN 'ADVERTENCIA' ELSE 'CRITICO' END AS status_color
                            FROM drive_free
                        )
                        SELECT drive_letter AS Volumen, FORMAT(total_mb, 'N2') AS Total_MB, FORMAT(free_mb, 'N2') AS Libre_MB,
                            FORMAT(pct_free, 'N2') AS Porcentaje_Libre, FORMAT(pct_used, 'N2') AS Porcentaje_Usado, status_color AS Estado
                        FROM color_status ORDER BY drive_letter;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            resultados.Add(new {
                                volumen = reader["Volumen"].ToString(),
                                totalMB = reader["Total_MB"].ToString(),
                                libreMB = reader["Libre_MB"].ToString(),
                                porcentajeLibre = reader["Porcentaje_Libre"].ToString(),
                                porcentajeUsado = reader["Porcentaje_Usado"].ToString(),
                                estado = reader["Estado"].ToString() // "OK", "ADVERTENCIA", "CRITICO"
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) { return BadRequest(ex.Message); }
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
