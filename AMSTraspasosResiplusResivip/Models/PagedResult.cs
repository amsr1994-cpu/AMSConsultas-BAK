namespace AMSTraspasosResiplusResivip.Models;

public class PagedResult {
    // La lista de filas de la página actual
    public List<Dictionary<string, object>> Items { get; set; } = new();

    // El conteo total de filas en la tabla (necesario para la paginación de Vue)
    public int TotalItems { get; set; }
}