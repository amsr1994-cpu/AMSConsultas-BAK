-- Origen: {Origen} | Destino: {Destino}
-- Migración de registros de Pulso / Frecuencia Cardíaca a la tabla de Constantes

INSERT INTO {Destino}.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    FrecuenciaCardiaca
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Pulso
FROM {Origen}.dbo.ResiPulso rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;