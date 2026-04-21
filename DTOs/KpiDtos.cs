namespace ALOControlEstadistica.DTOs {
    // 1. La de recursos que ya usábamos
    public class UsoRecursosServidorDto {
        public double UsoCpuDelServidor { get; set; }
        public double MemoriaEnUsoMB { get; set; }
        public double PageLifeExpectancy { get; set; }
    }

    // 2. La de seguridad (NUEVA)
    public class SeguridadDto {
        public int IntentosLoginFallidos { get; set; }
        public int UsuariosBloqueados { get; set; }
        public int AccesosSospechosos { get; set; }
    }

    // 3. La de mantenimiento (NUEVA)
    public class MantenimientoDto {
        public double FragmentacionIndicesPorcentaje { get; set; }
        public DateTime UltimaCopiaSeguridad { get; set; }
        public int EspacioLibreBaseDatosMB { get; set; }
    }
    // Añade esto al final del namespace ALOControlEstadistica.DTOs
    public class KpiResultadoDto {
        public object Configuracion { get; set; } // Aquí irá tu KpiConfig con la Categoria
        public List<Dictionary<string, object>> Datos { get; set; }
    }
}