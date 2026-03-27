INSERT INTO AyFaResidenciaGestora.dbo.Incidencias 
(
    ResidenteId,
    Descripcion,
    FechaInsercion,
    FechaRegistro,
    IdTipoIncidencia
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    'Actividad realizada: ' + CAST(af.Actividad AS NVARCHAR(MAX))
        + CASE 
            WHEN rf.Observaciones IS NULL OR LTRIM(RTRIM(CAST(rf.Observaciones AS NVARCHAR(MAX)))) = ''
            THEN ''
            ELSE ' ,Observaciones: ' + CAST(rf.Observaciones AS NVARCHAR(MAX))
          END,
    rf.Fecha,
    rf.Fecha,
    15
FROM DatosResidencia_001_01.dbo.ResiActPSICO rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.ActividadesPSICO af
    ON af.IDActividad = rf.IDActividad
WHERE r.IdResidenteResiteVIP IS NOT NULL;