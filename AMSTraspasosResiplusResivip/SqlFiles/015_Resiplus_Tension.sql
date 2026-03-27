INSERT INTO AyFaResidenciaGestora.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Tension
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    CAST(CAST(rf.Sistolica AS INT) AS VARCHAR(10)) + '/' + CAST(CAST(rf.Diastolica AS INT) AS VARCHAR(10))
FROM DatosResidencia_001_01.dbo.ResiTension rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;