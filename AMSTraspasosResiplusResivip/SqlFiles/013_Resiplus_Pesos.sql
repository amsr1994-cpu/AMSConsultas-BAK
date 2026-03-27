INSERT INTO AyFaResidenciaGestora.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Peso
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Peso
FROM DatosResidencia_001_01.dbo.ResiPeso rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

