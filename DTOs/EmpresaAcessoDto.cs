public class EmpresaAccesoDto {
    public string NombreEmpresa { get; set; }
    public string RazonSocial { get; set; }
    public string NifCif { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaCaducidad { get; set; }
    public string Estado { get; set; } // Esto vendrá de la tabla EstadoEmpresa
}