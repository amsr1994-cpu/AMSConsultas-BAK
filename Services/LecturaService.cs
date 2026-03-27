using ALOControlEstadistica.Data;
using Microsoft.EntityFrameworkCore;

namespace ALOControlEstadistica.Services {
    public class LecturaService : ILecturaService, IKpiService {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly string _queriesPath;

        public LecturaService(IConfiguration configuration, ApplicationDbContext context) {
            _configuration = configuration;
            _context = context;
            _queriesPath = Path.Combine(Directory.GetCurrentDirectory(), "Queries");
        }

        public async Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string nombreKpi, string? archivoKpi = null) {
            // Quitamos espacios de la ruta para cumplir con el requisito
            string nombreCarpetaLimpio = nombreKpi.Replace(" ", "");
            string rutaCarpeta = Path.Combine(_queriesPath, nombreCarpetaLimpio);

            var listaResultados = new List<dynamic>();
            string[] archivosSql;

            if (!string.IsNullOrEmpty(archivoKpi)) {
                string nombreArchivoLimpio = archivoKpi.Replace(" ", "");
                string rutaArchivo = Path.Combine(rutaCarpeta, $"{nombreArchivoLimpio}.sql");
                if (!File.Exists(rutaArchivo)) throw new Exception($"El KPI '{archivoKpi}' no existe.");
                archivosSql = [rutaArchivo];
            } else {
                if (!Directory.Exists(rutaCarpeta)) throw new Exception($"La categoría '{nombreKpi}' no existe.");
                archivosSql = Directory.GetFiles(rutaCarpeta, "*.sql");
            }

            // Ejecución con Entity Framework (sustituyendo SqlConnection/Dapper)
            using (var command = _context.Database.GetDbConnection().CreateCommand()) {
                await _context.Database.OpenConnectionAsync();

                foreach (var archivo in archivosSql) {
                    string sql = await File.ReadAllTextAsync(archivo);
                    command.CommandText = sql;

                    using (var reader = await command.ExecuteReaderAsync()) {
                        var resultados = new List<Dictionary<string, object>>();
                        while (await reader.ReadAsync()) {
                            var fila = new Dictionary<string, object>();
                            for (int i = 0; i < reader.FieldCount; i++) {
                                fila.Add(reader.GetName(i), reader.GetValue(i));
                            }
                            resultados.Add(fila);
                        }

                        listaResultados.Add(new {
                            Consulta = Path.GetFileNameWithoutExtension(archivo),
                            Resultado = resultados
                        });
                    }
                }
            }
            return listaResultados;
        }

        public async Task<int> ObtenerTotalLecturasAsync() {
            return await Task.FromResult(0);
        }
    }
}
