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

                // 1. Obtener la BASE_ACTIVA de la maestra
                string sqlMaestra = "SELECT BaseActiva FROM dbo.Empresas WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(sqlMaestra, conn)) {
                    cmd.Parameters.AddWithValue("@Id", id);
                    var res = await cmd.ExecuteScalarAsync();
                    baseActiva = res?.ToString();
                }

                if (string.IsNullOrWhiteSpace(baseActiva))
                    return Ok(new { baseDatos = "Sin asignar", datos = resultados });

                // 2. Intentar cambiar de base de datos
                try {
                    await conn.ChangeDatabaseAsync(baseActiva);
                } catch (SqlException) {
                    return Ok(new { baseDatos = baseActiva, mensaje = "Base de datos no encontrada localmente", datos = resultados });
                }

                // 3. Obtener tablas que contienen la columna Id_Empresa
                string sqlTablas = "SELECT t.name FROM sys.tables t INNER JOIN sys.columns c ON t.object_id = c.object_id WHERE c.name = 'Id_Empresa'";
                var tablas = new List<string>();
                using (SqlCommand cmdT = new SqlCommand(sqlTablas, conn)) {
                    using (SqlDataReader rdrT = await cmdT.ExecuteReaderAsync()) {
                        while (await rdrT.ReadAsync()) tablas.Add(rdrT["name"].ToString());
                    }
                }

                // 4. Conteo de registros para el ID seleccionado
                foreach (var tabla in tablas) {
                    try {
                        string sqlCount = $"SELECT COUNT(*) FROM [{tabla}] WHERE Id_Empresa = @Id";
                        using (SqlCommand cmdC = new SqlCommand(sqlCount, conn)) {
                            cmdC.Parameters.AddWithValue("@Id", id);
                            int count = (int)await cmdC.ExecuteScalarAsync();

                            // ELIMINAMOS el "if (count > 0)" para devolverlo TODO
                            resultados.Add(new {
                                tabla = tabla,
                                registros = count // Aquí irá 0 si no hay datos
                            });
                        }
                    } catch { continue; }
                }
            }
            return Ok(new { baseDatos = baseActiva, datos = resultados });
        } catch (Exception ex) {
            return Ok(new { error = true, mensaje = ex.Message });
        }
    }
}