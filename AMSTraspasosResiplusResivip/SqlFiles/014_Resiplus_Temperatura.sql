INSERT INTO AyFaResidenciaGestora.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Temperatura
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Temperatura
FROM DatosResidencia_001_01.dbo.ResiTemperatura rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

