using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

[Route("api/[controller]")]
[ApiController]
public class EmpresaController : ControllerBase {
    private readonly string _connectionString;

    // El constructor recibe la configuración del appsettings.json
    public EmpresaController(IConfiguration configuration) {
        _connectionString = configuration.GetConnectionString("CloudConnection");
    }

    [HttpGet("listado-cloud")]
    public IActionResult GetEmpresas() {
        try {
            var empresas = new List<object>();
            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                conn.Open();
                // 1. Corregimos los nombres de las columnas reales (Id y Nombre)
                // 2. Usamos "AS" para que el JSON siga teniendo los nombres que el Frontend espera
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
    public IActionResult GetAnalisisEmpresa(int id) {
        try {
            // Por ahora, devolvemos un objeto vacío o un mensaje de éxito 
            // para que el Frontend no dé error 404
            return Ok(new { mensaje = "Análisis para la empresa " + id + " completado" });
        } catch (Exception ex) {
            return BadRequest(ex.Message);
        }
    }
}