namespace AMSTraspasosResiplusResivip.Models; // Asegúrate de que el namespace coincida con tu proyecto

public class TraspasoRequest {
    // El nombre del archivo .sql (ej: "TraspasoPacientes.sql")
    public string Nombre { get; set; } = string.Empty;

    // El nombre de la base de datos de donde salen los datos
    public string Origen { get; set; } = string.Empty;

    // El nombre de la base de datos a donde van los datos
    public string Destino { get; set; } = string.Empty;
}