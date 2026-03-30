-- Origen: {Origen} | Destino: {Destino}
-- Migración de registros de temperatura a la tabla de Constantes

INSERT INTO {Destino}.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Temperatura
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Temperatura
FROM {Origen}.dbo.ResiTemperatura rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;