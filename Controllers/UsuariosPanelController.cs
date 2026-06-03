using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ALOControlEstadistica.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosPanelController : ControllerBase {
        // Usamos exactamente tu misma cadena de conexión
        private readonly string _connectionString = "Server=beta.amsystem.es;Database=AMSYSTEMRegistroCloud;User Id=sa;Password=Mk810osd12345;TrustServerCertificate=True;";

        // 1️⃣ ENDPOINT: LISTADO PAGINADO Y FILTRADO DE USUARIOS
        [HttpGet("usuarios")]
        public async Task<IActionResult> GetUsuarios([FromQuery] int pagina = 1, [FromQuery] int size = 8) {
            var usuarios = new List<object>();
            int totalCount = 0;

            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // Consulta A: Contar el total de usuarios activos (evitando borrados lógicos)
                    var countQuery = "SELECT COUNT(*) FROM [Usuarios] WHERE BoradoLogico = 0 OR BoradoLogico IS NULL";
                    using (var cmdCount = new SqlCommand(countQuery, conn)) {
                        totalCount = (int)await cmdCount.ExecuteScalarAsync();
                    }

                    // Consulta B: Traer los registros paginados usando OFFSET y FETCH (SQL Server moderno)
                    var offset = (pagina - 1) * size;
                    var dataQuery = @"
                        SELECT Usuario, Nombre, Apellidos, EMail, FechaCreacion, Desactivar, Id_Empresa, Id_GrupoUsuario 
                        FROM [Usuarios] 
                        WHERE BoradoLogico = 0 OR BoradoLogico IS NULL
                        ORDER BY FechaCreacion DESC
                        OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY";

                    using (var cmdData = new SqlCommand(dataQuery, conn)) {
                        cmdData.Parameters.AddWithValue("@Offset", offset);
                        cmdData.Parameters.AddWithValue("@Size", size);

                        using (var reader = await cmdData.ExecuteReaderAsync()) {
                            while (await reader.ReadAsync()) {
                                usuarios.Add(new {
                                    Usuario = reader.IsDBNull(0) ? "" : reader.GetString(0),
                                    Nombre = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Apellidos = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Email = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    FechaCreacion = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4),
                                    Desactivar = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                                    IdEmpresa = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6),
                                    IdGrupoUsuario = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7)
                                });
                            }
                        }
                    }
                }

                return Ok(new { Items = usuarios, TotalCount = totalCount });
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // 2️⃣ ENDPOINT: ESTADÍSTICAS PARA EL DONUT (ACTIVOS VS DESACTIVADOS)
        [HttpGet("stats-estados")]
        public async Task<IActionResult> GetStatsEstados() {
            var stats = new List<object>();
            try {
                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // Agrupamos en SQL directamente por el campo Desactivar
                    var query = @"
                        SELECT Desactivar, COUNT(*) as Cantidad 
                        FROM [Usuarios] 
                        WHERE BoradoLogico = 0 OR BoradoLogico IS NULL 
                        GROUP BY Desactivar";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            var desactivarVal = reader.GetValue(0);
                            // Si Desactivar es 1 o true -> EstadoId 99 (Inactivo en tu Front), si no -> 1 (Activo)
                            bool isDesactivado = desactivarVal != DBNull.Value && Convert.ToBoolean(desactivarVal);

                            stats.Add(new {
                                EstadoNombre = isDesactivado ? 99 : 1,
                                Cantidad = reader.GetInt32(1)
                            });
                        }
                    }
                }
                return Ok(stats);
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // 3️⃣ ENDPOINT: KPIs METRICAS DE TIEMPO (ALTAS DE USUARIOS)
        [HttpGet("kpis-tiempo")]
        public async Task<IActionResult> GetKpisTiempo() {
            try {
                var hoy = DateTime.Today;
                var inicioEstaSemana = hoy.AddDays(-(int)hoy.DayOfWeek + (int)DayOfWeek.Monday);
                var inicioSemanaPasada = inicioEstaSemana.AddDays(-7);
                var inicioEsteMes = new DateTime(hoy.Year, hoy.Month, 1);
                var inicioMesAnterior = inicioEsteMes.AddMonths(-1);
                var inicioEsteAno = new DateTime(hoy.Year, 1, 1);

                int conteoHoy = 0, conteoEstaSemana = 0, conteoSemanaPasada = 0;
                int conteoEsteMes = 0, conteoMesAnterior = 0, conteoEsteAno = 0;

                using (var conn = new SqlConnection(_connectionString)) {
                    await conn.OpenAsync();

                    // Nos traemos las fechas de creación válidas para procesar los KPIs en memoria rápidamente
                    var query = "SELECT FechaCreacion FROM [Usuarios] WHERE (BoradoLogico = 0 OR BoradoLogico IS NULL) AND FechaCreacion IS NOT NULL";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync()) {
                        while (await reader.ReadAsync()) {
                            DateTime fecha = reader.GetDateTime(0);

                            if (fecha.Date == hoy) conteoHoy++;
                            if (fecha >= inicioEstaSemana && fecha < inicioEstaSemana.AddDays(7)) conteoEstaSemana++;
                            if (fecha >= inicioSemanaPasada && fecha < inicioEstaSemana) conteoSemanaPasada++;
                            if (fecha >= inicioEsteMes && fecha < inicioEsteMes.AddMonths(1)) conteoEsteMes++;
                            if (fecha >= inicioMesAnterior && fecha < inicioEsteMes) conteoMesAnterior++;
                            if (fecha >= inicioEsteAno) conteoEsteAno++;
                        }
                    }
                }

                return Ok(new {
                    hoy = conteoHoy,
                    estaSemana = conteoEstaSemana,
                    semanaPasada = conteoSemanaPasada,
                    esteMes = conteoEsteMes,
                    mesAnterior = conteoMesAnterior,
                    esteAno = conteoEsteAno
                });
            } catch (Exception ex) { return BadRequest(ex.Message); }
        }
    }
}