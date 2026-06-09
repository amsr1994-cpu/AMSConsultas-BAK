using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

[Route("api/[controller]")]
[ApiController]
public class EmpresaController : ControllerBase {
    private readonly string _connectionString;

    public EmpresaController(IConfiguration configuration) {
        _connectionString = configuration.GetConnectionString("CloudConnection");
    }

    [HttpGet("listado-cloud")]
    public IActionResult GetEmpresas() {
        try {
            var empresas = new List<object>();
            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                conn.Open();
                string sql = "SELECT Id AS IdEmpresa, Nombre AS NombreEmpresa FROM dbo.Empresas ORDER BY Nombre";
                using (SqlCommand cmd = new SqlCommand(sql, conn)) {
                    using (SqlDataReader rdr = cmd.ExecuteReader()) {
                        while (rdr.Read()) {
                            empresas.Add(new {
                                idEmpresa = rdr["IdEmpresa"],
                                nombreEmpresa = rdr["NombreEmpresa"].ToString()
                            });
                        }
                    }
                }
            }
            return Ok(empresas);
        } catch (Exception ex) {
            return BadRequest("Error en Backend: " + ex.Message);
        }
    }

    [HttpGet("analisis-crecimiento/{id}")]
    public async Task<IActionResult> GetAnalisisCrecimiento(int id) {
        try {
            var resultados = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();

                // Consultamos el histórico que el Worker llena semanalmente en AMAuditoria
                string sql = @"
                    SELECT FechaRegistro, TablaOrigen, Categoria, Cantidad 
                    FROM [AMAuditoria].[dbo].[HistorialCrecimientoNegocio] 
                    WHERE IdEmpresa = @Id 
                    ORDER BY FechaRegistro ASC";

                using (SqlCommand cmd = new SqlCommand(sql, conn)) {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            resultados.Add(new {
                                fecha = Convert.ToDateTime(reader["FechaRegistro"]).ToString("yyyy-MM-dd"), 
                                tabla = reader["TablaOrigen"].ToString(),
                                categoria = reader["Categoria"].ToString(),
                                cantidad = Convert.ToInt32(reader["Cantidad"])
                            });
                        }
                    }
                }
            }
            return Ok(resultados);
        } catch (Exception ex) {
            return BadRequest(new { error = true, mensaje = ex.Message });
        }
    }


    // =========================================================================
    // 🏢 ENDPOINTS DE ANÁLISIS DE EMPRESA ULTRA-OPTIMIZADOS (Milisegundos)
    // =========================================================================

    [HttpGet("analisis/{id}")]
    public async Task<IActionResult> GetAnalisisEmpresa(int id) {
        try {
            string baseActiva = "";
            var resultados = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();

                // 1. Obtener la BaseActiva (Consulta maestra ultra-rápida)
                string sqlMaestra = "SELECT BaseActiva FROM dbo.Empresas WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(sqlMaestra, conn)) {
                    cmd.Parameters.AddWithValue("@Id", id);
                    var res = await cmd.ExecuteScalarAsync();
                    baseActiva = res?.ToString();
                }

                if (string.IsNullOrWhiteSpace(baseActiva))
                    return Ok(new { baseDatos = "Sin asignar", datos = resultados });

                // 2. Cambiar a la base de datos de la empresa
                try {
                    await conn.ChangeDatabaseAsync(baseActiva);
                } catch {
                    return Ok(new { baseDatos = baseActiva, mensaje = "Base de datos no accesible", datos = resultados });
                }

                // 💡 3. LA MAGIA: Un solo script SQL dinámico para evitar el bucle foreach en C#
                // SQL Server calculará todo en memoria interna de golpe de forma ultra-eficiente
                string sqlScriptDinamico = @"
                DECLARE @Sql NVARCHAR(MAX) = '';

                SELECT @Sql = @Sql + '
                SELECT ''' + t.name + ''' AS [Tabla],
                       COUNT(*) as TotalE,
                       COALESCE(SUM(CASE WHEN ' + CASE WHEN c2.name IS NOT NULL THEN '[BorradoLogico]' ELSE '0' END + ' = 1 THEN 1 ELSE 0 END), 0) as Elim,
                       COALESCE(SUM(CASE WHEN ' + CASE WHEN c2.name IS NOT NULL THEN '[BorradoLogico]' ELSE '0' END + ' = 0 OR ' + CASE WHEN c2.name IS NOT NULL THEN '[BorradoLogico]' ELSE '0' END + ' IS NULL THEN 1 ELSE 0 END), 0) as Act,
                       CAST(' + CAST(MAX(p.rows) AS VARCHAR(20)) + ' AS BIGINT) AS TotalRowsInTable,
                       CAST(' + CAST(SUM(a.total_pages) * 8.0 / 1024.0 AS VARCHAR(20)) + ' AS FLOAT) AS TotalSizeMB
                FROM [' + t.name + '] WHERE [Id_Empresa] = @IdEmpresa UNION ALL '
                FROM sys.tables t 
                INNER JOIN sys.columns c ON t.object_id = c.object_id 
                INNER JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0,1)
                INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
                LEFT JOIN sys.columns c2 ON t.object_id = c2.object_id AND c2.name = 'BorradoLogico'
                WHERE c.name = 'Id_Empresa'
                GROUP BY t.name, c2.name;

                IF LEN(@Sql) > 0
                BEGIN
                    SET @Sql = SUBSTRING(@Sql, 1, LEN(@Sql) - 10) + ' ORDER BY [Tabla] ASC'; -- Quitamos el último UNION ALL
                    EXEC sp_executesql @Sql, N'@IdEmpresa INT', @IdEmpresa = @Id;
                END
                ELSE
                BEGIN
                    SELECT '''' AS [Tabla], 0 AS TotalE, 0 AS Elim, 0 AS Act, 0 AS TotalRowsInTable, 0.0 AS TotalSizeMB WHERE 1=0;
                END";

                using (SqlCommand cmdDinamico = new SqlCommand(sqlScriptDinamico, conn)) {
                    cmdDinamico.Parameters.AddWithValue("@Id", id);
                    using (SqlDataReader rdr = await cmdDinamico.ExecuteReaderAsync()) {
                        while (await rdr.ReadAsync()) {
                            string name = rdr["Tabla"].ToString();
                            long totalE = Convert.ToInt64(rdr["TotalE"]);
                            long totalRows = Convert.ToInt64(rdr["TotalRowsInTable"]);
                            double totalSizeMB = Convert.ToDouble(rdr["TotalSizeMB"]);

                            double pesoCalculado = 0;
                            if (totalRows > 0 && totalE > 0) {
                                pesoCalculado = (totalSizeMB / (double)totalRows) * totalE;
                            }

                            resultados.Add(new {
                                tabla = name,
                                activos = Convert.ToInt64(rdr["Act"]),
                                eliminados = Convert.ToInt64(rdr["Elim"]),
                                totalEmpresa = totalE,
                                pesoMB = pesoCalculado
                            });
                        }
                    }
                }

                return Ok(new { baseDatos = baseActiva, datos = resultados });
            }
        } catch (Exception ex) {
            return Ok(new { error = true, mensaje = ex.Message });
        }
    }


    [HttpGet("desglose-negocio/{id}")]
    public async Task<IActionResult> GetDesgloseNegocio(int id) {
        try {
            string baseActiva = "";
            var resultados = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();

                string sqlMaestra = "SELECT BaseActiva FROM dbo.Empresas WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(sqlMaestra, conn)) {
                    cmd.Parameters.AddWithValue("@Id", id);
                    var res = await cmd.ExecuteScalarAsync();
                    baseActiva = res?.ToString();
                }

                if (string.IsNullOrWhiteSpace(baseActiva))
                    return Ok(new { baseDatos = "Sin asignar", datos = resultados });

                try {
                    await conn.ChangeDatabaseAsync(baseActiva);
                } catch {
                    return Ok(new { baseDatos = baseActiva, mensaje = "Base de datos no accesible", datos = resultados });
                }

                // Obtenemos los tipos de Terceros y Documentos 
                string sqlUnificada = @"
            IF OBJECT_ID('FicheroTerceros', 'U') IS NOT NULL
            BEGIN
                SELECT 'FicheroTerceros' AS Tabla, Tipo, COUNT(*) AS Total
                FROM FicheroTerceros WHERE Id_Empresa = @Id AND (BorradoLogico = 0 OR BorradoLogico IS NULL) GROUP BY Tipo
            END
            
            IF OBJECT_ID('Documentos', 'U') IS NOT NULL
            BEGIN
                SELECT 'Documentos' AS Tabla, TipoDocumento AS Tipo, COUNT(*) AS Total
                FROM Documentos WHERE Id_Empresa = @Id AND (BorradoLogico = 0 OR BorradoLogico IS NULL) GROUP BY TipoDocumento
            END";

                // Inicializamos TODOS tus subtipos reales de Terceros a 0
                var conteoTerceros = new Dictionary<int, int> {
                { 0, 0 }, { 1, 0 }, { 2, 0 }, { 4, 0 }, { 5, 0 }, { 6, 0 }, { 7, 0 },
                { 8, 0 }, { 9, 0 }, { 10, 0 }, { 11, 0 }, { 12, 0 }, { 13, 0 }, { 14, 0 },
                { 15, 0 }, { 16, 0 }, { 17, 0 }, { 18, 0 }, { 19, 0 }, { 20, 0 }, { 21, 0 }, { 99, 0 }
            };

                // Inicializamos TODOS tus subtipos reales de Documentos a 0 (¡Incluyendo el 0, 1, 2...!)
                var conteoDocumentos = new Dictionary<int, int> {
                { 0, 0 }, { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 0 }, { 5, 0 },
                { 6, 0 }, { 7, 0 }, { 8, 0 }, { 9, 0 }, { 10, 0 }, { 11, 0 }, { 12, 0 }, { 13, 0 }
            };

                using (var cmd = new SqlCommand(sqlUnificada, conn)) {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = await cmd.ExecuteReaderAsync()) {

                        // Rellenamos el diccionario de Terceros con lo que devuelva SQL Server
                        while (await reader.ReadAsync()) {
                            int tipo = Convert.ToInt32(reader["Tipo"]);
                            int total = Convert.ToInt32(reader["Total"]);
                            if (conteoTerceros.ContainsKey(tipo)) {
                                conteoTerceros[tipo] = total;
                            } else {
                                conteoTerceros[tipo] = total; // Por si existiera un ID extra en BD
                            }
                        }

                        // Avanzamos al conjunto de resultados de Documentos y rellenamos su diccionario
                        if (await reader.NextResultAsync()) {
                            while (await reader.ReadAsync()) {
                                int tipo = reader["Tipo"] != DBNull.Value ? Convert.ToInt32(reader["Tipo"]) : -1;
                                int total = Convert.ToInt32(reader["Total"]);
                                if (conteoDocumentos.ContainsKey(tipo)) {
                                    conteoDocumentos[tipo] = total;
                                } else if (tipo != -1) {
                                    conteoDocumentos[tipo] = total;
                                }
                            }
                        }
                    }
                }

                // Añadimos al JSON todos los Terceros con su mapeo de texto correcto
                foreach (var kvp in conteoTerceros) {
                    string categoria = MapearTipoTercero(kvp.Key);
                    resultados.Add(new {
                        categoria = categoria,
                        cantidad = kvp.Value,
                        tabla = "FicheroTerceros"
                    });
                }

                // Añadimos al JSON todos los Documentos 
                foreach (var kvp in conteoDocumentos) {
                    string categoria = MapearTipoDocumento(kvp.Key);
                    resultados.Add(new {
                        categoria = categoria,
                        cantidad = kvp.Value,
                        tabla = "Documentos"
                    });
                }

                return Ok(new { baseDatos = baseActiva, datos = resultados });
            }
        } catch (Exception ex) {
            return Ok(new { error = true, mensaje = ex.Message });
        }
    }

    // MÉTODOS AUXILIARES DE MAPEO (Para limpiar el código de switch/case infinitos)
    private static string MapearTipoTercero(int tipo) {
        return tipo switch {
            0 => "Cliente",
            1 => "Proveedor",
            2 => "Aplicador",
            4 => "Asesor",
            5 => "Representante Legal",
            6 => "Taxista",
            7 => "Trabajador",
            8 => "Vendedor",
            9 => "Almacén",
            10 => "Sucursal",
            11 => "Entidades Administrativas",
            12 => "Transportista",
            13 => "Agente Transporte",
            14 => "Conductor",
            15 => "Autorizado",
            16 => "Puesto Compra",
            17 => "Socio",
            18 => "Productor",
            19 => "Laboratorio",
            20 => "Preparador",
            21 => "Empaquetador",
            99 => "Sin Determinar",
            _ => $"Otro (Tipo: {tipo})"
        };
    }

    private static string MapearTipoDocumento(int tipo) {
        return tipo switch {
            0 => "Facturas",
            1 => "Pedidos",
            2 => "Albaranes",
            3 => "Presupuestos",
            4 => "Contratos",
            5 => "Partes de caja",
            6 => "Inventarios",
            7 => "Bajas",
            8 => "Traspasos",
            9 => "Fabricación",
            10 => "Despieces",
            11 => "Liquidaciones",
            12 => "Partes de trabajo",
            13 => "Órdenes de trabajo",
            _ => $"Documento Tipo {tipo}"
        };
    }

}   