
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DatabaseController : ControllerBase {
        // 🔒 Cadena de conexión centralizada hacia el servidor de bases de datos
        private readonly string _connectionString = "Server=beta.amsystem.es;Database=AMSYSTEMRegistroCloud;User Id=sa;Password=Mk810osd12345;TrustServerCertificate=True;";

        // ==========================================================================
        // 🏢 SECCIÓN 1: MONITORIZACIÓN GLOBAL DE TABLAS (DASHBOARD PRINCIPAL)
        // ==========================================================================

        /// GET: api/database/list
        /// Recupera un listado con los nombres de todas las bases de datos del servidor,
        /// saltándose las del sistema nativo de Microsoft (master, model, msdb, tempdb).
        [HttpGet("list")]
        public async Task<IActionResult> GetDatabases() {
            var dbs = new List<string>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // Excluimos las primeras 4 bases de datos internas del motor de SQL Server
                    var query = "SELECT name FROM sys.databases WHERE database_id > 4";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            dbs.Add(reader.GetString(0));
                        }
                    }
                }
                return Ok(dbs);
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        /// GET: api/database/stats/{dbName}
        /// Lógica de alto rendimiento para contar el volumen de filas de todas las tablas de una BD.
        /// No hace COUNT(*) físicos pesados; lee los metadatos de los índices en la memoria RAM del servidor.
        [HttpGet("stats/{dbName}")]
        public async Task<IActionResult> GetTableStats(string dbName) {
            var stats = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();
                    // Forzamos al hilo de conexión a saltar al contexto de la BD seleccionada en Vue
                    await conn.ChangeDatabaseAsync(dbName);

                    // ⚡ FOTO GLOBAL: Consulta a catálogos del sistema para saber el peso de las tablas.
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
                                Tabla = rdr["Tabla"].ToString() ?? string.Empty,
                                TotalFilas = Convert.ToInt64(rdr["TotalFilas"]),
                                TieneBorrado = Convert.ToInt32(rdr["TieneBorradoLogico"])
                            });
                        }
                    }

                    // ⚡ CONTEO FILTRADO: Ejecuta una micro-query ultra rápida de recuento de borrados
                    // EXCLUSIVAMENTE sobre las tablas que sí manejan la columna 'BorradoLogico'.
                    foreach (var item in mapeoFilas) {
                        long total = item.TotalFilas;
                        long eliminados = 0;
                        long activos = total;

                        if (item.TieneBorrado == 1 && total > 0) {
                            try {
                                string sqlEliminados = $"SELECT COUNT(1) FROM [{item.Tabla}] WHERE BorradoLogico = 1";
                                using (var cmdElim = new SqlCommand(sqlEliminados, conn)) {
                                    eliminados = Convert.ToInt64(await cmdElim.ExecuteScalarAsync());
                                    activos = total - eliminados;
                                }
                            } catch { /* Salvaguarda por si la tabla se bloquea en producción */ }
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

        /// GET: api/database/empresas
        /// Recupera un listado plano de códigos y nombres comerciales de empresas del almacén máster.
        [HttpGet("empresas")]
        public async Task<IActionResult> GetEmpresas() {
            var lista = new List<object>();
            try {
                using (var connection = new SqlConnection(_connectionString)) {
                    await connection.OpenAsync();

                    var query = "USE AMSYSTEMRegistroCloud; SELECT cd_empresa, nombre_empresa FROM dbo.Empresas ORDER BY nombre_empresa";

                    using (var command = new SqlCommand(query, connection))
                    using (var reader = await command.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            lista.Add(new {
                                cd_empresa = reader["cd_empresa"]?.ToString() ?? string.Empty,
                                nombre_empresa = reader["nombre_empresa"]?.ToString() ?? string.Empty
                            });
                        }
                    }
                }
                return Ok(lista);
            } catch (Exception ex) {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ==========================================================================
        // 💾 SECCIÓN 2: ANALÍTICA DE DISCOS Y ALMACENAMIENTO (QUERIES DEL JEFE)
        // ==========================================================================

        /// GET: api/database/disk-summary
        /// Interroga a las funciones dinámicas del sistema operativo (sys.dm_os_volume_stats)
        /// para calcular el espacio total, espacio libre y porcentaje de salud de los discos duros del servidor.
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
                                driveLetter = reader["drive_letter"].ToString() ?? string.Empty,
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
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        /// GET: api/database/db-drive-sizes
        /// Muestra el tamaño que ocupa cada base de datos (datos + transacciones) desglosado por unidad de disco.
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
                                databaseName = reader["database_name"].ToString() ?? string.Empty,
                                drives = reader["drives"].ToString() ?? string.Empty,
                                driveSizes = reader["drive_sizes"].ToString() ?? string.Empty,
                                totalSizeMb = Convert.ToDouble(reader["total_size_mb"])
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        /// GET: api/database/db-drive-details
        /// Genera un informe exhaustivo unificando las cuotas ocupadas de las BDs junto con el espacio libre del disco físico.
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
                                databaseName = reader["database_name"].ToString() ?? string.Empty,
                                drives = reader["drives"].ToString() ?? string.Empty,
                                driveSizes = reader["drive_sizes"].ToString() ?? string.Empty,
                                totalSizeMb = Convert.ToDouble(reader["total_size_mb"]),
                                freeSpaceByDrive = reader["free_space_by_drive"].ToString() ?? string.Empty
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        /// GET: api/database/disk-health
        /// Devuelve un semáforo de estado de salud de discos duro basado en porcentajes de holgura (OK, ADVERTENCIA, CRITICO).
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
                                volumen = reader["Volumen"].ToString() ?? string.Empty,
                                totalMB = reader["Total_MB"].ToString() ?? string.Empty,
                                libreMB = reader["Libre_MB"].ToString() ?? string.Empty,
                                porcentajeLibre = reader["Porcentaje_Libre"].ToString() ?? string.Empty,
                                porcentajeUsado = reader["Porcentaje_Usado"].ToString() ?? string.Empty,
                                estado = reader["Estado"].ToString() ?? string.Empty
                            });
                        }
                    }
                }
                return Ok(resultados);
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        /// GET: api/database/size-stats
        /// Lógica analítica compleja. Lanza un iterador dinámico global (sp_MSforeachdb) para medir el espacio libre
        /// real de los archivos internos de transacciones y datos, y luego lo cruza mapeando la densidad de empresas por base de datos.
        [HttpGet("size-stats")]
        public async Task<IActionResult> GetDatabaseSizeStats() {
            var resultados = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    string query = @"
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
                        LEFT JOIN #DbStats ds ON d.name COLLATE DATABASE_DEFAULT = ds.DbName COLLATE DATABASE_DEFAULT
                        LEFT JOIN (
                            SELECT BaseActiva COLLATE DATABASE_DEFAULT as BaseActiva, COUNT(*) as NumEmpresas 
                            FROM AMSYSTEMRegistroCloud.dbo.Empresas 
                            GROUP BY BaseActiva
                        ) e ON d.name COLLATE DATABASE_DEFAULT = e.BaseActiva
                        WHERE d.database_id > 4
                        GROUP BY d.name 
                        ORDER BY TamañoTotal_MB DESC;

                        DROP TABLE #DbStats;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            int numEmpresas = Convert.ToInt32(reader["EmpresasPorBD"]);
                            double tamañoTotalGb = Convert.ToDouble(reader["TamañoTotal_GB"]);
                            double pesoMedio = numEmpresas > 0 ? tamañoTotalGb / numEmpresas : 0;

                            resultados.Add(new {
                                baseDeDatos = reader["BaseDeDatos"].ToString() ?? string.Empty,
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
            } catch (Exception ex) {
                return BadRequest(ex.Message);
            }
        }

        // ==========================================================================
        // 🚀 SECCIÓN 3: CONTROL ANALÍTICO DE PRODUCCIÓN (GESTIÓN ERP AMERP)
        // ==========================================================================

        /// GET: api/database/list-amerp
        /// Filtra la lista de catálogos del servidor para aislar y devolver únicamente
        /// los entornos de producción que cumplan el patrón del nombre 'AMERP%'.
        [HttpGet("list-amerp")]
        public async Task<IActionResult> GetAmerpDatabaseList() {
            try {
                var dbs = new List<string>();
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // state = 0 garantiza que la BDD está ONLINE y accesible
                    string sql = "SELECT name FROM sys.databases WHERE name LIKE 'AMERP%' AND state = 0 ORDER BY name;";

                    using (var cmd = new SqlCommand(sql, conn))
                    using (var rdr = await cmd.ExecuteReaderAsync()) {
                        while (await rdr.ReadAsync()) {
                            dbs.Add(rdr["name"].ToString() ?? string.Empty);
                        }
                    }
                }
                return Ok(dbs);
            } catch (Exception ex) {
                return BadRequest($"Error al listar BDDs AMERP: {ex.Message}");
            }
        }

       
        /// GET: api/database/stats-documentos/{dbName}
        /// Cuenta de forma agrupada los documentos asociados a cada empresa dentro de la BBDD AMERP elegida.
        [HttpGet("stats-documentos/{dbName}")]
        public async Task<IActionResult> GetEmpresaDocumentosStats(string dbName) {
            long totalDocumentosGenerales = 0;

            try {
                if (string.IsNullOrEmpty(dbName)) {
                    return BadRequest("El nombre de la base de datos no puede estar vacío.");
                }

                if (!System.Text.RegularExpressions.Regex.IsMatch(dbName, @"^[a-zA-Z0-9_]+$")) {
                    return BadRequest("Nombre de base de datos no válido.");
                }

                var listaEmpresasCentral = new List<Tuple<string, string>>();
                var dictDocumentos = new Dictionary<string, long>();
                var empresasTemp = new List<(string EmpresaId, string EmpresaNombre, long TotalDocumentos)>();
                var tiposTemp = new List<(string Nombre, long Total)>();

                // 14 Diccionarios para cruzar los datos reales mapeados del ERP
                var dictTipo0 = new Dictionary<string, long>();
                var dictTipo1 = new Dictionary<string, long>();
                var dictTipo2 = new Dictionary<string, long>();
                var dictTipo3 = new Dictionary<string, long>();
                var dictTipo4 = new Dictionary<string, long>();
                var dictTipo5 = new Dictionary<string, long>();
                var dictTipo6 = new Dictionary<string, long>();
                var dictTipo7 = new Dictionary<string, long>();
                var dictTipo8 = new Dictionary<string, long>();
                var dictTipo9 = new Dictionary<string, long>();
                var dictTipo10 = new Dictionary<string, long>();
                var dictTipo11 = new Dictionary<string, long>();
                var dictTipo12 = new Dictionary<string, long>();
                var dictTipo13 = new Dictionary<string, long>();
                var dictTipoNull = new Dictionary<string, long>();

                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // 1️- Empresas asociadas a la BBDD
                    string sqlEmpresas = @"
                SELECT CAST(Id AS VARCHAR(50)) AS Id, Nombre
                FROM AMSystemRegistroCloud.dbo.Empresas
                WHERE LTRIM(RTRIM(UPPER(BaseActiva))) = LTRIM(RTRIM(UPPER(@DbName)));";

                    using (var cmd = new SqlCommand(sqlEmpresas, conn)) {
                        cmd.Parameters.AddWithValue("@DbName", dbName);
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                listaEmpresasCentral.Add(new Tuple<string, string>(
                                    rdr["Id"].ToString() ?? string.Empty,
                                    rdr["Nombre"].ToString() ?? string.Empty
                                ));
                            }
                        }
                    }

                    // 2️- Conteo global y desglose por empresa (Mapeo de los 14 tipos del ERP)
                    string sqlDocs = $@"
                SELECT
                    CAST(Id_Empresa AS VARCHAR(50)) AS Id_Empresa,
                    COUNT(*) AS Total,
                    SUM(CASE WHEN Tipo = 0 THEN 1 ELSE 0 END) AS Tipo0,
                    SUM(CASE WHEN Tipo = 1 THEN 1 ELSE 0 END) AS Tipo1,
                    SUM(CASE WHEN Tipo = 2 THEN 1 ELSE 0 END) AS Tipo2,
                    SUM(CASE WHEN Tipo = 3 THEN 1 ELSE 0 END) AS Tipo3,
                    SUM(CASE WHEN Tipo = 4 THEN 1 ELSE 0 END) AS Tipo4,
                    SUM(CASE WHEN Tipo = 5 THEN 1 ELSE 0 END) AS Tipo5,
                    SUM(CASE WHEN Tipo = 6 THEN 1 ELSE 0 END) AS Tipo6,
                    SUM(CASE WHEN Tipo = 7 THEN 1 ELSE 0 END) AS Tipo7,
                    SUM(CASE WHEN Tipo = 8 THEN 1 ELSE 0 END) AS Tipo8,
                    SUM(CASE WHEN Tipo = 9 THEN 1 ELSE 0 END) AS Tipo9,
                    SUM(CASE WHEN Tipo = 10 THEN 1 ELSE 0 END) AS Tipo10,
                    SUM(CASE WHEN Tipo = 11 THEN 1 ELSE 0 END) AS Tipo11,
                    SUM(CASE WHEN Tipo = 12 THEN 1 ELSE 0 END) AS Tipo12,
                    SUM(CASE WHEN Tipo = 13 THEN 1 ELSE 0 END) AS Tipo13,
                    SUM(CASE WHEN Tipo IS NULL THEN 1 ELSE 0 END) AS TipoNull
                FROM [{dbName}].dbo.Documentos
                WHERE Id_Empresa IS NOT NULL
                GROUP BY Id_Empresa;";

                    using (var cmd = new SqlCommand(sqlDocs, conn)) {
                        cmd.CommandTimeout = 60;
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                string idEmp = rdr["Id_Empresa"].ToString() ?? string.Empty;
                                dictDocumentos[idEmp] = Convert.ToInt64(rdr["Total"]);
                                dictTipo0[idEmp] = Convert.ToInt64(rdr["Tipo0"]);
                                dictTipo1[idEmp] = Convert.ToInt64(rdr["Tipo1"]);
                                dictTipo2[idEmp] = Convert.ToInt64(rdr["Tipo2"]);
                                dictTipo3[idEmp] = Convert.ToInt64(rdr["Tipo3"]);
                                dictTipo4[idEmp] = Convert.ToInt64(rdr["Tipo4"]);
                                dictTipo5[idEmp] = Convert.ToInt64(rdr["Tipo5"]);
                                dictTipo6[idEmp] = Convert.ToInt64(rdr["Tipo6"]);
                                dictTipo7[idEmp] = Convert.ToInt64(rdr["Tipo7"]);
                                dictTipo8[idEmp] = Convert.ToInt64(rdr["Tipo8"]);
                                dictTipo9[idEmp] = Convert.ToInt64(rdr["Tipo9"]);
                                dictTipo10[idEmp] = Convert.ToInt64(rdr["Tipo10"]);
                                dictTipo11[idEmp] = Convert.ToInt64(rdr["Tipo11"]);
                                dictTipo12[idEmp] = Convert.ToInt64(rdr["Tipo12"]);
                                dictTipo13[idEmp] = Convert.ToInt64(rdr["Tipo13"]);
                                dictTipoNull[idEmp] = Convert.ToInt64(rdr["TipoNull"]);
                            }
                        }
                    }

                    // 3️- Conteo agrupado general con el nuevo diccionario del ERP
                    string sqlTipos = $@"
                SELECT
                    CASE 
                        WHEN Tipo = 0 THEN 'Facturas'
                        WHEN Tipo = 1 THEN 'Pedidos'
                        WHEN Tipo = 2 THEN 'Albaranes'
                        WHEN Tipo = 3 THEN 'Presupuestos'
                        WHEN Tipo = 4 THEN 'Contratos'
                        WHEN Tipo = 5 THEN 'Partes de Caja'
                        WHEN Tipo = 6 THEN 'Inventarios'
                        WHEN Tipo = 7 THEN 'Bajas'
                        WHEN Tipo = 8 THEN 'Traspasos Almacén'
                        WHEN Tipo = 9 THEN 'Fabricación'
                        WHEN Tipo = 10 THEN 'Despieces'
                        WHEN Tipo = 11 THEN 'Liquidaciones'
                        WHEN Tipo = 12 THEN 'Partes de Trabajo'
                        WHEN Tipo = 13 THEN 'Órdenes de Trabajo'
                        WHEN Tipo IS NULL THEN 'Sin Clasificar'
                        ELSE 'Tipo ' + CAST(Tipo AS VARCHAR(10))
                    END AS TipoDoc,
                    COUNT(*) AS Total
                FROM [{dbName}].dbo.Documentos
                GROUP BY Tipo
                ORDER BY Total DESC;";

                    using (var cmd = new SqlCommand(sqlTipos, conn)) {
                        cmd.CommandTimeout = 60;
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                tiposTemp.Add((
                                    rdr["TipoDoc"].ToString() ?? "Sin Clasificar",
                                    Convert.ToInt64(rdr["Total"])
                                ));
                            }
                        }
                    }
                }

                // 4️- Calcular total general en memoria
                foreach (var emp in listaEmpresasCentral) {
                    string empresaId = emp.Item1;
                    long totalDocs = dictDocumentos.TryGetValue(empresaId, out long docs) ? docs : 0;
                    totalDocumentosGenerales += totalDocs;
                    empresasTemp.Add((empresaId, emp.Item2, totalDocs));
                }

                // 5️- Segunda pasada: Construcción segura del objeto para Vue
                var empresasList = empresasTemp
                    .Select(emp => {
                        dictTipo0.TryGetValue(emp.EmpresaId, out long t0);
                        dictTipo1.TryGetValue(emp.EmpresaId, out long t1);
                        dictTipo2.TryGetValue(emp.EmpresaId, out long t2);
                        dictTipo3.TryGetValue(emp.EmpresaId, out long t3);
                        dictTipo4.TryGetValue(emp.EmpresaId, out long t4);
                        dictTipo5.TryGetValue(emp.EmpresaId, out long t5);
                        dictTipo6.TryGetValue(emp.EmpresaId, out long t6);
                        dictTipo7.TryGetValue(emp.EmpresaId, out long t7);
                        dictTipo8.TryGetValue(emp.EmpresaId, out long t8);
                        dictTipo9.TryGetValue(emp.EmpresaId, out long t9);
                        dictTipo10.TryGetValue(emp.EmpresaId, out long t10);
                        dictTipo11.TryGetValue(emp.EmpresaId, out long t11);
                        dictTipo12.TryGetValue(emp.EmpresaId, out long t12);
                        dictTipo13.TryGetValue(emp.EmpresaId, out long t13);
                        dictTipoNull.TryGetValue(emp.EmpresaId, out long tN);

                        return new {
                            empresaId = emp.EmpresaId,
                            empresaNombre = emp.EmpresaNombre,
                            totalDocumentos = emp.TotalDocumentos,
                            tipo0 = t0,
                            tipo1 = t1,
                            tipo2 = t2,
                            tipo3 = t3,
                            tipo4 = t4,
                            tipo5 = t5,
                            tipo6 = t6,
                            tipo7 = t7,
                            tipo8 = t8,
                            tipo9 = t9,
                            tipo10 = t10,
                            tipo11 = t11,
                            tipo12 = t12,
                            tipo13 = t13,
                            tipoNull = tN,
                            porcentaje = totalDocumentosGenerales > 0
                                ? Math.Round((double)emp.TotalDocumentos * 100 / totalDocumentosGenerales, 2)
                                : 0
                        };
                    })
                    .OrderByDescending(x => x.totalDocumentos)
                    .ToList();

                var tiposList = tiposTemp
                    .Select(t => new {
                        nombre = t.Nombre,
                        total = t.Total,
                        porcentaje = totalDocumentosGenerales > 0
                            ? Math.Round((double)t.Total * 100 / totalDocumentosGenerales, 2)
                            : 0
                    })
                    .ToList();

                return Ok(new {
                    totalDocumentosGenerales,
                    empresas = empresasList,
                    tiposDocumentos = tiposList
                });
            } catch (Exception ex) {
                return BadRequest($"Error en el controlador (Código 1099/Timeout): {ex.Message}");
            }
        }

        /// GET: api/database/stats-terceros/{dbName}
        /// Cuenta de forma agrupada los terceros asociados a cada empresa dentro de la BBDD AMERP elegida.
        [HttpGet("stats-terceros/{dbName}")]
        public async Task<IActionResult> GetEmpresaTercerosStats(string dbName) {
            long totalTercerosGenerales = 0;

            try {
                if (string.IsNullOrEmpty(dbName)) {
                    return BadRequest(new { error = "El nombre de la base de datos no puede estar vacío." });
                }

                if (!System.Text.RegularExpressions.Regex.IsMatch(dbName, @"^[a-zA-Z0-9_]+$")) {
                    return BadRequest(new { error = "Nombre de base de datos no válido." });
                }

                var listaEmpresasCentral = new List<Tuple<string, string>>();
                var dictTerceros = new Dictionary<string, long>();
                var dictTiposGlobales = new Dictionary<string, long>();

                // Diccionarios en memoria para indexar las columnas a velocidad de RAM
                var dictT0 = new Dictionary<string, long>(); var dictT1 = new Dictionary<string, long>();
                var dictT2 = new Dictionary<string, long>(); var dictT3 = new Dictionary<string, long>();
                var dictT4 = new Dictionary<string, long>(); var dictT5 = new Dictionary<string, long>();
                var dictT6 = new Dictionary<string, long>(); var dictT7 = new Dictionary<string, long>();
                var dictT8 = new Dictionary<string, long>(); var dictT9 = new Dictionary<string, long>();
                var dictT10 = new Dictionary<string, long>(); var dictT11 = new Dictionary<string, long>();
                var dictT12 = new Dictionary<string, long>(); var dictT13 = new Dictionary<string, long>();
                var dictT14 = new Dictionary<string, long>(); var dictT15 = new Dictionary<string, long>();
                var dictT16 = new Dictionary<string, long>(); var dictT17 = new Dictionary<string, long>();
                var dictT18 = new Dictionary<string, long>(); var dictT19 = new Dictionary<string, long>();
                var dictT20 = new Dictionary<string, long>(); var dictT21 = new Dictionary<string, long>();
                var dictTNull = new Dictionary<string, long>();

                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // 1️. Recuperar mapa de empresas activas desde la maestra central
                    string sqlEmpresas = @"
                SELECT CAST(Id AS VARCHAR(50)) AS Id, Nombre
                FROM AMSystemRegistroCloud.dbo.Empresas
                WHERE LTRIM(RTRIM(UPPER(BaseActiva))) = LTRIM(RTRIM(UPPER(@DbName)));";

                    using (var cmd = new SqlCommand(sqlEmpresas, conn)) {
                        cmd.Parameters.AddWithValue("@DbName", dbName);
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                listaEmpresasCentral.Add(new Tuple<string, string>(
                                    rdr["Id"].ToString() ?? string.Empty,
                                    rdr["Nombre"].ToString() ?? string.Empty
                                ));
                            }
                        }
                    }

                    // 2️. CONSULTA PIVOT INMUNE: Ataca a 'FicheroTerceros' aplicando el filtro de BorradoLogico
                    string sqlTerceros = $@"
                SELECT
                    CAST(Id_Empresa AS VARCHAR(50)) AS Id_Empresa,
                    COUNT(*) AS Total,
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '0' THEN 1 ELSE 0 END) AS T0,   -- Cliente
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '1' THEN 1 ELSE 0 END) AS T1,   -- Proveedor
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '2' THEN 1 ELSE 0 END) AS T2,   -- Aplicador
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '4' THEN 1 ELSE 0 END) AS T3,   -- Asesor
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '5' THEN 1 ELSE 0 END) AS T4,   -- Representante Legal
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '6' THEN 1 ELSE 0 END) AS T5,   -- Taxista
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '7' THEN 1 ELSE 0 END) AS T6,   -- Trabajador
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '8' THEN 1 ELSE 0 END) AS T7,   -- Vendedor
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '9' THEN 1 ELSE 0 END) AS T8,   -- Almacén
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '10' THEN 1 ELSE 0 END) AS T9,  -- Sucursal
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '11' THEN 1 ELSE 0 END) AS T10, -- Entidades Administrativas
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '12' THEN 1 ELSE 0 END) AS T11, -- Transportista
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '13' THEN 1 ELSE 0 END) AS T12, -- Agente Transporte
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '14' THEN 1 ELSE 0 END) AS T13, -- Conductor
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '15' THEN 1 ELSE 0 END) AS T14, -- Autorizado
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '16' THEN 1 ELSE 0 END) AS T15, -- Puesto Compra
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '17' THEN 1 ELSE 0 END) AS T16, -- Socio
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '18' THEN 1 ELSE 0 END) AS T17, -- Productor
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '19' THEN 1 ELSE 0 END) AS T18, -- Laboratorio
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '20' THEN 1 ELSE 0 END) AS T19, -- Preparador
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '21' THEN 1 ELSE 0 END) AS T20, -- Empaquetador
                    SUM(CASE WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '99' THEN 1 ELSE 0 END) AS T21, -- Sin Determinar
                    SUM(CASE WHEN Tipo IS NULL THEN 1 ELSE 0 END) AS TNull
                FROM [{dbName}].dbo.FicheroTerceros
                WHERE Id_Empresa IS NOT NULL AND (BorradoLogico = 0 OR BorradoLogico IS NULL)
                GROUP BY Id_Empresa;";

                    using (var cmd = new SqlCommand(sqlTerceros, conn)) {
                        cmd.CommandTimeout = 60;
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                string idEmp = rdr["Id_Empresa"].ToString() ?? string.Empty;
                                dictTerceros[idEmp] = Convert.ToInt64(rdr["Total"]);
                                dictT0[idEmp] = Convert.ToInt64(rdr["T0"]); dictT1[idEmp] = Convert.ToInt64(rdr["T1"]);
                                dictT2[idEmp] = Convert.ToInt64(rdr["T2"]); dictT3[idEmp] = Convert.ToInt64(rdr["T3"]);
                                dictT4[idEmp] = Convert.ToInt64(rdr["T4"]); dictT5[idEmp] = Convert.ToInt64(rdr["T5"]);
                                dictT6[idEmp] = Convert.ToInt64(rdr["T6"]); dictT7[idEmp] = Convert.ToInt64(rdr["T7"]);
                                dictT8[idEmp] = Convert.ToInt64(rdr["T8"]); dictT9[idEmp] = Convert.ToInt64(rdr["T9"]);
                                dictT10[idEmp] = Convert.ToInt64(rdr["T10"]); dictT11[idEmp] = Convert.ToInt64(rdr["T11"]);
                                dictT12[idEmp] = Convert.ToInt64(rdr["T12"]); dictT13[idEmp] = Convert.ToInt64(rdr["T13"]);
                                dictT14[idEmp] = Convert.ToInt64(rdr["T14"]); dictT15[idEmp] = Convert.ToInt64(rdr["T15"]);
                                dictT16[idEmp] = Convert.ToInt64(rdr["T16"]); dictT17[idEmp] = Convert.ToInt64(rdr["T17"]);
                                dictT18[idEmp] = Convert.ToInt64(rdr["T18"]); dictT19[idEmp] = Convert.ToInt64(rdr["T19"]);
                                dictT20[idEmp] = Convert.ToInt64(rdr["T20"]); dictT21[idEmp] = Convert.ToInt64(rdr["T21"]);
                                dictTNull[idEmp] = Convert.ToInt64(rdr["TNull"]);
                            }
                        }
                    }

                    // 3️. Conteo macro agrupado para las tarjetas visuales
                    string sqlTipos = $@"
                SELECT
                    CASE 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '0' THEN 'Cliente' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '1' THEN 'Proveedor' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '2' THEN 'Aplicador' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '4' THEN 'Asesor' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '5' THEN 'Representante Legal' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '6' THEN 'Taxista'
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '7' THEN 'Trabajador' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '8' THEN 'Vendedor' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '9' THEN 'Almacén' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '10' THEN 'Sucursal' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '11' THEN 'Entidades Administrativas' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '12' THEN 'Transportista'
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '13' THEN 'Agente Transporte' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '14' THEN 'Conductor' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '15' THEN 'Autorizado' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '16' THEN 'Puesto Compra' 
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '17' THEN 'Socio' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '18' THEN 'Productor'
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '19' THEN 'Laboratorio' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '20' THEN 'Preparador'
                        WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '21' THEN 'Empaquetador' WHEN LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))) = '99' THEN 'Sin Determinar' 
                        ELSE 'Otro (Tipo: ' + ISNULL(LTRIM(RTRIM(CAST(Tipo AS VARCHAR(10)))), 'Null') + ')'
                    END AS TipoNombre,
                    COUNT(*) AS Total
                FROM [{dbName}].dbo.FicheroTerceros
                WHERE Id_Empresa IS NOT NULL AND (BorradoLogico = 0 OR BorradoLogico IS NULL)
                GROUP BY Tipo;";

                    using (var cmd = new SqlCommand(sqlTipos, conn)) {
                        using (var rdr = await cmd.ExecuteReaderAsync()) {
                            while (await rdr.ReadAsync()) {
                                string tipoNombre = rdr["TipoNombre"].ToString() ?? "Otro";
                                dictTiposGlobales[tipoNombre] = Convert.ToInt64(rdr["Total"]);
                            }
                        }
                    }
                }

                // 4️. Consolidación de datos físicos en memoria
                var empresasListaFisica = listaEmpresasCentral.Select(emp => {
                    long total = dictTerceros.TryGetValue(emp.Item1, out long t) ? t : 0;
                    return new { Id = emp.Item1, Nombre = emp.Item2, Total = total };
                }).ToList();

                totalTercerosGenerales = empresasListaFisica.Sum(x => x.Total);

                // 5️. Mapeo final del DTO para Vue
                var empresasList = empresasListaFisica
                    .Select(emp => {
                        dictT0.TryGetValue(emp.Id, out long t0); dictT1.TryGetValue(emp.Id, out long t1);
                        dictT2.TryGetValue(emp.Id, out long t2); dictT3.TryGetValue(emp.Id, out long t3);
                        dictT4.TryGetValue(emp.Id, out long t4); dictT5.TryGetValue(emp.Id, out long t5);
                        dictT6.TryGetValue(emp.Id, out long t6); dictT7.TryGetValue(emp.Id, out long t7);
                        dictT8.TryGetValue(emp.Id, out long t8); dictT9.TryGetValue(emp.Id, out long t9);
                        dictT10.TryGetValue(emp.Id, out long t10); dictT11.TryGetValue(emp.Id, out long t11);
                        dictT12.TryGetValue(emp.Id, out long t12); dictT13.TryGetValue(emp.Id, out long t13);
                        dictT14.TryGetValue(emp.Id, out long t14); dictT15.TryGetValue(emp.Id, out long t15);
                        dictT16.TryGetValue(emp.Id, out long t16); dictT17.TryGetValue(emp.Id, out long t17);
                        dictT18.TryGetValue(emp.Id, out long t18); dictT19.TryGetValue(emp.Id, out long t19);
                        dictT20.TryGetValue(emp.Id, out long t20); dictT21.TryGetValue(emp.Id, out long t21);
                        dictTNull.TryGetValue(emp.Id, out long tN);

                        return new {
                            empresaId = emp.Id,
                            empresaNombre = emp.Nombre,
                            totalTerceros = emp.Total,
                            tipo0 = t0,
                            tipo1 = t1,
                            tipo2 = t2,
                            tipo3 = t3,
                            tipo4 = t4,
                            tipo5 = t5,
                            tipo6 = t6,
                            tipo7 = t7,
                            tipo8 = t8,
                            tipo9 = t9,
                            tipo10 = t10,
                            tipo11 = t11,
                            tipo12 = t12,
                            tipo13 = t13,
                            tipo14 = t14,
                            tipo15 = t15,
                            tipo16 = t16,
                            tipo17 = t17,
                            tipo18 = t18,
                            tipo19 = t19,
                            tipo20 = t20,
                            tipo21 = t21,
                            tipoNull = tN,
                            porcentaje = totalTercerosGenerales > 0 ? Math.Round((double)emp.Total * 100 / totalTercerosGenerales, 2) : 0
                        };
                    })
                    .OrderByDescending(x => x.totalTerceros)
                    .ToList();

                var tiposTercerosList = dictTiposGlobales.Select(kv => new {
                    nombre = kv.Key,
                    total = kv.Value,
                    porcentaje = totalTercerosGenerales > 0 ? Math.Round((double)kv.Value * 100 / totalTercerosGenerales, 2) : 0
                }).OrderByDescending(o => o.total).ToList();

                return Ok(new {
                    totalTercerosGenerales,
                    empresas = empresasList,
                    tiposTerceros = tiposTercerosList
                });

            } catch (Exception ex) {
                // Enviar un JSON estructurado para que el Front no salte por los aires al parsear
                return Ok(new { error = true, mensaje = ex.Message });
            }
        }


    }
}
