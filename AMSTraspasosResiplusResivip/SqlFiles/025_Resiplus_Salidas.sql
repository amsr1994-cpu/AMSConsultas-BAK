INSERT INTO AyFaResidenciaGestora.dbo.Salidas 
(
    ResidenteId,
    FechaHoraSalida,
    FechaHoraEntrada,
    Acompañantes,
    Observaciones,
    Motivo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHoraSalida,
    rf.FechaHoraEntrada,
    rf.Acompanante,
    COALESCE(CAST(rf.Observaciones AS NVARCHAR(MAX)), '') + 
    CASE WHEN rf.LugarDestino IS NOT NULL THEN ' Destino: ' + rf.LugarDestino ELSE '' END +
    CASE WHEN rf.MedioTransporte IS NOT NULL THEN ', Medio trasporte: ' + rf.MedioTransporte ELSE '' END,
    rf.MotivoSalida
FROM DatosResidencia_001_01.dbo.SalidasResidentes rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;
