INSERT INTO AyFaResidenciaGestora.dbo.Vacunas 
(
    ResidenteId,
    TipoVacuna,
    FechaVacuna,
    Observaciones,
    Activo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    v.Vacuna,
    rf.FechaHora,
    rf.Observaciones,
    1
FROM DatosResidencia_001_01.dbo.ResiVacunas rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.Vacunas v
    ON rf.IDVacuna = v.IDVacuna
WHERE r.IdResidenteResiteVIP IS NOT NULL;