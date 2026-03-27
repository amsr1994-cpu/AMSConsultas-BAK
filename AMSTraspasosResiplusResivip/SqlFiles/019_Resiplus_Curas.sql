INSERT INTO AyFaResidenciaGestora.dbo.Curas 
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
    CONVERT(date, FechaHora),
    CONVERT(date, FechaHora),
    1,
    'Tratamiento enfermeria: ' + COALESCE(TtoEnfermeria, '*') + ' Observaciones: ' + COALESCE(rf.Observaciones, '*') + 
    ' Origen: ' + COALESCE(co.Origen, '*') + 
    ' Estadio: ' + COALESCE(ce.Estadio, '*') + 
    ' Estado local: ' + COALESCE(cel.EstadoLocal, '*'),
    COALESCE(lo.Localizacion, '*')
FROM DatosResidencia_001_01.dbo.[ResiCuras] rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.CurasOrigen co
    ON rf.IDOrigen = co.IDOrigen
LEFT JOIN DatosResidencia_001_01.dbo.CurasLocalizacion lo
    ON rf.IDLocalizacion = lo.IDLocalizacion
LEFT JOIN DatosResidencia_001_01.dbo.CurasEstadio ce
    ON rf.IDEstadio = ce.IDEstadio
LEFT JOIN DatosResidencia_001_01.dbo.CurasEstadoLocal cel
    ON rf.IDEstadoLocal = cel.IDEstadoLocal
WHERE r.IdResidenteResiteVIP IS NOT NULL;