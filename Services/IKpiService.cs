using ALOControlEstadistica.DTOs;

namespace ALOControlEstadistica.Services {
    public interface IKpiService {
        // El método para las consultas dinámicas que ya tenías
        Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string nombreKpi, string? archivoKpi = null);
        Task<List<dynamic>> ObtenerTodoConfiguradoAsync();

        // Los dos nuevos métodos para las tarjetas fijas
        Task<SeguridadDto> ObtenerSeguridadAsync();
        Task<MantenimientoDto> ObtenerMantenimientoAsync();
    }
}