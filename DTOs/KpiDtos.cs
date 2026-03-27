namespace ALOControlEstadistica.DTOs {
    public class RendimientoConsultasDto {
        public string Consulta { get; set; }
        public long CpuPorConsulta { get; set; }
        public long TiempoPromedioEjecucion { get; set; }
    }

    public class UsoRecursosServidorDto {
        public int UsoDeCpuDelServidor { get; set; }
        public long PageLifeExpectancy { get; set; }
        public long UsoDeMemoriaMB { get; set; }
    }

    public class RendimientoDiscoIoDto {
        public string BaseDeDatos { get; set; }
        public int LatenciaDeLecturaMs { get; set; }
        public int LatenciaDeEscrituraMs { get; set; }
    }

    public class SeguridadDto {
        public DateTime EventTime { get; set; }
        public string DescripcionDelEvento { get; set; }
        public string UsoDeCuentasPrivilegiadas { get; set; }
    }

    public class ConcurrenciaBloqueosDto {
        public int LongestBlockingSession { get; set; }
        public long TiempoPromedioDeEspera { get; set; }
        public int NumeroDeConexionesActivas { get; set; }
    }

    public class MantenimientoSaludDto {
        public string Tabla { get; set; }
        public string Indice { get; set; }
        public decimal FragmentacionDeIndices { get; set; }
    }

    public class QueryStoreDto {
        public int QueryId { get; set; }
        public string QuerySqlText { get; set; }
        public long TopConsultasPorFrecuencia { get; set; }
    }

    public class DisponibilidadDto {
        public string NombreGrupoDisponibilidad { get; set; }
        public string EstadoDeReplicaAlwaysOn { get; set; }
        public string EstadoSincronizacion { get; set; }
    }
}