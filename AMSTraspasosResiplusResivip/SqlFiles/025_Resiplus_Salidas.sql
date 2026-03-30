-- Origen: {Origen} | Destino: {Destino}
-- Migración del histórico de salidas, incluyendo destino y medio de transporte

INSERT INTO {Destino}.dbo.Salidas 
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
    -- Concatenación segura de Observaciones + Destino + Transporte
    COALESCE(CAST(rf.Observaciones AS NVARCHAR(MAX)), '') + 
    CASE WHEN rf.LugarDestino IS NOT NULL THEN ' Destino: ' + rf.LugarDestino ELSE '' END +
    CASE WHEN rf.MedioTransporte IS NOT NULL THEN ', Medio trasporte: ' + rf.MedioTransporte ELSE '' END,
    rf.MotivoSalida
FROM {Origen}.dbo.SalidasResidentes rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;