using ALOControlEstadistica.Data;
using ALOControlEstadistica.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

public class KpiConfig {
    public string Titulo { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Grupo { get; set; } = string.Empty;
    public bool NecesitaBd { get; set; }
}

namespace ALOControlEstadistica.Services {
    public class LecturaService : ILecturaService, IKpiService {
        private readonly ApplicationDbContext _context;

        public LecturaService(ApplicationDbContext context) {
            _context = context;
        }

        public async Task<List<dynamic>> ObtenerTodoConfiguradoAsync() {
            var resultados = new List<dynamic>();
            // Usamos la ruta que te funcionaba hace 5 días
            string rutaJson = Path.Combine(AppContext.BaseDirectory, "configuracionKpis.json");
            if (!File.Exists(rutaJson)) {
                rutaJson = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "configuracionKpis.json");
            }

            try {
                var contenido = await File.ReadAllTextAsync(rutaJson);
                var configs = JsonSerializer.Deserialize<List<KpiConfig>>(contenido, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (configs != null) {
                    foreach (var c in configs) {
                        var datosKpi = new List<dynamic>();
                        if (c.NecesitaBd) {
                            // Esta es la ruta exacta basada en tu explorador de archivos
                            string rutaQueries = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Queries", c.Grupo);

                            if (Directory.Exists(rutaQueries)) {
                                foreach (var sqlFile in Directory.GetFiles(rutaQueries, "*.sql")) {
                                    string sql = await File.ReadAllTextAsync(sqlFile);
                                    var filas = await EjecutarSqlGenerico(sql);
                                    datosKpi.AddRange(filas);
                                }
                            }
                        } else {
                            datosKpi.Add(new Dictionary<string, object> { { "Info", "Dato de sistema" }, { "Estado", "Activo" } });
                        }
                        resultados.Add(new { configuracion = c, datos = datosKpi });
                    }
                }
            } catch (Exception ex) {
                Console.WriteLine($"Error CRÍTICO: {ex.Message}");
            }
            return resultados;
        }

        private async Task<List<Dictionary<string, object>>> EjecutarSqlGenerico(string sql) {
            var filas = new List<Dictionary<string, object>>();
            try {
                var connection = _context.Database.GetDbConnection();

                // Abrimos primero
                if (connection.State != ConnectionState.Open) await _context.Database.OpenConnectionAsync();

                // Cambiamos a master (Esto es lo que faltaba en la versión de hace 5 días para que diera datos)
                if (connection.Database != "master") connection.ChangeDatabase("master");

                using var command = connection.CreateCommand();
                command.CommandTimeout = 60;
                command.CommandText = sql;

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) {
                    var fila = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++) {
                        fila.Add(reader.GetName(i), reader.GetValue(i));
                    }
                    filas.Add(fila);
                }
            } catch (Exception ex) {
                Console.WriteLine($"Error ejecutando SQL: {ex.Message}");
            }
            return filas;
        }

        public async Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string n, string? a = null) => new List<dynamic>();
        public async Task<int> ObtenerTotalLecturasAsync() => 0;
        public async Task<SeguridadDto> ObtenerSeguridadAsync() => new SeguridadDto();
        public async Task<MantenimientoDto> ObtenerMantenimientoAsync() => new MantenimientoDto();
    }
}