namespace AMSTraspasosResiplusResivip.Models;

public class ResultadoTraspaso {
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int FilasAfectadas { get; set; }
    public string Fecha { get; set; } = string.Empty;
}
