INSERT INTO AyFaResidenciaGestora.dbo.Llamadas 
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
FROM DatosResidencia_001_01.dbo.RegistroLlamadas rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

