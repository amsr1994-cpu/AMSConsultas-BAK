using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ALOControlEstadistica.Models {
    [Table("Usuarios")] // Nombre exacto de la tabla en SQL
    public class LecturaKpi {
        [Key]
        [Column("Id")] // Usamos esta columna como identificador
        public int PK_ID { get; set; }

        // No necesitamos mapear más columnas ahora; para contar filas esto basta.
    }
}
