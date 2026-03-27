INSERT INTO AyFaResidenciaGestora.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    FrecuenciaCardiaca
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Pulso
FROM DatosResidencia_001_01.dbo.ResiPulso rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;