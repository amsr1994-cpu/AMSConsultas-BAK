namespace AMSTraspasosResiplusResivip.Models; // Asegúrate de que el namespace coincida con tu proyecto

public class TraspasoRequest {
    // El nombre del archivo .sql (ej: "TraspasoPacientes.sql")
    public string Nombre { get; set; } = string.Empty;

    // El nombre de la base de datos de donde salen los datos
    public string Origen { get; set; } = string.Empty;

    // El nombre de la base de datos a donde van los datos
    public string Destino { get; set; } = string.Empty; 

    // La dirección del servidor (ej: "localhost" o "192.168.1.50")
    public string Ruta { get; set; } = string.Empty;

    // Tiempo de espera en segundos para la conexión
    public int Timeout { get; set; } = 30; // Valor por defecto de 30 segundos              
    public string DbOrigen { get; set; }           // B.D. Binaria ResiPlus
    public string DbPrincipalOrigen { get; set; }  // B.D. Principal ResiPlus
    public string TablaOrigen { get; set; }        // Ej: 'fotos' o 'Documentos'
    public string DbVipPrincipal { get; set; }     // B.D. Principal ResiteVIP
    public string DbVipDocumentos { get; set; }    // B.D. Destino Documentos
    public string ColumnaId { get; set; }          // Ej: "IdFoto" o "IdDocumento"
    public string ColumnaArchivo { get; set; }     // Ej: "CodigoFoto" o "Fichero"
}