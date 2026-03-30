-- Origen: {Origen} | Destino: {Destino}
-- Migración de actividades de Terapia Ocupacional a la tabla de incidencias global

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
    13 -- ID específico para Terapia Ocupacional en la base de destino
FROM {Origen}.dbo.ResiActTOC rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.ActividadesTOC af
    ON af.IDActividad = rf.IDActividad
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Indispensable para que la web marque el número de filas procesadas
SELECT @@ROWCOUNT AS FilasAfectadas;