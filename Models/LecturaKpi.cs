using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ALOControlEstadistica.Models {
    [Keyless]
    public class LecturaKpi {
        public string Titulo { get; set; } = string.Empty;
        public string Consulta { get; set; } = string.Empty;
        public string Icono { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
    }
}