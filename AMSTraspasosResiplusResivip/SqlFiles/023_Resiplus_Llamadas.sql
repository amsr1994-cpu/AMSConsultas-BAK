-- Origen: {Origen} | Destino: {Destino}
-- Migración del histórico de llamadas (inicio, fin y contacto) de los residentes

INSERT INTO {Destino}.dbo.Llamadas 
(
    ResidenteId,
    FechaHoraInicio,
    FechaHoraFin,
    Destinatario,
    Observaciones
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHoraLlamadaInicio,
    rf.FechaHoraLlamadaFin,
    rf.Contacto,
    rf.Observaciones
FROM {Origen}.dbo.RegistroLlamadas rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;