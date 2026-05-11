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


    [HttpGet("analisis/{id}")]
    public async Task<IActionResult> GetAnalisisEmpresa(int id) {
        try {
            string baseActiva = "";
            var resultados = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();

                // 1. Obtener la BaseActiva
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

                // 3. Obtener tablas, TOTAL de filas de la tabla y TAMAÑO total (Para la regla de 3)
                // Usamos una Tupla para guardar la información de cada tabla
                var tablasInfo = new List<(string Name, long TotalRows, double TotalSizeMB)>();

                string sqlTablas = @"
                    SELECT 
                        t.name, 
                        MAX(p.rows) AS TotalRowsInTable,
                        SUM(a.total_pages) * 8.0 / 1024.0 AS TotalSizeMB
                    FROM sys.tables t 
                    INNER JOIN sys.columns c ON t.object_id = c.object_id 
                    INNER JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0,1)
                    INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
                    WHERE c.name = 'Id_Empresa'
                    GROUP BY t.name";

                using (SqlCommand cmdT = new SqlCommand(sqlTablas, conn)) {
                    using (SqlDataReader rdrT = await cmdT.ExecuteReaderAsync()) {
                        while (await rdrT.ReadAsync()) {
                            tablasInfo.Add((
                                rdrT["name"].ToString(),
                                Convert.ToInt64(rdrT["TotalRowsInTable"]),
                                Convert.ToDouble(rdrT["TotalSizeMB"])
                            ));
                        }
                    }
                }

                foreach (var tablaInfo in tablasInfo) {
                    string tabla = tablaInfo.Name;
                    try {
                        // Consultamos activos y eliminados específicos para la empresa seleccionada
                        string sqlE = $@"
                            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('[{tabla}]') AND name = 'BorradoLogico')
                            BEGIN
                                SELECT 
                                    COUNT(*) as TotalE,
                                    COALESCE(SUM(CASE WHEN BorradoLogico = 1 THEN 1 ELSE 0 END), 0) as Elim,
                                    COALESCE(SUM(CASE WHEN BorradoLogico = 0 OR BorradoLogico IS NULL THEN 1 ELSE 0 END), 0) as Act
                                FROM [{tabla}] 
                                WHERE Id_Empresa = @Id
                            END
                            ELSE
                            BEGIN
                                SELECT COUNT(*) as TotalE, 0 as Elim, COUNT(*) as Act 
                                FROM [{tabla}] 
                                WHERE Id_Empresa = @Id
                            END";

                        using (var cmdE = new SqlCommand(sqlE, conn)) {
                            cmdE.Parameters.AddWithValue("@Id", id);
                            using (var rdrE = await cmdE.ExecuteReaderAsync()) {
                                if (await rdrE.ReadAsync()) {
                                    long totalE = Convert.ToInt64(rdrE["TotalE"]);
                                    double pesoCalculado = 0;

                                    // REGLA DE 3: Si la tabla tiene datos, calculamos el peso proporcional
                                    if (tablaInfo.TotalRows > 0 && totalE > 0) {
                                        pesoCalculado = (tablaInfo.TotalSizeMB / (double)tablaInfo.TotalRows) * totalE;
                                    }

                                    resultados.Add(new {
                                        tabla = tabla,
                                        activos = Convert.ToInt64(rdrE["Act"]),
                                        eliminados = Convert.ToInt64(rdrE["Elim"]),
                                        totalEmpresa = totalE,
                                        pesoMB = pesoCalculado // <--- Aquí enviamos el dato que Vue estaba esperando
                                    });
                                }
                            }
                        }
                    } catch { continue; }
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

                // 1. Obtener la BaseActiva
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

                // 3. Consultar FicheroTerceros con control de errores individual
                try {
                    string sqlTerceros = @"
        IF OBJECT_ID('FicheroTerceros', 'U') IS NOT NULL
        BEGIN
            -- ¡AQUÍ ESTÁ EL CAMBIO! Quitamos el SubTipo del SELECT y del GROUP BY
            SELECT Tipo, COUNT(*) AS Total
            FROM FicheroTerceros 
            WHERE Id_Empresa = @Id
            GROUP BY Tipo
        END";

                    bool tieneTerceros = false;
                    using (var cmd = new SqlCommand(sqlTerceros, conn)) {
                        cmd.Parameters.AddWithValue("@Id", id);
                        using (var reader = await cmd.ExecuteReaderAsync()) {
                            while (await reader.ReadAsync()) {
                                tieneTerceros = true;
                                int tipo = Convert.ToInt32(reader["Tipo"]);
                                int total = Convert.ToInt32(reader["Total"]);
                                string categoria = "Desconocido";

                                switch (tipo) {
                                    case 0: categoria = "Cliente"; break;
                                    case 1: categoria = "Proveedor"; break;
                                    case 2: categoria = "Aplicador"; break;
                                    case 4: categoria = "Asesor"; break;
                                    case 5: categoria = "Representante Legal"; break;
                                    case 6: categoria = "Taxista"; break;
                                    case 7: categoria = "Trabajador"; break;
                                    case 8: categoria = "Vendedor"; break;
                                    case 9: categoria = "Almacén"; break;
                                    case 10: categoria = "Sucursal"; break;
                                    case 11: categoria = "Entidades Administrativas"; break;
                                    case 12: categoria = "Transportista"; break;
                                    case 13: categoria = "Agente Transporte"; break;
                                    case 14: categoria = "Conductor"; break;
                                    case 15: categoria = "Autorizado"; break;
                                    case 16: categoria = "Puesto Compra"; break;
                                    case 17: categoria = "Socio"; break;
                                    case 18: categoria = "Productor"; break;
                                    case 19: categoria = "Laboratorio"; break;
                                    case 20: categoria = "Preparador"; break;
                                    case 21: categoria = "Empaquetador"; break;
                                    case 99: categoria = "Sin Determinar"; break;
                                    default: categoria = $"Otro (Tipo: {tipo})"; break;
                                }

                                resultados.Add(new { categoria = categoria, cantidad = total, tabla = "FicheroTerceros" });
                            }
                        }
                    }
                    if (!tieneTerceros) resultados.Add(new { categoria = "Sin registros para esta empresa", cantidad = 0, tabla = "FicheroTerceros" });

                } catch (Exception ex) {
                    resultados.Add(new { categoria = "Error SQL", cantidad = 0, tabla = "FicheroTerceros (" + ex.Message + ")" });
                }

                // 4. Consultar Documentos con control de errores individual
                try {
                    string sqlDocumentos = @"
        IF OBJECT_ID('Documentos', 'U') IS NOT NULL
        BEGIN
            SELECT Tipo, COUNT(*) AS Total
            FROM Documentos 
            WHERE Id_Empresa = @Id
            GROUP BY Tipo
        END";

                    bool tieneDocumentos = false;
                    using (var cmd = new SqlCommand(sqlDocumentos, conn)) {
                        cmd.Parameters.AddWithValue("@Id", id);
                        using (var reader = await cmd.ExecuteReaderAsync()) {
                            while (await reader.ReadAsync()) {
                                tieneDocumentos = true;
                                int tipo = reader["Tipo"] != DBNull.Value ? Convert.ToInt32(reader["Tipo"]) : -1;
                                int total = Convert.ToInt32(reader["Total"]);

                                string categoria = $"Documento Tipo {tipo}";

                                // ¡AQUÍ ESTÁ LA MAGIA DEL ENUM DEL PROFESOR!
                                switch (tipo) {
                                    case 0: categoria = "Facturas"; break;
                                    case 1: categoria = "Pedidos"; break;
                                    case 2: categoria = "Albaranes"; break;
                                    case 3: categoria = "Presupuestos"; break;
                                    case 4: categoria = "Contratos"; break;
                                    case 5: categoria = "Partes de caja"; break;
                                    case 6: categoria = "Inventarios"; break;
                                    case 7: categoria = "Bajas"; break;
                                    case 8: categoria = "Traspasos"; break;
                                    case 9: categoria = "Fabricación"; break;
                                    case 10: categoria = "Despieces"; break;
                                    case 11: categoria = "Liquidaciones"; break;
                                    case 12: categoria = "Partes de trabajo"; break;
                                    case 13: categoria = "Órdenes de trabajo"; break;
                                }

                                resultados.Add(new { categoria = categoria, cantidad = total, tabla = "Documentos" });
                            }
                        }
                    }
                    if (!tieneDocumentos) resultados.Add(new { categoria = "Sin registros para esta empresa", cantidad = 0, tabla = "Documentos" });

                } catch (Exception ex) {
                    resultados.Add(new { categoria = "Error SQL: Revisa columnas", cantidad = 0, tabla = "Documentos (" + ex.Message + ")" });
                }

                return Ok(new { baseDatos = baseActiva, datos = resultados });
            }
        } catch (Exception ex) {
            return Ok(new { error = true, mensaje = ex.Message });
        }
    }

}