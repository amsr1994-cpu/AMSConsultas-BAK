namespace AMSTraspasosResiplusResivip.Models;

// Este se usará para el POST (Crear)
public class CrearConsultaDto {
    public string NombreArchivo { get; set; } = string.Empty;
    public string ContenidoSql { get; set; } = string.Empty;
}

// Este se usará para el PUT (Editar)
public class EditarConsultaDto {
    public string NombreActual { get; set; } = string.Empty;
    public string NuevoNombre { get; set; } = string.Empty;
    public string NuevoContenido { get; set; } = string.Empty;
}