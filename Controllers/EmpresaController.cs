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

                foreach (var tabla in tablas) {
                    try {
                        // Consultamos activos y eliminados específicos para la empresa seleccionada
                        // Usamos Id_Empresa (con guion bajo)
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
                                    resultados.Add(new {
                                        tabla = tabla,
                                        activos = Convert.ToInt64(rdrE["Act"]),
                                        eliminados = Convert.ToInt64(rdrE["Elim"]),
                                        totalEmpresa = Convert.ToInt64(rdrE["TotalE"])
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
}