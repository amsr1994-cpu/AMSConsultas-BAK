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

                // 3. Obtener tablas que tienen la columna Id_Empresa
                var tablas = new List<string>();
                string sqlTablas = "SELECT t.name FROM sys.tables t INNER JOIN sys.columns c ON t.object_id = c.object_id WHERE c.name = 'Id_Empresa'";
                using (SqlCommand cmdT = new SqlCommand(sqlTablas, conn)) {
                    using (SqlDataReader rdrT = await cmdT.ExecuteReaderAsync()) {
                        while (await rdrT.ReadAsync()) tablas.Add(rdrT["name"].ToString());
                    }
                }

                // 4. Bucle de conteo
                foreach (var tabla in tablas) {
                    try {
                        // CONTEO 1: Total absoluto de la tabla en esta BD (REGISTROS BD)
                        long totalBD = 0;
                        using (var cmd1 = new SqlCommand($"SELECT COUNT(*) FROM [{tabla}]", conn)) {
                            totalBD = Convert.ToInt64(await cmd1.ExecuteScalarAsync());
                        }

                        // CONTEO 2: Datos específicos de la empresa seleccionada
                        // Usamos Id_Empresa (con guion bajo) que es como se llama en tu BD
                        int totalE = 0, act = 0, elim = 0;
                        string sqlE = $@"
                        SELECT 
                            COUNT(*) as TotalE,
                            SUM(CASE WHEN BorradoLogico = 1 THEN 1 ELSE 0 END) as Elim,
                            SUM(CASE WHEN BorradoLogico = 0 OR BorradoLogico IS NULL THEN 1 ELSE 0 END) as Act
                        FROM [{tabla}] 
                        WHERE Id_Empresa = @Id";

                        using (var cmd2 = new SqlCommand(sqlE, conn)) {
                            cmd2.Parameters.AddWithValue("@Id", id);
                            using (var rdrE = await cmd2.ExecuteReaderAsync()) {
                                if (await rdrE.ReadAsync()) {
                                    totalE = rdrE["TotalE"] != DBNull.Value ? Convert.ToInt32(rdrE["TotalE"]) : 0;
                                    elim = rdrE["Elim"] != DBNull.Value ? Convert.ToInt32(rdrE["Elim"]) : 0;
                                    act = rdrE["Act"] != DBNull.Value ? Convert.ToInt32(rdrE["Act"]) : 0;
                                }
                            }
                        }

                        resultados.Add(new {
                            tabla = tabla,
                            registrosBD = totalBD,
                            totalEmpresa = totalE,
                            activos = act,
                            eliminados = elim
                        });
                    } catch {
                        // Si una tabla falla (ej. no tiene BorradoLogico), intentamos al menos traer el total
                        continue;
                    }
                }
                return Ok(new { baseDatos = baseActiva, datos = resultados });
            }
        } catch (Exception ex) {
            return Ok(new { error = true, mensaje = ex.Message });
        }
    }
}