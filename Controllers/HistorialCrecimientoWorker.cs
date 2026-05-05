using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ALOControlEstadistica.Workers {

    public class HistorialCrecimientoWorker : BackgroundService {
        private readonly string _connectionString;

        public HistorialCrecimientoWorker(IConfiguration configuration) {
            // USAMOS LA CONEXIÓN CLOUD QUE SÍ TIENE LOS DATOS
            _connectionString = configuration.GetConnectionString("CloudConnection");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
            while (!stoppingToken.IsCancellationRequested) {
                try {
                    await GuardarFotografiaSemanalAsync();
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] WORKER: ¡Éxito! Datos guardados en amauditoria.");
                } catch (Exception ex) {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ERROR: {ex.Message}");
                }

                // Espera de 1 minuto para pruebas. Luego cambiar a 7 días.
                await Task.Delay(TimeSpan.FromDays(7), stoppingToken);
            }
        }

        private async Task GuardarFotografiaSemanalAsync() {
            using (SqlConnection conn = new SqlConnection(_connectionString)) {
                await conn.OpenAsync();

                // Confirmación visual en consola
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] WORKER: Conectado con éxito a {conn.Database} en el servidor 192.168.1.131");

                var empresas = new List<(int Id, string BaseActiva)>();

                // 1. Sacamos la lista de empresas de la base de datos Cloud
                string sqlEmpresas = "SELECT Id, BaseActiva FROM dbo.Empresas WHERE BaseActiva IS NOT NULL AND BaseActiva <> ''";

                using (SqlCommand cmdEmpresas = new SqlCommand(sqlEmpresas, conn))
                using (SqlDataReader reader = await cmdEmpresas.ExecuteReaderAsync()) {
                    while (await reader.ReadAsync()) {
                        empresas.Add((Convert.ToInt32(reader["Id"]), reader["BaseActiva"].ToString()));
                    }
                }

                // 2. Recorremos cada base de datos de cliente (AMERP_1, AMERP_2...)
                foreach (var emp in empresas) {
                    try {
                        // INSERT DE TERCEROS
                        string sqlTerceros = $@"
                            IF OBJECT_ID('[{emp.BaseActiva}].dbo.FicheroTerceros', 'U') IS NOT NULL
                            BEGIN
                                INSERT INTO [AMAuditoria].dbo.HistorialCrecimientoNegocio (IdEmpresa, TablaOrigen, Categoria, Cantidad)
                                SELECT @IdEmpresa, 'FicheroTerceros', 
                                    CASE Tipo 
                                        WHEN 0 THEN 'Cliente' WHEN 1 THEN 'Proveedor' WHEN 2 THEN 'Aplicador'
                                        ELSE 'Otro'
                                    END,
                                    COUNT(*)
                                FROM [{emp.BaseActiva}].dbo.FicheroTerceros
                                GROUP BY Tipo
                            END";

                        using (SqlCommand cmd = new SqlCommand(sqlTerceros, conn)) {
                            cmd.Parameters.AddWithValue("@IdEmpresa", emp.Id);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // INSERT DE DOCUMENTOS
                        string sqlDocumentos = $@"
                            IF OBJECT_ID('[{emp.BaseActiva}].dbo.Documentos', 'U') IS NOT NULL
                            BEGIN
                                INSERT INTO [AMAuditoria].dbo.HistorialCrecimientoNegocio (IdEmpresa, TablaOrigen, Categoria, Cantidad)
                                SELECT @IdEmpresa, 'Documentos', 
                                    CASE Tipo 
                                        WHEN 0 THEN 'Facturas' WHEN 1 THEN 'Pedidos' WHEN 2 THEN 'Albaranes'
                                        ELSE 'Otro Doc'
                                    END,
                                    COUNT(*)
                                FROM [{emp.BaseActiva}].dbo.Documentos
                                GROUP BY Tipo
                            END";

                        using (SqlCommand cmd = new SqlCommand(sqlDocumentos, conn)) {
                            cmd.Parameters.AddWithValue("@IdEmpresa", emp.Id);
                            await cmd.ExecuteNonQueryAsync();
                        }
                    } catch (Exception ex) {
                        Console.WriteLine($"Aviso: No se pudo procesar la base de datos {emp.BaseActiva}: {ex.Message}");
                    }
                }
            }
        }
    }
}