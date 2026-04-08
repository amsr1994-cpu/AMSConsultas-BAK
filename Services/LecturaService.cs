using ALOControlEstadistica.Data;
using ALOControlEstadistica.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ALOControlEstadistica.Services {
    public class LecturaService : ILecturaService, IKpiService {
        private readonly ApplicationDbContext _context;

        public LecturaService(ApplicationDbContext context) {
            _context = context;
        }

        public async Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string nombreKpi, string? archivoKpi = null) {
            string baseDir = AppContext.BaseDirectory;
            string rutaProyecto = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
            string rutaQueries = Path.Combine(rutaProyecto, "Queries");
            string rutaCarpeta = Path.Combine(rutaQueries, nombreKpi);

            List<string> archivosSql = new List<string>();

            if (Directory.Exists(rutaCarpeta)) {
                if (!string.IsNullOrEmpty(archivoKpi)) {
                    string rutaArchivo = Path.Combine(rutaCarpeta, archivoKpi);
                    if (File.Exists(rutaArchivo)) archivosSql.Add(rutaArchivo);
                    else archivosSql.AddRange(Directory.GetFiles(rutaCarpeta, "*.sql"));
                } else {
                    archivosSql.AddRange(Directory.GetFiles(rutaCarpeta, "*.sql"));
                }
            }

            var listaFinal = new List<dynamic>();
            if (archivosSql.Count == 0) return listaFinal;

            using (var command = _context.Database.GetDbConnection().CreateCommand()) {
                await _context.Database.OpenConnectionAsync();

                foreach (var archivo in archivosSql) {
                    try {
                        string sql = await File.ReadAllTextAsync(archivo);
                        command.CommandText = sql;

                        using (var reader = await command.ExecuteReaderAsync()) {
                            while (await reader.ReadAsync()) {
                                var fila = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++) {
                                    fila.Add(reader.GetName(i), reader.GetValue(i));
                                }
                                listaFinal.Add(fila);
                            }
                        }
                    } catch (Exception) { /* Ignorar errores individuales */ }
                }
            }
            return listaFinal;
        }

        // Métodos requeridos por las interfaces
        public async Task<int> ObtenerTotalLecturasAsync() {
            return await Task.FromResult(0);
        }

        public async Task<SeguridadDto> ObtenerSeguridadAsync() {
            return new SeguridadDto { IntentosLoginFallidos = 5, UsuariosBloqueados = 1, AccesosSospechosos = 0 };
        }

        public async Task<MantenimientoDto> ObtenerMantenimientoAsync() {
            return new MantenimientoDto { FragmentacionIndicesPorcentaje = 12.5, UltimaCopiaSeguridad = DateTime.Now.AddHours(-2), EspacioLibreBaseDatosMB = 1024 };
        }
    }
}