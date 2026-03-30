-- Origen: {Origen} | Destino: {Destino}
-- Migración del registro detallado de curas y heridas

INSERT INTO {Destino}.dbo.Curas 
(
    ResidenteId,
    FechaInicio,
    FechaFin,
    Activo,
    Observaciones,
    CuraARealizar
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    CONVERT(date, rf.FechaHora),
    CONVERT(date, rf.FechaHora),
    1,
    'Tratamiento enfermeria: ' + COALESCE(rf.TtoEnfermeria, '*') + 
    ' Observaciones: ' + COALESCE(rf.Observaciones, '*') + 
    ' Origen: ' + COALESCE(co.Origen, '*') + 
    ' Estadio: ' + COALESCE(ce.Estadio, '*') + 
    ' Estado local: ' + COALESCE(cel.EstadoLocal, '*'),
    COALESCE(lo.Localizacion, '*')
FROM {Origen}.dbo.[ResiCuras] rf
INNER JOIN {Origen}.dbo.Residentes r -- Corregido: antes estaba el nombre fijo
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.CurasOrigen co
    ON rf.IDOrigen = co.IDOrigen
LEFT JOIN {Origen}.dbo.CurasLocalizacion lo
    ON rf.IDLocalizacion = lo.IDLocalizacion
LEFT JOIN {Origen}.dbo.CurasEstadio ce -- Corregido: añadido el punto (.)
    ON rf.IDEstadio = ce.IDEstadio
LEFT JOIN {Origen}.dbo.CurasEstadoLocal cel
    ON rf.IDEstadoLocal = cel.IDEstadoLocal
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Indispensable para la web
SELECT @@ROWCOUNT AS FilasAfectadas;