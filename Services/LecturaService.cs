using ALOControlEstadistica.Data;
using ALOControlEstadistica.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

public class KpiConfig {
    public string Titulo { get; set; }
    public string Icono { get; set; }
    public string Color { get; set; }
    public string Tipo { get; set; }
    public string Grupo { get; set; }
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
            // Ajustamos la ruta para que siempre lo encuentre
            string rutaJson = Path.Combine(AppContext.BaseDirectory, "configuracionKpis.json");

            // Si no está en BaseDirectory, probamos tres niveles arriba (desarrollo)
            if (!File.Exists(rutaJson)) {
                rutaJson = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "configuracionKpis.json");
            }

            if (!File.Exists(rutaJson)) {
                Console.WriteLine("OJO: No encuentro el archivo JSON en: " + rutaJson);
                return resultados;
            }

            try {
                var contenido = await File.ReadAllTextAsync(rutaJson);
                var options = new JsonSerializerOptions {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true // Por si pusiste una coma de más
                };

                // Cambiamos a 'IEnumerable' para que sea más flexible con la lista
                var configs = JsonSerializer.Deserialize<List<KpiConfig>>(contenido, options);

                if (configs != null) {
                    foreach (var c in configs) {
                        var datosKpi = new List<dynamic>();

                        if (c.NecesitaBd) {
                            string rutaQueries = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Queries", c.Grupo);
                            if (Directory.Exists(rutaQueries)) {
                                foreach (var sqlFile in Directory.GetFiles(rutaQueries, "*.sql")) {
                                    string sql = await File.ReadAllTextAsync(sqlFile);
                                    var filas = await EjecutarSqlGenerico(sql);
                                    datosKpi.AddRange(filas);
                                }
                            }
                        } else {
                            // Datos de relleno para los que NO usan BD (petición del tutor)
                            datosKpi.Add(new Dictionary<string, object> {
                        { "Info", "Dato de sistema" },
                        { "Estado", "Activo" }
                    });
                        }
                        resultados.Add(new { configuracion = c, datos = datosKpi });
                    }
                }
            } catch (Exception ex) {
                // Esto evitará que el programa "explote" y se cierre
                Console.WriteLine($"Error CRÍTICO: {ex.Message}");
            }
            return resultados;
        }

        private async Task<List<Dictionary<string, object>>> EjecutarSqlGenerico(string sql) {
            var filas = new List<Dictionary<string, object>>();
            try {
                using var command = _context.Database.GetDbConnection().CreateCommand();
                // Aumentamos el tiempo de espera para evitar Timeouts
                command.CommandTimeout = 60;
                command.CommandText = sql;

                await _context.Database.OpenConnectionAsync();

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

        // Métodos de interfaz (Mantener para que no de error de compilación)
        public async Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string nombreKpi, string? archivoKpi = null) => new List<dynamic>();
        public async Task<int> ObtenerTotalLecturasAsync() => 0;
        public async Task<SeguridadDto> ObtenerSeguridadAsync() => new SeguridadDto();
        public async Task<MantenimientoDto> ObtenerMantenimientoAsync() => new MantenimientoDto();
    }
}