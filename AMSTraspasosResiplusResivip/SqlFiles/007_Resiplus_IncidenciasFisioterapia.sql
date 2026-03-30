-- Origen: {Origen} (Resiplus) | Destino: {Destino} (Resivip)

INSERT INTO {Destino}.dbo.Incidencias 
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
    16 -- Id fijo para este tipo de incidencia en la gestora
FROM {Origen}.dbo.ResiActFISIO rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.ActividadesFISIO af
    ON af.IDActividad = rf.IDActividad
WHERE r.IdResidenteResiteVIP IS NOT NULL;-- Created by GitHub Copilot in SSMS - review carefully before executing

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
    16
FROM DatosResidencia_001_01.dbo.ResiActFISIO rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.ActividadesFISIO af
    ON af.IDActividad = rf.IDActividad
WHERE r.IdResidenteResiteVIP IS NOT NULL;