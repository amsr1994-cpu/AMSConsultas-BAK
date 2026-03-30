-- Origen: {Origen} | Destino: {Destino}
-- Migración de niveles de glucemia a la tabla general de Constantes

INSERT INTO {Destino}.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Glucemia
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Glucemia
FROM {Origen}.dbo.ResiGlucemia rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;