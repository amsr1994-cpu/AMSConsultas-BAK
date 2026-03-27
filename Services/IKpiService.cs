namespace ALOControlEstadistica.Services {
    // La interfaz define "qué" hace el servicio sin decir "cómo"
    public interface IKpiService {
        // Añadimos el parámetro opcional archivoKpi
        Task<IEnumerable<dynamic>> ObtenerDatosKpiAsync(string nombreKpi, string? archivoKpi = null);
        Task<int> ObtenerTotalLecturasAsync();
    }
}